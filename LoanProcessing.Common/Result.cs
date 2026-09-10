using System.Diagnostics.CodeAnalysis;

namespace LoanProcessing.Common;

public sealed class Result
{
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess { get; }

    [MemberNotNullWhen(true, nameof(Error))]
    public bool IsFailed => !IsSuccess;

    public AppError? Error { get; }

    public string Message => Error?.Message ?? string.Empty;

    private Result(bool success, AppError? error)
    {
        ResultBase.Validate(success, error);
        IsSuccess = success;
        Error = error;
    }

    public static Result Success() => new(true, null);

    public static Result Failed(AppError error) => new(false, error);

    public TResult Match<TResult>(
        Func<TResult> onSuccess,
        Func<AppError, TResult> onFailure)
    {
        return IsSuccess ? onSuccess() : onFailure(Error!);
    }

    public void Match(Action onSuccess, Action<AppError> onFailure)
    {
        if (IsSuccess) onSuccess();
        else onFailure(Error!);
    }

    public Result Bind(Func<Result> func)
    {
        return IsSuccess ? func() : this;
    }

    public AppError GetErrorOrThrow()
    {
        if (IsSuccess)
            throw new InvalidOperationException(
                "Cannot get error from a successful result.");
        return Error!;
    }
}

public sealed class Result<T>
{
    [MemberNotNullWhen(true, nameof(Value))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess { get; }

    [MemberNotNullWhen(false, nameof(Value))]
    [MemberNotNullWhen(true, nameof(Error))]
    public bool IsFailed => !IsSuccess;

    public AppError? Error { get; }

    public string Message => Error?.Message ?? string.Empty;

    public T? Value { get; }

    private Result(bool success, T? value, AppError? error)
    {
        ResultBase.Validate(success, error);
        if (success && value is null)
            throw new ArgumentException(ResultErrors.SuccessValueIsNull);
        IsSuccess = success;
        Value = value;
        Error = error;
    }

    public static Result<T> Success(T value) => new(true, value, null);

    public static Result<T> Failed(AppError error) => new(false, default, error);

    public TResult Match<TResult>(
        Func<T, TResult> onSuccess,
        Func<AppError, TResult> onFailure)
    {
        return IsSuccess ? onSuccess(Value!) : onFailure(Error!);
    }

    public void Match(Action<T> onSuccess, Action<AppError> onFailure)
    {
        if (IsSuccess) onSuccess(Value!);
        else onFailure(Error!);
    }

    public Result<TNew> Map<TNew>(Func<T, TNew> mapper)
    {
        return IsSuccess
            ? Result<TNew>.Success(mapper(Value!))
            : Result<TNew>.Failed(Error!);
    }

    public Result<TNew> Bind<TNew>(Func<T, Result<TNew>> binder)
    {
        return IsSuccess ? binder(Value!) : Result<TNew>.Failed(Error!);
    }

    public Result Bind(Func<T, Result> binder)
    {
        return IsSuccess ? binder(Value!) : Result.Failed(Error!);
    }

    public T GetValueOrThrow()
    {
        if (IsFailed)
            throw new InvalidOperationException(
                $"Cannot get value from a failed result. Error: {Error!.Code}");
        return Value!;
    }

    public AppError GetErrorOrThrow()
    {
        if (IsSuccess)
            throw new InvalidOperationException(
                "Cannot get error from a successful result.");
        return Error!;
    }
}

/// <summary>
/// Общая логика валидации. Не является базовым классом —
/// только статический хелпер для устранения дублирования.
/// </summary>
internal static class ResultBase
{
    public static void Validate(bool success, AppError? error)
    {
        switch (success)
        {
            case false when error is null:
                throw new ArgumentException(ResultErrors.NegativeResultInvalid);
            case true when error is not null:
                throw new ArgumentException(ResultErrors.PositiveResultInvalid);
        }
    }
}