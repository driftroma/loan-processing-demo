namespace LoanProcessing.Common;

public static class PaymentErrors
{
    public static readonly AppError PaymentEffectiveDateEmpty = new(
        Code: "Payment.DateEmpty",
        Message: "Дата платежа не заполнена.",
        Type: ErrorType.Validation);
    
    public static readonly AppError PaymentRecordedAtEmpty = new(
        Code: "Payment.RecordedDateEmpty",
        Message: "Дата регистрации платежа не заполнена.",
        Type: ErrorType.Validation);

    public static readonly AppError LoanContractIdEmpty = new(
        Code: "Payment.LoanContractIdEmpty",
        Message: "Идентификатор договора пустой.",
        Type: ErrorType.Validation);

    public static readonly AppError PaymentAmountIsNegative = new(
        Code: "Payment.AmountIsNegative",
        Message: "Сумма платежа должна быть положительная.",
        Type: ErrorType.Validation);

    public static readonly AppError PaymentAmountIsGreaterThanRemainingAmount = new(
        Code: "Payment.AmountIsGreaterThanRemainingAmount",
        Message: "Сумма платежа больше остатка по договору.",
        Type: ErrorType.Conflict);

    public static readonly AppError PaymentDateEarlierStartDateOfContract = new(
        Code: "Payment.DateEarlierThanContractStartDate",
        Message: "Дата платежа не может быть меньше даты начала договора.",
        Type: ErrorType.Conflict);

    public static readonly AppError ExistNotPaidOffPayment = new(
        Code: "Payment.ExistNotPaidOffPayment",
        Message: "По договору есть непогашенные платежи.",
        Type: ErrorType.Conflict);
}