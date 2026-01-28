namespace Keystone.Api.Infrastructure.Results;

public sealed record Error(
    int StatusCode,
    string Code,
    string Message,
    IDictionary<string, string[]>? Errors = null);

public readonly record struct Result<T>(
    T? Value,
    Error? Error,
    string? Location,
    bool IsCreated)
{
    public bool IsSuccess => Error is null;

    public static Result<T> Ok(T value) => new(value, null, null, false);

    public static Result<T> Created(string location, T value) => new(value, null, location, true);

    public static Result<T> Fail(
        int statusCode,
        string code,
        string message,
        IDictionary<string, string[]>? errors = null)
        => new(default, new Error(statusCode, code, message, errors), null, false);
}
