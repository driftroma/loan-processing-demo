# Loan Processing Demo

Учебный backend-проект на .NET для демонстрации базового понимания DDD-lite, Clean Architecture, SOLID, работы с EF Core/PostgreSQL и тестирования по слоям.

Проект моделирует простой жизненный цикл кредитной заявки и кредитного договора:

1. создание кредитной заявки;
2. отправка заявки на рассмотрение;
3. одобрение или отклонение заявки;
4. создание договора только из одобренной заявки;
5. генерация простого графика платежей;
6. регистрация платежей;
7. расчёт задолженности на дату;
8. закрытие договора только после полной оплаты.

Это не банковская система промышленного уровня. Проект намеренно ограничен учебным scope: без scoring, процентов, аннуитетов, ролей, авторизации, микросервисов и очередей.

---

## Цель проекта

Цель проекта — показать не сложность бизнес-домена, а умение разложить небольшой backend-сценарий по слоям:

* выделить aggregate root и child entities;
* держать бизнес-правила в домене;
* не менять состояние агрегатов напрямую из Application/API;
* отделить HTTP DTO от доменной модели;
* вынести persistence в Infrastructure;
* покрыть основные правила unit и integration tests.

---

## Технологии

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

---

## Архитектура проекта

Проект разделён на несколько слоёв:

```text
LoanProcessing.Domain
LoanProcessing.Application
LoanProcessing.Infrastructure
LoanProcessing.Bootstrap
LoanProcessing.Common
```

### LoanProcessing.Domain

Доменный слой содержит основные бизнес-сущности и правила:

* `LoanApplication`
* `LoanContract`
* `PaymentScheduleItem`
* `Payment`

Domain не зависит от API, EF Core или Infrastructure.
Domain зависит только от общего проекта `LoanProcessing.Common`, где находятся `Result`, `AppError` и типы ошибок.

### LoanProcessing.Application

Application слой содержит use cases и абстракции:

* `ILoanApplicationHandler`
* `ILoanContractHandler`
* `ILoanApplicationRepository`
* `ILoanContractRepository`
* `IUnitOfWork`

Application слой:

* получает command/query;
* загружает агрегат через repository;
* вызывает доменный метод;
* сохраняет изменения через `IUnitOfWork`;
* возвращает `Result`.

Application не меняет состояние доменных объектов напрямую.

### LoanProcessing.Infrastructure

Infrastructure слой содержит реализацию persistence через EF Core/PostgreSQL:

* `LoanProcessingDbContext`
* EF Core configurations
* repositories
* `UnitOfWork`
* migrations

Используется схема базы данных:

```text
loans
```

Основные таблицы:

* `loan_applications`
* `loan_contracts`
* `payment_schedule_items`
* `payments`

### LoanProcessing.Bootstrap

API слой содержит:

* ASP.NET Core controllers;
* request/response DTO;
* mapper-классы;
* Swagger configuration;
* регистрацию Application handlers и Infrastructure services.

Контроллеры остаются тонкими: они принимают HTTP request, создают command/query, вызывают Application handler и мапят результат в HTTP response.

---

## Основная доменная модель

### LoanApplication

`LoanApplication` — кредитная заявка.

Это aggregate root со своим жизненным циклом:

```text
Draft -> Submitted -> Approved
Draft -> Submitted -> Rejected
```

Заявка создаётся через factory method `Create` и получает начальный статус `Draft`.

Реализованные правила:

* `BorrowerId` не должен быть пустым;
* `TermMonths` должен быть больше или равен 1;
* `RequestedAmount` должен быть больше 0;
* `CreatedAt` должен быть задан;
* `CreatedAt` должен быть в UTC;
* отправить можно только заявку в статусе `Draft`;
* дата отправки должна быть в UTC;
* дата отправки не может быть раньше даты создания;
* одобрить можно только заявку в статусе `Submitted`;
* дата одобрения должна быть в UTC;
* дата одобрения не может быть раньше даты отправки;
* отклонить можно только заявку в статусе `Submitted`;
* причина отклонения не должна быть пустой;
* дата отклонения должна быть в UTC;
* дата отклонения не может быть раньше даты отправки.

