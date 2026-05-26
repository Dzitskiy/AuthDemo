using AuthDemo.Api.Auth;
using Microsoft.AspNetCore.Authorization;

namespace AuthDemo.Api.Features.MultiScheme;

public static class MultiSchemeEndpoints
{
    public static IEndpointRouteBuilder MapMultiSchemeEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/multi-scheme/me", (HttpContext context) =>
        {
            var identities = context.User.Identities
                .Where(identity => identity.IsAuthenticated)
                .Select(identity => new
                {
                    AuthenticationType = identity.AuthenticationType,
                    Name = identity.Name,
                    Claims = identity.Claims.Select(claim => new { claim.Type, claim.Value }).ToArray()
                })
                .ToArray();

            return Results.Ok(new
            {
                Message = "This endpoint accepts local JWT Bearer or local Cookies explicitly.",
                DefaultAuthenticateScheme = AuthConstants.Schemes.LocalJwt,
                DefaultChallengeScheme = AuthConstants.Schemes.LocalJwt,
                AuthenticatedIdentities = identities
            });
        })
        .RequireAuthorization(new AuthorizeAttribute
        {
            AuthenticationSchemes = $"{AuthConstants.Schemes.LocalJwt},{AuthConstants.Schemes.Cookies}"
        })
        .WithTags("06. Multiple schemes")
        .WithSummary("Accepts local JWT or cookie authentication.");

        return app;
    }
}
