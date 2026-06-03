namespace LoanProcessing.Common;

public static class PaymentErrors
{
    public const string PaymentDateEmpty = "Дата платежа не заполнена";
    public const string LoanContractIdEmpty = ("Идентификатор договора пустой.");
    public const string PaymentAmountIsNegative = "Сумма платежа должна быть положительная";
    public const string PaymentAmountIsGreaterThanRemainingAmount = "Сумма платежа больше остатка по договору";
    public const string PaymentDateEarlierStartDateOfContract = "Дата платежа не может быть меньше даты начала договора";
    public const string ExistNotPaidOffPayment = "По договору есть непогашенные платежи";
    
   
  
}