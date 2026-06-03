using LoanProcessing.Application.Abstractions;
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

    public async Task<LoanContract?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default)
    {
        return await _dbContext.LoanContracts
            .Include(x => x.ScheduleItems)
            .Include(x => x.Payments)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken: cancellationToken);
    }

    public async Task AddAsync(LoanContract loanContract,CancellationToken cancellationToken = default)
    {
        await  _dbContext.LoanContracts.AddAsync(loanContract, cancellationToken);
    }
}