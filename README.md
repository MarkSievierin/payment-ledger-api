# Payment Ledger API

Demonstration backend project built with C#/.NET.

The repository currently contains the empty .NET solution scaffold. Business behavior is being designed and implemented incrementally through OpenSpec.

## Solution layout

```text
src/
  PaymentLedger.Api/
  PaymentLedger.Application/
  PaymentLedger.Domain/
  PaymentLedger.Infrastructure/

tests/
  PaymentLedger.UnitTests/
  PaymentLedger.IntegrationTests/
```

## Local prerequisites

- .NET 10 SDK
- Docker Compose

## Run

```bash
dotnet restore PaymentLedger.slnx
dotnet build PaymentLedger.slnx
dotnet test PaymentLedger.slnx
```

OpenSpec artifacts live under `openspec/` and are the source of truth for the incremental implementation.
