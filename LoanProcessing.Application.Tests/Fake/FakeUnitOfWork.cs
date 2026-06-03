using LoanProcessing.Application.Abstractions;

namespace LoanProcessing.Application.Tests.Fake;

public class FakeUnitOfWork : IUnitOfWork
{
    public int SaveChangesCallCount { get; private set; }
    public bool SaveChangesCalled => SaveChangesCallCount > 0;

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveChangesCallCount++;
        return Task.CompletedTask;
    }
}