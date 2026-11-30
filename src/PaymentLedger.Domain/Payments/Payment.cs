namespace PaymentLedger.Domain.Payments;

public sealed record Payment(
    Guid Id,
    string ProviderPaymentId,
    long AmountMinor,
    string Currency,
    PaymentStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
