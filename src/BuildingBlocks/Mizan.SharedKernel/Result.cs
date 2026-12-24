namespace Mizan.SharedKernel;

/// <summary>
/// The outcome of an operation that can fail for expected reasons. Exceptions are kept for the
/// unexpected: a lost database connection, a bug.
/// </summary>
public class Result : IFailureFactory<Result>
{
    private static readonly Result Succeeded = new(null);

    private readonly Error? _error;

    protected Result(Error? error) => _error = error;

    public bool IsSuccess => _error is null;

    public bool IsFailure => !IsSuccess;

    public Error Error => _error ?? throw new InvalidOperationException("A successful result has no error.");

    public static Result Success() => Succeeded;

    public static Result<T> Success<T>(T value) => new(value);

    public static implicit operator Result(Error error) => new(error);

    static Result IFailureFactory<Result>.Fail(Error error) => new(error);
}

public sealed class Result<T> : Result, IFailureFactory<Result<T>>
{
    private readonly T? _value;

    internal Result(T value)
        : base(null) => _value = value;

    private Result(Error error)
        : base(error)
    {
    }

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException($"A failed result has no value. Error: {Error.Code}");

    public static implicit operator Result<T>(T value) => new(value);

    public static implicit operator Result<T>(Error error) => new(error);

    static Result<T> IFailureFactory<Result<T>>.Fail(Error error) => new(error);
}
