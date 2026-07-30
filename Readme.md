# Loan Processing Demo

Учебный backend-проект на .NET 9 для обработки кредитных заявок и договоров.

Проект сделан как небольшое приложение с отдельными слоями для доменной логики, сценариев использования, работы с базой данных и HTTP API. Основная цель — показать не просто CRUD, а полный жизненный цикл заявки и договора с бизнес-правилами, обработкой ошибок, идемпотентностью и защитой от конкурентных изменений.

В проекте реализованы:

* создание кредитной заявки;
* отправка заявки на рассмотрение;
* одобрение и отклонение заявки;
* создание договора по одобренной заявке;
* автоматическая генерация графика платежей;
* регистрация платежей;
* расчёт задолженности на выбранную дату;
* закрытие полностью погашенного договора;
* постраничное получение заявок и договоров;
* идемпотентное создание кредитной заявки;
* optimistic concurrency для заявок и договоров.

Проект намеренно упрощён. В нём нет процентов, скоринга, аннуитетных платежей, штрафов, авторизации и интеграций с внешними системами.

---

## Стек

* .NET 9
* ASP.NET Core Web API
* Entity Framework Core 9
* PostgreSQL
* Npgsql
* Swagger / Swashbuckle
* xUnit
* FluentAssertions
* Moq
* Testcontainers for PostgreSQL
* Respawn
* Docker Compose

---

## Структура решения

```text
LoanProcessing.Api
LoanProcessing.Application
LoanProcessing.Domain
LoanProcessing.Infrastructure
LoanProcessing.Common

LoanProcessing.Api.Tests
LoanProcessing.Application.Tests
LoanProcessing.Domain.Tests
LoanProcessing.Infrastructure.Tests
```

### LoanProcessing.Api

HTTP-слой приложения.

Здесь находятся:

* контроллеры;
* request/response contracts;
* маппинг DTO в API responses;
* настройка Swagger;
* регистрация application-обработчиков и Infrastructure.

Контроллеры не содержат бизнес-логику. Они создают command или query, передают их соответствующему handler и преобразуют результат в HTTP response.

### LoanProcessing.Application

Слой сценариев использования.

Содержит:

* handlers;
* commands;
* queries;
* DTO;
* интерфейсы репозиториев;
* `IUnitOfWork`;
* `IClock`.

Handler загружает агрегат через repository, вызывает доменный метод и сохраняет изменения через `IUnitOfWork`.

### LoanProcessing.Domain

Доменная модель и основные бизнес-правила.

Главные сущности:

* `LoanApplication` — кредитная заявка;
* `LoanContract` — кредитный договор;
* `PaymentScheduleItem` — строка графика платежей;
* `Payment` — зарегистрированный платёж.

Изменение состояния агрегатов выполняется через доменные методы. Публичных setters для изменения статуса, платежей или графика нет.

Domain не зависит от API, EF Core или Infrastructure. Общие типы `Result`, `AppError` и описание ошибок вынесены в `LoanProcessing.Common`.

### LoanProcessing.Infrastructure

Работа с PostgreSQL и EF Core.

Слой содержит:

* `LoanProcessingDbContext`;
* EF Core configurations;
* repositories;
* `UnitOfWork`;
* миграции;
* `SystemClock`;
* регистрацию инфраструктурных зависимостей.

### LoanProcessing.Common

Общие типы результата и ошибок:

* `Result`;
* `Result<T>`;
* `AppError`;
* `ErrorType`;
* доменные и persistence-ошибки.

---

## Доменная модель

### LoanApplication

`LoanApplication` представляет кредитную заявку.

Жизненный цикл заявки:

```text
Draft -> Submitted -> Approved -> ContractCreated
Draft -> Submitted -> Rejected
```

Новая заявка создаётся в статусе `Draft`.

Доступные переходы:

* отправить заявку можно только из `Draft`;
* одобрить или отклонить можно только заявку в статусе `Submitted`;
* создать договор можно только по заявке в статусе `Approved`;
* после создания договора заявка получает статус `ContractCreated`.

При создании заявки проверяются:

* непустой `BorrowerId`;
* положительный срок;
* положительная сумма;
* не более двух знаков после запятой в сумме;
* наличие `IdempotencyKey`;
* длина `IdempotencyKey` не более 100 символов;
* корректная дата создания.

При изменении статуса также проверяется порядок дат. Например, дата одобрения или отклонения не может быть раньше даты отправки заявки.

Причина отклонения обязательна и не может быть длиннее 500 символов.

### Идемпотентность создания заявки

Для создания заявки используется `IdempotencyKey`.

