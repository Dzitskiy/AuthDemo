using AuthDemo.Api.Auth;

namespace AuthDemo.Api.Features.Roles;

public static class RoleEndpoints
{
    public static IEndpointRouteBuilder MapRoleEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/roles").WithTags("07. Roles");

        group.MapGet("/admin-only", () =>
            Results.Ok(new { Message = "Only Admin can access this role-based endpoint." }))
            .RequireAuthorization(AuthConstants.Policies.AdminOnly)
            .WithSummary("Requires role Admin.");

        group.MapGet("/manager-or-admin", () =>
            Results.Ok(new { Message = "Manager or Admin can access this role-based endpoint." }))
            .RequireAuthorization(AuthConstants.Policies.ManagerOrAdmin)
            .WithSummary("Requires role Manager or Admin.");

        return app;
    }
}
