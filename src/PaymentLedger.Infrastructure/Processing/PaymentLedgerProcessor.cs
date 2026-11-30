using Microsoft.EntityFrameworkCore;
using PaymentLedger.Application.Abstractions;
using PaymentLedger.Domain;
using PaymentLedger.Domain.Ledger;
using PaymentLedger.Infrastructure.Persistence;
using PaymentLedger.Infrastructure.Persistence.Entities;

namespace PaymentLedger.Infrastructure.Processing;

public sealed class PaymentLedgerProcessor(PaymentLedgerDbContext db) : ILedgerProcessor
{
    public async Task ProcessAsync(Guid eventId, CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var webhook = await db.WebhookEvents
            .SingleAsync(item => item.Id == eventId, cancellationToken);

        if (webhook.Status is WebhookEventStatus.Processed or WebhookEventStatus.Unsupported)
        {
            return;
        }

        switch (PaymentEventTypeClassifier.Classify(webhook.EventType))
        {
            case PaymentEventType.Authorized:
                await ProcessAuthorizedAsync(webhook, cancellationToken);
                break;
            case PaymentEventType.Alerted:
                await ProcessAlertedAsync(webhook, cancellationToken);
                break;
            default:
                webhook.Status = WebhookEventStatus.Unsupported;
                webhook.ProcessedAt = DateTimeOffset.UtcNow;
                await db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return;
        }

        webhook.Status = WebhookEventStatus.Processed;
        webhook.ProcessedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task ProcessAuthorizedAsync(WebhookEventRecord webhook, CancellationToken cancellationToken)
    {
        var currency = CurrencyCodes.Parse(webhook.Currency);
        var existingPayment = await db.Payments
            .SingleOrDefaultAsync(item => item.ProviderPaymentId == webhook.ProviderPaymentId, cancellationToken);

        if (existingPayment is not null)
        {
            return;
        }

        var authRate = await new FeeRateStore(db).GetApplicableAsync("auth_fee", webhook.OccurredAt, cancellationToken)
            ?? throw new InvalidOperationException("No applicable auth_fee rate was found.");

        var payment = new PaymentRecord
        {
            Id = Guid.NewGuid(),
            ProviderPaymentId = webhook.ProviderPaymentId,
            AmountMinor = webhook.AmountMinor,
            Currency = currency.ToCode(),
            Status = "Authorized",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        db.Payments.Add(payment);

        AddJournal(
            payment.Id,
            currency,
            new LedgerEntry(LedgerAccount.PspClearing, LedgerDirection.Debit, webhook.AmountMinor, currency),
            new LedgerEntry(LedgerAccount.MerchantPayable, LedgerDirection.Credit, webhook.AmountMinor, currency),
            new LedgerEntry(LedgerAccount.MerchantPayable, LedgerDirection.Debit, authRate.AmountMinor, currency, "auth_fee"),
            new LedgerEntry(LedgerAccount.PlatformAuthFeeRevenue, LedgerDirection.Credit, authRate.AmountMinor, currency, "auth_fee"));
    }

    private async Task ProcessAlertedAsync(WebhookEventRecord webhook, CancellationToken cancellationToken)
    {
        var currency = CurrencyCodes.Parse(webhook.Currency);
        var payment = await db.Payments
            .SingleOrDefaultAsync(item => item.ProviderPaymentId == webhook.ProviderPaymentId, cancellationToken)
            ?? throw new InvalidOperationException("Cannot alert a payment that does not exist.");

        var alertRate = await new FeeRateStore(db).GetApplicableAsync("alert_fee", webhook.OccurredAt, cancellationToken)
            ?? throw new InvalidOperationException("No applicable alert_fee rate was found.");

        AddJournal(
            payment.Id,
            currency,
            new LedgerEntry(LedgerAccount.MerchantPayable, LedgerDirection.Debit, alertRate.AmountMinor, currency, "alert_fee"),
            new LedgerEntry(LedgerAccount.PlatformAlertFeeRevenue, LedgerDirection.Credit, alertRate.AmountMinor, currency, "alert_fee"));

        payment.UpdatedAt = DateTimeOffset.UtcNow;
    }

    private void AddJournal(Guid paymentId, Currency currency, params LedgerEntry[] entries)
    {
        var journal = Journal.Create(entries);
        var journalId = Guid.NewGuid();

        db.LedgerEntries.AddRange(journal.Entries.Select(entry => new LedgerEntryRecord
        {
            Id = Guid.NewGuid(),
            PaymentId = paymentId,
            JournalId = journalId,
            Account = entry.Account.ToCode(),
            Direction = entry.Direction.ToString().ToLowerInvariant(),
            AmountMinor = entry.AmountMinor,
            Currency = currency.ToCode(),
            FeeType = entry.FeeType,
            CreatedAt = DateTimeOffset.UtcNow
        }));
    }
}
