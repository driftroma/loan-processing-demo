using LoanProcessing.Application.LoanApplications;
using LoanProcessing.Common;

namespace LoanProcessing.Application.Abstractions;

public interface ILoanApplicationService
{
    Task<Result<Guid>> CreateAsync(CreateLoanApplicationCommand command);
    Task<Result> SubmitAsync(SubmitLoanApplicationCommand command);
    Task<Result> RejectAsync(RejectLoanApplicationCommand command);
    Task<Result> ApproveAsync(ApproveLoanApplicationCommand command);
}