Ключ уникален в рамках конкретного заёмщика:

```text
BorrowerId + IdempotencyKey
```

Если клиент повторно отправляет тот же запрос с тем же ключом, handler возвращает идентификатор уже существующей заявки.

Если тот же ключ используется с другой суммой или сроком, возвращается конфликт.

На уровне базы данных дополнительно настроен уникальный индекс:

```text
BorrowerId + IdempotencyKey
```

Это защищает от ситуации, когда два одинаковых запроса приходят одновременно.

### LoanApplication.Version

У заявки есть поле `Version`, которое используется EF Core как concurrency token.

Версия увеличивается при успешных изменениях состояния:

* отправке;
* одобрении;
* отклонении;
* создании договора.

Если два запроса одновременно изменяют одну заявку, один из них может получить `409 Conflict`.

---

### LoanContract

`LoanContract` представляет кредитный договор.

Договор создаётся только по одобренной заявке. Дата начала договора не может быть раньше даты одобрения заявки.

При создании договора:

1. проверяется статус заявки;
2. проверяется дата начала;
3. создаётся график платежей;
4. заявка переводится в статус `ContractCreated`;
5. договор и изменения заявки сохраняются одной операцией `SaveChanges`.

Договор создаётся в статусе `Active`.

Закрыть его можно только после полного погашения. После закрытия договор получает статус `Closed`, и зарегистрировать новый платёж по нему уже нельзя.

На одну заявку может быть создан только один договор. Это проверяется в Application-слое и дополнительно защищается уникальным индексом по `LoanApplicationId`.

### LoanContract.Version

У договора также есть поле `Version`, настроенное как concurrency token.

Версия увеличивается при:

* регистрации платежа;
* закрытии договора.

Это защищает договор от конфликтующих параллельных изменений. Например, если два запроса одновременно пытаются внести платёж на весь остаток, только один из них должен сохраниться.

---

## График платежей

График создаётся автоматически при создании договора.

Количество строк графика соответствует сроку заявки в месяцах. Первый платёж назначается через один месяц после даты начала договора.

Сумма переводится в минимальные денежные единицы, после чего делится на количество месяцев. Остаток добавляется к последнему платежу.

Пример:

```text
1000.00 / 3 месяца

333.33
333.33
333.34
```

Это позволяет сохранить точную общую сумму без потери копеек при округлении.

Для строки графика проверяются:

* идентификатор договора;
* порядковый номер;
* дата платежа;
* положительная сумма;
* точность суммы до двух знаков после запятой.

В базе настроен уникальный индекс:

```text
LoanContractId + InstallmentNumber
```

---

## Платежи

Платёж регистрируется только через `LoanContract.RegisterPayment`.

У платежа есть две даты:

* `EffectiveDate` — дата, к которой относится платёж;
* `RecordedAt` — техническое время регистрации платежа в системе.

`EffectiveDate` передаётся через API как `PaymentDate`, а `RecordedAt` берётся из `IClock.UtcNow`.

При регистрации проверяется:

* договор существует;
* договор ещё не закрыт;
* дата платежа указана;
* дата платежа не раньше даты начала договора;
* сумма положительная;
* сумма имеет не более двух знаков после запятой;
* сумма не превышает оставшийся долг;
* договор ещё не погашен полностью.

Переплата в текущей версии не поддерживается.

---

## Расчёт задолженности

Задолженность рассчитывается на конкретную календарную дату:

```text
Debt =
    сумма строк графика с DueDate <= OnDate
    -
    сумма платежей с EffectiveDate <= OnDate
```

Если результат меньше нуля, метод возвращает `0`.

Задолженность не хранится отдельным полем в базе. Она рассчитывается из графика и зарегистрированных платежей.

Это позволяет не дублировать состояние и не синхронизировать отдельное поле долга после каждого платежа.

---

## API

### Loan Applications

| Method | Endpoint                              | Назначение             |
| ------ | ------------------------------------- | ---------------------- |
| `POST` | `/api/loan-applications`              | Создать заявку         |
| `GET`  | `/api/loan-applications/{id}`         | Получить заявку        |
| `GET`  | `/api/loan-applications`              | Получить список заявок |
| `POST` | `/api/loan-applications/{id}/submit`  | Отправить заявку       |
| `POST` | `/api/loan-applications/{id}/approve` | Одобрить заявку        |
| `POST` | `/api/loan-applications/{id}/reject`  | Отклонить заявку       |

### Loan Contracts

