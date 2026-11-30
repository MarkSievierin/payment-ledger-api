# Payment Ledger API

## Цель

Демонстрационный backend-сервис на C#/.NET для приёма платёжных webhook-событий, идемпотентной обработки и формирования ledger-записей.

Данные тестовые. Реальных платёжных провайдеров и денег нет.

## Не входит в MVP

- frontend;
- полноценная авторизация;
- реальные интеграции со Stripe/Adyen;
- Kafka/RabbitMQ;
- Kubernetes;
- микросервисы;
- сложная админка;
- production deployment.

## Основной сценарий

Провайдер присылает webhook с `eventId`, `eventType`, `paymentId`, `amount`, `currency` и `occurredAt`.

Сервис должен:

1. проверить HMAC-подпись;
2. проверить структуру события;
3. сохранить входящее событие;
4. защититься от повторной обработки по `eventId`;
5. создать платёж;
6. начислить применимые комиссии;
7. создать сбалансированные debit/credit ledger-записи;
8. выполнить изменения в одной транзакции PostgreSQL;
9. повторить обработку при временной ошибке.

`amount` хранится в минимальных денежных единицах, например центах.

## Комиссии и revenue

В MVP обязательно добавить две комиссии платформы. Значения комиссий не должны быть захардкожены в application code: они хранятся в PostgreSQL и загружаются идемпотентным seeder-ом.

- `auth_fee` — начальное значение `$1.50` (`150` minor units), начисляется один раз за соответствующее событие авторизации;
- `alert_fee` — начальное значение `$35.00` (`3500` minor units), начисляется только при фактическом alert-событии.

### FeeRates

`Id`, `FeeType`, `AmountMinor`, `Currency`, `ValidFrom`, `ValidTo`, `CreatedAt`.

Требования к тарифам:

- для каждого `FeeType` может существовать только одна действующая ставка на момент события;
- изменение ставки создаёт новую запись с новой датой `ValidFrom`, старые записи не перезаписываются;
- ставка выбирается по времени бизнес-события (`occurredAt`), а не по времени обработки webhook;
- `FeeRates` не изменяется повторной обработкой webhook;
- seeder создаёт начальные ставки `auth_fee = 150 USD` и `alert_fee = 3500 USD`, не создавая дубликаты при повторном запуске;
- отдельный административный API для изменения ставок в MVP не требуется — достаточно миграции, seeder-а и доступа к базе.

Комиссии являются отдельными потоками `revenue`:

- `platform_auth_fee_revenue`;
- `platform_alert_fee_revenue`.

Повторная доставка или параллельная обработка одного события не должна повторно начислять комиссию. Если для одного платежа применились обе комиссии, они отражаются отдельными ledger-проводками.

Базовая проводка платежа на `100.00`:

```text
Debit  psp_clearing       100.00
Credit merchant_payable   100.00
```

Проводка `auth_fee`:

```text
Debit  merchant_payable             1.50
Credit platform_auth_fee_revenue    1.50
```

Проводка `alert_fee`:

```text
Debit  merchant_payable              35.00
Credit platform_alert_fee_revenue    35.00
```

Расширенное бухгалтерское равенство:

```text
Assets + Expenses = Liabilities + Equity + Revenue
```

Для платёжной модели:

```text
PSP clearing + Expenses
= Merchant payable + Platform fee revenue + Equity
```

Каждая группа ledger-записей должна быть сбалансирована:

```text
SUM(debit) = SUM(credit)
```

Комиссии хранятся в minor units. В MVP валюта комиссий — USD; автоматическая конвертация комиссий между валютами в MVP не входит. Для webhook с другой валютой должна быть явно выбрана политика: отклонение события либо отдельная реализованная конвертация.

## API

- `POST /api/v1/webhooks/payments` — приём webhook;
- `GET /api/v1/payments/{paymentId}` — платёж;
- `GET /api/v1/payments/{paymentId}/ledger` — ledger-записи;
- `GET /health` — health check приложения и базы.

Webhook возвращает `200` при успешной или уже выполненной обработке, `202` при постановке в background processing, `400` при неверном событии и `401` при неверной подписи.

## Модель данных

### Payments

`Id`, `ProviderPaymentId`, `AmountMinor`, `Currency`, `Status`, `CreatedAt`, `UpdatedAt`.

### WebhookEvents

`Id`, `ProviderEventId`, `EventType`, `Payload`, `Status`, `Attempts`, `LastError`, `ReceivedAt`, `ProcessedAt`.

Уникальный индекс: `ProviderEventId`.

### LedgerEntries

`Id`, `PaymentId`, `JournalId`, `Account`, `Direction`, `AmountMinor`, `Currency`, `FeeType`, `CreatedAt`.

`FeeType` допускает `auth_fee` и `alert_fee` и заполняется для соответствующих revenue-проводок. `JournalId` объединяет записи одной бухгалтерской операции.

## Идемпотентность и retry

Повторный или параллельный webhook не создаёт второй платёж и повторные ledger-записи. Используются unique constraint, транзакция базы и повторная проверка состояния внутри транзакции.

Для временной ошибки событие получает `pending`/`failed`, обрабатывается стандартным `BackgroundService` максимум три раза, затем получает `dead_letter`.

## Архитектура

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

- `Domain` — сущности и бизнес-правила;
- `Application` — use cases;
- `Infrastructure` — EF Core, PostgreSQL и worker;
- `Api` — HTTP, validation и middleware.

## Стек

- C#;
- .NET 10 LTS;
- ASP.NET Core Web API;
- Entity Framework Core;
- PostgreSQL;
- Docker Compose;
- xUnit и FluentAssertions;
- Swagger/OpenAPI;
- `BackgroundService`.

Redis добавлять только если останется время.

## Обязательные тесты

1. успешная обработка webhook;
2. повторный webhook без дубля;
3. два одинаковых webhook одновременно;
4. неверная подпись;
5. некорректная сумма;
6. rollback при ошибке внутри транзакции;
7. сбалансированный ledger;
8. seeder создаёт начальные ставки;
9. повторный запуск seeder-а не создаёт дубликаты;
10. выбор ставки по `occurredAt`;
11. корректное начисление `auth_fee` один раз;
12. корректное начисление `alert_fee` только для alert-события;
13. отсутствие повторного начисления комиссий при duplicate и concurrent webhook;
14. сбалансированность проводок с одной и двумя комиссиями;
15. retry worker;
16. переход в `dead_letter` после трёх ошибок.

## README проекта

Описать запуск, Docker Compose, API-примеры, схему обработки webhook, идемпотентность, хранение денег в minor units и production-доработки.

## План

- solution, ASP.NET Core, PostgreSQL, Docker, сущности, миграции, health check;
- webhook, HMAC, сохранение события, платёж и ledger;
- идемпотентность, unique indexes, транзакции, worker и retry;
- unit/integration tests, Swagger, README;
- исправления, архитектурная схема, GitHub Actions и демонстрация;
- расширение: дополнительные интеграции и production-доработки.
