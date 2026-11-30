using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Regneraeven.Server.Auth;
using Regneraeven.Web.Data;
using Xunit;

namespace Regneraeven.Server.Tests;

/// <summary>The website with a fresh SQLite file per test class.</summary>
public sealed class Site : WebApplicationFactory<Program>
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "regneraeven-tests-" + Guid.NewGuid().ToString("N"));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Regneraeven", $"Data Source={Path.Combine(_folder, "test.db")}");
        builder.UseSetting("Registration:InviteCode", "raev");
        builder.UseSetting("RateLimit:LoginAttempts", "10000");
    }

    public Browser NewBrowser() => new(CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true }));

    public T Db<T>(Func<AppDb, AuthDb, T> query)
    {
        using var scope = Services.CreateScope();
        return query(scope.ServiceProvider.GetRequiredService<AppDb>(), scope.ServiceProvider.GetRequiredService<AuthDb>());
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        SqliteConnection.ClearAllPools();
        try { Directory.Delete(_folder, recursive: true); } catch (IOException) { }
    }
}

/// <summary>One device: its own cookies.</summary>
public sealed partial class Browser(HttpClient http)
{
    public async Task<(HttpStatusCode Status, string Html, string? Location)> GetAsync(string url)
    {
        var response = await http.GetAsync(url);
        return (response.StatusCode, WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync()), response.Headers.Location?.OriginalString);
    }

    public async Task<(HttpStatusCode Status, string Html, string? Location)> PostAsync(string url, params (string Key, string Value)[] fields)
    {
        // The anti-forgery token belongs to whoever is logged in right now; the login page shows it to everyone.
        var (_, page, _) = await GetAsync("/konto/log-ind");
        var token = TokenRegex().Match(page).Groups[1].Value;
        var form = fields.Append(("__RequestVerificationToken", token)).Select(f => new KeyValuePair<string, string>(f.Item1, f.Item2));
        var response = await http.PostAsync(url, new FormUrlEncodedContent(form));
        return (response.StatusCode, WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync()), response.Headers.Location?.OriginalString);
    }

    /// <summary>Creates a family with a parent and returns the family code ("ABCD-EFGH").</summary>
    public async Task<string> CreateFamilyAsync(string parent = "Mor", string password = "hemmelig-kode")
    {
        var r = await PostAsync("/konto/opret", ("Name", parent), ("Password", password), ("InviteCode", "raev"));
        Assert.Equal(HttpStatusCode.Redirect, r.Status);
        Assert.Equal("/familie", r.Location);
        var (_, html, _) = await GetAsync("/familie");
        return FamilyCodeRegex().Match(html).Groups[1].Value;
    }

    public async Task AddChildAsync(string name, string pictures = "1,2,3,4")
    {
        var r = await PostAsync("/familie/barn", ("name", name), ("grade", "5"), ("color", "#2563eb"), ("pictures", pictures));
        Assert.Equal("/familie#boern", r.Location);
    }

    public Task<(HttpStatusCode Status, string Html, string? Location)> LoginChildAsync(string familyCode, string name, string pictures) =>
        PostAsync("/konto/log-ind", ("Mode", "barn"), ("FamilyCode", familyCode), ("Name", name), ("Pictures", pictures));

    public Task<(HttpStatusCode Status, string Html, string? Location)> LoginParentAsync(string familyCode, string name, string password) =>
        PostAsync("/konto/log-ind", ("Mode", "voksen"), ("FamilyCode", familyCode), ("Name", name), ("Password", password));

    [GeneratedRegex("name=\"rr-token\" content=\"([^\"]+)\"")]
    private static partial Regex TokenRegex();

    [GeneratedRegex("class=\"family-code\">([A-Z0-9-]+)<")]
    public static partial Regex FamilyCodeRegex();
}

public class FamilyTests : IClassFixture<Site>
{
    private readonly Site _site;
    public FamilyTests(Site site) => _site = site;

