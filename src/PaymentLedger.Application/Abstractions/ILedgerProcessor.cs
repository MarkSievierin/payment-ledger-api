namespace PaymentLedger.Application.Abstractions;

public interface ILedgerProcessor
{
    Task ProcessAsync(Guid eventId, CancellationToken cancellationToken = default);
}
