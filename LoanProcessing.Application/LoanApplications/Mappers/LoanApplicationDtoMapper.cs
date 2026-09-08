using LoanProcessing.Application.LoanApplications.Dtos;
using LoanProcessing.Application.LoanApplications.Enums;
using LoanProcessing.Domain.Applications;

namespace LoanProcessing.Application.LoanApplications.Mappers;

public static class LoanApplicationDtoMapper
{
    public static LoanApplicationDetailDto ToDetailDto(this LoanApplication application)
    {
        return new LoanApplicationDetailDto(
            application.Id,
            application.BorrowerId,
            application.TermMonths,
            application.RequestedAmount,
            application.CreatedAt,
            application.SubmittedAt,
            application.ApprovedAt,
            application.RejectedAt,
            application.RejectionReason,
            MapStatus(application.Status),
            application.Version);
    }

    public static LoanApplicationListItemDto ToListItemDto(this LoanApplication application)
    {
        return new LoanApplicationListItemDto(
            application.Id,
            application.BorrowerId,
            application.RequestedAmount,
            application.TermMonths,
            application.CreatedAt,
            MapStatus(application.Status));
    }

    private static LoanApplicationStatusDto MapStatus(LoanApplicationStatus status)
    {
        return status switch
        {
            LoanApplicationStatus.Draft => LoanApplicationStatusDto.Draft,
            LoanApplicationStatus.Submitted => LoanApplicationStatusDto.Submitted,
            LoanApplicationStatus.Approved => LoanApplicationStatusDto.Approved,
            LoanApplicationStatus.Rejected => LoanApplicationStatusDto.Rejected,
            LoanApplicationStatus.ContractCreated => LoanApplicationStatusDto.ContractCreated,
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, null)
        };
    }
}