using NetEscapades.AspNetCore.SecurityHeaders;
using NetEscapades.AspNetCore.SecurityHeaders.Headers;

namespace Keystone.Api.Infrastructure.Security;

public static class SecurityHeadersPolicy
{
    public static HeaderPolicyCollection Build()
    {
        var policy = new HeaderPolicyCollection()
            .AddDefaultSecurityHeaders()
            .AddContentSecurityPolicy(builder =>
            {
                builder.AddDefaultSrc().Self();
                builder.AddObjectSrc().None();
                builder.AddFrameAncestors().None();
                builder.AddBaseUri().Self();
                builder.AddFormAction().Self();
            });

        policy.RemoveServerHeader();
        policy.AddCustomHeader("X-Content-Type-Options", "nosniff");
        policy.AddCustomHeader("Referrer-Policy", "no-referrer");

        return policy;
    }
}