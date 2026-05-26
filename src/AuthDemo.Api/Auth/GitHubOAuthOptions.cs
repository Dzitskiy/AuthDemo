namespace AuthDemo.Api.Auth;

public sealed class GitHubOAuthOptions
{
    public const string SectionName = "Authentication:GitHub";

    public string ClientId { get; init; } = "";
    public string ClientSecret { get; init; } = "";
}
