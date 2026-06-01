# PROJECT_MEMORY.md
# START HERE — 5 минут

## Где я сейчас

Проект: Loan Processing Demo.

Сделано:
- Domain готов и покрыт unit-тестами.
- Application готов и покрыт unit-тестами.
- Infrastructure реализован.
- EF Core mappings и migrations есть.
- Сейчас добиваю infrastructure tests.

## Текущий blocker

Infrastructure test падает из-за DateTimeKind.Unspecified при записи в PostgreSQL timestamp with time zone.

## Следующий маленький шаг

Починить только один тест:
LoanContractRepository_AddAndGetById_LoadsContractWithScheduleItems

Действие:
- заменить даты в этом тесте на DateTimeKind.Utc;
- запустить только этот тест;
- записать результат.

## Сегодня НЕ делать

- не переписывать архитектуру;
- не трогать API;
- не чинить все infrastructure tests сразу;
- не пересматривать весь Domain/Application;
- не начинать новый проект.


## 1. Цель проекта

Loan Processing Demo — минимальный показываемый backend-проект для портфолио.

Цель:

* показать DDD-lite;
* показать Clean Architecture;
* показать бизнес-правила в Domain;
* показать use cases в Application;
* показать EF Core persistence;
* показать разумные тесты;
* показать умение объяснять архитектурные решения простыми словами.

Не цель:

* идеальная enterprise-архитектура;
* 100% test coverage;
* бесконечный рефакторинг;
* настоящий банковский scoring;
* сложные проценты и аннуитеты;
* CQRS, Event Sourcing, Saga, Outbox, RabbitMQ, Kafka, микросервисы.

Главный фокус проекта:

```text
state owner → invariants → mutation methods → tests
```

---

## 2. Главный сценарий

Пользователь подаёт заявку на кредит.

Flow:

```text
API / User action
→ Application use case
→ Domain model applies business rules
→ Repository saves aggregate
→ Infrastructure persists through EF Core/PostgreSQL
```

Основной бизнес-flow:

1. Создать кредитную заявку.
2. Отправить заявку на рассмотрение.
3. Одобрить заявку.
4. Создать договор только из Approved-заявки.
5. Сгенерировать простой график платежей.
6. Зарегистрировать платёж.
7. Посчитать задолженность на дату.
8. Закрыть договор можно только если договор полностью погашен.

---

## 3. Слои

### Domain

Отвечает за:

* бизнес-правила;
* инварианты;
* состояние заявки;
* состояние договора;
* допустимые переходы статусов;
* создание графика платежей;
* регистрацию платежа;
* расчёт задолженности;
* закрытие договора;
* защиту child-коллекций от внешнего изменения.

Не отвечает за:

* EF Core;
* БД;
* HTTP;
* DTO;
* repository implementation;
* dependency injection;
* migrations;
* controllers.

Основные domain objects:

```text
LoanApplication — aggregate root
LoanContract — aggregate root
PaymentScheduleItem — child entity внутри LoanContract
Payment — child entity внутри LoanContract
Debt — derived state, не отдельная сущность
```

---

### Application

Отвечает за:

* use cases;
* orchestration;
* загрузку aggregate через repository abstraction;
* вызов методов Domain;
* сохранение через UnitOfWork;
* возврат Result / ошибок;
* not found scenarios.

Не должен:

* содержать основные бизнес-правила, которые принадлежат Domain;
* знать EF Core details;
* напрямую менять состояние сущностей;
* напрямую менять child-коллекции;
* превращаться в God layer.

Принцип:

```text
Application loads aggregate
→ calls domain method
→ saves changes
```

---

### Infrastructure

Отвечает за:

* EF Core mappings;
* DbContext;
* repository implementations;
* PostgreSQL;
* migrations;
* Testcontainers/infrastructure tests;
* UnitOfWork implementation.

Не должна:

* содержать бизнес-правила;
* создавать Payment напрямую в обход LoanContract;
* открывать отдельные repositories для child entities;
* заставлять Domain зависеть от EF Core.

Текущий подход:

```text
DbSet только для aggregate roots:
- LoanApplications
- LoanContracts

Нет DbSet:
- Payments
- PaymentScheduleItems
```

`Payment` и `PaymentScheduleItem` мапятся через `HasMany`, но остаются child внутри `LoanContract`.

---

## 4. Основные бизнес-правила

