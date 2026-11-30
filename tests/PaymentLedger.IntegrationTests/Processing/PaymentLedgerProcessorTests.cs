using Microsoft.EntityFrameworkCore;
using PaymentLedger.Infrastructure.Persistence;
using PaymentLedger.Infrastructure.Persistence.Entities;
using PaymentLedger.Infrastructure.Processing;

namespace PaymentLedger.IntegrationTests.Processing;

public sealed class PaymentLedgerProcessorTests : IAsyncLifetime
{
    private readonly PaymentLedgerDbContext _db;

    public PaymentLedgerProcessorTests()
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
    public async Task Authorized_event_creates_payment_base_journal_and_auth_fee()
    {
        await DatabaseSeeder.SeedAsync(_db);
        var authorized = AddEvent("payment.authorized", "provider-auth", "payment-1", 10_000);
        await _db.SaveChangesAsync();

        await new PaymentLedgerProcessor(_db).ProcessAsync(authorized.Id);

        var payment = await _db.Payments.SingleAsync();
        var entries = await _db.LedgerEntries.OrderBy(item => item.Account).ToListAsync();

        Assert.Equal("payment-1", payment.ProviderPaymentId);
        Assert.Equal(4, entries.Count);
        Assert.Contains(entries, item => item.Account == "psp_clearing" && item.Direction == "debit" && item.AmountMinor == 10_000);
        Assert.Contains(entries, item => item.Account == "merchant_payable" && item.Direction == "credit" && item.AmountMinor == 10_000);
        Assert.Contains(entries, item => item.Account == "merchant_payable" && item.Direction == "debit" && item.AmountMinor == 150);
        Assert.Contains(entries, item => item.Account == "platform_auth_fee_revenue" && item.Direction == "credit" && item.AmountMinor == 150);
        Assert.Equal(1, entries.Select(item => item.JournalId).Distinct().Count());
    }

    [Fact]
    public async Task Alerted_event_adds_only_one_alert_fee_journal()
    {
        await DatabaseSeeder.SeedAsync(_db);
        var authorized = AddEvent("payment.authorized", "provider-auth", "payment-1", 10_000);
        await _db.SaveChangesAsync();
        var processor = new PaymentLedgerProcessor(_db);
        await processor.ProcessAsync(authorized.Id);

        var alerted = AddEvent("payment.alerted", "provider-alert", "payment-1", 10_000);
        await _db.SaveChangesAsync();
        await processor.ProcessAsync(alerted.Id);

        var entries = await _db.LedgerEntries.ToListAsync();

        Assert.Equal(6, entries.Count);
        Assert.Equal(2, entries.Select(item => item.JournalId).Distinct().Count());
        Assert.Contains(entries, item => item.Account == "merchant_payable" && item.Direction == "debit" && item.AmountMinor == 3_500 && item.FeeType == "alert_fee");
        Assert.Contains(entries, item => item.Account == "platform_alert_fee_revenue" && item.Direction == "credit" && item.AmountMinor == 3_500 && item.FeeType == "alert_fee");
        Assert.Equal(1, await _db.Payments.CountAsync());
    }

    [Fact]
    public async Task Missing_auth_rate_rolls_back_payment_and_ledger()
    {
        var authorized = AddEvent("payment.authorized", "provider-auth", "payment-1", 10_000);
        await _db.SaveChangesAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new PaymentLedgerProcessor(_db).ProcessAsync(authorized.Id));

        Assert.Equal(0, await _db.Payments.CountAsync());
        Assert.Equal(0, await _db.LedgerEntries.CountAsync());
    }

    private WebhookEventRecord AddEvent(string eventType, string providerEventId, string paymentId, long amountMinor)
    {
        var record = new WebhookEventRecord
        {
            Id = Guid.NewGuid(),
            ProviderEventId = providerEventId,
            EventType = eventType,
            ProviderPaymentId = paymentId,
            AmountMinor = amountMinor,
            Currency = "USD",
            OccurredAt = DateTimeOffset.UtcNow,
            Payload = "{}",
            Status = WebhookEventStatus.Pending,
            ReceivedAt = DateTimeOffset.UtcNow
        };

        _db.WebhookEvents.Add(record);
        return record;
    }
}
