using Microsoft.EntityFrameworkCore;
using PaymentLedger.Application.Abstractions;
using PaymentLedger.Infrastructure.Persistence.Entities;

namespace PaymentLedger.Infrastructure.Persistence;

public sealed class WebhookInboxStore(PaymentLedgerDbContext db) : IWebhookInbox
{
    public async Task<InboxWriteResult> CreateOrGetAsync(
        WebhookEnvelope envelope,
        CancellationToken cancellationToken = default)
    {
        var existing = await db.WebhookEvents.SingleOrDefaultAsync(
            item => item.ProviderEventId == envelope.ProviderEventId,
            cancellationToken);

        if (existing is not null)
        {
            return new InboxWriteResult(existing.Id, false);
        }

        var status = PaymentEventTypeClassifier.Classify(envelope.EventType) is not PaymentEventType.Unsupported
            ? WebhookEventStatus.Pending
            : WebhookEventStatus.Unsupported;

        var record = new WebhookEventRecord
        {
            Id = Guid.NewGuid(),
            ProviderEventId = envelope.ProviderEventId,
            EventType = envelope.EventType,
            ProviderPaymentId = envelope.ProviderPaymentId,
            AmountMinor = envelope.AmountMinor,
            Currency = envelope.Currency,
            OccurredAt = envelope.OccurredAt,
            Payload = envelope.Payload,
            Status = status,
            ReceivedAt = DateTimeOffset.UtcNow
        };

        db.WebhookEvents.Add(record);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return new InboxWriteResult(record.Id, true);
        }
        catch (DbUpdateException)
        {
            db.Entry(record).State = EntityState.Detached;
            existing = await db.WebhookEvents.SingleAsync(
                item => item.ProviderEventId == envelope.ProviderEventId,
                cancellationToken);
            return new InboxWriteResult(existing.Id, false);
        }
    }
}
