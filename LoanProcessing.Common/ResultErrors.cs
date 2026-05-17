namespace LoanProcessing.Common;

public static class ResultErrors
{
    public const string NegativeResultInvalid = "Для негативного результата необходимо указывать текст ошибки";
    public const string PositiveResultInvalid = "Позитивный результат не должен содержат ошибок";
    public const string SuccessValueIsNull = "Успешный результат должен содержать значение";
}