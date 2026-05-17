namespace LoanProcessing.Common;

public static class LoanErrors
{
    public const string LoanApplicationStatusInvalid = "Невалидный статус заявки. Необходим статус Approved";
    public const string LoanApplicationIsNull = "Заявка не заполнена";
    public const string LoanApplicationApprovedAtMissing = "Не заполнена дата утверждения заявки";
    public const string StartDateEmpty = "Дата начала договора не заполнена";
    public const string StartDateInvalid = "Дата начала договора меньше даты утверждения заявки";
    public const string AmountTooSmallForTerm = "Сумма кредита для данного количества периодов слишком мала";
    public const string LoanIsPaidOff = "Все платежи по кредиту погашены";
    public const string LoanContractIsClosed = "Кредитный договор закрыт";
    public const string LoanContractClosedDateIsEmpty = "Дата закрытия кредитного договора пустая";
    public const string LoanContractClosedDateEarlierStartDate = "Дата закрытия кредитного ранее даты начала договора";
    public const string LoanContractClosedDateEarlierLastPaymentDate =
        "Дата закрытия договора не может быть раньше даты последнего платежа";
 
}