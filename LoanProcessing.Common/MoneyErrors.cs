namespace LoanProcessing.Common;

public static class MoneyErrors
{
    public static readonly AppError PrecisionError = new(
        Code: "Money.PrecisionError",
        Message: "Сумма не может содержать более 2 знаков после запятой.",
        Type: ErrorType.Validation);
}