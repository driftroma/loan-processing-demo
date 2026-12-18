# Loan Processing Demo

Demo backend на ASP.NET Core, моделирующий жизненный цикл кредитной заявки, создание кредитного договора и регистрацию платежей.

> **Статус:** portfolio/demo project. Проект предназначен для демонстрации архитектурных и backend-практик и **не является production-ready кредитной системой или scoring engine**.

## Что демонстрирует проект

- ASP.NET Core Web API и REST endpoints;
- разделение API / Application / Domain / Infrastructure;
- rich-domain подход к переходам состояния и инвариантам;
- Entity Framework Core + PostgreSQL;
- идемпотентность отдельных write-операций;
- optimistic concurrency на агрегатах;
- database constraints как дополнительный уровень защиты инвариантов;
- RFC-style `ProblemDetails` для API-ошибок;
- абстракцию времени через `IClock`;
- unit, integration и API tests;
- Testcontainers PostgreSQL и Respawn для интеграционных тестов.

## Scope

Система моделирует следующий упрощённый процесс:

```text
Loan Application
    Draft
      |
    Submit
      v
  Submitted
   /      \
Approve   Reject
  |         |
  v         v
Approved  Rejected
  |
Create contract
  v
ContractCreated
  |
  v
Loan Contract (Active)
  |
Payments
  |
Fully paid + Close
  v
Closed
```

### Loan Applications

Поддерживаются:

- создание заявки;
- отправка заявки на рассмотрение;
- одобрение;
- отказ с указанием причины;
- получение заявки по id;
- получение пагинированного списка.

### Loan Contracts

Поддерживаются:

- создание договора из одобренной заявки;
- построение ежемесячного графика платежей;
- регистрация платежей;
- расчёт задолженности на дату;
- закрытие полностью погашенного договора;
- получение договора по id;
- получение пагинированного списка.

## Архитектура

Проект реализован как **слоистый монолит в стиле Clean Architecture** с DDD-inspired domain model. Это сознательно более точная формулировка, чем «полноценный DDD» или «modular monolith»: в текущей версии нет отдельных bounded-context модулей и межмодульных контрактов.

```text
HTTP
 |
 v
LoanProcessing.Api
 |  controllers, API contracts, mapping, ProblemDetails
 v
LoanProcessing.Application
 |  use cases, commands/queries, orchestration, repository abstractions
 v
LoanProcessing.Domain
 |  state transitions, invariants, payment schedule, debt rules

LoanProcessing.Infrastructure
 |  EF Core, PostgreSQL, repositories, UnitOfWork, migrations
 v
PostgreSQL
```

`LoanProcessing.Common` содержит общий `Result`/error model и разделяемые ошибки. `LoanProcessing.Testing` содержит builders и тестовые utilities.

## Ключевые инженерные решения

### Domain invariants

Изменение бизнес-состояния выполняется через методы domain entities, а не прямым изменением public setters. Например, заявка может быть одобрена или отклонена только из `Submitted`, договор создаётся только из `Approved`, а закрытие договора возможно только после полного погашения.

### Idempotency

Идемпотентность реализована для:

- создания loan application — ключ уникален в пределах borrower;
- регистрации payment — ключ уникален в пределах loan contract.
- создания contract — идентификатор заявки уникален в пределах таблицы договоров (инвариант: одна заявка = один договор).

Повтор с тем же key(или applicationId) и тем же payload возвращает результат уже выполненной операции. Повтор с тем же key и другим payload возвращает `409 Conflict`.

Уникальные ограничения PostgreSQL используются как финальная защита от race condition. Для payment conflict recovery выполняется отдельное чтение через новый `DbContext`, потому что write-context после неуспешного `SaveChanges` не переиспользуется для повторного сохранения.

### Persistence error recovery и состояние `DbContext`

После неуспешного `SaveChangesAsync` write-контекст (`LoanProcessingDbContext`) остаётся в **грязном состоянии**:

- в ChangeTracker висят несохранённые сущности;
- оптимистичные блокировки и уникальные нарушения уже зафиксированы EF Core как ошибки;
- повторное использование этого контекста для чтения или сохранения может привести к некорректным результатам.

Поэтому после любого recoverable-конфликта (уникальное нарушение идемпотентного ключа, конкурентное обновление) **сервис не переиспользует write-контекст**. Вместо этого:

