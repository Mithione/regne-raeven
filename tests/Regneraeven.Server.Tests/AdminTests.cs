using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Regneraeven.Server.Admin;
using Regneraeven.Server.Auth;
using Xunit;

namespace Regneraeven.Server.Tests;

/// <summary>
/// Stands in for Microsoft Entra ID in tests: the request header says which app roles the signed-in administrator has.
/// Everything after the sign-in (the policy, the pages, the codes) is the real thing.
/// </summary>
public sealed class TestAdminAuth(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "TestAdmin";
    public const string Header = "X-Test-Admin-Roles";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(Header, out var roles)) return Task.FromResult(AuthenticateResult.NoResult());
        var identity = new ClaimsIdentity(SchemeName, "name", "roles");
        identity.AddClaim(new Claim("name", "Test Admin"));
        identity.AddClaim(new Claim("preferred_username", "admin@example.test"));
        identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, "admin-oid"));
        foreach (var role in roles.ToString().Split(',', StringSplitOptions.RemoveEmptyEntries)) identity.AddClaim(new Claim("roles", role));
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
    }
}

/// <summary>The website with the admin area turned on (fake Entra settings, test sign-in).</summary>
public sealed class AdminSite : Site
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("Admin:TenantId", "00000000-0000-0000-0000-000000000001");
        builder.UseSetting("Admin:ClientId", "00000000-0000-0000-0000-000000000002");
        builder.ConfigureTestServices(services =>
        {
            services.AddAuthentication().AddScheme<AuthenticationSchemeOptions, TestAdminAuth>(TestAdminAuth.SchemeName, _ => { });
            services.PostConfigure<AuthorizationOptions>(o => o.AddPolicy(AdminSetup.Policy, p => p
                .AddAuthenticationSchemes(TestAdminAuth.SchemeName).RequireAuthenticatedUser().RequireRole(AdminSetup.Role)));
        });
    }
}

public class AdminTests(AdminSite site) : IClassFixture<AdminSite>
{
    private static string NewCode(string html, string label) =>
        Regex.Match(html, label + "[^:]*: ([A-Z0-9-]{12})").Groups[1].Value;

    [Fact]
    public async Task Only_administrators_with_the_Admin_role_get_in()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await site.NewBrowser().GetAsync("/admin")).Status);
        Assert.Equal(HttpStatusCode.Forbidden, (await site.NewBrowser().AsAdmin("Reader").GetAsync("/admin")).Status);

        // A parent logged in with both factors is still not an administrator.
        var mor = await site.NewFamilyAsync();
        Assert.Equal(HttpStatusCode.Unauthorized, (await mor.Browser.GetAsync("/admin")).Status);

        var admin = await site.NewBrowser().AsAdmin().GetAsync("/admin");
        Assert.Equal(HttpStatusCode.OK, admin.Status);
        Assert.Contains("Test Admin", admin.Html);
    }

    [Fact]
    public async Task The_overview_shows_families_but_not_the_childrens_names()
    {
        var mor = await site.NewFamilyAsync("Synlig");
        await mor.Browser.AddChildAsync("Hemmelig");
        var page = await site.NewBrowser().AsAdmin().GetAsync("/admin");
        Assert.Contains(mor.FamilyCode, page.Html);
        Assert.Contains("Synlig", page.Html);
        Assert.DoesNotContain("Hemmelig", page.Html);
    }

    [Fact]
    public async Task An_invitation_works_once()
    {
        var admin = site.NewBrowser().AsAdmin();
        Assert.Equal("/admin#invitationer", (await admin.PostAsync("/admin/invitation", ("note", "Familien Test"))).Location);
        var page = await admin.GetAsync("/admin");
        var code = NewCode(page.Html, "Invitationskode");
        Assert.Equal(12, code.Length);

        var family = site.NewBrowser();
        Assert.Equal("/konto/sikkerhed", (await family.PostAsync("/konto/opret", ("Name", "Inviteret"), ("Password", "lang-nok-kode"), ("InviteCode", code.ToLowerInvariant()))).Location);

        var again = await site.NewBrowser().PostAsync("/konto/opret", ("Name", "Snylter"), ("Password", "lang-nok-kode"), ("InviteCode", code));
        Assert.Contains("Invitationskoden er forkert eller udløbet", again.Html);
        Assert.DoesNotContain("Familien Test", (await admin.GetAsync("/admin")).Html); // no longer an open invitation
    }

    [Fact]
    public async Task A_reset_code_lets_an_adult_choose_a_new_password_and_set_up_a_new_app()
    {
        var mor = await site.NewFamilyAsync("Glemsom", "gammel-kode-123");
        var memberId = site.MemberId(mor.FamilyCode, "Glemsom");
        var admin = site.NewBrowser().AsAdmin();
        await admin.PostAsync($"/admin/nulstil/{memberId}");
        var code = NewCode((await admin.GetAsync("/admin")).Html, "Nulstillingskode til Glemsom");
        Assert.Equal(12, code.Length);

        // The code only works for the adult it was made for.
        var other = await site.NewFamilyAsync("Anden");
        Assert.Contains("passer ikke", (await site.NewBrowser().PostAsync("/konto/nulstil",
            ("FamilyCode", other.FamilyCode), ("Name", "Anden"), ("ResetCode", code), ("Password", "ny-kode-12345"))).Html);

        var b = site.NewBrowser();
        var reset = await b.PostAsync("/konto/nulstil", ("FamilyCode", mor.FamilyCode), ("Name", "glemsom"), ("ResetCode", code), ("Password", "ny-kode-12345"));
        Assert.Equal("/konto/sikkerhed", reset.Location);
        await b.SetUpAuthenticatorAsync();
        Assert.Equal(HttpStatusCode.OK, (await b.GetAsync("/familie")).Status);

        Assert.Contains("Forkert familiekode", (await site.NewBrowser().LoginParentAsync(mor.FamilyCode, "Glemsom", "gammel-kode-123", mor.AuthenticatorKey)).Html);
        Assert.Contains("Forkert kode", (await site.NewBrowser().LoginParentAsync(mor.FamilyCode, "Glemsom", "ny-kode-12345", mor.AuthenticatorKey)).Html);
        Assert.Contains("passer ikke", (await site.NewBrowser().PostAsync("/konto/nulstil",
            ("FamilyCode", mor.FamilyCode), ("Name", "Glemsom"), ("ResetCode", code), ("Password", "tredje-kode-123"))).Html);
    }

    [Fact]
    public async Task Reset_codes_can_only_be_made_for_adults()
    {
        var mor = await site.NewFamilyAsync();
        await mor.Browser.AddChildAsync("Barnet");
        var admin = site.NewBrowser().AsAdmin();
        Assert.Equal("/admin#familier", (await admin.PostAsync($"/admin/nulstil/{site.MemberId(mor.FamilyCode, "Barnet")}")).Location);
        Assert.Contains("Den voksne findes ikke", (await admin.GetAsync("/admin")).Html);
    }

    [Fact]
    public async Task An_administrator_can_delete_a_family()
    {
        var mor = await site.NewFamilyAsync("Slettes");
        await mor.Browser.AddChildAsync("Væk");
        var familyId = site.Db((_, auth) => auth.Families.Single(f => f.Code == Codes.Normalize(mor.FamilyCode)).Id);
        var admin = site.NewBrowser().AsAdmin();

        await admin.PostAsync($"/admin/familie/{familyId}/slet", ("confirmCode", "forkert"));
        Assert.Contains("Skriv familiekoden", (await admin.GetAsync("/admin")).Html);
        Assert.True(site.Db((_, auth) => auth.Families.Any(f => f.Id == familyId)));

        await admin.PostAsync($"/admin/familie/{familyId}/slet", ("confirmCode", mor.FamilyCode));
        Assert.False(site.Db((app, auth) => auth.Families.Any(f => f.Id == familyId) || auth.Users.Any(u => u.FamilyId == familyId) || app.Profiles.Any(p => p.FamilyId == familyId)));
    }
}

