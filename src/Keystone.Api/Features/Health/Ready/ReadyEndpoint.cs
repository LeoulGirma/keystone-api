namespace Keystone.Api.Features.Health.Ready;

public static class ReadyEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/health/ready", () => Results.Ok(new { status = "ready" }))
            .AllowAnonymous();
    }
}