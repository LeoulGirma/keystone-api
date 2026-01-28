namespace Keystone.Api.Features.Health.Live;

public static class LiveEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/health/live", () => Results.Ok(new { status = "live" }))
            .AllowAnonymous();
    }
}