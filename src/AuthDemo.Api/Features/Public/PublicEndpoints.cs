namespace AuthDemo.Api.Features.Public;

public static class PublicEndpoints
{
    public static IEndpointRouteBuilder MapPublicEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/public", () =>
            Results.Ok(new { Message = "Public endpoint. Authentication is not required." }))
            .WithTags("01. Public")
            .WithSummary("Endpoint without authentication.");

        return app;
    }
}
