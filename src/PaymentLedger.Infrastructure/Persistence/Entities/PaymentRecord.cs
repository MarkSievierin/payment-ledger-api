namespace PaymentLedger.Infrastructure.Persistence.Entities;

public sealed class PaymentRecord
{
    public Guid Id { get; set; }
    public string ProviderPaymentId { get; set; } = string.Empty;
    public long AmountMinor { get; set; }
    public string Currency { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<LedgerEntryRecord> LedgerEntries { get; set; } = new List<LedgerEntryRecord>();
}