| Method | Endpoint                            | Назначение                |
| ------ | ----------------------------------- | ------------------------- |
| `POST` | `/api/loan-contracts`               | Создать договор           |
| `GET`  | `/api/loan-contracts/{id}`          | Получить договор          |
| `GET`  | `/api/loan-contracts`               | Получить список договоров |
| `POST` | `/api/loan-contracts/{id}/payments` | Зарегистрировать платёж   |
| `GET`  | `/api/loan-contracts/{id}/debt`     | Рассчитать задолженность  |
| `POST` | `/api/loan-contracts/{id}/close`    | Закрыть договор           |

---

## Примеры запросов

### Создание заявки

```http
POST /api/loan-applications
Content-Type: application/json
```

```json
{
  "borrowerId": "00000000-0000-0000-0000-000000000001",
  "termMonths": 12,
  "requestedAmount": 1000.00,
  "idempotencyKey": "application-0001"
}
```

Успешный ответ:

```http
HTTP/1.1 201 Created
```

```json
{
  "id": "c0c9b129-a67f-4ca5-8789-53b05f30262f"
}
```

### Отклонение заявки

```http
POST /api/loan-applications/{id}/reject
Content-Type: application/json
```

```json
{
  "rejectReason": "Недостаточно данных для одобрения"
}
```

### Создание договора

```http
POST /api/loan-contracts
Content-Type: application/json
```

```json
{
  "loanApplicationId": "c0c9b129-a67f-4ca5-8789-53b05f30262f",
  "startDate": "2026-02-01"
}
```

### Регистрация платежа

```http
POST /api/loan-contracts/{id}/payments
Content-Type: application/json
```

```json
{
  "paymentDate": "2026-03-01",
  "amount": 100.00
}
```

### Расчёт задолженности

```http
GET /api/loan-contracts/{id}/debt?OnDate=2026-03-01
```

Параметр `OnDate` имеет тип `DateOnly`, поэтому передаётся в формате:

```text
yyyy-MM-dd
```

---

## Pagination

Списки заявок и договоров поддерживают постраничное получение:

```http
GET /api/loan-applications?PageNumber=1&PageSize=20
GET /api/loan-contracts?PageNumber=1&PageSize=20
```

Ограничения:

* `PageNumber` должен быть больше `0`;
* `PageSize` должен быть от `1` до `100`;
* значение `PageSize` по умолчанию — `20`.

Формат ответа:

```json
{
  "items": [],
  "pageNumber": 1,
  "pageSize": 20,
  "totalCount": 0
}
```

---

## Обработка ошибок

Для ожидаемых ошибок используется `Result`-подход.

Доменный или Application-слой возвращает `AppError`, после чего API преобразует его в HTTP response.

| ErrorType    | HTTP status       |
| ------------ | ----------------- |
| `Validation` | `400 Bad Request` |
| `NotFound`   | `404 Not Found`   |
| `Conflict`   | `409 Conflict`    |

Пример ответа:

```json
{
  "code": "LoanApplication.IdempotencyKeyPayloadConflict",
  "message": "Ключ идемпотентности уже использовался с другим содержимым запроса."
}
```

`409 Conflict` используется для конфликтов состояния и конкурентных изменений. Например:

* попытка создать второй договор по одной заявке;
* повторное использование idempotency key с другим содержимым;
* изменение устаревшей версии заявки;
* изменение устаревшей версии договора.

---

## Persistence

Данные хранятся в PostgreSQL через Entity Framework Core.

Используется схема:

```text
loans
```

Основные настройки:

* денежные значения — `numeric(18,2)`;
* статусы — строки длиной до 50 символов;
* `DateOnly` — PostgreSQL `date`;
* `DateTimeOffset` — PostgreSQL `timestamp with time zone`;
* идентификаторы создаются в доменной модели;
* платежи и график удаляются каскадно вместе с договором.

Основные индексы:

```text
loan_applications:
    BorrowerId + IdempotencyKey — unique

loan_contracts:
    LoanApplicationId — unique

payment_schedule_items:
    LoanContractId + InstallmentNumber — unique

payments:
    LoanContractId + EffectiveDate
```

Для `LoanApplication.Version` и `LoanContract.Version` настроены concurrency tokens.

При загрузке договора по идентификатору repository также загружает его график и платежи через `Include`.

---

## Тестирование

Тесты разделены по слоям.

### Domain tests

Проверяют:

* создание заявки;
* валидацию суммы и срока;
* переходы статусов;
* причину отклонения;
* создание договора;
* генерацию графика;
* распределение копеек;
* регистрацию платежей;
* запрет переплаты;
* расчёт задолженности;
* закрытие договора;
* полный жизненный цикл заявки и договора.

