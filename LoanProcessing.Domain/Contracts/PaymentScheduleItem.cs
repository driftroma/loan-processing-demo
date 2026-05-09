using LoanProcessing.Common;

namespace LoanProcessing.Domain.Contracts;

public class PaymentScheduleItem
{
    public int InstallmentNumber { get; }
    public DateTime DueDate  { get; }
    public decimal AmountDue  { get; }

    internal PaymentScheduleItem(int installmentNumber, DateTime dueDate, decimal amountDue)
    {
        if (installmentNumber <= 0)
        {
            throw new ArgumentException(PaymentScheduleItemErrors.InstallmentNumberInvalid);
        }

        if (dueDate == default)
        {
            throw new ArgumentException(PaymentScheduleItemErrors.PaymentDateEmpty);
        }
        if (amountDue <= 0)
        {
            throw new ArgumentException(PaymentScheduleItemErrors.AmountInvalid);
        }
        InstallmentNumber = installmentNumber;
        DueDate = dueDate;
        AmountDue = amountDue;
    }

    public override string ToString()
    {
        return $"{InstallmentNumber} : {DueDate} - {AmountDue}";
    }
}