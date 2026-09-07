using LoanProcessing.Application.LoanContracts.Dtos;
using LoanProcessing.Application.LoanContracts.Enums;
using LoanProcessing.Domain.Contracts;

namespace LoanProcessing.Application.LoanContracts.Mappers;

public static class LoanContractDtoMapper
{
    public static LoanContractDetailDto ToDetailDto(this LoanContract contract)
    {
        return new LoanContractDetailDto(
            contract.Id,
            contract.LoanApplicationId,
            contract.BorrowerId,
            contract.Amount,
            contract.TermMonths,
            contract.StartDate,
            contract.CloseDate,
            MapStatus(contract.Status),
            contract.ScheduleItems.Select(x => x.ToDto()).ToList(),
            contract.Payments.Select(x => x.ToDto()).ToList());
    }

    public static LoanContractListItemDto ToListItemDto(this LoanContract contract)
    {
        return new LoanContractListItemDto(
            contract.Id,
            contract.LoanApplicationId,
            contract.BorrowerId,
            contract.Amount,
            contract.TermMonths,
            contract.StartDate,
            contract.CloseDate,
            MapStatus(contract.Status));
    }

    private static LoanContractStatusDto MapStatus(LoanContractStatus status)
    {
        return status switch
        {
            LoanContractStatus.Active => LoanContractStatusDto.Active,
            LoanContractStatus.Closed => LoanContractStatusDto.Closed,
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, null)
        };
    }

    private static PaymentDto ToDto(this Payment payment)
    {
        return new PaymentDto(
            payment.Id,
            payment.LoanContractId,
            payment.EffectiveDate,
            payment.Amount,
            payment.RecordedAt);
    }

    private static PaymentScheduleItemDto ToDto(this PaymentScheduleItem item)
    {
        return new PaymentScheduleItemDto(
            item.Id,
            item.LoanContractId,
            item.InstallmentNumber,
            item.DueDate,
            item.AmountDue);
    }
}