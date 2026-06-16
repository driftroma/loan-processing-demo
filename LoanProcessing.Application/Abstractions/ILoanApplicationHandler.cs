using LoanProcessing.Application.Common;
using LoanProcessing.Application.LoanApplications.Commands;
using LoanProcessing.Application.LoanApplications.Dtos;
using LoanProcessing.Application.LoanApplications.Queries;
using LoanProcessing.Common;

namespace LoanProcessing.Application.Abstractions;

public interface ILoanApplicationHandler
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
    Task<Result<LoanApplicationDetailDto>> GetLoanApplicationByIdAsync(
        GetLoanApplicationByIdQuery query,
        CancellationToken cancellationToken = default);
    Task<Result<PagedResult<LoanApplicationListItemDto>>> GetLoanApplicationsAsync(
        GetAllLoanApplicationsQuery query,
        CancellationToken cancellationToken = default);
}