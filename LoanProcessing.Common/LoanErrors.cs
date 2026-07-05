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
    
    public static readonly AppError LoanContractAlreadyExist = new(
        Code: "LoanContract.LoanContractAlreadyExist",
        Message: "По заявке уже создан кредитный договор.",
        Type: ErrorType.Conflict);
    
    public static readonly AppError UtcFormatDateInvalid = new(
        Code: "LoanContract.UtcFormatDateInvalid",
        Message: "Дата создания должна быть в UTC.",
        Type: ErrorType.Validation);
    
    public static readonly AppError LoanContractConcurrencyConflict = new(
        Code: "LoanContract.ConcurrencyConflict",
        Message: "Договор был изменён другим запросом. Повторите операцию.",
        Type: ErrorType.Conflict);
    
    
}