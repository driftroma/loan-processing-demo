using LoanProcessing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LoanProcessing.Infrastructure.Tests.Fixtures;

public sealed class FixtureDbContextFactory(
    InfrastructureTestFixture fixture) : IDbContextFactory<LoanProcessingDbContext>
{
    public LoanProcessingDbContext CreateDbContext() => fixture.CreateDbContext();

    public Task<LoanProcessingDbContext> CreateDbContextAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(CreateDbContext());
    }
}