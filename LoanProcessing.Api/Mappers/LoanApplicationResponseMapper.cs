using LoanProcessing.Api.Contracts.LoanApplications;
using LoanProcessing.Api.Contracts.LoanApplications.Enums;
using LoanProcessing.Application.LoanApplications.Dtos;
using LoanProcessing.Application.LoanApplications.Enums;

namespace LoanProcessing.Api.Mappers;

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
            Status: dto.Status.ToResponse(),
            Version:dto.Version);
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