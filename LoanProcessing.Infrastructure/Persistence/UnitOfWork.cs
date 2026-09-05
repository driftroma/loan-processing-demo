using LoanProcessing.Application.Abstractions;
using LoanProcessing.Common;
using LoanProcessing.Domain.Applications;
using LoanProcessing.Domain.Contracts;
using LoanProcessing.Infrastructure.Constants;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace LoanProcessing.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly LoanProcessingDbContext _dbContext;
    private readonly ILogger<UnitOfWork> _logger;

    public UnitOfWork(
        LoanProcessingDbContext dbContext,
        ILogger<UnitOfWork> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<Result> SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);

            // Успех бизнес-операции логирует handler после сохранения.
            // Дополнительный Information здесь не нужен.
            return Result.Success();
        }
        catch (DbUpdateConcurrencyException exception)
            when (HasConcurrencyConflict<LoanApplication>(exception))
        {
            var error =
                LoanApplicationErrors.LoanApplicationConcurrencyConflict;

            LogConcurrencyConflict(
                exception,
                conflictTarget: nameof(LoanApplication),
                error: error);

            return Result.Failed(error);
        }
        catch (DbUpdateConcurrencyException exception)
            when (HasConcurrencyConflict<LoanContract>(exception))
        {
            var error =
                LoanErrors.LoanContractConcurrencyConflict;

            LogConcurrencyConflict(
                exception,
                conflictTarget: nameof(LoanContract),
                error: error);

            return Result.Failed(error);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            var error =
                ResultErrors.ConcurrencyConflict;

            LogConcurrencyConflict(
                exception,
                conflictTarget: "Unclassified",
                error: error);

            return Result.Failed(error);
        }
        catch (DbUpdateException exception)
            when (IsUniqueViolation(
                exception,
                PersistenceConstraintNames.ContractPerApplication))
        {
            var error =
                LoanErrors.LoanContractAlreadyExists;

            LogUniqueViolation(
                PersistenceConstraintNames.ContractPerApplication,
                error);

            return Result.Failed(error);
        }
        catch (DbUpdateException exception)
            when (IsUniqueViolation(
                exception,
                PersistenceConstraintNames.PaymentIdempotency))
        {
            var error =
                PaymentErrors.IdempotencyKeyAlreadyExists;

            LogUniqueViolation(
                PersistenceConstraintNames.PaymentIdempotency,
                error);

            return Result.Failed(error);
        }
        catch (DbUpdateException exception)
            when (IsUniqueViolation(
                exception,
                PersistenceConstraintNames.LoanApplicationIdempotency))
        {
            var error =
                LoanApplicationErrors.IdempotencyKeyAlreadyExists;

            LogUniqueViolation(
                PersistenceConstraintNames.LoanApplicationIdempotency,
                error);

            return Result.Failed(error);
        }

        // Остальные исключения намеренно не перехватываются:
        // они передаются вызывающему коду и далее на общую
        // границу обработки ошибок.
        //
        // OperationCanceledException также проходит наружу.
        // Обычная отмена запроса не является серверной ошибкой.
    }

    private void LogConcurrencyConflict(
        DbUpdateConcurrencyException exception,
        string conflictTarget,
        AppError error)
    {
        // Логируем только безопасные технические сведения:
        // без значений свойств сущностей и полного exception.
        _logger.LogDebug(
            "Optimistic concurrency conflict during SaveChanges. " +
            "ConflictTarget: {ConflictTarget}. " +
            "EntryCount: {EntryCount}. " +
            "ErrorCode: {ErrorCode}",
            conflictTarget,
            exception.Entries.Count,
            error.Code);
    }

    private void LogUniqueViolation(
        string constraintName,
        AppError error)
    {
        // Ключи идемпотентности и PostgreSQL Detail не логируем.
        // Нарушение ограничения ещё не определяет итог операции:
        // handler может восстановить идемпотентный повтор.
        _logger.LogDebug(
            "Unique constraint violation during SaveChanges. " +
            "ConstraintName: {ConstraintName}. " +
            "SqlState: {SqlState}. " +
            "ErrorCode: {ErrorCode}",
            constraintName,
            PostgresErrorCodes.UniqueViolation,
            error.Code);
    }

    private static bool HasConcurrencyConflict<TEntity>(
        DbUpdateConcurrencyException exception)
    {
        return exception.Entries.Any(
            entry => entry.Entity is TEntity);
    }

    private static bool IsUniqueViolation(
        DbUpdateException exception,
        string constraintName)
    {
        return exception.InnerException is PostgresException postgresException
               && postgresException.SqlState ==
                  PostgresErrorCodes.UniqueViolation
               && postgresException.ConstraintName == constraintName;
    }
}