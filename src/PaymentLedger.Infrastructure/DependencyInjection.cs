using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PaymentLedger.Application.Abstractions;
using PaymentLedger.Infrastructure.Persistence;

namespace PaymentLedger.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddPaymentLedgerPersistence(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("PaymentLedger")
            ?? throw new InvalidOperationException("ConnectionStrings:PaymentLedger is required.");

        services.AddDbContext<PaymentLedgerDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IWebhookInbox, WebhookInboxStore>();
        services.AddScoped<IFeeRateProvider, FeeRateStore>();
        services.AddScoped<FeeRateStore>();

        return services;
    }
}