### LoanApplication rules

* Заявка создаётся только с валидным `BorrowerId`, `TermMonths`, `RequestedAmount`, `CreatedAt`.
* Новая заявка создаётся в статусе `Draft`.
* Отправить заявку можно только из статуса `Draft`.
* Одобрить заявку можно только из статуса `Submitted`.
* Отклонить заявку можно только из статуса `Submitted`.
* Для отклонения нужна причина.
* Дата отправки не может быть раньше даты создания.
* Дата одобрения не может быть раньше даты отправки.
* Дата отклонения не может быть раньше даты отправки.

### LoanContract rules

* Договор можно создать только из `Approved` заявки.
* Дата начала договора не может быть раньше даты одобрения заявки.
* График платежей создаётся внутри `LoanContract`.
* Количество строк графика должно соответствовать сроку кредита.
* Сумма строк графика должна соответствовать сумме кредита.
* Платёж можно зарегистрировать только через `LoanContract.RegisterPayment`.
* Нельзя зарегистрировать платёж в закрытый договор.
* Нельзя зарегистрировать платёж с пустой датой.
* Нельзя зарегистрировать платёж раньше даты начала договора.
* Нельзя зарегистрировать платёж с суммой меньше или равной нулю.
* Нельзя зарегистрировать платёж больше остатка по договору.
* Долг считается как derived state: начислено по графику минус оплачено.
* Договор можно закрыть только если он полностью погашен.
* Дата закрытия не может быть раньше даты начала договора.
* Дата закрытия не может быть раньше даты последнего платежа.

---

## 5. Основные use cases

### Use case 1: CreateLoanApplication

Input:

* BorrowerId;
* TermMonths;
* RequestedAmount;
* CreatedAt.

Does:

* вызывает `LoanApplication.Create(...)`;
* если Domain вернул ошибку — возвращает failed result;
* если всё хорошо — сохраняет заявку через repository;
* вызывает `UnitOfWork.SaveChangesAsync()`.

Domain methods/rules used:

* `LoanApplication.Create`.

Returns:

* `Result<Guid>` с Id созданной заявки.

---

### Use case 2: SubmitLoanApplication

Input:

* LoanApplicationId;
* SubmittedAt.

Does:

* загружает заявку через `ILoanApplicationRepository`;
* если заявка не найдена — возвращает not found;
* вызывает `loanApplication.Submit(...)`;
* сохраняет изменения.

Domain methods/rules used:

* `LoanApplication.Submit`.

Returns:

* `Result`.

---

### Use case 3: ApproveLoanApplication

Input:

* LoanApplicationId;
* ApprovedAt.

Does:

* загружает заявку;
* проверяет not found на Application уровне;
* вызывает `loanApplication.Approve(...)`;
* сохраняет изменения.

Domain methods/rules used:

* `LoanApplication.Approve`.

Returns:

* `Result`.

---

### Use case 4: RejectLoanApplication

Input:

* LoanApplicationId;
* RejectedAt;
* Reason.

Does:

* загружает заявку;
* проверяет not found;
* вызывает `loanApplication.Reject(...)`;
* сохраняет изменения.

Domain methods/rules used:

* `LoanApplication.Reject`.

Returns:

* `Result`.

---

### Use case 5: CreateLoanContract

Input:

* LoanApplicationId;
* StartDate.

Does:

* загружает заявку;
* проверяет not found;
* вызывает `LoanContract.CreateFromApprovedApplication(...)`;
* сохраняет договор через `ILoanContractRepository`;
* вызывает `UnitOfWork.SaveChangesAsync()`.

Domain methods/rules used:

* `LoanContract.CreateFromApprovedApplication`.

Returns:

* `Result<Guid>` с Id созданного договора.

---

### Use case 6: RegisterPayment

Input:

* LoanContractId;
* PaymentDate;
* Amount.

Does:

* загружает договор вместе с `ScheduleItems` и `Payments`;
* проверяет not found;
* вызывает `loanContract.RegisterPayment(...)`;
* сохраняет изменения.

Domain methods/rules used:

* `LoanContract.RegisterPayment`.

Returns:

* `Result`.

---

### Use case 7: GetDebt

Input:

* LoanContractId;
* OnDate.

Does:

* загружает договор вместе с графиком и платежами;
* проверяет not found;
* вызывает `loanContract.DebtOn(...)`.

Domain methods/rules used:

