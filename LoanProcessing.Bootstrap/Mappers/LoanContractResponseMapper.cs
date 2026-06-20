using LoanProcessing.Application.LoanContracts.Dtos;
using LoanProcessing.Application.LoanContracts.enums;
using LoanProcessing.Bootstrap.Contracts.LoanContracts;
using LoanProcessing.Bootstrap.Contracts.LoanContracts.Enums;

namespace LoanProcessing.Bootstrap.Mappers;

internal static class LoanContractResponseMapper
{
    internal static LoanContractDetailResponse ToResponse(
        this LoanContractDetailDto dto)
    {
        return new LoanContractDetailResponse(
            Id: dto.Id,
            LoanApplicationId: dto.LoanApplicationId,
            BorrowerId: dto.BorrowerId,
            RequestedAmount: dto.Amount,
            TermMonths: dto.TermMonths,
            StartDate: dto.StartDate,
            CloseDate: dto.CloseDate,
            Status: dto.Status.ToResponse(),
            PaymentScheduleItems: dto.PaymentScheduleItems
                .Select(x => x.ToResponse())
                .ToList(),
            Payments: dto.PaymentDetails
                .Select(x => x.ToResponse())
                .ToList());
    }

    internal static LoanContractListItemResponse ToResponse(
        this LoanContractListItemDto dto)
    {
        return new LoanContractListItemResponse(
            Id: dto.Id,
            LoanApplicationId: dto.LoanApplicationId,
            BorrowerId: dto.BorrowerId,
            Amount: dto.Amount,
            TermMonths: dto.TermMonths,
            StartDate: dto.StartDate,
            CloseDate: dto.CloseDate,
            Status: dto.Status.ToResponse());
    }

    private static PaymentScheduleItemResponse ToResponse(
        this PaymentScheduleItemDto dto)
    {
        return new PaymentScheduleItemResponse(
            Id: dto.Id,
            LoanContractId: dto.LoanContractId,
            InstallmentNumber: dto.InstallmentNumber,
            DueDate: dto.DueDate,
            AmountDue: dto.AmountDue);
    }

    private static PaymentResponse ToResponse(
        this PaymentDto dto)
    {
        return new PaymentResponse(
            Id: dto.Id,
            LoanContractId: dto.LoanContractId,
            PaidAt: dto.PaidAt,
            Amount: dto.Amount);
    }

    private static LoanContractStatusResponse ToResponse(
        this LoanContractStatusDto status)
    {
        return status switch
        {
            LoanContractStatusDto.Active => LoanContractStatusResponse.Active,
            LoanContractStatusDto.Closed => LoanContractStatusResponse.Closed,
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, null)
        };
    }
}