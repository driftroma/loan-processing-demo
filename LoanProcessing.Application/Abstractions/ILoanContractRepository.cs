using LoanProcessing.Domain.Contracts;

namespace LoanProcessing.Application.Abstractions;

public interface ILoanContractRepository
{
    Task<LoanContract?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default);
    Task AddAsync(LoanContract loanContract,CancellationToken cancellationToken = default);
}