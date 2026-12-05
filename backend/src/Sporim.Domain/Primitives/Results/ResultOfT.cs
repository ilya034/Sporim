namespace Sporim.Domain.Primitives.Results;

public sealed class Result<T> : Result
{
    private readonly T? _value;

    private Result(T value)
        : base(true, null)
    {
        _value = value;
    }

    private Result(DomainError error)
        : base(false, error)
    {
        _value = default;
    }

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException(
            $"Невозможно получить Value у неуспешного результата: {Error?.Code} ({Error?.Message}).");

    public static Result<T> Success(T value)
    {
        return new Result<T>(value);
    }

    public new static Result<T> Failure(DomainError error)
    {
        return new Result<T>(error);
    }
}
