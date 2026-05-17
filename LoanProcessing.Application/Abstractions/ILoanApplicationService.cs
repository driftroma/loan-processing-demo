using LoanProcessing.Application.Applications;
using LoanProcessing.Common;

namespace LoanProcessing.Application.Abstractions;

public interface ILoanApplicationService
{
    public Task<Result<Guid>> CreateAsync(CreateLoanApplicationCommand command);
    public Task<Result> SubmitAsync(SubmitLoanApplicationCommand command);
    public Task<Result> RejectAsync(RejectLoanApplicationCommand command);
    public Task<Result> ApproveAsync(ApproveLoanApplicationCommand command);
}