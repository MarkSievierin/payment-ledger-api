using PaymentLedger.Domain.Fees;
using PaymentLedger.Domain.Ledger;

namespace PaymentLedger.UnitTests.Domain;

public sealed class LedgerTests
{
    [Fact]
    public void Payment_journal_is_balanced()
    {
        var journal = Journal.Create(
            new LedgerEntry("psp_clearing", LedgerDirection.Debit, 10_000, "USD"),
            new LedgerEntry("merchant_payable", LedgerDirection.Credit, 10_000, "USD"));

        Assert.True(journal.IsBalanced);
    }

    [Fact]
    public void Auth_fee_is_a_separate_revenue_flow()
    {
        var journal = Journal.Create(
            new LedgerEntry("merchant_payable", LedgerDirection.Debit, 150, "USD", "auth_fee"),
            new LedgerEntry("platform_auth_fee_revenue", LedgerDirection.Credit, 150, "USD", "auth_fee"));

        Assert.True(journal.IsBalanced);
        Assert.All(journal.Entries, entry => Assert.Equal("auth_fee", entry.FeeType));
    }

    [Fact]
    public void Alert_fee_is_a_separate_revenue_flow()
    {
        var journal = Journal.Create(
            new LedgerEntry("merchant_payable", LedgerDirection.Debit, 3_500, "USD", "alert_fee"),
            new LedgerEntry("platform_alert_fee_revenue", LedgerDirection.Credit, 3_500, "USD", "alert_fee"));

        Assert.True(journal.IsBalanced);
        Assert.All(journal.Entries, entry => Assert.Equal("alert_fee", entry.FeeType));
    }

    [Fact]
    public void Unbalanced_journal_is_rejected()
    {
        Assert.Throws<InvalidOperationException>(() => Journal.Create(
            new LedgerEntry("psp_clearing", LedgerDirection.Debit, 10_000, "USD"),
            new LedgerEntry("merchant_payable", LedgerDirection.Credit, 9_999, "USD")));
    }

    [Fact]
    public void Fee_rate_uses_minor_units_and_usd()
    {
        var rate = new FeeRate("auth_fee", 150, "USD", DateTimeOffset.UtcNow);

        Assert.Equal(150, rate.AmountMinor);
        Assert.Equal("USD", rate.Currency);
    }

    [Fact]
    public void Non_usd_fee_rate_is_rejected()
    {
        Assert.Throws<ArgumentException>(() => new FeeRate("auth_fee", 150, "EUR", DateTimeOffset.UtcNow));
    }
}
