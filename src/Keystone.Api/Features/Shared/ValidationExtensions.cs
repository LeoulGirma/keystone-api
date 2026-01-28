using FluentValidation.Results;
using Keystone.Api.Infrastructure.Errors;

namespace Keystone.Api.Features.Shared;

public static class ValidationExtensions
{
    public static ApiErrorResponse ToApiErrorResponse(this ValidationResult result, string traceId)
    {
        var errors = result.Errors
            .GroupBy(e => e.PropertyName)
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());

        return ApiErrorResponse.From(traceId, "ValidationError", "Validation failed.", errors);
    }
}