* `LoanContract.DebtOn`.

Returns:

* `Result<decimal>`.

---

### Use case 8: CloseContract

Input:

* LoanContractId;
* CloseDate.

Does:

* загружает договор;
* проверяет not found;
* вызывает `loanContract.CloseLoanContract(...)`;
* сохраняет изменения.

Domain methods/rules used:

* `LoanContract.CloseLoanContract`.

Returns:

* `Result`.

---

## 6. Тесты

### Domain tests

Проверяют:

* бизнес-правила;
* инварианты;
* status transitions;
* owner состояния;
* точки мутации;
* derived state.

Примеры:

* нельзя создать заявку с пустым BorrowerId;
* нельзя submit заявку не из Draft;
* нельзя approve заявку не из Submitted;
* нельзя создать договор из не Approved заявки;
* график создаётся на правильное количество месяцев;
* сумма графика равна сумме договора;
* нельзя зарегистрировать платёж больше остатка;
* долг на дату считается корректно;
* нельзя закрыть непогашенный договор;
* можно закрыть полностью погашенный договор.

---

### Application tests

Проверяют:

* сценарии use cases;
* orchestration;
* not found cases;
* вызовы repository abstractions;
* вызов UnitOfWork;
* что Application вызывает Domain methods, а не меняет state напрямую.

Не должны проверять заново всю бизнес-логику Domain.

---

### Infrastructure tests

Проверяют:

* EF Core mapping;
* сохранение и чтение aggregate roots;
* загрузку child-коллекций;
* работу private collections / field access;
* PostgreSQL/Testcontainers;
* migrations;
* constraints/indexes, если нужно.

Минимальный набор:

* `LoanApplicationRepository_AddAndGetById_ReturnsSavedApplication`;
* `LoanContractRepository_AddAndGetById_LoadsContractWithScheduleItems`;
* `LoanContractRepository_AddAndGetById_LoadsContractWithPayments`;
* `UnitOfWork_SaveChanges_PersistsTrackedChanges`;
* `PaymentScheduleItemConfiguration_DuplicateInstallmentNumberForSameContract_ThrowsDbUpdateException`.

---

## 7. Что уже сделано

* Domain layer implemented.
* LoanApplication implemented.
* LoanContract implemented.
* Payment implemented.
* PaymentScheduleItem implemented.
* Debt calculation implemented as derived state.
* Domain unit tests done / mostly done.
* Application layer implemented.
* Application services implemented.
* Repository abstractions added.
* UnitOfWork abstraction added.
* Infrastructure layer implemented.
* EF Core DbContext added.
* EF Core mappings added.
* PostgreSQL persistence configured.
* Migrations created.
* Migration applied to dev PostgreSQL.
* Infrastructure tests started.
* Testcontainers setup started.
* Respawn cleanup setup started.

---

## 8. Текущий блокер

Current blocker:

* Infrastructure tests / PostgreSQL / Testcontainers / EF Core DateTime mapping.

First concrete problem:

* Infrastructure test fails on saving entities because `DateTime` values have `DateTimeKind.Unspecified`, but PostgreSQL `timestamp with time zone` via Npgsql expects UTC `DateTime`.

Error:

```text
Cannot write DateTime with Kind=Unspecified to PostgreSQL type 'timestamp with time zone', only UTC is supported.
```

Likely fix:

* use UTC dates in tests;
* create `TestClock.UtcDate(...)`;
* optionally add Domain validation that persisted dates must be UTC.

---

## 9. Следующий маленький шаг

Next tiny step:

* заменить даты в одном infrastructure test на UTC.

Не задача:

```text
доделать все infrastructure tests
```

А только один маленький шаг:

```text
починить один тест AddAndGetById_LoadsContractWithScheduleItems
```

Конкретно:

```csharp
var createdAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
var submittedAt = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc);
var approvedAt = new DateTime(2026, 1, 3, 0, 0, 0, DateTimeKind.Utc);
var startDate = new DateTime(2026, 1, 4, 0, 0, 0, DateTimeKind.Utc);
```

После этого:

```text
1. запустить только один тест;
2. если он падает — скопировать первую ошибку;
3. не переписывать архитектуру;
4. не чинить сразу всё.
```

---

## 10. Правила работы над проектом

