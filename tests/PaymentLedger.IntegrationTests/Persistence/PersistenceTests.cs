using Microsoft.EntityFrameworkCore;
using PaymentLedger.Application.Abstractions;
using PaymentLedger.Infrastructure.Persistence;
using PaymentLedger.Infrastructure.Persistence.Entities;

namespace PaymentLedger.IntegrationTests.Persistence;

public sealed class PersistenceTests : IAsyncLifetime
{
    private readonly PaymentLedgerDbContext _db;

    public PersistenceTests()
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
    public async Task Provider_event_id_is_unique()
    {
        var eventId = Guid.NewGuid();
        _db.WebhookEvents.AddRange(
            NewEvent(eventId, "provider-event-1"),
            NewEvent(Guid.NewGuid(), "provider-event-1"));

        await Assert.ThrowsAsync<DbUpdateException>(() => _db.SaveChangesAsync());
    }

    [Fact]
    public async Task Seeder_is_idempotent()
    {
        await DatabaseSeeder.SeedAsync(_db);
        var firstCount = await _db.FeeRates.CountAsync();

        await DatabaseSeeder.SeedAsync(_db);
        var secondCount = await _db.FeeRates.CountAsync();

        Assert.Equal(2, firstCount);
        Assert.Equal(firstCount, secondCount);
    }

    [Fact]
    public async Task Create_or_get_returns_the_existing_event_for_duplicate_delivery()
    {
        var store = new WebhookInboxStore(_db);
        var envelope = new WebhookEnvelope(
            "provider-event-2",
            "payment.authorized",
            "payment-2",
            10_000,
            "USD",
            DateTimeOffset.UtcNow,
            "{}");

        var first = await store.CreateOrGetAsync(envelope);
        var duplicate = await store.CreateOrGetAsync(envelope);

        Assert.True(first.Created);
        Assert.False(duplicate.Created);
        Assert.Equal(first.EventId, duplicate.EventId);
        Assert.Equal(1, await _db.WebhookEvents.CountAsync(item => item.ProviderEventId == "provider-event-2"));
    }

    [Fact]
    public async Task Unsupported_event_is_saved_without_being_processable()
    {
        var store = new WebhookInboxStore(_db);
        var envelope = new WebhookEnvelope(
            "provider-event-unsupported",
            "payment.refunded",
            "payment-3",
            10_000,
            "USD",
            DateTimeOffset.UtcNow,
            "{}");

        var result = await store.CreateOrGetAsync(envelope);
        var saved = await _db.WebhookEvents.SingleAsync(item => item.Id == result.EventId);

        Assert.True(result.Created);
        Assert.Equal(WebhookEventStatus.Unsupported, saved.Status);
        Assert.Equal(0, saved.Attempts);
    }

    [Fact]
    public async Task Concurrent_create_or_get_creates_one_event()
    {
        var envelope = new WebhookEnvelope(
            "provider-event-concurrent",
            "payment.authorized",
            "payment-4",
            10_000,
            "USD",
            DateTimeOffset.UtcNow,
            "{}");

        var results = await Task.WhenAll(Enumerable.Range(0, 8).Select(async _ =>
        {
            await using var db = CreateDb();
            return await new WebhookInboxStore(db).CreateOrGetAsync(envelope);
        }));

        Assert.Single(results.Where(result => result.Created));
        Assert.Single(results.Select(result => result.EventId).Distinct());
        Assert.Equal(1, await _db.WebhookEvents.CountAsync(item => item.ProviderEventId == envelope.ProviderEventId));
    }

    private static WebhookEventRecord NewEvent(Guid id, string providerEventId) => new()
    {
        Id = id,
        ProviderEventId = providerEventId,
        EventType = "payment.authorized",
        ProviderPaymentId = "payment-1",
        AmountMinor = 10_000,
        Currency = "USD",
        OccurredAt = DateTimeOffset.UtcNow,
        Payload = "{}",
        Status = WebhookEventStatus.Pending,
        ReceivedAt = DateTimeOffset.UtcNow
    };

    private static PaymentLedgerDbContext CreateDb()
    {
        var connectionString = Environment.GetEnvironmentVariable("PAYMENT_LEDGER_TEST_CONNECTION")
            ?? "Host=localhost;Port=5432;Database=payment_ledger;Username=payment_ledger;Password=payment_ledger_local";

        var options = new DbContextOptionsBuilder<PaymentLedgerDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new PaymentLedgerDbContext(options);
    }
}