### LoanContract

`LoanContract` — кредитный договор.

Это aggregate root, который создаётся только из одобренной заявки.

При создании договора сохраняется snapshot данных заявки:

* `LoanApplicationId`
* `BorrowerId`
* `Amount`
* `TermMonths`
* `StartDate`

Реализованные правила создания договора:

* заявка не должна быть `null`;
* заявка должна быть в статусе `Approved`;
* у заявки должна быть дата одобрения;
* дата начала договора должна быть задана;
* дата начала договора не может быть раньше даты одобрения заявки;
* сумма договора должна быть достаточной для генерации графика с минимальным платежом 0.01.

После создания договор получает статус `Active`.

### PaymentScheduleItem

`PaymentScheduleItem` — строка графика платежей.

Это child entity внутри `LoanContract`.

График создаётся внутри договора при создании договора. Снаружи график не передаётся как изменяемая коллекция.

Реализованные правила:

* строка графика должна принадлежать договору;
* номер платежа должен быть больше 0;
* дата платежа должна быть задана;
* сумма платежа должна быть больше 0;
* количество строк графика должно совпадать со сроком договора;
* сумма всех строк графика должна совпадать с суммой договора.

График строится простым делением суммы договора на количество месяцев. Последний платёж корректируется так, чтобы итоговая сумма графика совпала с суммой договора.

### Payment

`Payment` — платёж по договору.

Это child entity внутри `LoanContract`.

Платёж регистрируется только через метод договора `RegisterPayment`.

Реализованные правила:

* платёж нельзя зарегистрировать в закрытый договор;
* платёж нельзя зарегистрировать, если договор уже полностью оплачен;
* дата платежа должна быть задана;
* дата платежа не может быть раньше даты начала договора;
* сумма платежа должна быть больше 0;
* сумма платежа не может быть больше оставшейся суммы по договору.

---

## Расчёт задолженности

Задолженность не хранится отдельной сущностью и не хранится отдельным полем.

Она рассчитывается методом договора на конкретную дату:

```text
Debt = сумма графика к указанной дате - сумма платежей к указанной дате
```

Если результат меньше нуля, возвращается 0.

Метод учитывает:

* только строки графика с `DueDate <= OnDate`;
* только платежи с `PaidAt <= OnDate`;
* платежи после указанной даты не уменьшают долг на эту дату;
* будущие строки графика не входят в долг на текущую дату.

---

## Закрытие договора

Договор можно закрыть только через доменный метод `CloseLoanContract`.

Реализованные правила:

* уже закрытый договор нельзя закрыть повторно;
* дата закрытия должна быть задана;
* дата закрытия не может быть раньше даты начала договора;
* договор можно закрыть только при полной оплате;
* дата закрытия не может быть раньше даты последнего платежа.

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

## Обработка ошибок

В проекте используется общий `Result`-подход.

Доменный или application слой возвращает ошибку как `AppError`, а API преобразует её в HTTP response:

| ErrorType    | HTTP status       |
| ------------ | ----------------- |
| `Validation` | `400 Bad Request` |
| `NotFound`   | `404 Not Found`   |
| `Conflict`   | `409 Conflict`    |

Ответ с ошибкой содержит:

```json
{
  "code": "Error.Code",
  "message": "Описание ошибки"
}
```

---

## Pagination

Для списков заявок и договоров используется pagination.

Параметры:

* `PageNumber`
* `PageSize`

Ограничения:

* `PageNumber` должен быть больше 0;
* `PageSize` должен быть от 1 до 100.

---

## Persistence

Persistence реализован через EF Core и PostgreSQL.

Особенности реализации:

