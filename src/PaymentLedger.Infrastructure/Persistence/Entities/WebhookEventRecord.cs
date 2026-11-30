namespace PaymentLedger.Infrastructure.Persistence.Entities;

public sealed class WebhookEventRecord
{
    public Guid Id { get; set; }
    public string ProviderEventId { get; set; } = string.Empty;
    public string EventType { get; set; } = string.Empty;
    public string ProviderPaymentId { get; set; } = string.Empty;
    public long AmountMinor { get; set; }
    public string Currency { get; set; } = string.Empty;
    public DateTimeOffset OccurredAt { get; set; }
    public string Payload { get; set; } = string.Empty;
    public WebhookEventStatus Status { get; set; }
    public int Attempts { get; set; }
    public string? LastError { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
    public DateTimeOffset? ProcessedAt { get; set; }
}
