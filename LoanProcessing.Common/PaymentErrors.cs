namespace LoanProcessing.Common;

public class PaymentErrors
{
    public const string PaymentDateEmpty = "Дата платежа не заполнена";
    public const string LoanContractIdEmpty = ("Loan contract id is empty.");
    public const string PaymentAmountIsNegative = "Сумма платежа должна быть положительная";
    public const string PaymentAmountIsAboveThenLoanAmount = "Сумма платежа больше чем сумма кредита";
    public const string PaymentDateEarlierStartDateOfContract = "Дата платежа не может быть меньше даты начала договора";
    public const string ExistNotPaidOffPayment = "По договору есть непогашенные платежи";
    
   
  
}