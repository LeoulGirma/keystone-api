namespace Keystone.Api.Infrastructure.Idempotency;

public static class IdempotencyKeyHelper
{
    public static bool TryGetKey(HttpRequest request, IdempotencyOptions options, out string key)
    {
        key = string.Empty;
        if (!request.Headers.TryGetValue(options.HeaderName, out var keyValues))
        {
            return false;
        }

        var value = keyValues.ToString();
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        key = value.Trim();
        return true;
    }

    public static string BuildCompositeKey(PathString path, string key)
    {
        return $"{path}:{key}";
    }
}
