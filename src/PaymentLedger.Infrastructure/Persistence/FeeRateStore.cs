using Microsoft.EntityFrameworkCore;
using PaymentLedger.Domain;
using PaymentLedger.Domain.Fees;
using PaymentLedger.Infrastructure.Persistence.Entities;
using PaymentLedger.Application.Abstractions;

namespace PaymentLedger.Infrastructure.Persistence;

public sealed class FeeRateStore(PaymentLedgerDbContext db) : IFeeRateProvider
{
    public async Task<FeeRate?> GetApplicableAsync(
        string feeType,
        DateTimeOffset occurredAt,
        CancellationToken cancellationToken = default)
    {
        var record = await db.FeeRates
            .AsNoTracking()
            .Where(item => item.FeeType == feeType)
            .Where(item => item.ValidFrom <= occurredAt)
            .Where(item => item.ValidTo == null || item.ValidTo > occurredAt)
            .OrderByDescending(item => item.ValidFrom)
            .FirstOrDefaultAsync(cancellationToken);

        return record is null
            ? null
            : new FeeRate(record.FeeType, record.AmountMinor, CurrencyCodes.Parse(record.Currency), record.ValidFrom, record.ValidTo);
    }

    public async Task AddAsync(FeeRateRecord record, CancellationToken cancellationToken = default)
    {
        _ = new FeeRate(record.FeeType, record.AmountMinor, CurrencyCodes.Parse(record.Currency), record.ValidFrom, record.ValidTo);

        var newEnd = record.ValidTo ?? DateTimeOffset.MaxValue;
        var overlaps = await db.FeeRates.AnyAsync(
            item => item.FeeType == record.FeeType
                && item.ValidFrom < newEnd
                && record.ValidFrom < (item.ValidTo ?? DateTimeOffset.MaxValue),
            cancellationToken);

        if (overlaps)
        {
            throw new InvalidOperationException("Fee rate validity interval overlaps an existing rate.");
        }

        db.FeeRates.Add(record);
        await db.SaveChangesAsync(cancellationToken);
    }
}
