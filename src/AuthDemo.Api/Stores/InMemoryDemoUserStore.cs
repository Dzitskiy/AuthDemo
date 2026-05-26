using AuthDemo.Api.Auth;

namespace AuthDemo.Api.Stores;

public sealed class InMemoryDemoUserStore
{
    private readonly IReadOnlyList<DemoUser> _users =
    [
        new("user-admin", "admin", "admin", AuthConstants.Roles.Admin,
            [AuthConstants.Permissions.UsersRead, AuthConstants.Permissions.UsersDelete, AuthConstants.Permissions.ReportsRead]),
        new("user-manager", "manager", "manager", AuthConstants.Roles.Manager,
            [AuthConstants.Permissions.ReportsRead]),
        new("user-user", "user", "user", AuthConstants.Roles.User,
            [AuthConstants.Permissions.ProfileRead])
    ];

    public DemoUser? ValidateCredentials(string userName, string password)
    {
        // Plain-text password comparison exists only to keep the lesson focused on auth flows.
        // Production code must hash passwords or, preferably, delegate sign-in to an identity provider.
        return _users.FirstOrDefault(user =>
            string.Equals(user.UserName, userName, StringComparison.OrdinalIgnoreCase) &&
            user.Password == password);
    }

    public DemoUser? FindByUserName(string userName)
    {
        return _users.FirstOrDefault(user =>
            string.Equals(user.UserName, userName, StringComparison.OrdinalIgnoreCase));
    }
}
