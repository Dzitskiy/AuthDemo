namespace AuthDemo.Api.Stores;

public sealed record DemoUser(
    string Id,
    string UserName,
    string Password,
    string Role,
    IReadOnlyCollection<string> Permissions);