public class AdminDisabledTests(Site site) : IClassFixture<Site>
{
    [Fact]
    public async Task Without_configuration_the_admin_area_does_not_exist()
    {
        var mor = await site.NewFamilyAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await mor.Browser.GetAsync("/admin")).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await mor.Browser.GetAsync("/admin/ingen-adgang")).Status);
    }
}

/// <summary>The real Entra ID setup (no test sign-in): an anonymous visit to /admin is sent to Microsoft's login page.</summary>
public sealed class EntraSite : Site
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("Admin:TenantId", "11111111-1111-1111-1111-111111111111");
        builder.UseSetting("Admin:ClientId", "22222222-2222-2222-2222-222222222222");
        // Entra's metadata document, so the test needs no network.
        builder.ConfigureTestServices(services => services.PostConfigure<Microsoft.AspNetCore.Authentication.OpenIdConnect.OpenIdConnectOptions>(AdminSetup.EntraScheme, o =>
        {
            o.Configuration = new Microsoft.IdentityModel.Protocols.OpenIdConnect.OpenIdConnectConfiguration
            {
                AuthorizationEndpoint = "https://login.microsoftonline.com/11111111-1111-1111-1111-111111111111/oauth2/v2.0/authorize",
                Issuer = "https://login.microsoftonline.com/11111111-1111-1111-1111-111111111111/v2.0",
            };
            o.ConfigurationManager = new Microsoft.IdentityModel.Protocols.StaticConfigurationManager<Microsoft.IdentityModel.Protocols.OpenIdConnect.OpenIdConnectConfiguration>(o.Configuration);
        }));
    }
}

public class EntraTests(EntraSite site) : IClassFixture<EntraSite>
{
    [Fact]
    public async Task Admin_pages_send_you_to_Entra_ID_without_any_secret()
    {
        var r = await site.NewBrowser().GetAsync("/admin");
        Assert.Equal(HttpStatusCode.Redirect, r.Status);
        Assert.StartsWith("https://login.microsoftonline.com/11111111-1111-1111-1111-111111111111/oauth2/v2.0/authorize?", r.Location);
        var query = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(new Uri(r.Location!).Query);
        Assert.Equal("22222222-2222-2222-2222-222222222222", query["client_id"]);
        Assert.Equal("id_token", query["response_type"]);
        Assert.Equal("form_post", query["response_mode"]);
        Assert.Equal("http://localhost/admin/signin-oidc", query["redirect_uri"]);
        Assert.Equal("openid profile", query["scope"]);
    }
}
