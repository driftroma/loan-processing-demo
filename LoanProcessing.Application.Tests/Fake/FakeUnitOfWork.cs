using LoanProcessing.Application.Abstractions;
using LoanProcessing.Common;

namespace LoanProcessing.Application.Tests.Fake;

public class FakeUnitOfWork : IUnitOfWork
{
    public int SaveChangesCallCount { get; private set; }

    public bool SaveChangesCalled => SaveChangesCallCount > 0;

    public Result SaveResult { get; set; } = Result.Success();

    public Task<Result> SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        SaveChangesCallCount++;

        return Task.FromResult(SaveResult);
    }
}