    [Fact]
    public async Task Child_logs_in_with_family_code_name_and_pictures()
    {
        var parent = _site.NewBrowser();
        var code = await parent.CreateFamilyAsync();
        Assert.Matches("^[A-Z0-9]{4}-[A-Z0-9]{4}$", code);
        await parent.AddChildAsync("Ida");

        var tablet = _site.NewBrowser();
        var login = await tablet.LoginChildAsync(code.ToLowerInvariant(), " ida ", "1,2,3,4");
        Assert.Equal(HttpStatusCode.Redirect, login.Status);
        Assert.Equal("/", login.Location);

        var home = await tablet.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, home.Status);
        Assert.Contains("Ida", home.Html);
        Assert.DoesNotContain("Skift person", home.Html);
        Assert.DoesNotContain("👪 Familie", home.Html);
    }

    [Fact]
    public async Task Wrong_pictures_unknown_name_and_unknown_family_give_the_same_answer()
    {
        var parent = _site.NewBrowser();
        var code = await parent.CreateFamilyAsync();
        await parent.AddChildAsync("Bo", "5,6,7,8");
        var tablet = _site.NewBrowser();

        foreach (var (family, name, pictures) in new[] { (code, "Bo", "5,6,7,9"), (code, "Ukendt", "5,6,7,8"), ("ZZZZ-ZZZZ", "Bo", "5,6,7,8") })
        {
            var r = await tablet.LoginChildAsync(family, name, pictures);
            Assert.Equal(HttpStatusCode.OK, r.Status);
            Assert.Contains("Forkert familiekode, navn eller kode.", r.Html);
        }
        Assert.Equal(HttpStatusCode.Redirect, (await tablet.LoginChildAsync(code, "Bo", "5,6,7,8")).Status);
    }

    [Fact]
    public async Task A_child_is_locked_out_after_six_wrong_tries_until_a_parent_gives_a_new_code()
    {
        var parent = _site.NewBrowser();
        var code = await parent.CreateFamilyAsync();
        await parent.AddChildAsync("Liv", "0,1,2,3");
        var tablet = _site.NewBrowser();
        for (var i = 0; i < 6; i++) await tablet.LoginChildAsync(code, "Liv", "3,2,1,0");

        var locked = await tablet.LoginChildAsync(code, "Liv", "0,1,2,3");
        Assert.Contains("For mange forkerte forsøg", locked.Html);

        var childId = _site.Db((_, auth) => auth.Users.Single(u => u.DisplayName == "Liv" && u.Kind == MemberKind.Child).Id);
        await parent.PostAsync($"/familie/barn/{childId}/kode", ("pictures", "9,9,8,8"));
        Assert.Equal(HttpStatusCode.Redirect, (await tablet.LoginChildAsync(code, "Liv", "9,9,8,8")).Status);
    }

    [Fact]
    public async Task A_child_cannot_use_parent_pages_or_switch_to_a_sibling()
    {
        var parent = _site.NewBrowser();
        var code = await parent.CreateFamilyAsync();
        await parent.AddChildAsync("Alma", "1,1,2,2");
        await parent.AddChildAsync("Carl", "3,3,4,4");
        var carlId = _site.Db((app, _) => app.Profiles.Single(p => p.Name == "Carl").Id);
        var almaId = _site.Db((app, _) => app.Profiles.Single(p => p.Name == "Alma").Id);

        var tablet = _site.NewBrowser();
        await tablet.LoginChildAsync(code, "Alma", "1,1,2,2");

        var family = await tablet.GetAsync("/familie");
        Assert.Equal(HttpStatusCode.Redirect, family.Status);
        Assert.DoesNotContain("/konto/log-ind", family.Location);

        await tablet.PostAsync($"/profiler/{carlId}/vaelg");
        Assert.Contains("Alma", (await tablet.GetAsync("/")).Html);

        await tablet.PostAsync("/profiler/dage/beloenninger", ("reward7", "Ny cykel"));
        await tablet.PostAsync("/profiler/rediger", ("Color", "#2563eb"), ("Grade", "6"), ("Name", "Hacker"));
        var alma = _site.Db((app, _) => app.Profiles.Single(p => p.Id == almaId));
        Assert.Null(alma.StreakRewards);
        Assert.Equal(5, alma.Grade);
        Assert.Equal("Alma", alma.Name);
        Assert.Equal("#2563eb", alma.Color); // the child may choose its own colour

        Assert.Equal(HttpStatusCode.Redirect, (await tablet.PostAsync("/familie/barn", ("name", "Snyd"), ("grade", "5"), ("pictures", "1,2,3,4"))).Status);
        Assert.False(_site.Db((_, auth) => auth.Users.Any(u => u.DisplayName == "Snyd")));
    }

    [Fact]
    public async Task Families_cannot_see_or_change_each_other()
    {
        var a = _site.NewBrowser();
        await a.CreateFamilyAsync("Anna");
        await a.AddChildAsync("Ella");
        var ella = _site.Db((app, _) => app.Profiles.Single(p => p.Name == "Ella"));

        var b = _site.NewBrowser();
        await b.CreateFamilyAsync("Bent");
        await b.PostAsync($"/profiler/{ella.Id}/vaelg");
        Assert.Equal("/profiler", (await b.GetAsync("/")).Location);
        Assert.DoesNotContain("Ella", (await b.GetAsync("/profiler")).Html);

        var r = await b.PostAsync($"/familie/barn/{ella.MemberId}/slet", ("confirmName", "Ella"));
        Assert.Equal("/familie#boern", r.Location);
        Assert.True(_site.Db((app, _) => app.Profiles.Any(p => p.Id == ella.Id)));
        await b.PostAsync($"/familie/barn/{ella.MemberId}/kode", ("pictures", "1,2,3,5"));
        await b.PostAsync($"/familie/barn/{ella.MemberId}/navn", ("name", "Overtaget"));
        Assert.Equal("Ella", _site.Db((app, _) => app.Profiles.Single(p => p.Id == ella.Id).Name));
    }

    [Fact]
    public async Task A_second_adult_joins_with_a_one_time_code()
    {
        var mor = _site.NewBrowser();
        var code = await mor.CreateFamilyAsync("Mette");
        await mor.PostAsync("/familie/voksen-kode");
        var page = (await mor.GetAsync("/familie")).Html;
        var join = Regex.Match(page, "Koden til den anden voksne er <span class=\"family-code\">([A-Z0-9-]+)<").Groups[1].Value;
        Assert.Equal(12, join.Length);

        var far = _site.NewBrowser();
        var r = await far.PostAsync("/konto/deltag", ("JoinCode", join), ("Name", "Far"), ("Password", "far-er-sej-123"));
        Assert.Equal("/familie", r.Location);
        Assert.Contains("Mette", (await far.GetAsync("/familie")).Html);

        var again = await _site.NewBrowser().PostAsync("/konto/deltag", ("JoinCode", join), ("Name", "Fremmed"), ("Password", "fremmed-1234"));
        Assert.Contains("Koden er forkert eller udløbet", again.Html);

        var later = _site.NewBrowser();
        Assert.Equal("/profiler", (await later.LoginParentAsync(code, "far", "far-er-sej-123")).Location);
    }

    [Fact]
    public async Task Names_are_unique_within_a_family_but_not_across_families()
    {
        var a = _site.NewBrowser();
        await a.CreateFamilyAsync("Hans");
        await a.AddChildAsync("Noah");
        await a.PostAsync("/familie/barn", ("name", "noah"), ("grade", "5"), ("pictures", "1,2,3,4"));
        Assert.Contains("Det navn er allerede brugt i familien.", (await a.GetAsync("/familie")).Html);

        var b = _site.NewBrowser();
        await b.CreateFamilyAsync("Hans");
        await b.AddChildAsync("Noah");
        Assert.Equal(2, _site.Db((app, _) => app.Profiles.Count(p => p.Name == "Noah")));
    }

    [Fact]
    public async Task Short_passwords_wrong_invite_codes_and_simple_picture_codes_are_refused()
    {
        var b = _site.NewBrowser();
        Assert.Contains("mindst 10 tegn", (await b.PostAsync("/konto/opret", ("Name", "Kim"), ("Password", "kort"), ("InviteCode", "raev"))).Html);
        Assert.Contains("Invitationskoden er forkert", (await b.PostAsync("/konto/opret", ("Name", "Kim"), ("Password", "lang-nok-kode"), ("InviteCode", "nej"))).Html);

        await b.CreateFamilyAsync("Kim");
        await b.PostAsync("/familie/barn", ("name", "Sif"), ("grade", "5"), ("pictures", "2,2,2,2"));
        Assert.Contains("samme billede fire gange", (await b.GetAsync("/familie")).Html);
        await b.PostAsync("/familie/barn", ("name", "Sif"), ("grade", "5"), ("pictures", "1,2,3"));
        Assert.Contains("Vælg 4 billeder", (await b.GetAsync("/familie")).Html);
        Assert.False(_site.Db((app, _) => app.Profiles.Any(p => p.Name == "Sif")));
    }

    [Fact]
    public async Task Deleting_the_family_removes_every_login_and_profile()
    {
        var b = _site.NewBrowser();
        var code = await b.CreateFamilyAsync("Gry");
        await b.AddChildAsync("Vigga");
        var familyId = _site.Db((_, auth) => auth.Families.Single(f => f.Code == code.Replace("-", "")).Id);
        var child = _site.NewBrowser();
        await child.LoginChildAsync(code, "Vigga", "1,2,3,4");

        var wrong = await b.PostAsync("/familie/slet", ("confirmCode", "forkert"));
        Assert.Equal("/familie#slet", wrong.Location);

        var r = await b.PostAsync("/familie/slet", ("confirmCode", code));
        Assert.StartsWith("/konto/log-ind", r.Location);
        Assert.False(_site.Db((app, auth) => auth.Users.Any(u => u.FamilyId == familyId) || app.Profiles.Any(p => p.FamilyId == familyId)));
        Assert.Equal(HttpStatusCode.Redirect, (await b.GetAsync("/familie")).Status);
        Assert.Equal(HttpStatusCode.OK, (await child.LoginChildAsync(code, "Vigga", "1,2,3,4")).Status); // shows the error again
    }

    [Fact]
    public async Task Pages_need_a_login_except_login_signup_and_health()
    {
        var anon = _site.NewBrowser();
        Assert.StartsWith("http://localhost/konto/log-ind", (await anon.GetAsync("/")).Location);
        Assert.StartsWith("http://localhost/konto/log-ind", (await anon.GetAsync("/opgaver")).Location);
        Assert.Equal(HttpStatusCode.OK, (await anon.GetAsync("/konto/log-ind")).Status);
        Assert.Equal(HttpStatusCode.OK, (await anon.GetAsync("/konto/opret")).Status);
        Assert.Equal(HttpStatusCode.OK, (await anon.GetAsync("/healthz")).Status);
    }
}

public class CodeTests
{
    [Theory]
    [InlineData("3,7,11,2", new[] { 3, 7, 11, 2 })]
    [InlineData(" 0, 15 ,0,1", new[] { 0, 15, 0, 1 })]
    public void Picture_codes_parse(string input, int[] expected) => Assert.Equal(expected, PicturePassword.Parse(input));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1,2,3")]
    [InlineData("1,2,3,4,5")]
    [InlineData("1,2,3,16")]
    [InlineData("1,2,3,-1")]
    [InlineData("a,b,c,d")]
    public void Bad_picture_codes_are_refused(string? input) => Assert.Null(PicturePassword.Parse(input));

    [Fact]
    public void Codes_are_easy_to_type()
    {
        var code = Codes.New(Codes.FamilyCodeLength);
        Assert.Matches("^[A-HJKMNP-Z2-9]{8}$", code);
        Assert.Equal(code, Codes.Normalize(Codes.Pretty(code).ToLowerInvariant()));
        Assert.Equal(Codes.Hash("abcd-efgh"), Codes.Hash("ABCDEFGH"));
    }
}
