using Microsoft.EntityFrameworkCore;
using PaymentLedger.Infrastructure.Persistence.Entities;

namespace PaymentLedger.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    private static readonly DateTimeOffset InitialValidFrom = DateTimeOffset.UnixEpoch;

    public static async Task SeedAsync(PaymentLedgerDbContext db, CancellationToken cancellationToken = default)
    {
        var initialRates = new[]
        {
            new FeeRateRecord
            {
                Id = Guid.Parse("00000000-0000-0000-0000-000000000001"),
                FeeType = "auth_fee",
                AmountMinor = 150,
                Currency = "USD",
                ValidFrom = InitialValidFrom,
                CreatedAt = InitialValidFrom
            },
            new FeeRateRecord
            {
                Id = Guid.Parse("00000000-0000-0000-0000-000000000002"),
                FeeType = "alert_fee",
                AmountMinor = 3_500,
                Currency = "USD",
                ValidFrom = InitialValidFrom,
                CreatedAt = InitialValidFrom
            }
        };

        foreach (var initialRate in initialRates)
        {
            var exists = await db.FeeRates.AnyAsync(
                item => item.FeeType == initialRate.FeeType && item.ValidFrom == initialRate.ValidFrom,
                cancellationToken);

            if (!exists)
            {
                db.FeeRates.Add(initialRate);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
