using AuthDemo.Api.Auth;
using AuthDemo.Api.Stores;
using Microsoft.AspNetCore.Authorization;

namespace AuthDemo.Api.Features.Orders;

public sealed class CanReadOrderHandler : AuthorizationHandler<CanReadOrderRequirement, DemoOrder>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        CanReadOrderRequirement requirement,
        DemoOrder resource)
    {
        // Resource-based authorization receives the concrete order, so the decision
        // can use both user claims and resource data. This avoids broad role checks
        // like "Manager can read every order" when the business rule is ownership.
        var userName = context.User.FindFirst(AuthConstants.ClaimTypes.Name)?.Value;
        var isAdmin = context.User.IsInRole(AuthConstants.Roles.Admin);
        var isOwner = string.Equals(userName, resource.OwnerUserName, StringComparison.OrdinalIgnoreCase);

        if (isAdmin || isOwner)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
