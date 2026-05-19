using LoanProcessing.Application.LoanContracts;
using LoanProcessing.Common;

namespace LoanProcessing.Application.Abstractions;

public interface ILoanContractService
{
    Task<Result<Guid>> CreateFromApplicationAsync(CreateLoanContractCommand command);
    Task<Result> RegisterPaymentAsync(RegisterPaymentCommand command);
    Task<Result<decimal>> GetDebtAsync(GetDebtQuery query);
    Task<Result> CloseContractAsync(CloseLoanContractCommand command);
}