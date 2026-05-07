namespace LoanProcessing.Common;

public class LoanErrors
{
    public const string LoanApplicationStatusInvalid = "Невалидный статус заявки. Необходим статус Approved";
    public const string LoanAmountInvalid = "Сумма кредита должна быть положительная";
    public const string TermMonthInvalid = "Срок кредита должен быть положительным";
    public const string ScheduleItemCountInvalid = "Количество периодов графика не соответствует количеству периодов в заявке";
    public const string ScheduleItemAmountInvalid = "Сумма платежей по графику не соответствует сумме заявки на кредит";
    public const string ScheduleItemLineNumberInvalid = "Порядковый номер платежа невалидный";
    public const string ScheduleItemPaymentDateEmpty = "Дата платежа графика не может быть пустой";
    public const string ScheduleAmountInvalid = "Невалидная сумма платежа";
    public const string ExistDuplicatedRowNumber = "Найдены дубли номеров периодов платежей в графике платежей";
    public const string CreatedDateEmpty = "Дата создания кредитного договора не должна быть пустой";
    public const string LoanApplicationIdEmpty = "Идентификатор заявки  не должен быть пустой";
    public const string BorrowerIdEmpty = "Идентификатор клиента  не должен быть пустой";
}