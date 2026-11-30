# Tasks

Разработка ведётся test-first: в каждой группе сначала добавляется тест, который описывает требуемое поведение и падает до реализации, затем пишется минимальный код до зелёного состояния.

## 1. Доменный ledger и контракты

- [x] 1.1 Добавить unit tests для Payment, Journal, LedgerEntry и FeeRate: базовая проводка, `auth_fee`, `alert_fee`, баланс и отказ не-USD; проверить, что тесты падают на пустом домене.
- [x] 1.2 Создать доменные типы и правила minor units, валюты, debit/credit и проверки `SUM(debit) = SUM(credit)`; проверить зелёный результат unit tests.
- [x] 1.3 Добавить compile-time проверки application-портов inbox, ledger processing, fee-rate lookup и unit of work; проверить сборку Application без EF Core и ASP.NET-зависимостей.

## 2. Persistence, миграция и тарифы

- [ ] 2.1 Добавить integration tests для схемы, unique `provider_event_id`, create-or-get duplicate event и повторного запуска seeder-а; проверить, что тесты описывают ожидаемый контракт до реализации persistence.
- [ ] 2.2 Добавить EF Core PostgreSQL-модель, конфигурации, уникальные индексы, миграцию и idempotent seeder ставок `auth_fee = 150 USD` и `alert_fee = 3500 USD`; проверить зелёный результат integration tests на чистой базе.
- [ ] 2.3 Добавить integration tests для выбора ставки по `occurredAt`, исторической ставки, пересекающихся интервалов и отклонения валюты, отличной от USD; проверить падение тестов до реализации policy.
- [ ] 2.4 Реализовать выбор тарифа и проверку непересекающихся интервалов, а также Docker Compose, конфигурацию PostgreSQL и health check; проверить зелёные rate tests и `/health` при доступной БД.

## 3. Inbox и асинхронный worker

- [ ] 3.1 Добавить integration tests для сохранения inbox, duplicate create-or-get и неизвестного event type со статусом `unsupported`; проверить отсутствие payment/ledger и отсутствие retry для unsupported.
- [ ] 3.2 Реализовать inbox persistence и application create-or-get с unique constraint по `ProviderEventId`; проверить зелёные tests при последовательной и параллельной доставке.
- [ ] 3.3 Добавить unit/integration tests для `payment.authorized`, штатного `payment.alerted`, атомарного ledger и rollback; проверить падение тестов до application processing.
- [ ] 3.4 Реализовать application processing для `payment.authorized` и `payment.alerted` в одной транзакции; проверить зелёный результат с одной и двумя комиссиями.
- [ ] 3.5 Добавить integration tests для .NET `BackgroundService`: резервирование через PostgreSQL, конкурентные worker-и, retry и `dead_letter` после третьей ошибки.
- [ ] 3.6 Реализовать worker с `FOR UPDATE SKIP LOCKED`, максимум тремя попытками и безопасными статусами; проверить зелёные worker tests и отсутствие повторных комиссий.

## 4. HTTP API и чтение ledger

- [ ] 4.1 Добавить API/integration tests для HMAC, malformed payload, не-USD, `payment.authorized`, `payment.alerted`, `unsupported` и HTTP-кодов 401/400/202.
- [ ] 4.2 Реализовать HMAC-проверку сырого тела, validation pipeline и `POST /api/v1/webhooks/payments`, который сохраняет валидный envelope и сразу возвращает HTTP 202; проверить зелёные API tests.
- [ ] 4.3 Добавить API tests для `GET /api/v1/payments/{paymentId}` и `/ledger`, включая отсутствующий payment; затем реализовать endpoints и проверить зелёный результат.
- [ ] 4.4 Обновить README примерами payload/signature, inbox → worker → ledger и Swagger/OpenAPI; проверить запуск API и соответствие маршрутов документации.

## 5. Интеграционная проверка и документация

- [ ] 5.1 Добавить integration tests для последовательной и параллельной доставки одинакового webhook, транзакционного rollback и сбалансированности journal с одной и двумя комиссиями; проверить выполнение на PostgreSQL.
- [ ] 5.2 Добавить integration test временной ошибки штатной обработки alert и перехода в `dead_letter` после третьей попытки; проверить сохранение payload, `LastError` и `Attempts`.
- [ ] 5.3 Обновить README ограничениями MVP: только USD, `unsupported`, retry, отсутствие admin API и отсутствие внешнего брокера; проверить команды запуска на чистой checkout-копии.
- [ ] 5.4 Выполнить `dotnet restore`, `dotnet build`, `dotnet test`, OpenSpec strict validation и `git diff --check`; зафиксировать результаты в PR.

## Workflow follow-up

- После каждой завершённой группы сделать отдельный коммит с одной логической целью.
- Пушить только ветку `codex/build-payment-ledger-api` и открыть PR в `main` для ревью.
- Не выполнять merge или прямой push в `main` без отдельного разрешения пользователя.
- После ревью и успешной проверки архивировать change через OpenSpec.

