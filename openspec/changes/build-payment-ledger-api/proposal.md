# Proposal

## Why

Нужен демонстрационный backend-сервис на C#/.NET, который показывает перенос production-опыта из PHP/Laravel в .NET на понятном платёжном сценарии. Сервис должен демонстрировать webhook processing, идемпотентность, PostgreSQL-транзакции, double-entry ledger и изменяемые тарифы комиссий.

## What Changes

- Создать Payment Ledger API с ASP.NET Core Web API, EF Core и PostgreSQL.
- Принимать и валидировать подписанные payment webhook-события.
- Сохранять webhook-события и обрабатывать их идемпотентно при повторной и параллельной доставке.
- Создавать payment и сбалансированные debit/credit ledger-проводки в одной транзакции.
- Добавить комиссии `auth_fee` и `alert_fee` как отдельные revenue-потоки.
- Хранить тарифы комиссий в PostgreSQL с историей действия и начальным idempotent seeder-ом.
- Добавить retry worker, `dead_letter`, health check, Swagger и unit/integration tests.

Открытые решения, которые должны быть согласованы в процессе OpenSpec и не фиксируются этим proposal:

- валюта комиссий и политика для payment в другой валюте;
- точное событие, на которое начисляется `auth_fee`;
- синхронная или background-модель первичной обработки webhook;
- правила изменения и аудита тарифов после начального seeder-а.

## Capabilities

### New Capabilities

- `payment-webhooks`: приём, проверка подписи, сохранение и идемпотентная обработка payment webhook-событий.
- `double-entry-ledger`: создание сбалансированных ledger-проводок для платежей и комиссий.
- `fee-rates`: хранение версионируемых тарифов комиссий и выбор применимой ставки для бизнес-события.
- `retry-processing`: повторная обработка временно неуспешных событий и переход в `dead_letter`.

### Modified Capabilities

- Нет.

## Impact

- Новый проект `src/` и `tests/` для .NET solution.
- PostgreSQL schema, EF Core migrations и seed data.
- HTTP API `/api/v1/webhooks/payments`, payment/ledger read endpoints и `/health`.
- Docker Compose, Swagger/OpenAPI и README.
- Тестовая инфраструктура для конкурентной обработки, rollback и retry.
