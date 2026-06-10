using LoanProcessing.Application.Common;
using LoanProcessing.Application.LoanApplications.Commands;
using LoanProcessing.Application.LoanApplications.Queries;
using LoanProcessing.Common;
using LoanProcessing.Domain.Applications;

namespace LoanProcessing.Application.Abstractions;

public interface ILoanApplicationService
{
    Task<Result<Guid>> CreateAsync(CreateLoanApplicationCommand command);
    Task<Result> SubmitAsync(SubmitLoanApplicationCommand command);
    Task<Result> RejectAsync(RejectLoanApplicationCommand command);
    Task<Result> ApproveAsync(ApproveLoanApplicationCommand command);
    Task<Result<LoanApplication>> GetLoanApplicationByIdAsync(GetLoanApplicationByIdQuery query);
    Task<Result<PagedResult<LoanApplication>>> GetLoanApplicationsAsync(GetAllLoanApplicationsQuery query);
}