using LoanProcessing.Application.Abstractions;
using LoanProcessing.Domain.Applications;
using LoanProcessing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LoanProcessing.Infrastructure.Repositories;

public class LoanApplicationRepository : ILoanApplicationRepository
{
    private readonly LoanProcessingDbContext _dbContext;

    public LoanApplicationRepository(LoanProcessingDbContext dbContext)
    {
        _dbContext = dbContext;
    }
    public async Task<LoanApplication?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default)
    {
        return await _dbContext.LoanApplications
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken: cancellationToken);
    }

    public async Task<List<LoanApplication>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.LoanApplications.ToListAsync(cancellationToken);
    }

    public async Task AddAsync(LoanApplication application,CancellationToken cancellationToken = default)
    {
        await _dbContext.LoanApplications.AddAsync(application, cancellationToken);
    }
}