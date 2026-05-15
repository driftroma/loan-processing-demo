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
                throw new ArgumentException(ResultErrors.NegativeResultInvalid);
            case true when !string.IsNullOrWhiteSpace(message):
                throw new ArgumentException(ResultErrors.PositiveResultInvalid);
            default:
                IsSuccess = success;
                Message = message;
                break;
        }
    }
    
    public static Result Success() => new (true, string.Empty);
    public static Result Failed(string message) => new (false, message);
}

public class Result<T>
{
    public bool IsSuccess { get; }
    public string Message { get; }
    public bool IsFailed => !IsSuccess;
    public T? Value { get; }
   

    private Result(bool success,T? value, string message)
    {
        switch (success)
        {
            case false when string.IsNullOrWhiteSpace(message):
                throw new ArgumentException(ResultErrors.NegativeResultInvalid);
            case true when !string.IsNullOrWhiteSpace(message):
                throw new ArgumentException(ResultErrors.PositiveResultInvalid);
            case true when value is null:
                throw new ArgumentException(ResultErrors.SuccessValueIsNull);
                
            default:
                Value = value;
                IsSuccess = success;
                Message = message;
                break;
        }
    }
    
    public static Result<T> Success(T value) => new (true,value, string.Empty);
    public static Result<T> Failed(string message) => new (false,default, message);
}