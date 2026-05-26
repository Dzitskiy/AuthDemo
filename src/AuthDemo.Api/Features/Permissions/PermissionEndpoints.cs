using AuthDemo.Api.Auth;

namespace AuthDemo.Api.Features.Permissions;

public static class PermissionEndpoints
{
    public static IEndpointRouteBuilder MapPermissionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/permissions").WithTags("08. Permissions");

        group.MapGet("/reports/read", () =>
            Results.Ok(new { Message = "Permission reports.read is present." }))
            .RequireAuthorization(AuthConstants.Policies.CanReadReports)
            .WithSummary("Requires permission reports.read.");

        group.MapDelete("/users/delete", () =>
            Results.Ok(new { Message = "Permission users.delete is present." }))
            .RequireAuthorization(AuthConstants.Policies.CanDeleteUsers)
            .WithSummary("Requires permission users.delete.");

        return app;
    }
}
