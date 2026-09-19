using LoanProcessing.Application.Snapshots;

namespace LoanProcessing.Application.Abstractions;


public interface ILoanContractQueryRepository
{
    Task<LoanContractCreationSnapshot?> GetByApplicationIdAsync(
        Guid applicationId,
        CancellationToken cancellationToken = default);
}