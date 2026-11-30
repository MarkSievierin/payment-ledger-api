using Microsoft.EntityFrameworkCore;
using PaymentLedger.Application.Abstractions;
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

        if (webhook.EventType == "payment.authorized")
        {
            await ProcessAuthorizedAsync(webhook, cancellationToken);
        }
        else if (webhook.EventType == "payment.alerted")
        {
            await ProcessAlertedAsync(webhook, cancellationToken);
        }
        else
        {
            webhook.Status = WebhookEventStatus.Unsupported;
        }

        webhook.Status = WebhookEventStatus.Processed;
        webhook.ProcessedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task ProcessAuthorizedAsync(WebhookEventRecord webhook, CancellationToken cancellationToken)
    {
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
            Currency = webhook.Currency,
            Status = "Authorized",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        db.Payments.Add(payment);

        AddJournal(
            payment.Id,
            webhook.Currency,
            new LedgerEntry("psp_clearing", LedgerDirection.Debit, webhook.AmountMinor, webhook.Currency),
            new LedgerEntry("merchant_payable", LedgerDirection.Credit, webhook.AmountMinor, webhook.Currency),
            new LedgerEntry("merchant_payable", LedgerDirection.Debit, authRate.AmountMinor, webhook.Currency, "auth_fee"),
            new LedgerEntry("platform_auth_fee_revenue", LedgerDirection.Credit, authRate.AmountMinor, webhook.Currency, "auth_fee"));
    }

    private async Task ProcessAlertedAsync(WebhookEventRecord webhook, CancellationToken cancellationToken)
    {
        var payment = await db.Payments
            .SingleOrDefaultAsync(item => item.ProviderPaymentId == webhook.ProviderPaymentId, cancellationToken)
            ?? throw new InvalidOperationException("Cannot alert a payment that does not exist.");

        var alertRate = await new FeeRateStore(db).GetApplicableAsync("alert_fee", webhook.OccurredAt, cancellationToken)
            ?? throw new InvalidOperationException("No applicable alert_fee rate was found.");

        AddJournal(
            payment.Id,
            webhook.Currency,
            new LedgerEntry("merchant_payable", LedgerDirection.Debit, alertRate.AmountMinor, webhook.Currency, "alert_fee"),
            new LedgerEntry("platform_alert_fee_revenue", LedgerDirection.Credit, alertRate.AmountMinor, webhook.Currency, "alert_fee"));

        payment.UpdatedAt = DateTimeOffset.UtcNow;
    }

    private void AddJournal(Guid paymentId, string currency, params LedgerEntry[] entries)
    {
        var journal = Journal.Create(entries);
        var journalId = Guid.NewGuid();

        db.LedgerEntries.AddRange(journal.Entries.Select(entry => new LedgerEntryRecord
        {
            Id = Guid.NewGuid(),
            PaymentId = paymentId,
            JournalId = journalId,
            Account = entry.Account,
            Direction = entry.Direction.ToString().ToLowerInvariant(),
            AmountMinor = entry.AmountMinor,
            Currency = currency,
            FeeType = entry.FeeType,
            CreatedAt = DateTimeOffset.UtcNow
        }));
    }
}
