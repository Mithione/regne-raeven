using System.Globalization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Regneraeven.Web.Data;
using Regneraeven.Web.Services;

namespace Regneraeven.Web;

public sealed class RegneraevenOptions
{
    /// <summary>Chooses the database: SQLite for the Windows program, SQL Server for the website.</summary>
    public required Action<DbContextOptionsBuilder> ConfigureDatabase { get; init; }

    /// <summary>
    /// Website mode: every profile belongs to the logged-in user's family (<see cref="RegneraevenClaims.Family"/>).
    /// Parents see their family's children; a child only sees its own profile. Off in the Windows program.
    /// </summary>
    public bool ProfilesPerAccount { get; init; }

    /// <summary>When set, the menu shows a "Log ud" button that posts here.</summary>
    public string? LogoutPath { get; init; }

    /// <summary>
    /// Website mode: children (and their logins) are created, renamed and deleted on this page of the host,
    /// not on the profile pages. The menu links to it for parents.
    /// </summary>
    public string? FamilyPath { get; init; }

    /// <summary>Website mode: a logged-in child's menu shows a "For voksne" button that posts here (the adult then logs in).</summary>
    public string? ParentModePath { get; init; }

    /// <summary>Website mode: the menu links to the privacy policy here (also before logging in).</summary>
    public string? PrivacyPath { get; init; }

    /// <summary>The Windows program: a SQLite file on this computer.</summary>
    public static RegneraevenOptions Sqlite(string databasePath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);
        return new RegneraevenOptions { ConfigureDatabase = o => o.UseSqlite($"Data Source={databasePath}") };
    }
}

/// <summary>Claims the website puts on the logged-in user (the Windows program has no login).</summary>
public static class RegneraevenClaims
{
    /// <summary>The family id.</summary>
    public const string Family = "rr:family";
    /// <summary><see cref="Parent"/> or <see cref="Child"/>.</summary>
    public const string Kind = "rr:kind";
    public const string Parent = "parent";
    public const string Child = "child";
}

/// <summary>
/// Plugs Regneræven into any ASP.NET Core host. The Windows program uses it today;
/// a website later only needs its own host project (plus login) that calls the same two methods.
/// </summary>
public static class RegneraevenApp
{
    public static IServiceCollection AddRegneraeven(this IServiceCollection services, RegneraevenOptions options)
    {
        services.AddSingleton(options);
        services.AddDbContext<AppDb>(options.ConfigureDatabase);
        services.AddHttpContextAccessor();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<CurrentProfile>();
        services.AddScoped<GameService>();
        services.AddScoped<TaskSetService>();
        services.AddScoped<RequireProfileFilter>();
        services.AddScoped<ParentOnlyFilter>();

        services.AddAntiforgery(o =>
        {
            o.HeaderName = "RequestVerificationToken";
            o.Cookie.Name = "rr.af";
        });
        // One-time messages ("Gemt!") between two pages.
        services.Configure<Microsoft.AspNetCore.Mvc.CookieTempDataProviderOptions>(o => o.Cookie.Name = "rr.msg");
        services.AddControllersWithViews(o =>
            {
                o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
                o.Filters.AddService<RequireProfileFilter>();
                o.Filters.AddService<ParentOnlyFilter>();
                o.Filters.Add<UserFacingExceptionFilter>();
            })
            .AddApplicationPart(typeof(RegneraevenApp).Assembly);
        return services;
    }

    /// <summary>Creates/updates the database and maps the pages. Call after any host-specific middleware (login etc.).</summary>
    public static WebApplication UseRegneraeven(this WebApplication app)
    {
        var da = CultureInfo.GetCultureInfo("da-DK");
        CultureInfo.DefaultThreadCurrentCulture = da;
        CultureInfo.DefaultThreadCurrentUICulture = da;

        using (var scope = app.Services.CreateScope())
            scope.ServiceProvider.GetRequiredService<AppDb>().Database.Migrate();

        if (!app.Environment.IsDevelopment()) app.UseExceptionHandler("/fejl");
        app.UseStaticFiles();
        app.UseRouting();
        if (app.Services.GetRequiredService<RegneraevenOptions>().ProfilesPerAccount)
        {
            app.UseAuthentication();
            app.UseAuthorization();
        }
        app.MapControllers();
        return app;
    }
}
