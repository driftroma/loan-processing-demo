using LoanProcessing.Domain.Contracts;

namespace LoanProcessing.Application.Abstractions;

public interface ILoanContractRepository
{
    Task<LoanContract?> GetByIdAsync(Guid id);
    Task AddAsync(LoanContract loanContract);
}