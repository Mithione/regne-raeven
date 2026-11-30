using System.Net;
using System.Text.RegularExpressions;
using Regneraeven.Server.Auth;
using Xunit;

namespace Regneraeven.Server.Tests;

public class FamilyTests(Site site) : IClassFixture<Site>
{
    [Fact]
    public async Task A_child_logs_in_on_an_approved_device_with_its_picture_code()
    {
        var mor = await site.NewFamilyAsync();
        Assert.Matches("^[A-Z0-9]{4}-[A-Z0-9]{4}$", mor.FamilyCode);
        await mor.Browser.AddChildAsync("Ida");

        var tablet = await site.NewApprovedDeviceAsync(mor, "Køkken-iPad");
        var page = await tablet.GetAsync("/konto/log-ind");
        Assert.Contains("Hvem er du?", page.Html);
        Assert.Contains("<b>Ida</b>", page.Html);
        Assert.Contains("Køkken-iPad", page.Html);

        var login = await tablet.LoginChildAsync(site.MemberId(mor.FamilyCode, "Ida"), "1,2,3,4");
        Assert.Equal("/", login.Location);
        var home = await tablet.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, home.Status);
        Assert.Contains("Ida", home.Html);
        Assert.Contains("For voksne", home.Html);
        Assert.DoesNotContain("Skift person", home.Html);
        Assert.DoesNotContain("👪 Familie", home.Html);
    }

    [Fact]
    public async Task A_child_cannot_log_in_on_a_device_that_is_not_approved()
    {
        var mor = await site.NewFamilyAsync();
        await mor.Browser.AddChildAsync("Bo", "5,6,7,8");
        var stranger = site.NewBrowser();

        Assert.DoesNotContain("<b>Bo</b>", (await stranger.GetAsync("/konto/log-ind")).Html);
        var r = await stranger.LoginChildAsync(site.MemberId(mor.FamilyCode, "Bo"), "5,6,7,8");
        Assert.Equal(HttpStatusCode.OK, r.Status);
        Assert.Contains("ikke godkendt til børn", r.Html);
        Assert.Equal(HttpStatusCode.Redirect, (await stranger.GetAsync("/")).Status);
    }

    [Fact]
    public async Task A_device_only_works_for_its_own_family()
    {
        var a = await site.NewFamilyAsync("Anna");
        var b = await site.NewFamilyAsync("Bent");
        await b.Browser.AddChildAsync("Ulla");
        var tabletA = await site.NewApprovedDeviceAsync(a);

        var r = await tabletA.LoginChildAsync(site.MemberId(b.FamilyCode, "Ulla"), "1,2,3,4");
        Assert.Contains("Tryk på dit navn", r.Html);
    }

    [Fact]
    public async Task A_stolen_child_session_does_not_work_without_the_device_cookie()
    {
        var mor = await site.NewFamilyAsync();
        await mor.Browser.AddChildAsync("Tim");
        var tablet = await site.NewApprovedDeviceAsync(mor);
        await tablet.LoginChildAsync(site.MemberId(mor.FamilyCode, "Tim"), "1,2,3,4");

        var stolen = new CookieContainer();
        foreach (Cookie c in tablet.Cookies.GetCookies(new Uri("http://localhost")))
            if (c.Name != DeviceService.CookieName) stolen.Add(new Cookie(c.Name, c.Value, "/", "localhost"));
        var thief = site.NewBrowser(stolen);
        Assert.Equal(HttpStatusCode.Redirect, (await thief.GetAsync("/")).Status);

        Assert.Equal(HttpStatusCode.OK, (await tablet.GetAsync("/")).Status); // the real tablet still works
    }

    [Fact]
    public async Task Removing_a_device_stops_children_logging_in_on_it()
    {
        var mor = await site.NewFamilyAsync();
        await mor.Browser.AddChildAsync("Asta");
        var tablet = await site.NewApprovedDeviceAsync(mor, "Gammel iPad");
        var deviceId = site.Db((_, auth) => auth.TrustedDevices.Single(d => d.Name == "Gammel iPad").Id);
        var stampBefore = site.Db((_, auth) => auth.Users.Single(u => u.DisplayName == "Asta").SecurityStamp);

        Assert.Equal("/familie#enheder", (await mor.Browser.PostAsync($"/familie/enhed/{deviceId}/fjern")).Location);

        Assert.Contains("ikke godkendt til børn", (await tablet.LoginChildAsync(site.MemberId(mor.FamilyCode, "Asta"), "1,2,3,4")).Html);
        // Sessions already open on the device end at the next security check.
        Assert.NotEqual(stampBefore, site.Db((_, auth) => auth.Users.Single(u => u.DisplayName == "Asta").SecurityStamp));
    }

    [Fact]
    public async Task A_child_is_locked_out_after_six_wrong_tries_until_a_parent_gives_a_new_code()
    {
        var mor = await site.NewFamilyAsync();
        await mor.Browser.AddChildAsync("Liv", "0,1,2,3");
        var tablet = await site.NewApprovedDeviceAsync(mor);
        var liv = site.MemberId(mor.FamilyCode, "Liv");
        Assert.Contains("ikke de rigtige billeder", (await tablet.LoginChildAsync(liv, "3,2,1,0")).Html);
        for (var i = 0; i < 5; i++) await tablet.LoginChildAsync(liv, "3,2,1,0");

        Assert.Contains("For mange forkerte forsøg", (await tablet.LoginChildAsync(liv, "0,1,2,3")).Html);

        await mor.Browser.PostAsync($"/familie/barn/{liv}/kode", ("pictures", "9,9,8,8"));
        Assert.Equal("/", (await tablet.LoginChildAsync(liv, "9,9,8,8")).Location);
    }

    [Fact]
    public async Task A_child_cannot_use_parent_pages_or_switch_to_a_sibling()
    {
        var mor = await site.NewFamilyAsync();
        await mor.Browser.AddChildAsync("Alma", "1,1,2,2");
        await mor.Browser.AddChildAsync("Carl", "3,3,4,4");
        var carlId = site.Db((app, _) => app.Profiles.Single(p => p.Name == "Carl").Id);
        var almaId = site.Db((app, _) => app.Profiles.Single(p => p.Name == "Alma").Id);
        var tablet = await site.NewApprovedDeviceAsync(mor);
        await tablet.LoginChildAsync(site.MemberId(mor.FamilyCode, "Alma"), "1,1,2,2");

        var family = await tablet.GetAsync("/familie");
        Assert.Equal(HttpStatusCode.Redirect, family.Status);
        Assert.DoesNotContain("/konto/log-ind", family.Location);
        Assert.Equal(HttpStatusCode.Redirect, (await tablet.GetAsync("/konto/sikkerhed")).Status);

        await tablet.PostAsync($"/profiler/{carlId}/vaelg");
        Assert.Contains("Alma", (await tablet.GetAsync("/")).Html);

        await tablet.PostAsync("/profiler/dage/beloenninger", ("reward7", "Ny cykel"));
        await tablet.PostAsync("/profiler/rediger", ("Color", "#2563eb"), ("Grade", "6"), ("Name", "Hacker"));
        var alma = site.Db((app, _) => app.Profiles.Single(p => p.Id == almaId));
        Assert.Null(alma.StreakRewards);
        Assert.Equal(5, alma.Grade);
        Assert.Equal("Alma", alma.Name);
        Assert.Equal("#2563eb", alma.Color); // the child may choose its own colour

        await tablet.PostAsync("/familie/barn", ("name", "Snyd"), ("grade", "5"), ("pictures", "1,2,3,4"));
        await tablet.PostAsync("/familie/enhed", ("name", "Min egen"));
        Assert.False(site.Db((_, auth) => auth.Users.Any(u => u.DisplayName == "Snyd") || auth.TrustedDevices.Any(d => d.Name == "Min egen")));
    }

    [Fact]
    public async Task Parent_mode_logs_the_child_out_and_needs_the_full_adult_login()
    {
        var mor = await site.NewFamilyAsync();
        await mor.Browser.AddChildAsync("Ebbe");
        var tablet = await site.NewApprovedDeviceAsync(mor);
        await tablet.LoginChildAsync(site.MemberId(mor.FamilyCode, "Ebbe"), "1,2,3,4");

        Assert.Equal("/konto/log-ind?mode=voksen", (await tablet.PostAsync("/konto/voksen")).Location);
        Assert.Equal(HttpStatusCode.Redirect, (await tablet.GetAsync("/")).Status);

        await tablet.LoginParentAsync(mor.FamilyCode, mor.Name, mor.Password, mor.AuthenticatorKey);
        Assert.Equal(HttpStatusCode.OK, (await tablet.GetAsync("/familie")).Status);
    }

    [Fact]
    public async Task The_password_alone_is_not_enough_for_an_adult()
    {
        var mor = await site.NewFamilyAsync("Rikke");
        var b = site.NewBrowser();
        var first = await b.PostAsync("/konto/log-ind", ("Mode", "voksen"), ("FamilyCode", mor.FamilyCode), ("Name", "rikke"), ("Password", mor.Password));
        Assert.Equal("/konto/kode", first.Location);
        Assert.Equal(HttpStatusCode.Redirect, (await b.GetAsync("/familie")).Status);
        Assert.Equal(HttpStatusCode.Redirect, (await b.GetAsync("/profiler")).Status);

        Assert.Contains("Forkert kode", (await b.PostAsync("/konto/kode", ("code", "000000"))).Html);
        Assert.Equal("/profiler", (await b.PostAsync("/konto/kode", ("code", Totp.Code(mor.AuthenticatorKey)))).Location);
        Assert.Equal(HttpStatusCode.OK, (await b.GetAsync("/familie")).Status);
    }

    [Fact]
    public async Task Wrong_family_name_or_password_give_the_same_answer()
    {
        var mor = await site.NewFamilyAsync("Sanne");
        await mor.Browser.AddChildAsync("Ole");
        var b = site.NewBrowser();
        foreach (var (family, name, password) in new[]
                 { (mor.FamilyCode, "Sanne", "forkert-kode"), (mor.FamilyCode, "Ukendt", mor.Password), ("ZZZZ-ZZZZ", "Sanne", mor.Password), (mor.FamilyCode, "Ole", "1,2,3,4") })
        {
            var r = await b.PostAsync("/konto/log-ind", ("Mode", "voksen"), ("FamilyCode", family), ("Name", name), ("Password", password));
            Assert.Equal(HttpStatusCode.OK, r.Status);
            Assert.Contains("Forkert familiekode, navn eller adgangskode.", r.Html);
        }
    }

    [Fact]
    public async Task A_new_adult_must_set_up_the_authenticator_before_anything_else()
    {
        var b = site.NewBrowser();
        await b.PostAsync("/konto/opret", ("Name", "Jens"), ("Password", "jens-er-sej-1"), ("InviteCode", "raev"));
        Assert.Equal("/konto/sikkerhed", (await b.GetAsync("/familie")).Location);
        Assert.Equal("/konto/sikkerhed", (await b.GetAsync("/profiler")).Location);
        Assert.Equal("/konto/sikkerhed", (await b.GetAsync("/")).Location);

        var setup = await b.GetAsync("/konto/sikkerhed");
        Assert.Contains("data:image/png;base64,", setup.Html);
        Assert.Contains("Jeres familiekode er", setup.Html);
        Assert.Contains("Koden passer ikke", (await b.PostAsync("/konto/sikkerhed", ("code", "123456"))).Html);

        await b.SetUpAuthenticatorAsync();
        Assert.Equal(HttpStatusCode.OK, (await b.GetAsync("/familie")).Status);
        Assert.Equal("/familie#mig", (await b.GetAsync("/konto/sikkerhed")).Location); // the key isn't shown again
    }

    [Fact]
    public async Task A_recovery_code_works_once()
    {
        var mor = await site.NewFamilyAsync("Pia");
        var code = mor.RecoveryCodes[0];
        var phoneLost = site.NewBrowser();
        Assert.Equal("/profiler", (await phoneLost.LoginParentAsync(mor.FamilyCode, "Pia", mor.Password, null, code.ToLowerInvariant().Replace("-", " "))).Location);
        Assert.Contains("9 tilbage", (await phoneLost.GetAsync("/profiler")).Html);

        var again = await site.NewBrowser().LoginParentAsync(mor.FamilyCode, "Pia", mor.Password, null, code);
        Assert.Contains("Forkert kode", again.Html);
    }

    [Fact]
    public async Task A_new_phone_gets_a_new_key_and_the_old_one_stops_working()
    {
        var mor = await site.NewFamilyAsync("Lis");
        Assert.Equal("/konto/sikkerhed", (await mor.Browser.PostAsync("/familie/ny-authenticator")).Location);
        var page = await mor.Browser.GetAsync("/konto/sikkerhed");
        var newKey = Regex.Match(page.Html, "font-size:1rem\">([a-z0-9 ]+)</code>").Groups[1].Value;
        Assert.NotEqual(mor.AuthenticatorKey.Replace(" ", ""), newKey.Replace(" ", ""));
        Assert.Equal("/familie#mig", (await mor.Browser.PostAsync("/konto/sikkerhed", ("code", Totp.Code(newKey)))).Location);

        Assert.Contains("Forkert kode", (await site.NewBrowser().LoginParentAsync(mor.FamilyCode, "Lis", mor.Password, mor.AuthenticatorKey)).Html);
        Assert.Equal("/profiler", (await site.NewBrowser().LoginParentAsync(mor.FamilyCode, "Lis", mor.Password, newKey)).Location);
    }

    [Fact]
    public async Task Families_cannot_see_or_change_each_other()
    {
        var a = await site.NewFamilyAsync("Anne");
        await a.Browser.AddChildAsync("Ella");
        var ella = site.Db((app, _) => app.Profiles.Single(p => p.Name == "Ella"));

        var b = await site.NewFamilyAsync("Bo");
        await b.Browser.PostAsync($"/profiler/{ella.Id}/vaelg");
        Assert.Equal("/profiler", (await b.Browser.GetAsync("/")).Location);
        Assert.DoesNotContain("Ella", (await b.Browser.GetAsync("/profiler")).Html);

        await b.Browser.PostAsync($"/familie/barn/{ella.MemberId}/slet", ("confirmName", "Ella"));
        await b.Browser.PostAsync($"/familie/barn/{ella.MemberId}/kode", ("pictures", "1,2,3,5"));
        await b.Browser.PostAsync($"/familie/barn/{ella.MemberId}/navn", ("name", "Overtaget"));
        var deviceA = await site.NewApprovedDeviceAsync(a);
        var deviceAId = site.Db((_, auth) => auth.TrustedDevices.OrderBy(d => d.Id).Last().Id);
        await b.Browser.PostAsync($"/familie/enhed/{deviceAId}/fjern");

        Assert.Equal("Ella", site.Db((app, _) => app.Profiles.Single(p => p.Id == ella.Id).Name));
        Assert.True(site.Db((_, auth) => auth.TrustedDevices.Any(d => d.Id == deviceAId)));
        Assert.Equal("/", (await deviceA.LoginChildAsync(ella.MemberId!, "1,2,3,4")).Location);
    }

    [Fact]
    public async Task A_second_adult_joins_with_a_one_time_code_and_sets_up_an_authenticator()
    {
        var mor = await site.NewFamilyAsync("Mette");
        await mor.Browser.PostAsync("/familie/voksen-kode");
        var page = (await mor.Browser.GetAsync("/familie")).Html;
        var join = Regex.Match(page, "Koden til den anden voksne er <span class=\"family-code\">([A-Z0-9-]+)<").Groups[1].Value;
        Assert.Equal(12, join.Length);

        var far = site.NewBrowser();
        Assert.Equal("/konto/sikkerhed", (await far.PostAsync("/konto/deltag", ("JoinCode", join), ("Name", "Far"), ("Password", "far-er-sej-123"))).Location);
        var (key, _) = await far.SetUpAuthenticatorAsync();
        Assert.Contains("Mette", (await far.GetAsync("/familie")).Html);

        var again = await site.NewBrowser().PostAsync("/konto/deltag", ("JoinCode", join), ("Name", "Fremmed"), ("Password", "fremmed-1234"));
        Assert.Contains("Koden er forkert eller udløbet", again.Html);

        Assert.Equal("/profiler", (await site.NewBrowser().LoginParentAsync(mor.FamilyCode, "far", "far-er-sej-123", key)).Location);
    }

    [Fact]
    public async Task Names_are_unique_within_a_family_but_not_across_families()
    {
        var a = await site.NewFamilyAsync("Hans");
        await a.Browser.AddChildAsync("Noah");
        await a.Browser.PostAsync("/familie/barn", ("name", "noah"), ("grade", "5"), ("pictures", "1,2,3,4"));
        Assert.Contains("Det navn er allerede brugt i familien.", (await a.Browser.GetAsync("/familie")).Html);

        var b = await site.NewFamilyAsync("Hans");
        await b.Browser.AddChildAsync("Noah");
        Assert.Equal(2, site.Db((app, _) => app.Profiles.Count(p => p.Name == "Noah")));
    }

    [Fact]
    public async Task Short_passwords_wrong_invite_codes_and_simple_picture_codes_are_refused()
    {
        var b = site.NewBrowser();
        Assert.Contains("mindst 10 tegn", (await b.PostAsync("/konto/opret", ("Name", "Kim"), ("Password", "kort"), ("InviteCode", "raev"))).Html);
        Assert.Contains("Invitationskoden er forkert", (await b.PostAsync("/konto/opret", ("Name", "Kim"), ("Password", "lang-nok-kode"), ("InviteCode", "nej"))).Html);

        var kim = await site.NewFamilyAsync("Kim");
        await kim.Browser.PostAsync("/familie/barn", ("name", "Sif"), ("grade", "5"), ("pictures", "2,2,2,2"));
        Assert.Contains("samme billede fire gange", (await kim.Browser.GetAsync("/familie")).Html);
        await kim.Browser.PostAsync("/familie/barn", ("name", "Sif"), ("grade", "5"), ("pictures", "1,2,3"));
        Assert.Contains("Vælg 4 billeder", (await kim.Browser.GetAsync("/familie")).Html);
        Assert.False(site.Db((app, _) => app.Profiles.Any(p => p.Name == "Sif")));
    }

    [Fact]
    public async Task Deleting_the_family_removes_every_login_device_and_profile()
    {
        var gry = await site.NewFamilyAsync("Gry");
        await gry.Browser.AddChildAsync("Vigga");
        var familyId = site.Db((_, auth) => auth.Families.Single(f => f.Code == gry.FamilyCode.Replace("-", "")).Id);
        var tablet = await site.NewApprovedDeviceAsync(gry);
        var vigga = site.MemberId(gry.FamilyCode, "Vigga");
        await tablet.LoginChildAsync(vigga, "1,2,3,4");

        Assert.Equal("/familie#slet", (await gry.Browser.PostAsync("/familie/slet", ("confirmCode", "forkert"))).Location);
        Assert.StartsWith("/konto/log-ind", (await gry.Browser.PostAsync("/familie/slet", ("confirmCode", gry.FamilyCode))).Location);

        Assert.False(site.Db((app, auth) => auth.Users.Any(u => u.FamilyId == familyId) || app.Profiles.Any(p => p.FamilyId == familyId)
            || auth.TrustedDevices.Any(d => d.FamilyId == familyId)));
        Assert.Equal(HttpStatusCode.Redirect, (await gry.Browser.GetAsync("/familie")).Status);
        Assert.Contains("ikke godkendt til børn", (await tablet.LoginChildAsync(vigga, "1,2,3,4")).Html);
    }

    [Fact]
    public async Task Pages_need_a_login_except_login_signup_and_health()
    {
        var anon = site.NewBrowser();
        Assert.StartsWith("http://localhost/konto/log-ind", (await anon.GetAsync("/")).Location);
        Assert.StartsWith("http://localhost/konto/log-ind", (await anon.GetAsync("/opgaver")).Location);
        Assert.Equal(HttpStatusCode.OK, (await anon.GetAsync("/konto/log-ind")).Status);
        Assert.Equal(HttpStatusCode.OK, (await anon.GetAsync("/konto/opret")).Status);
        Assert.Equal(HttpStatusCode.OK, (await anon.GetAsync("/healthz")).Status);
        Assert.Equal("/konto/log-ind?mode=voksen", (await anon.GetAsync("/konto/kode")).Location);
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

    [Theory]
    [InlineData("123 456", "123456")]
    [InlineData("abcde fghij", "ABCDE-FGHIJ")]
    [InlineData("ABCDE-FGHIJ", "ABCDE-FGHIJ")]
    public void Authenticator_and_recovery_codes_are_tidied(string input, string expected) => Assert.Equal(expected, Authenticator.NormalizeCode(input));

    [Fact]
    public void Totp_matches_the_rfc_example()
    {
        // RFC 6238 test vector: key "12345678901234567890" (Base32 below), time 59 → 94287082 (8 digits) → 287082.
        Assert.Equal("287082", Totp.Code("GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ", DateTimeOffset.FromUnixTimeSeconds(59)));
    }
}
