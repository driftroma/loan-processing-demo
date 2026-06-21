using LoanProcessing.Common;
using LoanProcessing.Domain.Rules;

namespace LoanProcessing.Domain.Contracts;

public class PaymentScheduleItem
{
    public Guid Id { get; private set; }
    public Guid LoanContractId { get; private set; }
    public int InstallmentNumber { get; private set; }
    public DateTime DueDate  { get; private set; }
    public decimal AmountDue  { get; private set; }
    
    private PaymentScheduleItem()
    {
    }
    internal PaymentScheduleItem(
        int installmentNumber,
        DateTime dueDate,
        decimal amountDue,
        Guid loanContractId)
    {
        if (loanContractId == Guid.Empty)
            throw new ArgumentException(PaymentErrors.LoanContractIdEmpty.Message);
        
        if (installmentNumber <= 0)
        {
            throw new ArgumentException(PaymentScheduleItemErrors.InstallmentNumberInvalid.Message);
        }

        if (dueDate == default)
        {
            throw new ArgumentException(PaymentScheduleItemErrors.PaymentDateEmpty.Message);
        }
        
        if (dueDate.Kind != DateTimeKind.Utc)
            throw new ArgumentException(LoanErrors.UtcFormatDateInvalid.Message);
        
        if (amountDue <= 0)
        {
            throw new ArgumentException(PaymentScheduleItemErrors.AmountInvalid.Message);
        }
        
        var checkPrecisionResult = MoneyPrecisionRule.EnsureMoneyPrecision(amountDue);
        if (checkPrecisionResult.IsFailed)
        {
            throw new ArgumentException(checkPrecisionResult.Error.Message);
        }
        
        Id = Guid.NewGuid();
        InstallmentNumber = installmentNumber;
        DueDate = dueDate;
        AmountDue = amountDue;
        LoanContractId = loanContractId;
    }

    public override string ToString()
    {
        return $"{InstallmentNumber} : {DueDate} - {AmountDue}";
    }
}