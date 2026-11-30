using System.Net;
using Microsoft.AspNetCore.Hosting;
using Xunit;

namespace Regneraeven.Server.Tests;

public sealed class PrivacySite : Site
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("Privacy:Contact", "raeven@example.test");
    }
}

public class PrivacyTests(PrivacySite site) : IClassFixture<PrivacySite>
{
    [Fact]
    public async Task Everyone_can_read_the_privacy_policy_and_find_the_contact()
    {
        var page = await site.NewBrowser().GetAsync("/privatliv");
        Assert.Equal(HttpStatusCode.OK, page.Status);
        Assert.Contains("Privatliv og cookies", page.Html);
        Assert.Contains("raeven@example.test", page.Html);
        // Every cookie the site sets is explained.
        foreach (var cookie in new[] { "rr.auth", "rr.2fa", "rr.device", "rr.family", "rr.profile", "rr.msg", "rr.af", "rr.admin" })
            Assert.Contains($"<b>{cookie}</b>", page.Html);
    }

    [Fact]
    public async Task The_site_only_sets_cookies_named_on_the_page()
    {
        // A parent's ordinary day: sign up, set up the app, add a child (a "saved" message), approve the device.
        var mor = await site.NewFamilyAsync("Cookiemor");
        await mor.Browser.AddChildAsync("Smule");
        await mor.Browser.PostAsync("/familie/enhed", ("name", "Tablet"));
        await mor.Browser.GetAsync("/familie");
        var page = (await site.NewBrowser().GetAsync("/privatliv")).Html;
        foreach (System.Net.Cookie cookie in mor.Browser.Cookies.GetAllCookies())
            Assert.Contains($"<b>{cookie.Name}</b>", page);
    }

    [Fact]
    public async Task The_policy_is_linked_from_the_menu_and_the_sign_up_pages()
    {
        foreach (var url in new[] { "/konto/log-ind", "/konto/opret", "/konto/deltag" })
            Assert.Contains("href=\"/privatliv\"", (await site.NewBrowser().GetAsync(url)).Html);

        // Also for logged-in children and parents (parents with the authenticator not set up yet get it too).
        var mor = await site.NewFamilyAsync();
        Assert.Equal(HttpStatusCode.OK, (await mor.Browser.GetAsync("/privatliv")).Status);
        var halfway = site.NewBrowser();
        await halfway.PostAsync("/konto/opret", ("Name", "Halvvejs"), ("Password", "lang-nok-kode"), ("InviteCode", "raev"));
        Assert.Equal(HttpStatusCode.OK, (await halfway.GetAsync("/privatliv")).Status);
    }
}

public class PrivacyWithoutContactTests(Site site) : IClassFixture<Site>
{
    [Fact]
    public async Task Without_a_contact_the_page_points_to_whoever_gave_the_invitation()
    {
        Assert.Contains("Kontakt den, der gav jer invitationskoden", (await site.NewBrowser().GetAsync("/privatliv")).Html);
    }
}
