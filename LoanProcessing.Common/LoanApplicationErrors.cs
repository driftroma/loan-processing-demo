namespace LoanProcessing.Common;

public class LoanApplicationErrors
{
    public const string NotApproved = "Невалидный статус заявки. Необходим статус Submitted";
    public const string NotSubmitted = "Невалидный статус заявки. Необходим статус Draft";
    public const string NotRejected = "Невалидный статус заявки. Необходим статус Submitted";
    public const string NegativeResultInvalid = "Для негативного результата необходимо указывать текст ошибки";
    public const string EmptyReasonForRejected = "Для отклоненной заявки необходимо указать причину";
    public const string PositiveResultInvalid = "Позитивный результат не должен содержат ошибок";
    public const string BorrowerIdInvalid = "Пустой идентификатор клиента";
    public const string TermMonthInvalid = "Недопустимое число месяцев";
    public const string RequestedAmountInvalid = "Недопустимая сумма заявки на кредит";
    public const string  SubmittedAtInvalid = "Дата отправки меньше даты начала заявки";
    public const string  RejectedAtInvalid = "Дата отклонения меньше  отправки";
    public const string  ApprovedAtInvalid = "Дата утверждения меньше  отправки";
    public const string  CreatedAtEmpty = "Дата создания не должна быть пустой";
    public const string  SubmittedAtMissing = "Дата отправки не заполнена";
}

