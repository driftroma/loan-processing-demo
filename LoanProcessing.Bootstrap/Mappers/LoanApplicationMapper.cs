using LoanProcessing.Bootstrap.Contracts.LoanApplications;
using LoanProcessing.Domain.Applications;

namespace LoanProcessing.Bootstrap.Mappers;

public static class LoanApplicationMapper
{
    public static LoanApplicationListItemResponse ToListItemResponse(this LoanApplication application)
    {
        return new LoanApplicationListItemResponse(
            application.Id,
            application.BorrowerId,
            application.TermMonths,
            application.RequestedAmount,
            application.CreatedAt,
            application.SubmittedAt,
            application.ApprovedAt,
            application.RejectedAt,
            application.RejectionReason,
            MapStatus(application.Status));
    }

    private static LoanApplicationStatusDtoEnum MapStatus(LoanApplicationStatus status)
    {
        return status switch
        {
            LoanApplicationStatus.Draft => LoanApplicationStatusDtoEnum.Draft,
            LoanApplicationStatus.Submitted => LoanApplicationStatusDtoEnum.Submitted,
            LoanApplicationStatus.Approved => LoanApplicationStatusDtoEnum.Approved,
            LoanApplicationStatus.Rejected => LoanApplicationStatusDtoEnum.Rejected,
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, null)
        };
    }
}