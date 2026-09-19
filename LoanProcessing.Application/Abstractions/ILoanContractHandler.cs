using LoanProcessing.Application.Common;
using LoanProcessing.Application.LoanContracts;
using LoanProcessing.Application.LoanContracts.Commands;
using LoanProcessing.Application.LoanContracts.Dtos;
using LoanProcessing.Application.LoanContracts.Queries;
using LoanProcessing.Common;

namespace LoanProcessing.Application.Abstractions;

public interface ILoanContractHandler
{
    Task<Result<Guid>> CreateFromApplicationAsync(
        CreateLoanContractCommand command,
        CancellationToken cancellationToken = default);
    Task<Result<Guid>> RegisterPaymentAsync(
        RegisterPaymentCommand command,
        CancellationToken cancellationToken = default);
    Task<Result<decimal>> GetDebtAsync(
        GetDebtQuery query,
        CancellationToken cancellationToken = default);
    Task<Result> CloseContractAsync(
        CloseLoanContractCommand command,
        CancellationToken cancellationToken = default);
    Task<Result<PagedResult<LoanContractListItemDto>>> GetLoanContractsAsync(
        GetAllLoanContractsQuery query,
        CancellationToken cancellationToken = default);
    Task<Result<LoanContractDetailDto>> GetLoanContractByIdAsync(
        GetLoanContractByIdQuery query,
        CancellationToken cancellationToken = default);
    
}