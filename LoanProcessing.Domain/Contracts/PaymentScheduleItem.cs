using LoanProcessing.Common;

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
    internal PaymentScheduleItem(int installmentNumber, DateTime dueDate, decimal amountDue,Guid loanContractId)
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
        if (amountDue <= 0)
        {
            throw new ArgumentException(PaymentScheduleItemErrors.AmountInvalid.Message);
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