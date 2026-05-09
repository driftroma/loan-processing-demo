namespace LoanProcessing.Common;

public class LoanErrors
{
    public const string LoanApplicationStatusInvalid = "Невалидный статус заявки. Необходим статус Approved";
    public const string LoanApplicationIdEmpty = "Идентификатор заявки  не должен быть пустой";
    public const string LoanApplicationApprovedAtMissing = "Не заполнена дата утверждения заявки";
    public const string AmountInvalid = "Сумма кредита должна быть положительная";
    public const string TermMonthsInvalid = "Срок кредита должен быть положительным";
    public const string CreatedDateEmpty = "Дата создания кредитного договора не должна быть пустой";
    public const string BorrowerIdEmpty = "Идентификатор клиента  не должен быть пустой";
    public const string StartDateEmpty = "Дата начала договора не заполнена";
    public const string StartDateInvalid = "Дата начала договора меньше даты утверждения заявки";
    public const string AmountTooSmallForTerm = "Сумма кредита для данного количества периодов слишком мала";
    public const string LoanIsPaidOff = "Все платежи по кредиту погашены";
    public const string LoanContractIsClosed = "Все платежи по кредиту погашены";
}