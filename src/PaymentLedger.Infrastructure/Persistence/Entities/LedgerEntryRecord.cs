namespace PaymentLedger.Infrastructure.Persistence.Entities;

public sealed class LedgerEntryRecord
{
    public Guid Id { get; set; }
    public Guid PaymentId { get; set; }
    public Guid JournalId { get; set; }
    public string Account { get; set; } = string.Empty;
    public string Direction { get; set; } = string.Empty;
    public long AmountMinor { get; set; }
    public string Currency { get; set; } = string.Empty;
    public string? FeeType { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public PaymentRecord? Payment { get; set; }
}
