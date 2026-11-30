namespace PaymentLedger.Infrastructure.Persistence.Entities;

public enum WebhookEventStatus
{
    Pending = 1,
    Processing = 2,
    Processed = 3,
    Failed = 4,
    Unsupported = 5,
    DeadLetter = 6
}
