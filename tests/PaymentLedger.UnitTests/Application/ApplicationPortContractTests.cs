using PaymentLedger.Application.Abstractions;

namespace PaymentLedger.UnitTests.Application;

public sealed class ApplicationPortContractTests
{
    [Fact]
    public void Application_exposes_the_expected_ports()
    {
        Assert.NotNull(typeof(IWebhookInbox));
        Assert.NotNull(typeof(ILedgerProcessor));
        Assert.NotNull(typeof(IFeeRateProvider));
        Assert.NotNull(typeof(IUnitOfWork));
    }
}
