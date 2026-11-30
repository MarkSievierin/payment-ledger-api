using Microsoft.EntityFrameworkCore;
using PaymentLedger.Infrastructure.Persistence;
using PaymentLedger.Infrastructure.Persistence.Entities;

namespace PaymentLedger.IntegrationTests.Persistence;

public sealed class FeeRateTests : IAsyncLifetime
{
    private readonly PaymentLedgerDbContext _db;

    public FeeRateTests()
    {
        var connectionString = Environment.GetEnvironmentVariable("PAYMENT_LEDGER_TEST_CONNECTION")
            ?? "Host=localhost;Port=5432;Database=payment_ledger;Username=payment_ledger;Password=payment_ledger_local";

        var options = new DbContextOptionsBuilder<PaymentLedgerDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        _db = new PaymentLedgerDbContext(options);
    }

    public async Task InitializeAsync()
    {
        await _db.Database.EnsureDeletedAsync();
        await _db.Database.EnsureCreatedAsync();
    }

    public Task DisposeAsync() => _db.DisposeAsync().AsTask();

    [Fact]
    public async Task Resolver_uses_the_rate_active_at_occurred_at()
    {
        _db.FeeRates.AddRange(
            Rate("auth_fee", 100, DateTimeOffset.Parse("2026-01-01T00:00:00Z"), DateTimeOffset.Parse("2026-02-01T00:00:00Z")),
            Rate("auth_fee", 150, DateTimeOffset.Parse("2026-02-01T00:00:00Z"), null));
        await _db.SaveChangesAsync();

        var resolver = new FeeRateStore(_db);
        var result = await resolver.GetApplicableAsync("auth_fee", DateTimeOffset.Parse("2026-01-15T00:00:00Z"));

        Assert.NotNull(result);
        Assert.Equal(100, result!.AmountMinor);
    }

    [Fact]
    public async Task Overlapping_rate_is_rejected()
    {
        var store = new FeeRateStore(_db);
        await store.AddAsync(Rate("alert_fee", 3_500, DateTimeOffset.Parse("2026-01-01T00:00:00Z"), null));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            store.AddAsync(Rate("alert_fee", 4_000, DateTimeOffset.Parse("2026-01-15T00:00:00Z"), null)));
    }

    [Fact]
    public async Task Non_usd_rate_is_rejected()
    {
        var store = new FeeRateStore(_db);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            store.AddAsync(Rate("auth_fee", 150, DateTimeOffset.UnixEpoch, null, "EUR")));
    }

    private static FeeRateRecord Rate(
        string feeType,
        long amountMinor,
        DateTimeOffset validFrom,
        DateTimeOffset? validTo,
        string currency = "USD") => new()
    {
        Id = Guid.NewGuid(),
        FeeType = feeType,
        AmountMinor = amountMinor,
        Currency = currency,
        ValidFrom = validFrom,
        ValidTo = validTo,
        CreatedAt = DateTimeOffset.UtcNow
    };
}
