namespace Keystone.Api.Infrastructure.Errors;

public sealed record ApiErrorResponse(
    string TraceId,
    string ErrorCode,
    string Message,
    IDictionary<string, string[]>? Errors = null)
{
    public static ApiErrorResponse From(string traceId, string errorCode, string message, IDictionary<string, string[]>? errors = null)
    {
        return new ApiErrorResponse(traceId, errorCode, message, errors);
    }
}