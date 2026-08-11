namespace LoanProcessing.Common;

public static class LoanApplicationErrors
{
    public static readonly AppError CannotApproveNotSubmitted = new(
        Code: "LoanApplication.CannotApproveNotSubmitted",
        Message: "Невалидный статус заявки. Для утверждения необходим статус Submitted.",
        Type: ErrorType.Conflict);

    public static readonly AppError CannotSubmitNotDraft = new(
        Code: "LoanApplication.CannotSubmitNotDraft",
        Message: "Невалидный статус заявки. Для отправки необходим статус Draft.",
        Type: ErrorType.Conflict);

    public static readonly AppError CannotRejectNotSubmitted = new(
        Code: "LoanApplication.CannotRejectNotSubmitted",
        Message: "Невалидный статус заявки. Для отклонения необходим статус Submitted.",
        Type: ErrorType.Conflict);

    public static readonly AppError EmptyReasonForRejected = new(
        Code: "LoanApplication.EmptyRejectReason",
        Message: "Для отклоненной заявки необходимо указать причину.",
        Type: ErrorType.Validation);

    public static readonly AppError BorrowerIdInvalid = new(
        Code: "LoanApplication.BorrowerIdInvalid",
        Message: "Пустой идентификатор клиента.",
        Type: ErrorType.Validation);

    public static readonly AppError TermMonthInvalid = new(
        Code: "LoanApplication.TermMonthInvalid",
        Message: "Недопустимое число месяцев.",
        Type: ErrorType.Validation);

    public static readonly AppError RequestedAmountInvalid = new(
        Code: "LoanApplication.RequestedAmountInvalid",
        Message: "Недопустимая сумма заявки на кредит.",
        Type: ErrorType.Validation);

    public static readonly AppError SubmittedAtInvalid = new(
        Code: "LoanApplication.SubmittedAtInvalid",
        Message: "Дата отправки меньше даты создания заявки.",
        Type: ErrorType.Validation);

    public static readonly AppError RejectedAtInvalid = new(
        Code: "LoanApplication.RejectedAtInvalid",
        Message: "Дата отклонения меньше даты отправки.",
        Type: ErrorType.Validation);

    public static readonly AppError ApprovedAtInvalid = new(
        Code: "LoanApplication.ApprovedAtInvalid",
        Message: "Дата утверждения меньше даты отправки.",
        Type: ErrorType.Validation);

    public static readonly AppError CreatedAtEmpty = new(
        Code: "LoanApplication.CreatedAtEmpty",
        Message: "Дата создания не должна быть пустой.",
        Type: ErrorType.Validation);

    public static readonly AppError SubmittedAtMissing = new(
        Code: "LoanApplication.SubmittedAtMissing",
        Message: "Дата отправки не заполнена.",
        Type: ErrorType.Validation);

    public static readonly AppError UtcFormatDateInvalid = new(
        Code: "LoanApplication.UtcFormatDateInvalid",
        Message: "Дата создания должна быть в UTC.",
        Type: ErrorType.Validation);
    
    public static readonly AppError CanNotCreatedNotApproved = new(
        Code: "LoanApplication.CanNotCreatedNotApproved",
        Message: "Для создания заявки необходим статус approved.",
        Type: ErrorType.Validation);
    
    public static readonly AppError RejectionReasonTooLong = new(
        Code: "LoanApplication.RejectionReasonTooLong",
        Message: "Причина отклонения заявки не может быть длиннее 500 символов.",
        Type: ErrorType.Validation);
    
    public static readonly AppError IdempotencyKeyEmpty = new(
        Code: "LoanApplication.IdempotencyKeyEmpty",
        Message: "Ключ идемпотентности обязателен.",
        Type: ErrorType.Validation);

    public static readonly AppError IdempotencyKeyTooLong = new(
        Code: "LoanApplication.IdempotencyKeyTooLong",
        Message: "Ключ идемпотентности слишком длинный.",
        Type: ErrorType.Validation);

    public static readonly AppError IdempotencyKeyAlreadyExists = new(
        Code: "LoanApplication.IdempotencyKeyAlreadyExists",
        Message: "Заявка с таким ключом идемпотентности уже существует.",
        Type: ErrorType.Conflict);

    public static readonly AppError IdempotencyKeyPayloadConflict = new(
        Code: "LoanApplication.IdempotencyKeyPayloadConflict",
        Message: "Ключ идемпотентности уже использовался с другим содержимым запроса.",
        Type: ErrorType.Conflict);

    public static readonly AppError LoanApplicationConcurrencyConflict = new(
        Code: "LoanApplication.ConcurrencyConflict",
        Message: "Кредитная заявка была изменена другим процессом.",
        Type: ErrorType.Conflict);
    
    public static readonly AppError CreatedAtMustBeUtc = new(
        Code: "LoanApplication.CreatedAtMustBeUtc",
        Message: "Дата должна быть в формате UTC.",
        Type: ErrorType.Validation);
}