* используется схема `loans`;
* enum-статусы сохраняются как строки;
* денежные значения настроены как `numeric(18,2)`;
* `LoanContract` загружается вместе с `ScheduleItems` и `Payments`;
* для `PaymentScheduleItem` настроен уникальный индекс по `LoanContractId + InstallmentNumber`;
* для `Payment` настроен индекс по `LoanContractId + PaidAt`;
* удаление договора каскадно удаляет его платежи и строки графика.

---

## Тестирование

В проекте есть тесты для каждого слоя.

Общее количество тестов по загруженным test projects: 119 xUnit tests.

### Domain tests

Проект:

```text
LoanProcessing.Domain.Tests
```

Проверяются доменные правила без базы данных и API.

Основные группы тестов:

* создание заявки;
* валидация входных данных заявки;
* переходы статусов заявки;
* запрет некорректных переходов;
* создание договора только из одобренной заявки;
* генерация графика платежей;
* регистрация платежей;
* расчёт задолженности на дату;
* закрытие договора;
* полный happy path жизненного цикла займа.

### Application tests

Проект:

```text
LoanProcessing.Application.Tests
```

Application tests используют fake repositories и fake UnitOfWork.

Проверяется, что handlers:

* создают заявку;
* возвращают доменные ошибки;
* возвращают NotFound, если агрегат не найден;
* вызывают доменные методы;
* сохраняют изменения через UnitOfWork;
* не вызывают SaveChanges при ошибке;
* возвращают paged results;
* валидируют параметры pagination.

### Infrastructure tests

Проект:

```text
LoanProcessing.Infrastructure.Tests
```

Infrastructure tests используют:

* Testcontainers for PostgreSQL;
* PostgreSQL `postgres:16-alpine`;
* EF Core migrations;
* Respawn для очистки базы между тестами.

Проверяется:

* ошибка при отсутствии connection string;
* сохранение и загрузка `LoanApplication`;
* сохранение tracked changes через UnitOfWork;
* загрузка `LoanContract` вместе с графиком платежей;
* загрузка `LoanContract` вместе с платежами;
* возможность выполнять доменные операции после загрузки агрегата из EF;
* восстановление коллекций агрегата через EF при закрытой внешней мутации;
* уникальный индекс для номера платежа в графике;
* cascade delete для платежей и строк графика.

### API tests

Проект:

```text
LoanProcessing.Api.Tests
```

В API tests используются два подхода:

1. `CustomWebApplicationFactory` с mock handlers.
2. `ApiTestcontainerWebApplicationFactory` с реальным PostgreSQL через Testcontainers.

Проверяется:

* создание заявки через HTTP API;
* сохранение заявки в PostgreSQL;
* получение заявки по id;
* отправка заявки на рассмотрение;
* одобрение заявки;
* отклонение заявки;
* создание договора из одобренной заявки;
* базовая проверка HTTP status codes;
* маппинг ошибок в `400`, `404`, `409`.

---

## Как запустить

### 1. Восстановить зависимости

```bash
dotnet restore
```

### 2. Собрать решение

```bash
dotnet build
```

### 3. Подготовить PostgreSQL

В `appsettings.Development.json` используется строка подключения:

```text
Host=localhost;Port=5432;Database=loan_processing_demo;Username=postgres;Password=postgres
```

Перед запуском API должна быть доступна PostgreSQL база с этими параметрами либо нужно изменить connection string под свою среду.

### 4. Применить миграции

```bash
dotnet ef database update \
  --project LoanProcessing.Infrastructure \
  --startup-project LoanProcessing.Bootstrap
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

## Пример минимального flow через API

### 1. Создать заявку

```http
POST /api/loan-applications
Content-Type: application/json

{
  "borrowerId": "00000000-0000-0000-0000-000000000001",
  "termMonths": 12,
  "requestedAmount": 1000,
  "createdAt": "2026-01-01T00:00:00Z"
}
```

### 2. Отправить заявку

```http
POST /api/loan-applications/{id}/submit
Content-Type: application/json

