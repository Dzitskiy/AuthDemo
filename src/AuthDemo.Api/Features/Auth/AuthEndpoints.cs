using AuthDemo.Api.Auth;
using AuthDemo.Api.Stores;

namespace AuthDemo.Api.Features.Auth;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/login", (LocalLoginRequest request, InMemoryDemoUserStore users, JwtTokenService tokens, InMemoryRefreshTokenStore refreshTokens, IConfiguration configuration) =>
        {
            var user = users.ValidateCredentials(request.UserName, request.Password);
            if (user is null)
            {
                return Results.Unauthorized();
            }

            var accessToken = tokens.CreateAccessToken(user);
            var refreshTokenLifetimeMinutes = configuration.GetValue("DemoJwt:RefreshTokenLifetimeMinutes", 120);
            var refreshToken = refreshTokens.Issue(user.UserName, DateTimeOffset.UtcNow.AddMinutes(refreshTokenLifetimeMinutes));

            return Results.Ok(new LocalLoginResponse(
                accessToken.AccessToken,
                accessToken.ExpiresAt,
                accessToken.TokenType,
                refreshToken.Token,
                refreshToken.ExpiresAt));
        })
        .WithTags("02. Local JWT")
        .WithSummary("Issues a local demo JWT and an opaque refresh token.");

        app.MapPost("/api/auth/refresh", (RefreshTokenRequest request, InMemoryRefreshTokenStore refreshTokens, InMemoryDemoUserStore users, JwtTokenService tokens) =>
        {
            var storedRefreshToken = refreshTokens.Find(request.RefreshToken);
            if (storedRefreshToken is null || !storedRefreshToken.IsActive(DateTimeOffset.UtcNow))
            {
                return Results.Unauthorized();
            }

            var user = users.FindByUserName(storedRefreshToken.UserName);
            return user is null
                ? Results.Unauthorized()
                : Results.Ok(tokens.CreateAccessToken(user));
        })
        .WithTags("02. Local JWT")
        .WithSummary("Exchanges a valid demo refresh token for a new access token.");

        app.MapPost("/api/auth/refresh/revoke", (RefreshTokenRequest request, InMemoryRefreshTokenStore refreshTokens) =>
        {
            refreshTokens.Revoke(request.RefreshToken);
            return Results.Ok(new { Message = "Refresh token revoked in the in-memory demo store." });
        })
        .WithTags("02. Local JWT")
        .WithSummary("Revokes a demo refresh token.");

        return app;
    }
}

public sealed record LocalLoginRequest(string UserName, string Password);

public sealed record RefreshTokenRequest(string RefreshToken);
