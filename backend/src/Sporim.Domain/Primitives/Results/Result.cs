namespace Sporim.Domain.Primitives.Results;

public class Result
{
    protected Result(bool isSuccess, DomainError? error)
    {
        if (isSuccess && error is not null)
        {
            throw new InvalidOperationException("Успешный результат не может содержать ошибку.");
        }

        if (!isSuccess && error is null)
        {
            throw new InvalidOperationException("Неуспешный результат обязан содержать ошибку.");
        }

        IsSuccess = isSuccess;
        Error = error;
    }

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public DomainError? Error { get; }

    public static Result Success()
    {
        return new Result(true, null);
    }

    public static Result Failure(DomainError error)
    {
        return new Result(false, error);
    }

    public static Result<T> Success<T>(T value)
    {
        return Result<T>.Success(value);
    }

    public static Result<T> Failure<T>(DomainError error)
    {
        return Result<T>.Failure(error);
    }
}
