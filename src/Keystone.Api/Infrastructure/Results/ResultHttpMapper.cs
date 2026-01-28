using Keystone.Api.Infrastructure.Errors;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Keystone.Api.Infrastructure.Results;

public static class ResultHttpMapper
{
    public static Results<Ok<T>, BadRequest<ApiErrorResponse>, NotFound<ApiErrorResponse>, Conflict<ApiErrorResponse>, JsonHttpResult<ApiErrorResponse>>
        ToHttpOkWithExtendedErrors<T>(this Result<T> result, HttpContext context)
    {
        if (result.IsSuccess)
        {
            return TypedResults.Ok(result.Value!);
        }

        var error = result.Error ?? new Error(
            StatusCodes.Status400BadRequest,
            "Unknown",
            "Unknown error.");

        var response = ApiErrorResponse.From(context.TraceIdentifier, error.Code, error.Message, error.Errors);

        return error.StatusCode switch
        {
            StatusCodes.Status404NotFound => TypedResults.NotFound(response),
            StatusCodes.Status409Conflict => TypedResults.Conflict(response),
            StatusCodes.Status400BadRequest => TypedResults.BadRequest(response),
            _ => TypedResults.Json(response, statusCode: error.StatusCode)
        };
    }

    public static Results<Ok<T>, BadRequest<ApiErrorResponse>, NotFound<ApiErrorResponse>, Conflict<ApiErrorResponse>, JsonHttpResult<ApiErrorResponse>>
        ToHttpOkWithAuth<T>(this Result<T> result, HttpContext context)
    {
        if (result.IsSuccess)
        {
            return TypedResults.Ok(result.Value!);
        }

        var error = result.Error ?? new Error(
            StatusCodes.Status400BadRequest,
            "Unknown",
            "Unknown error.");

        var response = ApiErrorResponse.From(context.TraceIdentifier, error.Code, error.Message, error.Errors);

        return error.StatusCode switch
        {
            StatusCodes.Status404NotFound => TypedResults.NotFound(response),
            StatusCodes.Status409Conflict => TypedResults.Conflict(response),
            StatusCodes.Status401Unauthorized or StatusCodes.Status403Forbidden
                => TypedResults.Json(response, statusCode: error.StatusCode),
            _ => TypedResults.BadRequest(response)
        };
    }

    public static Results<Created<T>, BadRequest<ApiErrorResponse>, NotFound<ApiErrorResponse>, Conflict<ApiErrorResponse>, JsonHttpResult<ApiErrorResponse>>
        ToHttpCreatedWithAuth<T>(this Result<T> result, HttpContext context)
    {
        if (result.IsSuccess)
        {
            return TypedResults.Created(result.Location ?? string.Empty, result.Value!);
        }

        var error = result.Error ?? new Error(
            StatusCodes.Status400BadRequest,
            "Unknown",
            "Unknown error.");

        var response = ApiErrorResponse.From(context.TraceIdentifier, error.Code, error.Message, error.Errors);

        return error.StatusCode switch
        {
            StatusCodes.Status404NotFound => TypedResults.NotFound(response),
            StatusCodes.Status409Conflict => TypedResults.Conflict(response),
            StatusCodes.Status401Unauthorized or StatusCodes.Status403Forbidden
                => TypedResults.Json(response, statusCode: error.StatusCode),
            _ => TypedResults.BadRequest(response)
        };
    }

    public static Results<NoContent, BadRequest<ApiErrorResponse>, NotFound<ApiErrorResponse>, Conflict<ApiErrorResponse>>
        ToHttpNoContent<T>(this Result<T> result, HttpContext context)
    {
        if (result.IsSuccess)
        {
            return TypedResults.NoContent();
        }

        var error = result.Error ?? new Error(
            StatusCodes.Status400BadRequest,
            "Unknown",
            "Unknown error.");

        var response = ApiErrorResponse.From(context.TraceIdentifier, error.Code, error.Message, error.Errors);

        return error.StatusCode switch
        {
            StatusCodes.Status404NotFound => TypedResults.NotFound(response),
            StatusCodes.Status409Conflict => TypedResults.Conflict(response),
            _ => TypedResults.BadRequest(response)
        };
    }

    public static Results<NoContent, BadRequest<ApiErrorResponse>, NotFound<ApiErrorResponse>, Conflict<ApiErrorResponse>, JsonHttpResult<ApiErrorResponse>>
        ToHttpNoContentWithAuth<T>(this Result<T> result, HttpContext context)
    {
        if (result.IsSuccess)
        {
            return TypedResults.NoContent();
        }

        var error = result.Error ?? new Error(
            StatusCodes.Status400BadRequest,
            "Unknown",
            "Unknown error.");

        var response = ApiErrorResponse.From(context.TraceIdentifier, error.Code, error.Message, error.Errors);

        return error.StatusCode switch
        {
            StatusCodes.Status404NotFound => TypedResults.NotFound(response),
            StatusCodes.Status409Conflict => TypedResults.Conflict(response),
            StatusCodes.Status401Unauthorized or StatusCodes.Status403Forbidden
                => TypedResults.Json(response, statusCode: error.StatusCode),
            _ => TypedResults.BadRequest(response)
        };
    }

    public static Results<Ok<T>, BadRequest<ApiErrorResponse>, NotFound<ApiErrorResponse>, Conflict<ApiErrorResponse>>
        ToHttpOk<T>(this Result<T> result, HttpContext context)
    {
        if (result.IsSuccess)
        {
            return TypedResults.Ok(result.Value!);
        }

        var error = result.Error ?? new Error(
            StatusCodes.Status400BadRequest,
            "Unknown",
            "Unknown error.");

        var response = ApiErrorResponse.From(context.TraceIdentifier, error.Code, error.Message, error.Errors);

        return error.StatusCode switch
        {
            StatusCodes.Status404NotFound => TypedResults.NotFound(response),
            StatusCodes.Status409Conflict => TypedResults.Conflict(response),
            _ => TypedResults.BadRequest(response)
        };
    }

    public static Results<Created<T>, BadRequest<ApiErrorResponse>, NotFound<ApiErrorResponse>, Conflict<ApiErrorResponse>>
        ToHttpCreated<T>(this Result<T> result, HttpContext context)
    {
        if (result.IsSuccess)
        {
            return TypedResults.Created(result.Location ?? string.Empty, result.Value!);
        }

        var error = result.Error ?? new Error(
            StatusCodes.Status400BadRequest,
            "Unknown",
            "Unknown error.");

        var response = ApiErrorResponse.From(context.TraceIdentifier, error.Code, error.Message, error.Errors);

        return error.StatusCode switch
        {
            StatusCodes.Status404NotFound => TypedResults.NotFound(response),
            StatusCodes.Status409Conflict => TypedResults.Conflict(response),
            _ => TypedResults.BadRequest(response)
        };
    }
}
