using AuthDemo.Api.Stores;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text;

namespace AuthDemo.Api.Auth;

public sealed class JwtTokenService(IOptions<DemoJwtOptions> options)
{
    private readonly DemoJwtOptions _options = options.Value;

    public AccessTokenResponse CreateAccessToken(DemoUser user)
    {
        var now = DateTimeOffset.UtcNow;
        var expiresAt = now.AddMinutes(_options.AccessTokenLifetimeMinutes);

        var claims = new List<Claim>
        {
            new(AuthConstants.ClaimTypes.Subject, user.Id),
            new(AuthConstants.ClaimTypes.Name, user.UserName),
            new(AuthConstants.ClaimTypes.Role, user.Role)
        };

        claims.AddRange(user.Permissions.Select(permission =>
            new Claim(AuthConstants.ClaimTypes.Permission, permission)));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _options.Issuer,
            Audience = _options.Audience,
            Subject = new ClaimsIdentity(claims),
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = credentials
        };

        var token = new JsonWebTokenHandler().CreateToken(descriptor);

        return new AccessTokenResponse(token, expiresAt, "Bearer");
    }
}

public sealed record AccessTokenResponse(string AccessToken, DateTimeOffset ExpiresAt, string TokenType);

public sealed record LocalLoginResponse(
    string AccessToken,
    DateTimeOffset ExpiresAt,
    string TokenType,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt);
