using PaymentLedger.Domain;

namespace PaymentLedger.Domain.Fees;

public sealed record FeeRate
{
    public FeeRate(
        string feeType,
        long amountMinor,
        Currency currency,
        DateTimeOffset validFrom,
        DateTimeOffset? validTo = null)
    {
        if (string.IsNullOrWhiteSpace(feeType))
        {
            throw new ArgumentException("Fee type is required.", nameof(feeType));
        }

        if (amountMinor <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amountMinor), "Fee amount must be positive.");
        }

        if (validTo <= validFrom)
        {
            throw new ArgumentException("ValidTo must be after ValidFrom.", nameof(validTo));
        }

        FeeType = feeType;
        AmountMinor = amountMinor;
        Currency = currency;
        ValidFrom = validFrom;
        ValidTo = validTo;
    }

    public string FeeType { get; }
    public long AmountMinor { get; }
    public Currency Currency { get; }
    public DateTimeOffset ValidFrom { get; }
    public DateTimeOffset? ValidTo { get; }
}
