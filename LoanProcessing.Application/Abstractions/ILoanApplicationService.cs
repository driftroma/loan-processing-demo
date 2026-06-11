using LoanProcessing.Application.Common;
using LoanProcessing.Application.LoanApplications.Commands;
using LoanProcessing.Application.LoanApplications.Queries;
using LoanProcessing.Common;
using LoanProcessing.Domain.Applications;

namespace LoanProcessing.Application.Abstractions;

public interface ILoanApplicationService
{
    Task<Result<Guid>> CreateAsync(
        CreateLoanApplicationCommand command,
        CancellationToken cancellationToken = default);
    Task<Result> SubmitAsync(
        SubmitLoanApplicationCommand command,
        CancellationToken cancellationToken = default);
    Task<Result> RejectAsync(
        RejectLoanApplicationCommand command,
        CancellationToken cancellationToken = default);
    Task<Result> ApproveAsync(
        ApproveLoanApplicationCommand command
        , CancellationToken cancellationToken = default);
    Task<Result<LoanApplication>> GetLoanApplicationByIdAsync(
        GetLoanApplicationByIdQuery query,
        CancellationToken cancellationToken = default);
    Task<Result<PagedResult<LoanApplication>>> GetLoanApplicationsAsync(
        GetAllLoanApplicationsQuery query,
        CancellationToken cancellationToken = default);
}