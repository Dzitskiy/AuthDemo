using AuthDemo.Api.Auth;

namespace AuthDemo.Api.Features.Profile;

public static class ProfileEndpoints
{
    public static IEndpointRouteBuilder MapProfileEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/profile", (HttpContext context) =>
            Results.Ok(context.User.ToCurrentUserResponse()))
            .RequireAuthorization()
            .WithTags("03. Profile")
            .WithSummary("Returns the authenticated user built by the default authentication scheme.");

        return app;
    }
}
