# Loan Processing Demo

Учебный backend-проект на .NET 9, в котором реализован простой жизненный цикл кредитной заявки и кредитного договора.

Я делал его не как копию банковской системы, а как небольшой backend vertical slice: доменная модель, API, PostgreSQL, EF Core, миграции и тесты. Главная задача была не в том, чтобы добавить как можно больше функций, а в том, чтобы нормально разложить бизнес-правила и не превратить проект в набор CRUD-эндпоинтов.

В проекте реализован базовый поток:

* создание кредитной заявки;
* отправка заявки на рассмотрение;
* одобрение или отклонение;
* создание договора только по одобренной заявке;
* генерация простого графика платежей;
* регистрация платежей;
* расчёт задолженности на дату;
* закрытие договора после полного погашения.

Проект специально ограничен учебным scope. Здесь нет процентов, scoring, аннуитетных платежей, авторизации, очередей, CQRS, Event Sourcing, Outbox, Saga и микросервисов.

---

## Что я отрабатывал

В первую очередь проект про моделирование небольшого бизнес-процесса.

Я старался держать в фокусе несколько вещей: где должны жить бизнес-правила, кто имеет право менять состояние объекта, как не размазать логику между Application и контроллерами, и как отделить домен от EF Core и HTTP.

Например, задолженность я не стал хранить отдельным полем или сущностью. В этой модели она выводится из графика платежей и уже внесённых платежей, поэтому хранить её отдельно было бы лишним дублированием состояния.

Отдельно в проекте отработана optimistic concurrency protection для `LoanContract`. Это нужно, чтобы два параллельных запроса не могли одновременно сохранить конфликтующие изменения одного и того же договора, например два платежа на весь остаток.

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
LoanProcessing.Domain
LoanProcessing.Application
LoanProcessing.Infrastructure
LoanProcessing.Bootstrap
LoanProcessing.Common

