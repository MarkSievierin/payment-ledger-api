namespace PaymentLedger.Domain.Ledger;

public sealed record LedgerEntry
{
    public LedgerEntry(
        string account,
        LedgerDirection direction,
        long amountMinor,
        string currency,
        string? feeType = null)
    {
        if (string.IsNullOrWhiteSpace(account))
        {
            throw new ArgumentException("Account is required.", nameof(account));
        }

        if (amountMinor <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amountMinor), "Amount must be positive.");
        }

        if (string.IsNullOrWhiteSpace(currency))
        {
            throw new ArgumentException("Currency is required.", nameof(currency));
        }

        Account = account;
        Direction = direction;
        AmountMinor = amountMinor;
        Currency = currency;
        FeeType = feeType;
    }

    public string Account { get; }
    public LedgerDirection Direction { get; }
    public long AmountMinor { get; }
    public string Currency { get; }
    public string? FeeType { get; }
}
