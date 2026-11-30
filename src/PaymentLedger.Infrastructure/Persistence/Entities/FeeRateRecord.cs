namespace PaymentLedger.Infrastructure.Persistence.Entities;

public sealed class FeeRateRecord
{
    public Guid Id { get; set; }
    public string FeeType { get; set; } = string.Empty;
    public long AmountMinor { get; set; }
    public string Currency { get; set; } = string.Empty;
    public DateTimeOffset ValidFrom { get; set; }
    public DateTimeOffset? ValidTo { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