1. Повторное чтение выполняется через **query-репозитории** (`IPaymentQueryRepository`, `ILoanContractQueryRepository`), которые создают **новый `DbContext`** через `IDbContextFactory<LoanProcessingDbContext>`.
2. Новый контекст читает состояние напрямую из PostgreSQL с `AsNoTracking`, минуя грязный ChangeTracker write-контекста.
3. Это гарантирует, что идемпотентный возврат или конфликт полезной нагрузки основан на фактическом состоянии базы, а не на локальных несохранённых изменениях.

Write-контекст текущего запроса после этого просто отбрасывается вместе со scope.

### Optimistic concurrency

`LoanApplication` и `LoanContract` имеют `Version`, настроенный в EF Core как concurrency token. Одновременные изменения одного агрегата не перезаписываются молча: конфликт преобразуется в domain/application error и возвращается клиенту как конфликт операции.

Это ORM-level (EF Core) optimistic concurrency на основе колонки Version (concurrency token), а не HTTP ETag/If-Match protocol.

### Error handling

Ожидаемые ошибки представлены через `Result` + типизированные `AppError` и отображаются в HTTP `ProblemDetails`.

Непредвиденные exception обрабатываются глобальной границей API. Внутренний exception message не возвращается клиенту; ответ содержит trace identifier для корреляции с логами.

### Time

Application layer использует `IClock`, благодаря чему time-dependent сценарии детерминированы в тестах.



## Финансовая модель: сознательные упрощения

Проект **не пытается моделировать полноценный банковский кредитный продукт**. В текущем demo приняты следующие ограничения:

- одна неявная валюта; currency code и FX отсутствуют;
- по одной заявке можно создать только один договор
- денежные суммы представлены `decimal` с точностью до двух знаков;
- договор хранит только principal amount;
- APR/interest, комиссии, страховки, штрафы и пени отсутствуют;
- график состоит из равных ежемесячных платежей по principal; остаток округления добавляется к последнему платежу;
- business calendar, выходные/праздники и перенос due date не моделируются;
- payment allocation между principal/interest/fees отсутствует;
- refunds, reversals, chargebacks и корректировки платежей отсутствуют;
- досрочное погашение реализуется фактически через внесение оставшейся суммы без отдельного recalculation workflow;
- задолженность на дату определяется как `scheduled principal due <= date - payments effective <= date`, с нижней границей `0`;
- кредитные лимиты, borrower profile, affordability checks и risk model отсутствуют.

Эти ограничения позволяют сфокусировать demo на lifecycle, consistency, idempotency и concurrency, а не на предметной сложности конкретного банковского продукта.

## Scoring и решение по заявке

**Credit scoring в проекте не реализован.** Endpoint `approve` моделирует уже принятое решение — например, результат ручного review или внешнего risk/scoring сервиса.

В production-подобной системе перед `Approve` могли бы появиться отдельные компоненты:

```text
Loan Application
       |
       v
Credit Bureau / Data Providers
       |
       v
Risk / Scoring Engine
       |
       v
Decision
       |
       +--> Approve
       +--> Reject
```

Этот функционал намеренно находится вне scope текущего demo.

## Security: вне scope demo

В API намеренно нет authentication/authorization. Поэтому текущую версию следует запускать только как локальное demo/test application, а не публиковать как защищённый кредитный API.

Перед реальным deployment потребуются как минимум:

- authentication (например, OIDC/OAuth2/JWT);
- authorization policies / RBAC для операций review, approval, payments и contract closure;
- управление secrets вне репозитория;
- rate limiting и abuse protection в зависимости от deployment topology;
- security/audit requirements, соответствующие предметной области.

Локальные PostgreSQL credentials в `appsettings.Development.json` являются disposable development credentials и не должны использоваться как production secrets.

## Audit и compliance: вне scope demo

Текущая модель хранит необходимые operational timestamps и rejection reason, но не является audit ledger.

Не реализованы:

- неизменяемая история всех state transitions;
- actor/user, выполнивший операцию;
- correlation с business decision;
- хранение версии decision inputs/model;
- compliance retention policy.

Для реальной кредитной системы audit trail должен проектироваться отдельно от обычного application logging.

## Messaging / Outbox

В текущем demo нет внешних integration events и внешних side effects, поэтому Kafka/RabbitMQ/Service Bus и Outbox не добавлены только ради архитектурного шаблона.

