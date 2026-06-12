namespace LoanProcessing.Common;

public static class ResultErrors
{
    public const string NegativeResultInvalid =
        "Для негативного результата необходимо указывать ошибку.";

    public const string PositiveResultInvalid =
        "Позитивный результат не должен содержать ошибку.";

    public const string SuccessValueIsNull =
        "Успешный результат должен содержать значение.";
}