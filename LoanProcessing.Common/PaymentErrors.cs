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
    
    public static readonly AppError IdempotencyKeyEmpty = new(
        Code: "Payment.IdempotencyKeyEmpty",
        Message: "Ключ идемпотентности обязателен.",
        Type: ErrorType.Validation);
    
    public static readonly AppError PaymentIdempotencyPayloadConflict = new(
        Code: "Payment.IdempotencyPayloadConflict",
        Message: "Ключ идемпотентности уже использовался с другими параметрами платежа.",
        Type: ErrorType.Conflict);
    
    public static readonly AppError IdempotencyKeyAlreadyExists = new(
        Code: "Payment.IdempotencyKeyAlreadyExists",
        Message: "Платёж с таким ключом идемпотентности уже существует",
        Type: ErrorType.Conflict);
    
    public static readonly AppError IdempotencyKeyTooLong = new(
        Code: "Payment.IdempotencyKeyTooLong",
        Message: "Ключ идемпотентности не может быть длиннее 100 символов.",
        Type: ErrorType.Validation);
    
    public static readonly AppError PaymentEffectiveDateInFuture = new(
        Code: "Payment.EffectiveDateInFuture",
        Message: "Дата платежа не может быть позже даты регистрации.",
        Type: ErrorType.Validation);
    
}