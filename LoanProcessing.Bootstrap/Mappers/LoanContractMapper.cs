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
         (LoanContractStatusDetail)loanContract.Status,
         loanContract.ScheduleItems.Select(x => x.ToDto()).ToList(),
         loanContract.Payments.Select(x => x.ToDto()).ToList());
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