{
  "submittedAt": "2026-01-02T00:00:00Z"
}
```

### 3. Одобрить заявку

```http
POST /api/loan-applications/{id}/approve
Content-Type: application/json

{
  "approvedAt": "2026-01-03T00:00:00Z"
}
```

### 4. Создать договор

```http
POST /api/loan-contracts
Content-Type: application/json

{
  "loanApplicationId": "{loanApplicationId}",
  "startDate": "2026-01-04T00:00:00Z"
}
```

### 5. Зарегистрировать платёж

```http
POST /api/loan-contracts/{id}/payments
Content-Type: application/json

{
  "paymentDate": "2026-02-04T00:00:00Z",
  "amount": 100
}
```

### 6. Получить долг на дату

```http
GET /api/loan-contracts/{id}/debt?OnDate=2026-02-04T00:00:00Z
```

### 7. Закрыть договор

```http
POST /api/loan-contracts/{id}/close
Content-Type: application/json

{
  "closeDate": "2027-01-05T00:00:00Z"
}
```

---

## Что намеренно не реализовано

Проект ограничен demo scope.

Не реализовано:

* реальный банковский scoring;
* проценты;
* аннуитетные платежи;
* штрафы и просрочки как отдельная модель;
* досрочное погашение с перерасчётом графика;
* внешний идентификатор платежа;
* idempotency для платежей;
* пользователи, роли и авторизация;
* CQRS;
* Event Sourcing;
* Outbox;
* RabbitMQ/Kafka;
* Saga;
* микросервисы.

---

## Важные технические ограничения текущей реализации

Эти ограничения указаны явно, чтобы README не обещал больше, чем реализовано в коде.

1. `ExternalPaymentId` отсутствует, поэтому защита от дублей платежей по внешнему идентификатору не реализована.

2. UTC строго проверяется в жизненном цикле `LoanApplication`, но в `LoanContract`, `Payment` и `DebtOn` проверки в основном связаны с `default` датами и хронологическим порядком.

3. Платёж больше оставшейся суммы запрещён. Переплата не поддерживается.

4. График платежей простой: сумма делится на количество месяцев без процентов и аннуитетной формулы.

5. Автоматическое применение миграций при старте API не реализовано. Миграции нужно применять отдельно.

---

## Что показывает этот проект

Этот проект показывает следующие навыки:

* базовое моделирование агрегатов;
* разделение aggregate root и child entities;
* инкапсуляция состояния;
* доменные методы как точки мутации;
* отделение stored state от derived state;
* thin controllers;
* Application layer как orchestration layer;
* Repository и UnitOfWork abstractions;
* EF Core mapping для доменных объектов с private setters и закрытыми коллекциями;
* integration testing с PostgreSQL через Testcontainers;
* честное ограничение demo scope без избыточной архитектуры.

---

## Краткое объяснение проекта для интервью

Loan Processing Demo — это учебный backend-проект на .NET 9, где я реализовал простой жизненный цикл кредитной заявки и договора.

Я разделил проект на Domain, Application, Infrastructure и API. В Domain находятся основные бизнес-правила: заявка может пройти путь Draft → Submitted → Approved или Rejected, договор создаётся только из Approved-заявки, график платежей создаётся внутри договора, платежи регистрируются через договор, а задолженность рассчитывается как derived state.

Application слой не меняет состояние напрямую, а загружает агрегаты, вызывает доменные методы и сохраняет изменения через UnitOfWork. Infrastructure реализует EF Core/PostgreSQL persistence, а API содержит тонкие controllers, request/response DTO и маппинг ошибок в HTTP responses.

Проект не пытается быть настоящей банковской системой. Я специально не добавлял scoring, проценты, CQRS, очереди и микросервисы, чтобы сфокусироваться на моделировании, границах агрегатов, инкапсуляции и минимальном vertical slice.
