namespace PaymentLedger.Domain;

public enum Currency
{
    Usd = 1
}

public static class CurrencyCodes
{
    public static string ToCode(this Currency currency) => currency switch
    {
        Currency.Usd => "USD",
        _ => throw new ArgumentOutOfRangeException(nameof(currency), currency, "Unsupported currency.")
    };

    public static Currency Parse(string code) => code.Trim().ToUpperInvariant() switch
    {
        "USD" => Currency.Usd,
        _ => throw new ArgumentException($"Unsupported currency '{code}'.", nameof(code))
    };
}
