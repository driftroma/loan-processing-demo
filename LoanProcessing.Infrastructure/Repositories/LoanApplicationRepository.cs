using LoanProcessing.Application.Abstractions;
using LoanProcessing.Common;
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
    public async Task<LoanApplication?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.LoanApplications
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyList<LoanApplication>> GetPageAsync(
        int  pageNumber,
        int pageSize, 
        CancellationToken cancellationToken = default)
    {
        var skip = PaginationHelper.CalculateSkip(pageNumber, pageSize);
        return   await _dbContext.LoanApplications
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .Skip(skip)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        LoanApplication application,
        CancellationToken cancellationToken = default)
    {
        await _dbContext.LoanApplications.AddAsync(application, cancellationToken);
    }

    public Task<int> CountAsync(
        CancellationToken cancellationToken = default)
    {
        return  _dbContext.LoanApplications.CountAsync(cancellationToken);
    }
    
    public async Task<LoanApplication?> GetByIdempotencyKeyAsync(
        Guid borrowerId,
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.LoanApplications
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.BorrowerId == borrowerId &&
                     x.IdempotencyKey == idempotencyKey,
                cancellationToken: cancellationToken);
    }
}