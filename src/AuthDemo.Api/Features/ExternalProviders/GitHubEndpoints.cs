using AuthDemo.Api.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace AuthDemo.Api.Features.ExternalProviders;

public static class GitHubEndpoints
{
    public static IEndpointRouteBuilder MapGitHubEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/external/github").WithTags("10. External provider: GitHub");

        group.MapGet("/login", (HttpContext context, IOptions<GitHubOAuthOptions> options, string? returnUrl) =>
        {
            if (string.IsNullOrWhiteSpace(options.Value.ClientId) || string.IsNullOrWhiteSpace(options.Value.ClientSecret))
            {
                return Results.Problem(
                    title: "GitHub OAuth is not configured.",
                    detail: "Set Authentication:GitHub:ClientId and Authentication:GitHub:ClientSecret with dotnet user-secrets.",
                    statusCode: StatusCodes.Status500InternalServerError);
            }

            var properties = new AuthenticationProperties
            {
                RedirectUri = IsAllowedDemoReturnUrl(returnUrl)
                    ? returnUrl
                    : "/api/external/github/profile"
            };

            // GitHub is used as a challenge scheme: it redirects the browser to GitHub.
            // After callback, ASP.NET Core signs in a local cookie; GitHub is not called
            // on every API request.
            return Results.Challenge(properties, [AuthConstants.Schemes.GitHub]);
        })
        .AllowAnonymous()
        .WithSummary("Starts GitHub OAuth login.");

        group.MapGet("/profile", (HttpContext context) =>
            Results.Ok(context.User.ToCurrentUserResponse()))
            .RequireAuthorization(new AuthorizeAttribute { AuthenticationSchemes = AuthConstants.Schemes.Cookies })
            .WithSummary("Returns claims created from the GitHub user profile.");

        group.MapGet("/provider-only", () =>
            Results.Ok(new { Message = "This endpoint requires a session created by the GitHub external provider." }))
            .RequireAuthorization(AuthConstants.Policies.GitHubAuthenticated)
            .WithSummary("Requires identity_provider=GitHub.");

        group.MapPost("/logout", async (HttpContext context) =>
        {
            await context.SignOutAsync(AuthConstants.Schemes.Cookies);
            return Results.Ok(new { Message = "External provider demo session ended." });
        })
        .RequireAuthorization(new AuthorizeAttribute { AuthenticationSchemes = AuthConstants.Schemes.Cookies })
        .WithSummary("Clears the local cookie created after GitHub login.");

        return app;
    }

    private static bool IsAllowedDemoReturnUrl(string? returnUrl)
    {
        if (!Uri.TryCreate(returnUrl, UriKind.Absolute, out var uri))
        {
            return false;
        }

        return uri is { Scheme: "http", Host: "localhost", Port: 5173 };
    }
}
