using PaymentLedger.Domain.Fees;

namespace PaymentLedger.Application.Abstractions;

public interface IFeeRateProvider
{
    Task<FeeRate?> GetApplicableAsync(
        string feeType,
        DateTimeOffset occurredAt,
        CancellationToken cancellationToken = default);
}
