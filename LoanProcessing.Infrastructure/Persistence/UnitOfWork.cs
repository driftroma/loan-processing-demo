using LoanProcessing.Application.Abstractions;
using LoanProcessing.Common;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace LoanProcessing.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private const string LoanContractLoanApplicationUniqueIndexName =
        "IX_loan_contracts_LoanApplicationId";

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
        catch (DbUpdateConcurrencyException)
        {
            return Result.Failed(LoanErrors.LoanContractConcurrencyConflict);
        }
        catch (DbUpdateException exception)
            when (IsLoanContractLoanApplicationUniqueViolation(exception))
        {
            return Result.Failed(LoanErrors.LoanContractAlreadyExist);
        }
    }

    private static bool IsLoanContractLoanApplicationUniqueViolation(
        DbUpdateException exception)
    {
        return exception.InnerException is PostgresException postgresException
               && postgresException.SqlState == PostgresErrorCodes.UniqueViolation
               && postgresException.ConstraintName == LoanContractLoanApplicationUniqueIndexName;
    }
}