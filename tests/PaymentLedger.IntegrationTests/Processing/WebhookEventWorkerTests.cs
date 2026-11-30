using Microsoft.EntityFrameworkCore;
using PaymentLedger.Application.Abstractions;
using PaymentLedger.Infrastructure.Persistence;
using PaymentLedger.Infrastructure.Persistence.Entities;
using PaymentLedger.Infrastructure.Workers;

namespace PaymentLedger.IntegrationTests.Processing;

public sealed class WebhookEventWorkerTests : IAsyncLifetime
{
    private readonly PaymentLedgerDbContext _db;

    public WebhookEventWorkerTests()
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
    public void Hosted_worker_uses_dotnet_background_service()
    {
        Assert.True(typeof(Microsoft.Extensions.Hosting.BackgroundService)
            .IsAssignableFrom(typeof(PaymentLedgerBackgroundService)));
    }

    [Fact]
    public async Task Worker_processes_one_pending_event()
    {
        var webhook = AddPendingEvent();
        await _db.SaveChangesAsync();
        var processor = new RecordingProcessor();

        var processed = await new WebhookEventWorker(_db, processor).ProcessPendingOnceAsync();

        Assert.True(processed);
        Assert.Equal(1, processor.ProcessedEventIds.Count);
        var saved = await _db.WebhookEvents.SingleAsync(item => item.Id == webhook.Id);
        Assert.Equal(WebhookEventStatus.Processed, saved.Status);
        Assert.Equal(1, saved.Attempts);
    }

    [Fact]
    public async Task Worker_dead_letters_after_third_failure()
    {
        var webhook = AddPendingEvent();
        await _db.SaveChangesAsync();
        var processor = new RecordingProcessor { Failure = new InvalidOperationException("temporary") };
        var worker = new WebhookEventWorker(_db, processor);

        await Assert.ThrowsAsync<InvalidOperationException>(() => worker.ProcessPendingOnceAsync());
        await Assert.ThrowsAsync<InvalidOperationException>(() => worker.ProcessPendingOnceAsync());
        await Assert.ThrowsAsync<InvalidOperationException>(() => worker.ProcessPendingOnceAsync());

        var saved = await _db.WebhookEvents.SingleAsync(item => item.Id == webhook.Id);
        Assert.Equal(WebhookEventStatus.DeadLetter, saved.Status);
        Assert.Equal(3, saved.Attempts);
        Assert.Equal("temporary", saved.LastError);
    }

    [Fact]
    public async Task Concurrent_workers_reserve_an_event_only_once()
    {
        var webhook = AddPendingEvent();
        await _db.SaveChangesAsync();
        var processor = new RecordingProcessor { Delay = TimeSpan.FromMilliseconds(250) };

        await using var firstDb = CreateDb();
        await using var secondDb = CreateDb();
        var results = await Task.WhenAll(
            new WebhookEventWorker(firstDb, processor).ProcessPendingOnceAsync(),
            new WebhookEventWorker(secondDb, processor).ProcessPendingOnceAsync());

        Assert.Single(results, result => result);
        Assert.Single(processor.ProcessedEventIds);
    }

    private WebhookEventRecord AddPendingEvent()
    {
        var record = new WebhookEventRecord
        {
            Id = Guid.NewGuid(),
            ProviderEventId = Guid.NewGuid().ToString("N"),
            EventType = "payment.authorized",
            ProviderPaymentId = "payment-1",
            AmountMinor = 10_000,
            Currency = "USD",
            OccurredAt = DateTimeOffset.UtcNow,
            Payload = "{}",
            Status = WebhookEventStatus.Pending,
            ReceivedAt = DateTimeOffset.UtcNow
        };

        _db.WebhookEvents.Add(record);
        return record;
    }

    private static PaymentLedgerDbContext CreateDb()
    {
        var connectionString = Environment.GetEnvironmentVariable("PAYMENT_LEDGER_TEST_CONNECTION")
            ?? "Host=localhost;Port=5432;Database=payment_ledger;Username=payment_ledger;Password=payment_ledger_local";
        var options = new DbContextOptionsBuilder<PaymentLedgerDbContext>()
            .UseNpgsql(connectionString)
            .Options;
        return new PaymentLedgerDbContext(options);
    }

    private sealed class RecordingProcessor : ILedgerProcessor
    {
        public List<Guid> ProcessedEventIds { get; } = [];
        public Exception? Failure { get; init; }
        public TimeSpan Delay { get; init; }

        public async Task ProcessAsync(Guid eventId, CancellationToken cancellationToken = default)
        {
            if (Delay > TimeSpan.Zero)
            {
                await Task.Delay(Delay, cancellationToken);
            }

            ProcessedEventIds.Add(eventId);
            if (Failure is not null)
            {
                throw Failure;
            }
        }
    }
}
