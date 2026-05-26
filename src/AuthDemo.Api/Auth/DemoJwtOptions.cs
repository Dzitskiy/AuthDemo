namespace AuthDemo.Api.Auth;

public sealed class DemoJwtOptions
{
    public const string SectionName = "DemoJwt";

    public string Issuer { get; init; } = "AuthDemo";
    public string Audience { get; init; } = "AuthDemo.Api";
    public string SigningKey { get; init; } = "demo-only-signing-key-change-this-before-any-real-use-2026";
    public int AccessTokenLifetimeMinutes { get; init; } = 30;
    public int RefreshTokenLifetimeMinutes { get; init; } = 120;
}
