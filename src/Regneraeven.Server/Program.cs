using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Regneraeven.Server.Admin;
using Regneraeven.Server.Auth;
using Regneraeven.Web;

// Regneræven as a website. Same app as the Windows program (Regneraeven.Web), plus:
//  - families without e-mail addresses: parents log in with password + authenticator app (or a passkey),
//    children with a picture code on a device a parent has approved
//  - one SQLite file, copied continuously to Azure Blob Storage by Litestream (see Dockerfile and litestream.yml)
//  - settings for Azure Container Apps (HTTPS proxy, health check, keys that survive restarts)

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Regneraeven");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException("Mangler forbindelsesstrengen ConnectionStrings:Regneraeven, fx \"Data Source=/data/regneraeven.db\".");
var dataFolder = Path.GetDirectoryName(Path.GetFullPath(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder(connectionString).DataSource));
if (!string.IsNullOrEmpty(dataFolder)) Directory.CreateDirectory(dataFolder);

// Both contexts share the file; the app data uses the SQLite migrations in Regneraeven.Web (same as the Windows program).
builder.Services.AddDbContext<AuthDb>(o => o.UseSqlite(connectionString, sql => sql.MigrationsHistoryTable(AuthDb.HistoryTable)));
builder.Services.AddIdentityCore<Member>(o =>
    {
        MemberSetup.Configure(o);
        o.Tokens.AuthenticatorIssuer = Authenticator.Issuer;
    })
    .AddEntityFrameworkStores<AuthDb>()
    .AddSignInManager()
    .AddClaimsPrincipalFactory<MemberClaimsFactory>()
    .AddDefaultTokenProviders();
builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
builder.Services.ConfigureApplicationCookie(LoginCookie.Configure);
builder.Services.ConfigureExternalCookie(o => o.Cookie.Name = "rr.ext");
builder.Services.Configure<CookieAuthenticationOptions>(IdentityConstants.TwoFactorUserIdScheme, o =>
{
    // "Password OK, now the code": only valid for a few minutes.
    o.Cookie.Name = "rr.2fa";
    o.ExpireTimeSpan = TimeSpan.FromMinutes(5);
});
// A deleted or changed login (new picture code, new password, removed device) stops working within a few minutes.
builder.Services.Configure<SecurityStampValidatorOptions>(LoginCookie.KeepLoginClaims);
// Everything needs a login, except pages marked [AllowAnonymous] (login, sign-up, health check).
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
    .AddPolicy(FamilyController.AdultPolicy, p => p.RequireClaim(RegneraevenClaims.Kind, RegneraevenClaims.Parent))
    .AddPolicy(FamilyController.ParentPolicy, p => p
        .RequireClaim(RegneraevenClaims.Kind, RegneraevenClaims.Parent)
        .RequireClaim(SecurityClaims.AuthMethod, SecurityClaims.Mfa));
// A parent who hasn't set up the authenticator app yet can only reach the setup page.
builder.Services.Configure<Microsoft.AspNetCore.Mvc.MvcOptions>(o => o.Filters.Add<RequireParentMfaFilter>());
// The admin area: Microsoft Entra ID, only when Admin:TenantId and Admin:ClientId are set.
builder.AddAdmin();
builder.Services.AddScoped<FamilyService>();
builder.Services.AddScoped<DeviceService>();
builder.Services.AddLoginRateLimit(builder.Configuration);

// Keys for login cookies are kept in the database – otherwise everyone is logged out when the container restarts.
builder.Services.AddDataProtection().PersistKeysToDbContext<AuthDb>().SetApplicationName("Regneraeven");

// Container Apps terminates HTTPS in front of the app and adds the caller's address to X-Forwarded-For.
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownIPNetworks.Clear();
    o.KnownProxies.Clear();
});

builder.Services.AddHealthChecks();
builder.Services.AddRegneraeven(new RegneraevenOptions
{
    ConfigureDatabase = o => o.UseSqlite(connectionString),
    ProfilesPerAccount = true,
    LogoutPath = "/konto/log-ud",
    FamilyPath = "/familie",
    ParentModePath = "/konto/voksen",
    PrivacyPath = PrivacyController.Path,
});

var app = builder.Build();
app.UseForwardedHeaders();
if (!app.Environment.IsDevelopment()) app.UseHsts();

using (var scope = app.Services.CreateScope())
{
    var auth = scope.ServiceProvider.GetRequiredService<AuthDb>();
    // Litestream needs write-ahead logging (the setting is stored in the file).
    await auth.Database.OpenConnectionAsync();
    await auth.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;");
    await auth.Database.CloseConnectionAsync();
    await auth.Database.MigrateAsync();
}

app.UseRateLimiter();
app.UseRegneraeven();
app.MapHealthChecks("/healthz").AllowAnonymous();
app.Run();

public partial class Program;
