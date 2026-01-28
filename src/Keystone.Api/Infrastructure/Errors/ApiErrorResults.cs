namespace Keystone.Api.Infrastructure.Errors;

public static class ApiErrorResults
{
    public static IResult From(HttpContext context, int statusCode, string errorCode, string message, IDictionary<string, string[]>? errors = null)
    {
        var payload = ApiErrorResponse.From(context.TraceIdentifier, errorCode, message, errors);
        return Microsoft.AspNetCore.Http.Results.Json(payload, statusCode: statusCode);
    }
}