LoanProcessing.Domain.Tests
LoanProcessing.Application.Tests
LoanProcessing.Infrastructure.Tests
LoanProcessing.Api.Tests
```

### LoanProcessing.Domain

Доменный слой содержит основные сущности и правила:

* `LoanApplication` — кредитная заявка;
* `LoanContract` — кредитный договор;
* `PaymentScheduleItem` — строка графика платежей;
* `Payment` — платёж по договору.

Domain не зависит от API, EF Core и Infrastructure. Из общего проекта он использует только базовые типы вроде `Result`, `AppError` и ошибок.

### LoanProcessing.Application

Application слой отвечает за сценарии использования. В нём находятся handlers, commands, queries, DTO, repository abstractions и `IUnitOfWork`.

Обычный сценарий такой: handler загружает агрегат через repository, вызывает доменный метод, сохраняет изменения через `IUnitOfWork` и возвращает `Result`. Сам Application слой не меняет состояние агрегатов напрямую.

### LoanProcessing.Infrastructure

Infrastructure содержит работу с базой данных: `LoanProcessingDbContext`, EF Core configurations, repositories, `UnitOfWork`, migrations и регистрацию инфраструктурных зависимостей.

Persistence реализован через EF Core и PostgreSQL.

### LoanProcessing.Bootstrap

Это API-слой проекта: controllers, request/response contracts, response mappers, Swagger configuration и регистрация сервисов.

Контроллеры сделаны тонкими. Они принимают HTTP request, создают command/query, вызывают handler и мапят результат в HTTP response.

---

## Доменная модель

### LoanApplication

`LoanApplication` — aggregate root кредитной заявки.

Жизненный цикл заявки:

```text
Draft -> Submitted -> Approved -> ContractCreated
Draft -> Submitted -> Rejected
```

Заявка создаётся в статусе `Draft`. Отправить её на рассмотрение можно только из `Draft`, а одобрить или отклонить — только после перехода в `Submitted`. Договор создаётся только из заявки в статусе `Approved`, после чего заявка переходит в `ContractCreated`.

В заявке также проверяются сумма, точность денежных значений, причина отклонения и UTC-формат дат. Состояние не меняется через открытые setters — для переходов используются доменные методы.

### LoanContract

`LoanContract` — aggregate root кредитного договора.

Договор создаётся только на основе одобренной заявки. Он владеет графиком платежей и платежами, поэтому регистрация платежа проходит через договор, а не через отдельную внешнюю коллекцию.

В договоре проверяется дата начала, сумма графика, оставшийся долг и возможность закрытия. Закрыть договор можно только после полной оплаты. Переплата в этой версии не поддерживается.

На одну заявку может быть создан только один договор. В Application слое есть предварительная проверка, но финальную защиту даёт уникальный индекс на `LoanApplicationId` в базе данных.

Для `LoanContract` также реализована optimistic concurrency protection. Договор хранит application-managed `Version`, который используется EF Core как concurrency token. Версия увеличивается при успешных бизнес-мутациях агрегата, например при регистрации платежа и закрытии договора. Это защищает договор от ситуации, когда два параллельных запроса одновременно загружают один и тот же остаток и пытаются сохранить конфликтующие платежи.

### PaymentScheduleItem

`PaymentScheduleItem` — строка графика платежей внутри договора.

График строится простым делением суммы договора на срок в месяцах. Расчёт идёт в минимальных денежных единицах, чтобы не ловить ошибки округления.

Пример:

```text
1000.00 / 3 месяца -> 333.33, 333.33, 333.34
```

Остаток от деления добавляется в последний платёж. Для строк графика проверяется номер платежа, дата, сумма и принадлежность к договору. В базе дополнительно настроен уникальный индекс по `LoanContractId + InstallmentNumber`.

### Payment

`Payment` — платёж по договору.

Платёж создаётся только через `LoanContract.RegisterPayment`. Нельзя внести платёж в закрытый договор, нельзя оплатить больше оставшегося долга, дата платежа не может быть раньше даты начала договора. Даты ожидаются в UTC.

При успешной регистрации платежа изменяется версия договора, потому что платёж является частью aggregate `LoanContract` и влияет на его инварианты.

---

## Расчёт задолженности

Задолженность рассчитывается на конкретную дату:

```text
Debt = сумма графика к указанной дате - сумма платежей к указанной дате
```

Метод учитывает только строки графика с `DueDate <= OnDate` и платежи с `PaidAt <= OnDate`. Будущие платежи не уменьшают долг на выбранную дату, а будущие строки графика ещё не считаются начисленными.

Если результат получается меньше 0, возвращается `0`.

---

## API endpoints

### Loan Applications

| Method | Endpoint                              | Назначение                          |
| ------ | ------------------------------------- | ----------------------------------- |
| `POST` | `/api/loan-applications`              | Создать кредитную заявку            |
| `GET`  | `/api/loan-applications/{id}`         | Получить заявку по id               |
| `GET`  | `/api/loan-applications`              | Получить список заявок с pagination |
| `POST` | `/api/loan-applications/{id}/submit`  | Отправить заявку на рассмотрение    |
| `POST` | `/api/loan-applications/{id}/approve` | Одобрить заявку                     |
| `POST` | `/api/loan-applications/{id}/reject`  | Отклонить заявку                    |

### Loan Contracts

| Method | Endpoint                            | Назначение                             |
| ------ | ----------------------------------- | -------------------------------------- |
| `POST` | `/api/loan-contracts`               | Создать договор из одобренной заявки   |
| `GET`  | `/api/loan-contracts/{id}`          | Получить договор по id                 |
| `GET`  | `/api/loan-contracts`               | Получить список договоров с pagination |
| `POST` | `/api/loan-contracts/{id}/payments` | Зарегистрировать платёж                |
| `GET`  | `/api/loan-contracts/{id}/debt`     | Получить задолженность на дату         |
| `POST` | `/api/loan-contracts/{id}/close`    | Закрыть договор                        |

---

## Ошибки и pagination

Для ожидаемых ошибок используется `Result`-подход. Доменный или application слой возвращает `AppError`, а API преобразует ошибку в HTTP response.

| ErrorType    | HTTP status       |
| ------------ | ----------------- |
| `Validation` | `400 Bad Request` |
| `NotFound`   | `404 Not Found`   |
| `Conflict`   | `409 Conflict`    |

`409 Conflict` используется не только для бизнес-конфликтов, например попытки создать второй договор по одной заявке, но и для optimistic concurrency conflicts. Например, если два запроса одновременно пытаются зарегистрировать платёж по одному договору, один запрос может успешно сохраниться, а второй получит `409 Conflict`.

Пример ответа:

```json
{
  "code": "Error.Code",
  "message": "Описание ошибки"
}
```

Для списков заявок и договоров используется pagination:

```http
GET /api/loan-applications?PageNumber=1&PageSize=20
```

`PageNumber` должен быть больше 0, `PageSize` — от 1 до 100.

---

## Persistence

Persistence реализован через EF Core и PostgreSQL.

В базе используется schema `loans`, enum-статусы сохраняются как строки, а денежные значения настроены как `numeric(18,2)`.

Для `LoanContract` настроена загрузка вместе с `ScheduleItems` и `Payments`. По графику есть уникальный индекс на `LoanContractId + InstallmentNumber`, а по договору — уникальный индекс на `LoanApplicationId`. Это нужно, чтобы одна одобренная заявка не могла получить несколько договоров.

Для `LoanContract` настроен concurrency token `Version`. Это application-managed версия агрегата: доменная модель увеличивает её при успешных изменениях состояния договора, а EF Core использует старое значение версии при `SaveChanges`. Если другой запрос уже изменил тот же договор, сохранение завершается concurrency conflict.

Для платежей есть индекс по `LoanContractId + PaidAt`. При удалении договора каскадно удаляются его платежи и строки графика.

---

## Тестирование

В проекте есть отдельные test projects для Domain, Application, Infrastructure и API.

Domain tests проверяют основные правила агрегатов: создание заявки, переходы статусов, создание договора, генерацию графика, регистрацию платежей, расчёт задолженности и закрытие договора. Также проверяется изменение `LoanContract.Version` при успешных мутациях агрегата и отсутствие изменения версии при невалидных операциях.

Application tests проверяют handlers: вызовы доменных методов, возврат ошибок, работу с fake repositories и `UnitOfWork`, а также pagination.

Infrastructure tests используют PostgreSQL через Testcontainers. В них проверяется сохранение и загрузка агрегатов, EF Core mapping, индексы, cascade delete, работа `UnitOfWork` и optimistic concurrency для `LoanContract` через два независимых `DbContext`.

В API tests используются два подхода: `CustomWebApplicationFactory` с mock handlers и `ApiTestcontainerWebApplicationFactory` с реальным PostgreSQL. Через API проверяются создание и получение заявки, переходы статусов, создание договора, базовый маппинг ошибок в HTTP responses и конкурентная регистрация платежей.

Отдельно проверяется конкурентная регистрация платежей: infrastructure-level тест доказывает, что два `DbContext`, загрузившие одну версию договора, не могут оба успешно сохранить конфликтующие изменения; API-level тест проверяет внешний контракт — один запрос на оплату проходит успешно, второй получает `409 Conflict`.

---

## Как запустить проект

### 1. Восстановить зависимости

```bash
dotnet restore
```

### 2. Собрать решение

```bash
dotnet build
```

### 3. Поднять PostgreSQL

```bash
docker compose -f Docker/compose.yaml up -d
```

По умолчанию используется база:

```text
Database: loan_processing_demo
Username: postgres
Password: postgres
Port: 5432
```

### 4. Применить миграции

```bash
dotnet ef database update \
  --project LoanProcessing.Infrastructure \
  --startup-project LoanProcessing.Bootstrap
