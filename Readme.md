# Loan Processing Demo

Demo кредитной платформы на ASP.NET Core для управления жизненным циклом кредитной заявки и кредитного договора.

Проект демонстрирует backend-разработку на C# с использованием:

* Clean Architecture подхода
* Domain-driven design элементов
* Entity Framework Core
* PostgreSQL
* REST API
* Automated testing
* Idempotent operations
* Optimistic concurrency control

---

# Основная идея

Система моделирует упрощенный процесс обработки кредита:

```
Loan Application
        |
        v
Approval Process
        |
        v
Loan Contract
        |
        v
Payments
```

---

# Возможности

## Loan Applications

Поддерживаются:

* создание заявки;
* отправка заявки на рассмотрение;
* одобрение;
* отказ;
* получение списка;
* получение деталей.

---

## Loan Contracts

Поддерживаются:

* создание договора;
* формирование платежного графика;
* регистрация платежей;
* расчет задолженности;
* закрытие договора.

---

# Архитектура

Проект разделен на слои:

```
LoanProcessing.Api

        |
        |

LoanProcessing.Application

        |
        |

LoanProcessing.Domain

        |
        |

LoanProcessing.Infrastructure

        |
        |

PostgreSQL
```

---

# Ответственность слоев

## API

Отвечает за:

* HTTP endpoints;
* validation;
* mapping DTO;
* HTTP responses.

---

## Application

Содержит:

* use cases;
* commands;
* queries;
* orchestration бизнес процессов.

---

## Domain

Содержит:

* entities;
* business rules;
* domain constraints.

---

## Infrastructure

Содержит:

* EF Core;
* database configuration;
* repositories;
* migrations.

---

# Технологии

* .NET 9
* ASP.NET Core Web API
* Entity Framework Core
* PostgreSQL
* Docker
* xUnit
* FluentAssertions
* Testcontainers

---

# Запуск проекта

## Требования

* .NET SDK 9
* Docker Desktop
* PostgreSQL

## Запуск базы данных

```bash
docker compose up -d
```

---

## Запуск приложения

```bash
dotnet run --project LoanProcessing.Api
```

Swagger:

```
https://localhost:7110/swagger
```

---

# Тестирование

Запуск всех тестов:

```bash
dotnet test
```

Типы тестов:

* Domain tests
* Application tests
* Infrastructure tests
* API integration tests

---

# Принятые инженерные решения

## Idempotency

Команды создания заявки и регистрации платежей поддерживают idempotency key.

Это предотвращает повторное выполнение операции при:

* retry клиента;
* сетевых сбоях;
* повторной отправке запроса.

---

## Optimistic concurrency

Для критических операций используется контроль версии сущностей.

Это предотвращает потерю данных при конкурентных изменениях.

---

# Сознательные упрощения Demo версии

Некоторые enterprise возможности намеренно не реализованы.

## Не реализовано:

### Authentication

В production версии требуется:

* JWT/OAuth2;
* RBAC;
* управление пользователями.

---

### Distributed messaging

В реальной системе события могли бы публиковаться через:

* Kafka;
* RabbitMQ;
* Azure Service Bus.

---

### External scoring providers

В demo версии scoring упрощен.

Production вариант:

```
Application
 |
Credit Scoring Service
 |
Risk Decision Engine
```

---

### Audit subsystem

Production система должна хранить:

* историю изменения статусов;
* пользователя изменения;
* причины решения.

---

# Что было бы добавлено в production версии

* Authentication & Authorization
* Audit logging
* OpenTelemetry
* Health checks
* API versioning
* FluentValidation pipeline
* Distributed events
* Currency-aware Money value object
* CI/CD pipeline

---

# Почему выбран монолит

Для demo выбран modular monolith.

Причины:

* проще поддерживать;
* проще тестировать;
* сохраняет разделение ответственности;
* позволяет выделить сервисы при росте нагрузки.

---

# Возможные следующие шаги развития

1. Добавить Credit Scoring Engine.
2. Добавить пользовательскую систему.
3. Добавить event-driven notifications.
4. Добавить audit storage.
5. Добавить deployment pipeline.

---

# Авторская цель проекта

Проект создан как демонстрация навыков backend разработки:

* проектирование API;
* работа с бизнес процессами;
* управление состояниями;
* работа с БД;
* тестирование;
* применение архитектурных принципов.
