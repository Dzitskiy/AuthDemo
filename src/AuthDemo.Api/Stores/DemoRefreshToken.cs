namespace AuthDemo.Api.Stores;

public sealed record DemoRefreshToken(
    string Token,
    string UserName,
    DateTimeOffset ExpiresAt,
    bool IsRevoked)
{
    public bool IsActive(DateTimeOffset now)
    {
        return !IsRevoked && ExpiresAt > now;
    }
}
