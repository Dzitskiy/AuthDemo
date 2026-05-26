using System.Security.Cryptography;

namespace AuthDemo.Api.Stores;

public sealed class InMemoryRefreshTokenStore
{
    private readonly object _lock = new();
    private readonly Dictionary<string, DemoRefreshToken> _tokens = new(StringComparer.Ordinal);

    public DemoRefreshToken Issue(string userName, DateTimeOffset expiresAt)
    {
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48))
            .Replace("+", "-", StringComparison.Ordinal)
            .Replace("/", "_", StringComparison.Ordinal)
            .TrimEnd('=');

        var refreshToken = new DemoRefreshToken(token, userName, expiresAt, IsRevoked: false);

        lock (_lock)
        {
            _tokens[token] = refreshToken;
        }

        return refreshToken;
    }

    public DemoRefreshToken? Find(string token)
    {
        lock (_lock)
        {
            return _tokens.GetValueOrDefault(token);
        }
    }

    public void Revoke(string token)
    {
        lock (_lock)
        {
            if (_tokens.TryGetValue(token, out var refreshToken))
            {
                _tokens[token] = refreshToken with { IsRevoked = true };
            }
        }
    }
}
