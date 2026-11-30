namespace PaymentLedger.Application.Abstractions;

public interface IWebhookInbox
{
    Task<InboxWriteResult> CreateOrGetAsync(
        WebhookEnvelope envelope,
        CancellationToken cancellationToken = default);
}

public sealed record InboxWriteResult(Guid EventId, bool Created);