### Application tests

Проверяют handlers с fake repositories и fake `UnitOfWork`:

* успешные сценарии;
* возврат доменных ошибок;
* обработку отсутствующих сущностей;
* вызов `SaveChanges`;
* pagination;
* создание и изменение заявок и договоров.

### Infrastructure tests

Используют настоящий PostgreSQL через Testcontainers.

Проверяются:

* сохранение и загрузка агрегатов;
* EF Core mappings;
* уникальные индексы;
* каскадное удаление;
* работа `UnitOfWork`;
* преобразование ошибок PostgreSQL в `Result`;
* optimistic concurrency для договора;
* конфликт при одновременной регистрации платежей.

### API tests

Используются два варианта `WebApplicationFactory`:

* с mock handlers для проверки HTTP-контрактов;
* с реальным PostgreSQL через Testcontainers.

Через API проверяются создание и получение заявок, переходы статусов, создание договора, маппинг ошибок и конкурентная регистрация платежей.

В интеграционном тесте два параллельных запроса пытаются оплатить один и тот же остаток. Один запрос получает `204 No Content`, второй — `409 Conflict`.

---

## Запуск проекта

### Требования

Для запуска нужны:

* .NET 9 SDK;
* Docker с поддержкой Docker Compose;
* `dotnet-ef` для ручного запуска миграций.

### 1. Восстановить зависимости

```bash
dotnet restore
```

### 2. Собрать решение

```bash
dotnet build
```

### 3. Запустить PostgreSQL

```bash
docker compose -f Docker/compose.yaml up -d
```

Development-конфигурация ожидает базу со следующими параметрами:

```text
Host: localhost
Port: 5432
Database: loan_processing_demo
Username: postgres
Password: postgres
```

### 4. Установить dotnet-ef

Если инструмент ещё не установлен:

```bash
dotnet tool install --global dotnet-ef
```

### 5. Применить миграции

```bash
dotnet ef database update --project LoanProcessing.Infrastructure --startup-project LoanProcessing.Api
```

Миграции автоматически при запуске API не применяются.

### 6. Запустить API

```bash
dotnet run --project LoanProcessing.Api
```

Адреса из `launchSettings.json`:

```text
http://localhost:5141
https://localhost:7110
```

Swagger доступен только в Development environment:

```text
http://localhost:5141/swagger
https://localhost:7110/swagger
```

### 7. Запустить тесты

```bash
dotnet test
```

Для Infrastructure и API integration tests должен быть запущен Docker, так как PostgreSQL создаётся через Testcontainers.

### Остановка PostgreSQL

```bash
docker compose -f Docker/compose.yaml down
```

---

## Минимальный сценарий работы

```text
1. POST /api/loan-applications
2. POST /api/loan-applications/{id}/submit
3. POST /api/loan-applications/{id}/approve
4. POST /api/loan-contracts
5. POST /api/loan-contracts/{id}/payments
6. GET  /api/loan-contracts/{id}/debt?OnDate=2026-03-01
7. POST /api/loan-contracts/{id}/close
```

После создания договора связанная заявка переходит в статус `ContractCreated`.

---

## Текущие ограничения

Проект остаётся учебным, поэтому в нём есть несколько осознанных ограничений:

1. Нет процентов, комиссий и аннуитетной формулы.

2. Нет скоринга и автоматического принятия решения по заявке.

3. Нет пользователей, ролей и авторизации.

4. Нет внешнего идентификатора платежа и идемпотентности регистрации платежей. Повтор одного запроса на платёж может создать второй платёж, если остаток по договору это позволяет.

5. Для создания договора нет отдельного idempotency key. Повторное создание защищено уникальным индексом по `LoanApplicationId`.

6. Не заданы максимальные ограничения для суммы кредита и срока в месяцах.

7. Переплата не поддерживается.

8. Нет частичного или полного досрочного погашения с перестроением графика.

9. Нет штрафов, просрочек и grace period.

10. Миграции применяются вручную.

11. Нет глобального обработчика неожиданных исключений и стандартного `ProblemDetails`.

12. API не содержит аудита действий пользователя.

---

## Цель проекта

Проект показывает базовый вариант DDD-lite подхода для небольшого backend-приложения.

Здесь нет сложной банковской модели и лишней инфраструктуры, но есть:

* отдельная доменная модель;
* контролируемые переходы состояния;
* Application handlers;
* EF Core persistence;
* идемпотентность создания заявки;
* optimistic concurrency;
* интеграционные тесты с настоящим PostgreSQL;
* разделение между HTTP, бизнес-логикой и хранением данных.
