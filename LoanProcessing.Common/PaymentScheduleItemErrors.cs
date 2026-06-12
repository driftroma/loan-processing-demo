namespace LoanProcessing.Common;

public static class PaymentScheduleItemErrors
{
    public static readonly AppError CountInvalid = new(
        Code: "PaymentSchedule.CountInvalid",
        Message: "Количество периодов графика не соответствует количеству периодов в заявке.",
        Type: ErrorType.Validation);

    public static readonly AppError AmountInvalid = new(
        Code: "PaymentSchedule.AmountInvalid",
        Message: "Сумма платежей по графику не соответствует сумме заявки на кредит.",
        Type: ErrorType.Validation);

    public static readonly AppError InstallmentNumberInvalid = new(
        Code: "PaymentScheduleItem.InstallmentNumberInvalid",
        Message: "Порядковый номер платежа невалидный.",
        Type: ErrorType.Validation);

    public static readonly AppError PaymentDateEmpty = new(
        Code: "PaymentScheduleItem.PaymentDateEmpty",
        Message: "Дата платежа графика не может быть пустой.",
        Type: ErrorType.Validation);

    public static readonly AppError ScheduleIsEmpty = new(
        Code: "PaymentSchedule.IsEmpty",
        Message: "График платежей пустой.",
        Type: ErrorType.Validation);
}