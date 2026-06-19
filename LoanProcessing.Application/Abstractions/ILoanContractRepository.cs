using LoanProcessing.Domain.Contracts;

namespace LoanProcessing.Application.Abstractions;

public interface ILoanContractRepository
{
    Task<LoanContract?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default);
    Task<LoanContract?> GetByLoanApplicationIdAsync(Guid id,CancellationToken cancellationToken = default);
    Task AddAsync(LoanContract loanContract,CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<LoanContract>> GetPageAsync(int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    Task<int> GetCountAsync( CancellationToken cancellationToken = default);
}