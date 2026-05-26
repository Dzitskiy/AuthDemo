using System.Security.Claims;

namespace AuthDemo.Api.Auth;

public static class ClaimsPrincipalExtensions
{
    public static CurrentUserResponse ToCurrentUserResponse(this ClaimsPrincipal user)
    {
        var identity = user.Identities.FirstOrDefault(identity => identity.IsAuthenticated);

        return new CurrentUserResponse(
            UserName: user.Identity?.Name
                ?? user.FindFirstValue(AuthConstants.ClaimTypes.Name)
                ?? user.FindFirstValue(AuthConstants.ClaimTypes.Subject)
                ?? "unknown",
            AuthenticationType: identity?.AuthenticationType ?? "unknown",
            Claims: user.Claims
                .Select(claim => new ClaimResponse(claim.Type, claim.Value))
                .OrderBy(claim => claim.Type)
                .ThenBy(claim => claim.Value)
                .ToArray(),
            Roles: user.FindAll(AuthConstants.ClaimTypes.Role).Select(claim => claim.Value).Distinct().Order().ToArray());
    }
}

public sealed record CurrentUserResponse(
    string UserName,
    string AuthenticationType,
    IReadOnlyCollection<ClaimResponse> Claims,
    IReadOnlyCollection<string> Roles);

public sealed record ClaimResponse(string Type, string Value);