* Не держать весь проект в голове.
* Перед кодингом читать этот файл 5 минут.
* После кодинга обновлять этот файл 5 минут.
* Не переписывать архитектуру без причины.
* Сейчас цель — MVP, не идеальная архитектура.
* Максимум 1 техническая задача за сессию.
* Если устал — записать состояние и остановиться.
* Не начинать новый слой, пока текущий минимально не работает.
* Не добавлять новые паттерны без конкретной боли.
* Не делать “по-взрослому” ценой потери движения.
* Если задача стала большой — уменьшить её до одного проверяемого шага.
* Если появилась ошибка — работать только с первой ошибкой.
* Если хочется всё бросить — не решать судьбу проекта в состоянии усталости.

---

## 11. Текущие архитектурные решения

### Aggregate roots

```text
LoanApplication
LoanContract
```

Только они имеют repositories.

---

### Child entities

```text
PaymentScheduleItem
Payment
```

Они не имеют отдельных repositories.

Работа с ними идёт только через `LoanContract`.

---

### Debt

`Debt` не хранится в базе.

Это derived state:

```text
DebtOn(date) = scheduled amount due by date - paid amount by date
```

---

### EF Core mapping

Текущий выбор:

```text
PaymentScheduleItem — HasMany child entity
Payment — HasMany child entity
```

Причина:

* child-объекты имеют свои таблицы;
* в будущем возможно частичное погашение;
* возможно появление PaidAmount / AllocatedAmount;
* но доменно они всё ещё не aggregate roots.

---

### DbSet policy

В `DbContext` есть `DbSet` только для aggregate roots:

```text
DbSet<LoanApplication>
DbSet<LoanContract>
```

Нет публичных:

```text
DbSet<Payment>
DbSet<PaymentScheduleItem>
```

Причина:

* не давать соблазна работать с child напрямую;
* сохранить owner состояния внутри `LoanContract`.

---

### Repository policy

Есть:

```text
ILoanApplicationRepository
ILoanContractRepository
```

Нет:

```text
IPaymentRepository
IPaymentScheduleItemRepository
```

Причина:

* Payment и ScheduleItem не живут отдельно от договора;
* все бизнес-правила регистрации платежа находятся в `LoanContract`.

---

## 12. Что можно отложить

Отложить до завершения MVP:

* Identity module;
* роли и авторизация;
* refresh tokens;
* RabbitMQ/Kafka;
* domain events;
* outbox;
* CQRS;
* MediatR;
* generic repository;
* сложные проценты;
* аннуитетные платежи;
* payment allocations;
* frontend;
* Docker Compose для всего приложения;
* advanced logging/monitoring;
* dynamic module loading через reflection.

---

## 13. Что нужно для MVP

Минимум:

* один working vertical slice;
* один infrastructure test проходит;
* API endpoints для основного flow;
* README;
* миграция PostgreSQL;
* понятное объяснение архитектуры.

MVP flow:

```text
Create application
→ Submit
→ Approve
→ Create contract
→ Register payment
→ Get debt
→ Close contract
```

---

## 14. Как объяснять проект на собеседовании

Кратко:

```text
Это учебный backend-проект Loan Processing Demo.

Я сделал его, чтобы показать DDD-lite и Clean Architecture без overengineering.

В Domain находятся бизнес-правила: переходы статусов заявки, создание договора только из approved-заявки, генерация графика, регистрация платежа, расчёт задолженности и закрытие договора.

Application layer не содержит бизнес-правил, а оркестрирует use cases: загружает aggregate, вызывает метод домена и сохраняет через UnitOfWork.

Infrastructure реализует EF Core persistence, repositories, DbContext, mappings и migrations.

Payment и PaymentScheduleItem имеют таблицы в базе, но доменно остаются child внутри LoanContract. У них нет отдельных repositories, потому что owner состояния — LoanContract.

Debt я не храню как отдельную сущность, потому что это derived state: он считается из графика платежей и фактических платежей.
```

---

## 15. Если я потерял мотивацию

Не пытаться “вернуть мотивацию” сразу.

Сделать только это:

```text
1. Открыть PROJECT_MEMORY.md.
2. Прочитать разделы 8 и 9.
3. Запустить один тест или одну команду.
4. Записать результат.
5. Остановиться.
```

Минимальный прогресс считается прогрессом.

Сегодняшний успех может быть таким:

```text
Я не доделал infrastructure tests,
но понял текущую ошибку и записал следующий шаг.
```
