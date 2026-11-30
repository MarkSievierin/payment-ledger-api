using Microsoft.EntityFrameworkCore;
using PaymentLedger.Application.Abstractions;
using PaymentLedger.Infrastructure.Persistence;
using PaymentLedger.Infrastructure.Persistence.Entities;

namespace PaymentLedger.Infrastructure.Workers;

public sealed class WebhookEventWorker(PaymentLedgerDbContext db, ILedgerProcessor processor)
{
    public async Task<bool> ProcessPendingOnceAsync(CancellationToken cancellationToken = default)
    {
        WebhookEventRecord? webhook;

        await using (var reservation = await db.Database.BeginTransactionAsync(cancellationToken))
        {
            webhook = await db.WebhookEvents
                .FromSqlRaw("""
                    SELECT *
                    FROM "webhook_events"
                    WHERE "Status" IN ('Pending', 'Failed')
                    ORDER BY "ReceivedAt"
                    LIMIT 1
                    FOR UPDATE SKIP LOCKED
                    """)
                .SingleOrDefaultAsync(cancellationToken);

            if (webhook is null)
            {
                await reservation.CommitAsync(cancellationToken);
                return false;
            }

            webhook.Status = WebhookEventStatus.Processing;
            webhook.Attempts++;
            await db.SaveChangesAsync(cancellationToken);
            await reservation.CommitAsync(cancellationToken);
        }

        try
        {
            await processor.ProcessAsync(webhook.Id, cancellationToken);
            webhook.Status = WebhookEventStatus.Processed;
            webhook.ProcessedAt = DateTimeOffset.UtcNow;
            webhook.LastError = null;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            webhook.Status = webhook.Attempts >= 3
                ? WebhookEventStatus.DeadLetter
                : WebhookEventStatus.Failed;
            webhook.LastError = exception.Message;
            await db.SaveChangesAsync(cancellationToken);
            throw;
        }

        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
