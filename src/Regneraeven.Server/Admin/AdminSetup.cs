using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Regneraeven.Server.Admin;

/// <summary>
/// The admin area (/admin) – signed in with Microsoft Entra ID, completely separate from the families' logins
/// (own cookie, own scheme). Only users who have the app role "Admin" on the app registration get in.
/// Configure with Admin:TenantId and Admin:ClientId (see infra/admin-app.ps1); without them the area doesn't exist.
/// </summary>
public static class AdminSetup
{
    public const string CookieScheme = "Admin";
    public const string EntraScheme = "AdminEntra";
    public const string Policy = "Admin";
    public const string Role = "Admin";

    public static bool IsEnabled(IConfiguration config) =>
        !string.IsNullOrWhiteSpace(config["Admin:TenantId"]) && !string.IsNullOrWhiteSpace(config["Admin:ClientId"]);

    public static void AddAdmin(this WebApplicationBuilder builder)
    {
        var config = builder.Configuration;
        var enabled = IsEnabled(config);
        // Without configuration the admin pages are removed entirely (404).
        builder.Services.Configure<Microsoft.AspNetCore.Mvc.MvcOptions>(o => o.Conventions.Add(new RemoveAdminWhenDisabled(enabled)));
        builder.Services.AddScoped<AdminService>();
        if (!enabled)
        {
            builder.Services.AddAuthorizationBuilder().AddPolicy(Policy, p => p.RequireAssertion(_ => false));
            return;
        }

        builder.Services.AddAuthentication()
            .AddCookie(CookieScheme, o =>
            {
                o.Cookie.Name = "rr.admin";
                o.Cookie.Path = "/admin";
                o.Cookie.SameSite = SameSiteMode.Lax;
                o.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                // One hour, then sign in with Entra again (usually silent).
                o.ExpireTimeSpan = TimeSpan.FromHours(1);
                o.SlidingExpiration = false;
                o.ForwardChallenge = EntraScheme;
                o.AccessDeniedPath = "/admin/ingen-adgang";
            })
            .AddOpenIdConnect(EntraScheme, o =>
            {
                o.SignInScheme = CookieScheme;
                o.Authority = $"https://login.microsoftonline.com/{config["Admin:TenantId"]}/v2.0";
                o.ClientId = config["Admin:ClientId"];
                // Sign-in only (no API calls): the ID token is posted back – no client secret to store or rotate.
                o.ResponseType = OpenIdConnectResponseType.IdToken;
                o.ResponseMode = OpenIdConnectResponseMode.FormPost;
                o.CallbackPath = "/admin/signin-oidc";
                o.SignedOutCallbackPath = "/admin/signout-callback-oidc";
                o.Scope.Clear();
                o.Scope.Add("openid");
                o.Scope.Add("profile");
                o.MapInboundClaims = false;
                o.TokenValidationParameters.NameClaimType = "name";
                o.TokenValidationParameters.RoleClaimType = "roles";
                o.CorrelationCookie.Name = "rr.admin.correlation.";
                o.NonceCookie.Name = "rr.admin.nonce.";
            });

        builder.Services.AddAuthorizationBuilder().AddPolicy(Policy, p => p
            .AddAuthenticationSchemes(CookieScheme)
            .RequireAuthenticatedUser()
            .RequireRole(Role));
    }

    /// <summary>Who did it, for the log.</summary>
    public static string Who(System.Security.Claims.ClaimsPrincipal user) =>
        user.FindFirst("preferred_username")?.Value ?? user.Identity?.Name ?? user.FindFirst("oid")?.Value ?? "admin";

    private sealed class RemoveAdminWhenDisabled(bool enabled) : IApplicationModelConvention
    {
        public void Apply(ApplicationModel application)
        {
            if (enabled) return;
            foreach (var c in application.Controllers.Where(c => c.ControllerType == typeof(AdminController)).ToList())
                application.Controllers.Remove(c);
        }
    }
}