```

Если `dotnet ef` не установлен:

```bash
dotnet tool install --global dotnet-ef
```

### 5. Запустить API

```bash
dotnet run --project LoanProcessing.Bootstrap
```

По launch settings API доступен на:

```text
http://localhost:5141
https://localhost:7110
```

Swagger доступен в Development environment.

### 6. Запустить тесты

```bash
dotnet test
```

Infrastructure и API integration tests используют Testcontainers, поэтому для них должен быть доступен Docker.

---

## Минимальный flow через API

```http
POST /api/loan-applications
POST /api/loan-applications/{id}/submit
POST /api/loan-applications/{id}/approve
POST /api/loan-contracts
POST /api/loan-contracts/{id}/payments
GET  /api/loan-contracts/{id}/debt?OnDate=2026-02-04T00:00:00Z
POST /api/loan-contracts/{id}/close
```

После создания договора заявка переходит в статус `ContractCreated`.

---

## Что намеренно не реализовано

Проект ограничен учебным scope.

Не реализовано:

* реальный банковский scoring;
* проценты;
* аннуитетные платежи;
* штрафы и просрочки как отдельная модель;
* досрочное погашение с перерасчётом графика;
* внешний идентификатор платежа;
* idempotency для платежей;
* полноценная работа с пользователями, ролями и авторизацией;
* CQRS;
* Event Sourcing;
* Outbox;
* RabbitMQ / Kafka;
* Saga;
* микросервисы.

---

## Текущие ограничения

Эти ограничения важно не скрывать при демонстрации проекта:

1. `ExternalPaymentId` отсутствует, поэтому защиты от дублей платежей по внешнему идентификатору нет.

2. Idempotency для создания договора и регистрации платежей не реализована. Для договора есть защита через уникальный индекс по `LoanApplicationId`, а конкурентные изменения договора защищены optimistic concurrency через `LoanContract.Version`, но полноценного idempotency key для повторных клиентских запросов нет.

3. Переплата не поддерживается. Платёж больше оставшейся суммы отклоняется.

4. График платежей простой: без процентов, штрафов, grace period и аннуитетной формулы.

5. Даты ожидаются в UTC. Отдельной работы с часовыми поясами пользователя нет.

6. Миграции не применяются автоматически при старте API. Их нужно запускать отдельно.

7. API не защищён авторизацией, потому что в рамках этого demo это не входило в задачу.

---

## Что в итоге получилось

В итоге это небольшой, но законченный backend-проект: заявка проходит понятный жизненный цикл, договор создаётся только из одобренной заявки, платежи и график находятся внутри договора, а задолженность считается как derived state.

Проект можно использовать как пример DDD-lite подхода на небольшом домене: без микросервисов и сложной банковской логики, но с нормальным разделением слоёв, EF Core persistence, API, optimistic concurrency protection и тестами.
