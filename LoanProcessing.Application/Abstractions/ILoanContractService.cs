using LoanProcessing.Application.Contracts;
using LoanProcessing.Common;

namespace LoanProcessing.Application.Abstractions;

public interface ILoanContractService
{
    public Task<Result<Guid>> CreateFromApplicationAsync(CreateLoanContractCommand command);
    public Task<Result> RegisterPaymentAsync(RegisterPaymentCommand command);
    public Task<Result<decimal>> GetDebtAsync(GetDebtQuery query);
    public Task<Result> CloseContractAsync(CloseContractCommand command);
}