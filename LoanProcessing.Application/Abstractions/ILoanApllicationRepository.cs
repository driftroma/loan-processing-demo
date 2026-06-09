using LoanProcessing.Domain.Applications;

namespace LoanProcessing.Application.Abstractions;

public interface ILoanApplicationRepository
{
    Task<LoanApplication?> GetByIdAsync(Guid id,CancellationToken cancellationToken = default);
    Task<List<LoanApplication>> GetAllAsync(CancellationToken cancellationToken = default);
    Task AddAsync(LoanApplication application,CancellationToken cancellationToken = default);
}