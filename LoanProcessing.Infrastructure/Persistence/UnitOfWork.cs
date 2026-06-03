using LoanProcessing.Application.Abstractions;

namespace LoanProcessing.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly LoanProcessingDbContext _dbContext;

    public UnitOfWork(LoanProcessingDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}