Если lifecycle events начнут публиковаться во внешние системы потребуется решить проблему dual write и применить transactional outbox (или эквивалентный механизм), чтобы изменение БД и публикация события не расходились.

## Persistence и масштабирование: сознательные ограничения

- один PostgreSQL database;
- один application process является основной целевой topology demo;
- read/write persistence не разделён на отдельные базы;
- списки используют offset pagination;
- `Count` и загрузка страницы выполняются отдельными запросами и не дают snapshot-consistency между двумя запросами;
- загрузка `LoanContract` materializes schedule и payments целиком, что удобно для агрегата demo, но не рассчитано на неограниченную историю операций;
- отдельный read model/CQRS storage отсутствует;
- distributed cache отсутствует.

При больших объёмах логичными следующими шагами были бы projection-based queries, keyset (cursor)  pagination для подходящих списков, отдельные read models и более узкая загрузка данных для query use cases.

## Operational scope

В demo пока не реализованы:

- OpenTelemetry traces/metrics;
- health/readiness endpoints;
- API versioning;
- distributed tracing;
- production deployment manifests;
- automated CI/CD pipeline.

Это не требуется для локального domain/concurrency demo, но health checks и CI с `dotnet test` являются приоритетными небольшими улучшениями перед использованием репозитория как production-like sample.

## Технологии

- .NET 9 / ASP.NET Core Web API;
- Entity Framework Core 9;
- PostgreSQL;
- Npgsql;
- Swagger / OpenAPI;
- xUnit;
- FluentAssertions;
- Moq;
- Testcontainers for PostgreSQL;
- Respawn.

> Репозиторий сейчас таргетирует .NET 9. Для долгоживущей production-like ветки запланирован переход на актуальную LTS-версию .NET.

## Запуск локально

### Требования

- .NET SDK 9.x;
- Docker с Docker Compose;
- `dotnet-ef` 9.x для ручного применения миграций.

### 1. Запустить PostgreSQL

Из корня репозитория:

```bash
docker compose -f Docker/compose.yaml up -d
```

### 2. Применить EF Core migrations

```bash
dotnet ef database update \
  --project LoanProcessing.Infrastructure \
  --startup-project LoanProcessing.Api
```

Приложение само не вызывает `Database.Migrate()` при старте: применение schema changes является отдельным deployment/dev step.

### 3. Запустить API

Для HTTPS launch profile:

```bash
dotnet run --project LoanProcessing.Api --launch-profile https
```

Swagger UI:

```text
https://localhost:7110/swagger
```

HTTP profile также доступен на:

```text
http://localhost:5141
```

## Тестирование

```bash
dotnet test
```

В репозитории есть:

- Domain unit tests;
- Application service tests;
- Infrastructure/EF Core tests;
- optimistic-concurrency tests;
- idempotency/recovery tests;
- API/controller tests;
- API integration tests с реальным PostgreSQL через Testcontainers;
- end-to-end lifecycle scenario внутри API test host.

Testcontainers-тесты требуют доступного Docker daemon.

## Что сознательно НЕ является целью текущей версии

Текущий demo не является:

- production-ready fintech platform;
- полноценным credit scoring engine;
- бухгалтерской системой/ledger;
- payment gateway;
- compliance/audit platform;
- distributed microservice system.

Главная цель — показать корректное моделирование состояния, границы слоёв, persistence, тестируемость, idempotency и optimistic concurrency на компактной предметной области.

## Приоритетные следующие шаги

1. Перейти с .NET 9 STS на .NET 10 LTS.
2. Добавить CI workflow: restore/build/test.
3. Добавить minimal authentication + authorization policies .
4. Добавить health/readiness checks и базовую observability.
5. Добавить audit model перед реализацией реального approval workflow.
6. Добавить scoring/risk integration только как отдельный bounded capability, не смешивая его с ручным `Approve` transition.

## Trade-offs

В проекте намеренно не добавлялись Kafka, MediatR, AutoMapper, FluentValidation, Redis, отдельный CQRS store или microservices только ради демонстрации технологий. Такие зависимости должны появляться тогда, когда они решают конкретную проблему, а не служат маркерами «enterprise architecture».
Локализация (i18n) доменных ошибок и API-ответов не реализована. В production-системе коды ошибок (AppError.Code) должны маппиться на локализованные сообщения на стороне клиента или BFF.

