using LoanProcessing.Application.Abstractions;
using LoanProcessing.Common;
using LoanProcessing.Domain.Applications;
using LoanProcessing.Domain.Contracts;
using LoanProcessing.Infrastructure.Constants;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace LoanProcessing.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly LoanProcessingDbContext _dbContext;

    public UnitOfWork(LoanProcessingDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result> SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);

            return Result.Success();
        }
        catch (DbUpdateConcurrencyException exception)
            when (HasConcurrencyConflict<LoanApplication>(exception))
        {
            return Result.Failed(
                LoanApplicationErrors.LoanApplicationConcurrencyConflict);
        }
        catch (DbUpdateConcurrencyException exception)
            when (HasConcurrencyConflict<LoanContract>(exception))
        {
            return Result.Failed(
                LoanErrors.LoanContractConcurrencyConflict);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Failed(
                ResultErrors.ConcurrencyConflict);
        }
        catch (DbUpdateException exception)
            when (IsUniqueViolation(
                      exception,
                      PersistenceConstraintNames.ContractPerApplication
                      ))
        {
            return Result.Failed(
                LoanErrors.LoanContractAlreadyExists);
        }
        
        catch (DbUpdateException exception)
            when (IsUniqueViolation(
                      exception,
                      PersistenceConstraintNames.PaymentIdempotency))
        {
            return Result.Failed(PaymentErrors.IdempotencyKeyAlreadyExists);
        }
        
        catch (DbUpdateException exception)
            when (IsUniqueViolation(
                      exception,
                      PersistenceConstraintNames.LoanApplicationIdempotency))
        {
            return Result.Failed(
                LoanApplicationErrors.IdempotencyKeyAlreadyExists);
        }
    }
    
    private static bool HasConcurrencyConflict<TEntity>(
        DbUpdateConcurrencyException exception)
    {
        return exception.Entries.Any(x => x.Entity is TEntity);
    }

    private static bool IsUniqueViolation(
        DbUpdateException exception,
        string constraintName)
    {
        return exception.InnerException is PostgresException postgresException
               && postgresException.SqlState == PostgresErrorCodes.UniqueViolation
               && postgresException.ConstraintName == constraintName;
    }
}