using LoanProcessing.Application.Abstractions;
using LoanProcessing.Application.Snapshots;
using LoanProcessing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LoanProcessing.Infrastructure.Repositories;

public class LoanContractQueryRepository : ILoanContractQueryRepository
{
    private readonly IDbContextFactory<LoanProcessingDbContext> _dbContextFactory;

    public LoanContractQueryRepository(IDbContextFactory<LoanProcessingDbContext> dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async Task<LoanContractCreationSnapshot?> GetByApplicationIdAsync(Guid applicationId, CancellationToken cancellationToken = default)
    {
        await using var dbContext =
            await _dbContextFactory.CreateDbContextAsync(
                cancellationToken);
        
        return await dbContext.LoanContracts
            .AsNoTracking()
            .Where(x => x.LoanApplicationId == applicationId)
            .Select(x=> new LoanContractCreationSnapshot(x.Id,x.LoanApplicationId,x.StartDate))
            .SingleOrDefaultAsync(cancellationToken: cancellationToken);
    }
}