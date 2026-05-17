namespace LoanProcessing.Common;

public static class PaymentScheduleItemErrors
{
    public const string CountInvalid = "Количество периодов графика не соответствует количеству периодов в заявке";
    public const string AmountInvalid = "Сумма платежей по графику не соответствует сумме заявки на кредит";
    public const string InstallmentNumberInvalid = "Порядковый номер платежа невалидный";
    public const string PaymentDateEmpty = "Дата платежа графика не может быть пустой";
    public const string ScheduleIsEmpty = "График платежей пустой";
}