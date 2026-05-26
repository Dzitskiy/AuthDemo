using AuthDemo.Api.Auth;
using AuthDemo.Api.Features.Auth;
using AuthDemo.Api.Features.Cookies;
using AuthDemo.Api.Features.ExternalProviders;
using AuthDemo.Api.Features.Jwt;
using AuthDemo.Api.Features.MultiScheme;
using AuthDemo.Api.Features.Orders;
using AuthDemo.Api.Features.Permissions;
using AuthDemo.Api.Features.Profile;
using AuthDemo.Api.Features.Public;
using AuthDemo.Api.Features.Roles;
using AuthDemo.Api.Stores;
using AuthDemo.Api.Swagger;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<DemoJwtOptions>(builder.Configuration.GetSection(DemoJwtOptions.SectionName));
builder.Services.Configure<GitHubOAuthOptions>(builder.Configuration.GetSection(GitHubOAuthOptions.SectionName));

builder.Services.AddSingleton<InMemoryDemoUserStore>();
builder.Services.AddSingleton<InMemoryRefreshTokenStore>();
builder.Services.AddSingleton<InMemoryOrderStore>();
builder.Services.AddSingleton<JwtTokenService>();
builder.Services.AddSingleton<IAuthorizationHandler, CanReadOrderHandler>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(SwaggerConfiguration.ConfigureSwagger);
builder.Services.AddCors(options =>
{
    options.AddPolicy("ReactUi", policy =>
    {
        policy
            .WithOrigins("http://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

var jwtOptions = builder.Configuration.GetSection(DemoJwtOptions.SectionName).Get<DemoJwtOptions>() ?? new DemoJwtOptions();
var gitHubOptions = builder.Configuration.GetSection(GitHubOAuthOptions.SectionName).Get<GitHubOAuthOptions>() ?? new GitHubOAuthOptions();

builder.Services
    // The default scheme is intentionally the local JWT Bearer scheme.
    // In a real API this should be a conscious decision: the default authenticate
    // scheme decides how HttpContext.User is built before authorization runs,
    // while the default challenge scheme decides which 401 response is produced.
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = AuthConstants.Schemes.LocalJwt;
        options.DefaultChallengeScheme = AuthConstants.Schemes.LocalJwt;
    })
    .AddJwtBearer(AuthConstants.Schemes.LocalJwt, options =>
    {
        // Local JWTs are for teaching claims, roles and policies without an external IdP.
        // Production systems should normally delegate identity to ASP.NET Core Identity
        // or to an external identity provider.
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidateLifetime = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidAudience = jwtOptions.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = AuthConstants.ClaimTypes.Name,
            RoleClaimType = AuthConstants.ClaimTypes.Role
        };
    })
    .AddCookie(AuthConstants.Schemes.Cookies, options =>
    {
        options.Cookie.Name = "auth-webinar-demo";
        options.Cookie.HttpOnly = true;
        // SecurePolicy.None allows this local HTTP demo to work without TLS.
        // Production cookie auth must use HTTPS and CookieSecurePolicy.Always.
        options.Cookie.SecurePolicy = CookieSecurePolicy.None;
        // Lax is reasonable for many browser flows. For cross-site frontends you must
        // deliberately choose SameSite=None together with Secure and CSRF protection.
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.SlidingExpiration = true;

        // API demos should return status codes instead of redirecting to HTML login pages.
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    })
    .AddOAuth(AuthConstants.Schemes.GitHub, options =>
    {
        // GitHub is an external OAuth provider. It authenticates the user in GitHub,
        // then this API creates a local cookie session from selected GitHub profile claims.
        // Authorization decisions should still be made by this API, not by trusting UI state.
        options.SignInScheme = AuthConstants.Schemes.Cookies;
        // Remote auth handlers validate these values when the middleware initializes.
        // Placeholders keep the rest of the demo runnable before the teacher configures
        // a real GitHub OAuth App; the /login endpoint still reports missing secrets.
        options.ClientId = string.IsNullOrWhiteSpace(gitHubOptions.ClientId) ? "not-configured" : gitHubOptions.ClientId;
        options.ClientSecret = string.IsNullOrWhiteSpace(gitHubOptions.ClientSecret) ? "not-configured" : gitHubOptions.ClientSecret;
        options.CallbackPath = "/signin-github";
        options.AuthorizationEndpoint = "https://github.com/login/oauth/authorize";
        options.TokenEndpoint = "https://github.com/login/oauth/access_token";
        options.UserInformationEndpoint = "https://api.github.com/user";
        options.Scope.Add("read:user");
        options.SaveTokens = true;

        options.ClaimActions.MapJsonKey(AuthConstants.ClaimTypes.GitHubUserId, "id");
        options.ClaimActions.MapJsonKey(AuthConstants.ClaimTypes.Name, "login");
        options.ClaimActions.MapJsonKey("urn:github:name", "name");
        options.ClaimActions.MapJsonKey("urn:github:profile", "html_url");

        options.Events = new OAuthEvents
        {
            OnCreatingTicket = async context =>
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, context.Options.UserInformationEndpoint);
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", context.AccessToken);
                request.Headers.UserAgent.ParseAdd("AuthDemo");

                using var response = await context.Backchannel.SendAsync(
                    request,
                    HttpCompletionOption.ResponseHeadersRead,
                    context.HttpContext.RequestAborted);
                response.EnsureSuccessStatusCode();

                using var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync(context.HttpContext.RequestAborted));
                context.RunClaimActions(payload.RootElement);

                if (context.Identity is not null)
                {
                    context.Identity.AddClaim(new Claim(AuthConstants.ClaimTypes.IdentityProvider, AuthConstants.Schemes.GitHub));
                }
            }
        };
    });

builder.Services.AddAuthorizationBuilder()
    // Policies model capabilities. They scale better than hard-coding every business rule
    // into a small set of roles such as Admin, Manager and User.
    .AddPolicy(AuthConstants.Policies.CanReadReports, policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireClaim(AuthConstants.ClaimTypes.Permission, AuthConstants.Permissions.ReportsRead);
    })
    .AddPolicy(AuthConstants.Policies.CanDeleteUsers, policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireClaim(AuthConstants.ClaimTypes.Permission, AuthConstants.Permissions.UsersDelete);
    })
    .AddPolicy(AuthConstants.Policies.AdminOnly, policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireRole(AuthConstants.Roles.Admin);
    })
    .AddPolicy(AuthConstants.Policies.ManagerOrAdmin, policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireRole(AuthConstants.Roles.Manager, AuthConstants.Roles.Admin);
    })
    .AddPolicy(AuthConstants.Policies.GitHubAuthenticated, policy =>
    {
        policy.AuthenticationSchemes.Add(AuthConstants.Schemes.Cookies);
        policy.RequireAuthenticatedUser();
        policy.RequireClaim(AuthConstants.ClaimTypes.IdentityProvider, AuthConstants.Schemes.GitHub);
    });

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(SwaggerConfiguration.ConfigureSwaggerUi);
}

app.UseHttpsRedirection();
app.UseCors("ReactUi");

// Authentication must run before authorization so HttpContext.User is populated
// before policies, roles and custom handlers evaluate access.
app.UseAuthentication();
app.UseAuthorization();

app.MapPublicEndpoints();
app.MapAuthEndpoints();
app.MapProfileEndpoints();
app.MapJwtEndpoints();
app.MapCookieEndpoints();
app.MapMultiSchemeEndpoints();
app.MapRoleEndpoints();
app.MapPermissionEndpoints();
app.MapOrderEndpoints();
app.MapGitHubEndpoints();

app.Run();
