using LoanProcessing.Application.LoanApplications.Dtos;
using LoanProcessing.Application.LoanApplications.enums;
using LoanProcessing.Bootstrap.Contracts.LoanApplications;
using LoanProcessing.Bootstrap.Contracts.LoanApplications.Enums;

namespace LoanProcessing.Bootstrap.Mappers;

internal static class LoanApplicationResponseMapper
{
    internal static LoanApplicationDetailResponse ToResponse(
        this LoanApplicationDetailDto dto)
    {
        return new LoanApplicationDetailResponse(
            Id: dto.Id,
            BorrowerId: dto.BorrowerId,
            TermMonths: dto.TermMonths,
            RequestedAmount: dto.RequestedAmount,
            CreatedAt: dto.CreatedAt,
            SubmittedAt: dto.SubmittedAt,
            ApprovedAt: dto.ApprovedAt,
            RejectedAt: dto.RejectedAt,
            RejectionReason: dto.RejectionReason,
            Status: dto.Status.ToResponse());
    }

    internal static LoanApplicationListItemResponse ToResponse(
        this LoanApplicationListItemDto dto)
    {
        return new LoanApplicationListItemResponse(
            Id: dto.Id,
            BorrowerId: dto.BorrowerId,
            RequestedAmount: dto.RequestedAmount,
            TermMonths: dto.TermMonths,
            CreatedAt: dto.CreatedAt,
            Status: dto.Status.ToResponse());
    }

    private static LoanApplicationStatusResponse ToResponse(
        this LoanApplicationStatusDto status)
    {
        return status switch
        {
            LoanApplicationStatusDto.Draft => LoanApplicationStatusResponse.Draft,
            LoanApplicationStatusDto.Submitted => LoanApplicationStatusResponse.Submitted,
            LoanApplicationStatusDto.Approved => LoanApplicationStatusResponse.Approved,
            LoanApplicationStatusDto.Rejected => LoanApplicationStatusResponse.Rejected,
            LoanApplicationStatusDto.ContractCreated => LoanApplicationStatusResponse.ContractCreated,
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, null)
        };
    }
}