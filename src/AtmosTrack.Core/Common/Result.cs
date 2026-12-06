namespace AtmosTrack.Core.Common;

public enum ErrorKind
{
    Validation,
    NotFound,
    Conflict,
    ExternalUnavailable
}

public sealed record Error(ErrorKind Kind, string Message);

/// <summary>Outcome of an operation that can fail for expected reasons (e.g. an external API outage).</summary>
public sealed class Result<T>
{
    private Result(T? value, Error? error)
    {
        Value = value;
        Error = error;
    }

    public T? Value { get; }
    public Error? Error { get; }
    public bool IsSuccess => Error is null;

    public static Result<T> Ok(T value) => new(value, null);
    public static Result<T> Fail(ErrorKind kind, string message) => new(default, new Error(kind, message));
}
