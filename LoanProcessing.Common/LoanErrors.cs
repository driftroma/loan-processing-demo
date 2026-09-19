namespace LoanProcessing.Common;

public static class LoanErrors
{
    public static readonly AppError LoanApplicationStatusInvalid = new(
        Code: "Loan.ApplicationStatusInvalid",
        Message: "Невалидный статус заявки. Необходим статус Approved.",
        Type: ErrorType.Conflict);

    public static readonly AppError LoanApplicationIsNull = new(
        Code: "Loan.ApplicationIsNull",
        Message: "Заявка не заполнена.",
        Type: ErrorType.NotFound);

    public static readonly AppError LoanApplicationApprovedAtMissing = new(
        Code: "Loan.ApplicationApprovedAtMissing",
        Message: "Не заполнена дата утверждения заявки.",
        Type: ErrorType.Validation);

    public static readonly AppError StartDateEmpty = new(
        Code: "Loan.StartDateEmpty",
        Message: "Дата начала договора не заполнена.",
        Type: ErrorType.Validation);

    public static readonly AppError StartDateInvalid = new(
        Code: "Loan.StartDateInvalid",
        Message: "Дата начала договора меньше даты утверждения заявки.",
        Type: ErrorType.Validation);

    public static readonly AppError AmountTooSmallForTerm = new(
        Code: "Loan.AmountTooSmallForTerm",
        Message: "Сумма кредита для данного количества периодов слишком мала.",
        Type: ErrorType.Validation);

    public static readonly AppError LoanIsPaidOff = new(
        Code: "Loan.IsPaidOff",
        Message: "Все платежи по кредиту погашены.",
        Type: ErrorType.Conflict);

    public static readonly AppError LoanContractIsClosed = new(
        Code: "LoanContract.IsClosed",
        Message: "Кредитный договор закрыт.",
        Type: ErrorType.Conflict);

    public static readonly AppError LoanContractClosedDateIsEmpty = new(
        Code: "LoanContract.ClosedDateIsEmpty",
        Message: "Дата закрытия кредитного договора пустая.",
        Type: ErrorType.Validation);

    public static readonly AppError LoanContractClosedDateEarlierStartDate = new(
        Code: "LoanContract.ClosedDateEarlierThanStartDate",
        Message: "Дата закрытия кредитного договора раньше даты начала договора.",
        Type: ErrorType.Conflict);

    public static readonly AppError LoanContractClosedDateEarlierLastPaymentDate = new(
        Code: "LoanContract.ClosedDateEarlierThanLastPaymentDate",
        Message: "Дата закрытия договора не может быть раньше даты последнего платежа.",
        Type: ErrorType.Conflict);
    
    public static readonly AppError LoanContractAlreadyExists = new(
        Code: "LoanContract.LoanContractAlreadyExist",
        Message: "По заявке уже создан кредитный договор.",
        Type: ErrorType.Conflict);

    public static readonly AppError LoanContractConcurrencyConflict = new(
        Code: "LoanContract.ConcurrencyConflict",
        Message: "Договор был изменён другим запросом. Повторите операцию.",
        Type: ErrorType.Conflict);
    
    public static readonly AppError RecordedAtMustBeUtc = new(
        Code: "Payment.RecordedAtMustBeUtc",
        Message: "Дата регистрации платежа должна быть в формате UTC.",
        Type: ErrorType.Validation);
    
    public static readonly AppError CloseDateMustBeUtc = new(
        Code: "LoanContract.RecordedAtMustBeUtc",
        Message: "Дата закрытия должна быть в формате UTC.",
        Type: ErrorType.Validation);
    
    public static readonly AppError StartDateTooLate = new(
        Code: "Loan.StartDateTooLate",
        Message: "Дата начала договора слишком поздняя для построения графика платежей.",
        Type: ErrorType.Validation);
    
    public static readonly AppError LoanContractCreationPayloadConflict = new(
        Code: "LoanContract.CreationPayloadConflict",
        Message: "По заявке уже создан договор с другой датой начала.",
        Type: ErrorType.Conflict);
    
    
}