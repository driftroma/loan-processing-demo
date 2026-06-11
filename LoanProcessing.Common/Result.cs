namespace LoanProcessing.Common;

public class Result
{
    public bool IsSuccess { get; }
    public AppError?  Error { get; }
    public string Message => Error?.Message ?? string.Empty;
    public bool IsFailed => !IsSuccess;
   

    private Result(bool success, AppError? error)
    {
        switch (success)
        {
            case false when error is null:
                throw new ArgumentException(ResultErrors.NegativeResultInvalid);

            case true when error is not null:
                throw new ArgumentException(ResultErrors.PositiveResultInvalid);
            
            default:
                IsSuccess = success;
                Error = error;
                break;
        }
    }

    public static Result Success()
    {
        return new Result(true, null);
    }

    public static Result Failed(string message)
    {
        return new Result(
            false,
            new AppError(
                Code: "General.Error",
                Message: message,
                Type: ErrorType.Validation));
    }
    
    public static Result Failed(AppError error)
    {
        return new Result(
            false,
            error);
    }
}

public class Result<T>
{
    public bool IsSuccess { get; }
    public AppError?  Error { get; }
    public string Message => Error?.Message ?? string.Empty;
    public bool IsFailed => !IsSuccess;
    public T? Value { get; }
   

    private Result(bool success,T? value, AppError? error)
    {
        switch (success)
        {
            case false when error is null:
                throw new ArgumentException(ResultErrors.NegativeResultInvalid);
            case true when error is not null:
                throw new ArgumentException(ResultErrors.PositiveResultInvalid);
            case true when value is null:
                throw new ArgumentException(ResultErrors.SuccessValueIsNull);

            default:
                IsSuccess = success;
                Value = value;
                Error = error;
                break;
        }
    }

    public static Result<T> Success(T value)
    {
        return new Result<T>(
            true, 
            value,
            null);
    }

    public static Result<T> Failed(string message)
    {
        return new Result<T>(
            false,
            default,
            new AppError(
                Code: "General.Error",
                Message: message,
                Type: ErrorType.Validation));
    }
    
    public static Result<T> Failed(AppError error)
    {
        return new Result<T>(
            false,
            default,
            error);
    }
}