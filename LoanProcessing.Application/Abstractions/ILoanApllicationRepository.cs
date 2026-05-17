using LoanProcessing.Domain.Applications;

namespace LoanProcessing.Application.Abstractions;

public interface ILoanApplicationRepository
{
    public Task<LoanApplication?> GetByIdAsync(Guid id);
    Task AddAsync(LoanApplication application);
}