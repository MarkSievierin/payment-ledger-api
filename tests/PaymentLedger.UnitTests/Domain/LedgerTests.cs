using PaymentLedger.Domain;
using PaymentLedger.Domain.Fees;
using PaymentLedger.Domain.Ledger;

namespace PaymentLedger.UnitTests.Domain;

public sealed class LedgerTests
{
    [Fact]
    public void Payment_journal_is_balanced()
    {
        var journal = Journal.Create(
            new LedgerEntry(LedgerAccount.PspClearing, LedgerDirection.Debit, 10_000, Currency.Usd),
            new LedgerEntry(LedgerAccount.MerchantPayable, LedgerDirection.Credit, 10_000, Currency.Usd));

        Assert.True(journal.IsBalanced);
    }

    [Fact]
    public void Auth_fee_is_a_separate_revenue_flow()
    {
        var journal = Journal.Create(
            new LedgerEntry(LedgerAccount.MerchantPayable, LedgerDirection.Debit, 150, Currency.Usd, "auth_fee"),
            new LedgerEntry(LedgerAccount.PlatformAuthFeeRevenue, LedgerDirection.Credit, 150, Currency.Usd, "auth_fee"));

        Assert.True(journal.IsBalanced);
        Assert.All(journal.Entries, entry => Assert.Equal("auth_fee", entry.FeeType));
    }

    [Fact]
    public void Alert_fee_is_a_separate_revenue_flow()
    {
        var journal = Journal.Create(
            new LedgerEntry(LedgerAccount.MerchantPayable, LedgerDirection.Debit, 3_500, Currency.Usd, "alert_fee"),
            new LedgerEntry(LedgerAccount.PlatformAlertFeeRevenue, LedgerDirection.Credit, 3_500, Currency.Usd, "alert_fee"));

        Assert.True(journal.IsBalanced);
        Assert.All(journal.Entries, entry => Assert.Equal("alert_fee", entry.FeeType));
    }

    [Fact]
    public void Unbalanced_journal_is_rejected()
    {
        Assert.Throws<InvalidOperationException>(() => Journal.Create(
            new LedgerEntry(LedgerAccount.PspClearing, LedgerDirection.Debit, 10_000, Currency.Usd),
            new LedgerEntry(LedgerAccount.MerchantPayable, LedgerDirection.Credit, 9_999, Currency.Usd)));
    }

    [Fact]
    public void Fee_rate_uses_minor_units_and_usd()
    {
        var rate = new FeeRate("auth_fee", 150, Currency.Usd, DateTimeOffset.UtcNow);

        Assert.Equal(150, rate.AmountMinor);
        Assert.Equal(Currency.Usd, rate.Currency);
    }

    [Fact]
    public void Unknown_currency_code_is_rejected()
    {
        Assert.Throws<ArgumentException>(() => CurrencyCodes.Parse("EUR"));
    }
}
