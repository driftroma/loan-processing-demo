namespace LoanProcessing.Common;

public class Messages
{
    public const string NotApproved = "Невалидный статус заявки. Необходи статус Submitted";
    public const string NotSubmitted = "Невалидный статус заявки. Необходи статус Draft";
    public const string NotRejected = "Невалидный статус заявки. Необходи статус Submitted";
    public const string EmptyMessageResult = "Для негативного результата необходимо указывать текст ошибки";
    public const string EmptyReasonForRejected = "Для отклоненной заявки необходимо указать причину";
    public const string TrueResultWithErrors = "Позитивный результат не должен содержат ошибок";
    public const string BorrowerIdInvalid = "Пустой идентификатор клиента";
    public const string MonthCountInvalid = "Недопустимое число месяцев";
    public const string RequestedAmountInvalid = "Недопустимая сумма заявки на кредит";
    public const string  SubmittedAtInvalid = "Дата отправки меньше даты начала заявки";
    public const string  RejectedAtInvalid = "Дата отклонения меньше  отправки";
    public const string  ApprovedAtInvalid = "Дата утверждения меньше  отправки";
}

