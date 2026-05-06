namespace LoanProcessing.Common;

public class Result
{
    public bool IsSuccess { get; }
    public string Message { get; }
    public bool IsFailed => !IsSuccess;

    private Result(bool success, string message)
    {
        switch (success)
        {
            case false when string.IsNullOrWhiteSpace(message):
                throw new ArgumentException(LoanApplicationErrors.NegativeResultInvalid);
            case true when !string.IsNullOrWhiteSpace(message):
                throw new ArgumentException(LoanApplicationErrors.PositiveResultInvalid);
            default:
                IsSuccess = success;
                Message = message;
                break;
        }
    }
    
    public static Result Success => new (true, string.Empty);
    public static Result Failed(string message) => new (false, message);
}