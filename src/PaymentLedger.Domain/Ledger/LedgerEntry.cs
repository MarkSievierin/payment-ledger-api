using PaymentLedger.Domain;

namespace PaymentLedger.Domain.Ledger;

public sealed record LedgerEntry
{
    public LedgerEntry(
        LedgerAccount account,
        LedgerDirection direction,
        long amountMinor,
        Currency currency,
        string? feeType = null)
    {
        if (amountMinor <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amountMinor), "Amount must be positive.");
        }

        Account = account;
        Direction = direction;
        AmountMinor = amountMinor;
        Currency = currency;
        FeeType = feeType;
    }

    public LedgerAccount Account { get; }
    public LedgerDirection Direction { get; }
    public long AmountMinor { get; }
    public Currency Currency { get; }
    public string? FeeType { get; }
}
