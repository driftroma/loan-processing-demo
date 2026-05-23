using LoanProcessing.Application.Abstractions;
using LoanProcessing.Domain.Applications;

namespace LoanProcessing.Infrastructure.Repositories;

public class LoanApplicationRepository : ILoanApplicationRepository
{
    public Task<LoanApplication?> GetByIdAsync(Guid id)
    {
        throw new NotImplementedException();
    }

    public Task AddAsync(LoanApplication application)
    {
        throw new NotImplementedException();
    }
}