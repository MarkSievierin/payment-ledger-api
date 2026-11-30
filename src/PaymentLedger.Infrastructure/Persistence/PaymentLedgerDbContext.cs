using Microsoft.EntityFrameworkCore;
using PaymentLedger.Infrastructure.Persistence.Entities;

namespace PaymentLedger.Infrastructure.Persistence;

public sealed class PaymentLedgerDbContext(DbContextOptions<PaymentLedgerDbContext> options) : DbContext(options)
{
    public DbSet<PaymentRecord> Payments => Set<PaymentRecord>();
    public DbSet<WebhookEventRecord> WebhookEvents => Set<WebhookEventRecord>();
    public DbSet<FeeRateRecord> FeeRates => Set<FeeRateRecord>();
    public DbSet<LedgerEntryRecord> LedgerEntries => Set<LedgerEntryRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PaymentRecord>(entity =>
        {
            entity.ToTable("payments");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.ProviderPaymentId).HasMaxLength(200).IsRequired();
            entity.Property(item => item.Currency).HasMaxLength(3).IsRequired();
            entity.Property(item => item.Status).HasMaxLength(50).IsRequired();
            entity.HasIndex(item => item.ProviderPaymentId).IsUnique();
        });

        modelBuilder.Entity<WebhookEventRecord>(entity =>
        {
            entity.ToTable("webhook_events");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.ProviderEventId).HasMaxLength(200).IsRequired();
            entity.Property(item => item.EventType).HasMaxLength(200).IsRequired();
            entity.Property(item => item.ProviderPaymentId).HasMaxLength(200).IsRequired();
            entity.Property(item => item.Currency).HasMaxLength(3).IsRequired();
            entity.Property(item => item.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
            entity.HasIndex(item => item.ProviderEventId).IsUnique();
            entity.HasIndex(item => new { item.Status, item.ReceivedAt });
        });

        modelBuilder.Entity<FeeRateRecord>(entity =>
        {
            entity.ToTable("fee_rates");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.FeeType).HasMaxLength(100).IsRequired();
            entity.Property(item => item.Currency).HasMaxLength(3).IsRequired();
            entity.HasIndex(item => new { item.FeeType, item.ValidFrom }).IsUnique();
        });

        modelBuilder.Entity<LedgerEntryRecord>(entity =>
        {
            entity.ToTable("ledger_entries");
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Account).HasMaxLength(200).IsRequired();
            entity.Property(item => item.Direction).HasMaxLength(10).IsRequired();
            entity.Property(item => item.Currency).HasMaxLength(3).IsRequired();
            entity.Property(item => item.FeeType).HasMaxLength(100);
            entity.HasIndex(item => new { item.PaymentId, item.JournalId });
            entity.HasOne(item => item.Payment)
                .WithMany(item => item.LedgerEntries)
                .HasForeignKey(item => item.PaymentId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
