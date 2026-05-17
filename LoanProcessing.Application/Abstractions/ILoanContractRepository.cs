using LoanProcessing.Domain.Contracts;

namespace LoanProcessing.Application.Abstractions;

public interface ILoanContractRepository
{
    Task<LoanContract?> GetById(Guid id);
    Task AddAsync(LoanContract loanContract);
}