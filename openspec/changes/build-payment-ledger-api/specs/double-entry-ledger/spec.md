# Spec Delta

## Purpose

Эта capability формирует проверяемый double-entry ledger для платежей и комиссий, чтобы каждая финансовая операция сохраняла бухгалтерский баланс и прозрачное назначение счетов.

## ADDED Requirements

### Requirement: Базовая проводка платежа
Система MUST создавать для успешного платежа одну сбалансированную journal-группу с дебетом PSP clearing и кредитом merchant payable.

#### Scenario: Платёж на 100 USD проведён
- **WHEN** успешно обработан платёж на 10000 minor units в USD
- **THEN** ledger содержит дебет `psp_clearing` на 10000 и кредит `merchant_payable` на 10000

#### Scenario: Платёж в другой валюте отклонён
- **WHEN** webhook содержит валюту, отличную от USD
- **THEN** платёж и его journal не создаются

### Requirement: Проводка auth fee
Система MUST отражать применённую `auth_fee` как дебет merchant payable и кредит `platform_auth_fee_revenue` на выбранную тарифом сумму.

#### Scenario: Auth fee начислена на authorized event
- **WHEN** обработано событие `payment.authorized` и для него применяется действующая ставка `auth_fee`
- **THEN** journal содержит дебет merchant payable и кредит platform auth fee revenue на сумму ставки

#### Scenario: Auth fee не дублируется
- **WHEN** webhook авторизации доставлен повторно или параллельно
- **THEN** для этого бизнес-события существует не более одной пары записей auth fee

### Requirement: Проводка alert fee
Система MUST отражать применённую `alert_fee` как дебет merchant payable и кредит `platform_alert_fee_revenue` на выбранную тарифом сумму.

#### Scenario: Alert fee начислена только для alert
- **WHEN** обработано событие `payment.alerted` для существующего платежа с применимой ставкой
- **THEN** journal содержит отдельную пару записей alert fee

#### Scenario: Для не-alert события alert fee отсутствует
- **WHEN** обработано событие, не являющееся фактическим alert-событием
- **THEN** ledger не содержит записи `platform_alert_fee_revenue`

### Requirement: Балансировка journal-группы
Система MUST отклонять или откатывать journal-группу, если сумма дебетов не равна сумме кредитов.

#### Scenario: Journal сбалансирован
- **WHEN** сумма всех дебетовых записей равна сумме всех кредитовых записей
- **THEN** journal сохраняется как завершённая операция

#### Scenario: Journal не сбалансирован
- **WHEN** сумма дебетов отличается от суммы кредитов
- **THEN** journal не сохраняется частично и обработка завершается ошибкой

### Requirement: Атомарность финансовых записей
Система MUST сохранять платёж, ledger и применённые комиссии атомарно в рамках одной бизнес-операции.

#### Scenario: Ошибка после создания платежа
- **WHEN** сохранение ledger или комиссии завершается ошибкой
- **THEN** платёж и все связанные финансовые записи откатываются

