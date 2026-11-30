using PaymentLedger.Infrastructure;
using PaymentLedger.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddPaymentLedgerPersistence(builder.Configuration);
builder.Services.AddHealthChecks()
    .AddCheck<PostgreSqlHealthCheck>("postgresql");

var app = builder.Build();

app.MapHealthChecks("/health");

app.Run();

public partial class Program;
