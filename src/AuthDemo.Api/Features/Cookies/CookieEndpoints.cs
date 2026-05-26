using AuthDemo.Api.Auth;
using AuthDemo.Api.Stores;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace AuthDemo.Api.Features.Cookies;

public static class CookieEndpoints
{
    public static IEndpointRouteBuilder MapCookieEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/cookie").WithTags("05. Cookies");

        group.MapPost("/login", async (LocalCookieLoginRequest request, HttpContext context, InMemoryDemoUserStore users) =>
        {
            var user = users.ValidateCredentials(request.UserName, request.Password);
            if (user is null)
            {
                return Results.Unauthorized();
            }

            var claims = new List<Claim>
            {
                new(AuthConstants.ClaimTypes.Subject, user.Id),
                new(AuthConstants.ClaimTypes.Name, user.UserName),
                new(AuthConstants.ClaimTypes.Role, user.Role)
            };
            claims.AddRange(user.Permissions.Select(permission => new Claim(AuthConstants.ClaimTypes.Permission, permission)));

            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, AuthConstants.Schemes.Cookies));

            await context.SignInAsync(AuthConstants.Schemes.Cookies, principal);

            return Results.Ok(new
            {
                Message = "Cookie issued. Browser-like clients will send it automatically on the next request.",
                Cookie = "HttpOnly cookie auth-webinar-demo"
            });
        })
        .WithSummary("Signs in with the cookie authentication scheme.");

        group.MapPost("/logout", async (HttpContext context) =>
        {
            await context.SignOutAsync(AuthConstants.Schemes.Cookies);
            return Results.Ok(new { Message = "Cookie authentication session ended." });
        })
        .RequireAuthorization(new AuthorizeAttribute { AuthenticationSchemes = AuthConstants.Schemes.Cookies })
        .WithSummary("Clears the authentication cookie.");

        group.MapGet("/profile", (HttpContext context) =>
            Results.Ok(context.User.ToCurrentUserResponse()))
            .RequireAuthorization(new AuthorizeAttribute { AuthenticationSchemes = AuthConstants.Schemes.Cookies })
            .WithSummary("Requires the Cookies scheme and returns claims.");

        return app;
    }
}

public sealed record LocalCookieLoginRequest(string UserName, string Password);
