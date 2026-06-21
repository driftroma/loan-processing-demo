using LoanProcessing.Common;

namespace LoanProcessing.Application.Abstractions;

public interface IUnitOfWork
{
    Task<Result> SaveChangesAsync(CancellationToken cancellationToken = default);
}