using LoanProcessing.Application.Abstractions;
using LoanProcessing.Common;
using LoanProcessing.Domain.Contracts;
using LoanProcessing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LoanProcessing.Infrastructure.Repositories;

public class LoanContractRepository : ILoanContractRepository
{
    private readonly LoanProcessingDbContext _dbContext;

    public LoanContractRepository(LoanProcessingDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<LoanContract?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.LoanContracts
            .Include(x => x.ScheduleItems)
            .Include(x => x.Payments)
            .AsSplitQuery()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken: cancellationToken);
    }

    public async Task<bool> ExistsByLoanApplicationIdAsync(Guid loanApplicationId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.LoanContracts
            .AsNoTracking()
            .AnyAsync(
                x => x.LoanApplicationId == loanApplicationId,
                cancellationToken);
    }

    public async Task AddAsync(
        LoanContract loanContract,
        CancellationToken cancellationToken = default)
    {
        await  _dbContext.LoanContracts.AddAsync(loanContract, cancellationToken);
    }

    public async Task<IReadOnlyCollection<LoanContract>> GetPageAsync(
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var skip = PaginationHelper.CalculateSkip(pageNumber, pageSize);
        return  await _dbContext.LoanContracts
            .AsNoTracking()
            .OrderByDescending(x => x.StartDate)
            .ThenBy(x => x.Id)
            .Skip(skip)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> GetCountAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.LoanContracts.CountAsync(cancellationToken);
    }
    
}