using AuthDemo.Api.Auth;
using Microsoft.AspNetCore.Authorization;

namespace AuthDemo.Api.Features.Jwt;

public static class JwtEndpoints
{
    public static IEndpointRouteBuilder MapJwtEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/jwt")
            .WithTags("04. JWT protected")
            .RequireAuthorization(new AuthorizeAttribute { AuthenticationSchemes = AuthConstants.Schemes.LocalJwt });

        group.MapGet("/profile", (HttpContext context) =>
            Results.Ok(context.User.ToCurrentUserResponse()))
            .WithSummary("Requires a local JWT Bearer token and returns claims.");

        group.MapGet("/admin", () =>
            Results.Ok(new { Message = "Only Admin role can read this JWT endpoint." }))
            .RequireAuthorization(AuthConstants.Policies.AdminOnly)
            .WithSummary("Requires role Admin.");

        group.MapGet("/reports", () =>
            Results.Ok(new { Message = "The reports endpoint requires permission reports.read." }))
            .RequireAuthorization(AuthConstants.Policies.CanReadReports)
            .WithSummary("Requires permission reports.read.");

        group.MapDelete("/users/{id}", (string id) =>
            Results.Ok(new { Message = $"User {id} deleted in the demo API." }))
            .RequireAuthorization(AuthConstants.Policies.CanDeleteUsers)
            .WithSummary("Requires permission users.delete.");

        return app;
    }
}
