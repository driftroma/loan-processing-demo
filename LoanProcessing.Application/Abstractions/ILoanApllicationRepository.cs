using LoanProcessing.Domain.Applications;

namespace LoanProcessing.Application.Abstractions;

public interface ILoanApplicationRepository
{
    public Task<LoanApplication> GetById(Guid id);
    Task AddAsync(LoanApplication application);
}