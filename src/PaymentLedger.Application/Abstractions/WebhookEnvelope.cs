namespace PaymentLedger.Application.Abstractions;

public sealed record WebhookEnvelope(
    string ProviderEventId,
    string EventType,
    string ProviderPaymentId,
    long AmountMinor,
    string Currency,
    DateTimeOffset OccurredAt,
    string Payload);
