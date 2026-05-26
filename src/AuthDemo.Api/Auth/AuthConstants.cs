namespace AuthDemo.Api.Auth;

public static class AuthConstants
{
    public static class Schemes
    {
        public const string LocalJwt = "Bearer";
        public const string Cookies = "Cookies";
        public const string GitHub = "GitHub";
    }

    public static class Roles
    {
        public const string Admin = "Admin";
        public const string Manager = "Manager";
        public const string User = "User";
    }

    public static class Permissions
    {
        public const string ProfileRead = "profile.read";
        public const string ReportsRead = "reports.read";
        public const string UsersRead = "users.read";
        public const string UsersDelete = "users.delete";
    }

    public static class Policies
    {
        public const string AdminOnly = "AdminOnly";
        public const string ManagerOrAdmin = "ManagerOrAdmin";
        public const string CanReadReports = "CanReadReports";
        public const string CanDeleteUsers = "CanDeleteUsers";
        public const string GitHubAuthenticated = "GitHubAuthenticated";
    }

    public static class ClaimTypes
    {
        public const string Subject = "sub";
        public const string Name = "name";
        public const string Role = "role";
        public const string Permission = "permission";
        public const string IdentityProvider = "identity_provider";
        public const string GitHubUserId = "github_user_id";
    }
}
