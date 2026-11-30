using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Regneraeven.Server.Auth;
using Regneraeven.Web;

// Regneræven as a website. Same app as the Windows program (Regneraeven.Web), plus:
//  - families: parents (name + password) and children (name + picture code), no e-mail addresses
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
builder.Services.AddIdentityCore<Member>(MemberSetup.Configure)
    .AddEntityFrameworkStores<AuthDb>()
    .AddSignInManager()
    .AddClaimsPrincipalFactory<MemberClaimsFactory>()
    .AddDefaultTokenProviders();
builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/konto/log-ind";
    o.AccessDeniedPath = "/"; // e.g. a child opening the family page
    o.Cookie.Name = "rr.auth";
    o.Cookie.SameSite = SameSiteMode.Lax;
    o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    o.ExpireTimeSpan = AccountController.ChildSession;
    o.SlidingExpiration = true;
});
// A deleted or changed login (new picture code, new password) stops working within a few minutes on other devices.
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(5));
// Everything needs a login, except pages marked [AllowAnonymous] (login, sign-up, health check).
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
    .AddPolicy(FamilyController.ParentPolicy, p => p.RequireClaim(RegneraevenClaims.Kind, RegneraevenClaims.Parent));
builder.Services.AddScoped<FamilyService>();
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
