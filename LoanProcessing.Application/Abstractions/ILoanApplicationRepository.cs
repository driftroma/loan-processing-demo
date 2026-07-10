using LoanProcessing.Domain.Applications;

namespace LoanProcessing.Application.Abstractions;

public interface ILoanApplicationRepository
{
    Task<LoanApplication?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LoanApplication>> GetPageAsync(
        int  pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task AddAsync(
        LoanApplication application,
        CancellationToken cancellationToken = default);
    Task<int> CountAsync(
        CancellationToken cancellationToken = default);

    Task<LoanApplication?> GetByIdempotencyKeyAsync(
        Guid borrowerId,
        string idempotencyKey,
        CancellationToken cancellationToken = default);
}