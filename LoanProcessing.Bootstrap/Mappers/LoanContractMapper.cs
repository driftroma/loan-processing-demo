using LoanProcessing.Bootstrap.Contracts.LoanContracts;
using LoanProcessing.Bootstrap.Responses;
using LoanProcessing.Domain.Contracts;

namespace LoanProcessing.Bootstrap.Mappers;

public static class LoanContractMapper
{
   public static LoanContractDetailResponse ToDto(this LoanContract loanContract)
   {
      return new LoanContractDetailResponse(
         loanContract.Id,
         loanContract.LoanApplicationId,
         loanContract.BorrowerId,
         loanContract.Amount,
         loanContract.TermMonths,
         loanContract.StartDate,
         loanContract.CloseDate,
         MapStatus(loanContract.Status),
         loanContract.ScheduleItems.Select(x => x.ToDto()).ToList(),
         loanContract.Payments.Select(x => x.ToDto()).ToList());
   }
   
   private static LoanContractStatusDetail MapStatus(LoanContractStatus status)
   {
      return status switch
      {
         LoanContractStatus.Active => LoanContractStatusDetail.Active,
         LoanContractStatus.Closed => LoanContractStatusDetail.Closed,
         _ => throw new ArgumentOutOfRangeException(nameof(status), status, null)
      };
   }
   
   public static LoanContractListItemResponse ToListItemResponse(this LoanContract contract)
   {
      return new LoanContractListItemResponse(
         contract.Id,
         contract.LoanApplicationId,
         contract.BorrowerId,
         contract.Amount,
         contract.TermMonths,
         contract.StartDate,
         contract.CloseDate,
         MapListStatus(contract.Status));
   }
   
   private static LoanContractStatusDto MapListStatus(LoanContractStatus status)
   {
      return status switch
      {
         LoanContractStatus.Active => LoanContractStatusDto.Active,
         LoanContractStatus.Closed => LoanContractStatusDto.Closed,
         _ => throw new ArgumentOutOfRangeException(nameof(status), status, null)
      };
   }
}

public static class PaymentMapper
{
   public static PaymentDetail ToDto(this Payment payment)
   {
      return new PaymentDetail(
         payment.Id,
         payment.LoanContractId,
         payment.PaidAt,
         payment.Amount
      );
   }
}

public static class PaymentScheduleItemMapper
{
   public static PaymentScheduleItemDetail ToDto(this PaymentScheduleItem paymentScheduleItem)
   {
      return new PaymentScheduleItemDetail(
         paymentScheduleItem.Id,
         paymentScheduleItem.LoanContractId,
         paymentScheduleItem.InstallmentNumber,
         paymentScheduleItem.DueDate,
         paymentScheduleItem.AmountDue
      );
   }
}


