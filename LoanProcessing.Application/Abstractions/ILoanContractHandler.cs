using LoanProcessing.Application.Common;
using LoanProcessing.Application.LoanContracts;
using LoanProcessing.Application.LoanContracts.Queries;
using LoanProcessing.Common;
using LoanProcessing.Domain.Contracts;

namespace LoanProcessing.Application.Abstractions;

public interface ILoanContractHandler
{
    Task<Result<Guid>> CreateFromApplicationAsync(
        CreateLoanContractCommand command,
        CancellationToken cancellationToken = default);
    Task<Result> RegisterPaymentAsync(
        RegisterPaymentCommand command,
        CancellationToken cancellationToken = default);
    Task<Result<decimal>> GetDebtAsync(
        GetDebtQuery query,
        CancellationToken cancellationToken = default);
    Task<Result> CloseContractAsync(
        CloseLoanContractCommand command,
        CancellationToken cancellationToken = default);
    Task<Result<PagedResult<LoanContract>>> GetLoanContractsAsync(
        GetAllLoanContractsQuery query,
        CancellationToken cancellationToken = default);
    Task<Result<LoanContract>> GetLoanContractByIdAsync(
        GetLoanContractByIdQuery query,
        CancellationToken cancellationToken = default);
    
}