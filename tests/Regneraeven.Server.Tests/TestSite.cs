using System.Net;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Regneraeven.Server.Auth;
using Regneraeven.Web.Data;
using Xunit;

namespace Regneraeven.Server.Tests;

public sealed record Page(HttpStatusCode Status, string Html, string? Location);

/// <summary>The website with a fresh SQLite file per test class.</summary>
public class Site : WebApplicationFactory<Program>
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "regneraeven-tests-" + Guid.NewGuid().ToString("N"));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Regneraeven", $"Data Source={Path.Combine(_folder, "test.db")}");
        builder.UseSetting("Registration:InviteCode", "raev");
        builder.UseSetting("RateLimit:LoginAttempts", "10000");
    }

    /// <summary>The test server's address (WebApplicationFactory's default).</summary>
    public const string Origin = "http://localhost";

    /// <summary>A new browser (own cookies, no automatic redirects).</summary>
    public Browser NewBrowser(CookieContainer? cookies = null)
    {
        cookies ??= new CookieContainer();
        var http = CreateDefaultClient(new CookieContainerHandler(cookies));
        // Like a real browser: requests say which site they come from (passkeys check it).
        http.DefaultRequestHeaders.Add("Origin", Origin);
        return new Browser(http, cookies);
    }

    /// <summary>A family with one parent who has finished setting up the authenticator app.</summary>
    public async Task<Parent> NewFamilyAsync(string name = "Mor", string password = "hemmelig-kode")
    {
        var browser = NewBrowser();
        var r = await browser.PostAsync("/konto/opret", ("Name", name), ("Password", password), ("InviteCode", "raev"));
        Assert.Equal("/konto/sikkerhed", r.Location);
        var (key, codes) = await browser.SetUpAuthenticatorAsync();
        var family = Browser.FamilyCodeRegex().Match((await browser.GetAsync("/familie")).Html).Groups[1].Value;
        return new Parent(browser, family, name, password, key, codes);
    }

    /// <summary>A new device that a parent logged in on and approved for the children.</summary>
    public async Task<Browser> NewApprovedDeviceAsync(Parent parent, string deviceName = "Tablet")
    {
        var device = NewBrowser();
        var login = await device.LoginParentAsync(parent.FamilyCode, parent.Name, parent.Password, parent.AuthenticatorKey);
        Assert.Equal("/profiler", login.Location);
        Assert.Equal("/familie#enheder", (await device.PostAsync("/familie/enhed", ("name", deviceName))).Location);
        await device.PostAsync("/konto/log-ud");
        return device;
    }

    public string MemberId(string familyCode, string name) => Db((_, auth) =>
    {
        var code = Codes.Normalize(familyCode);
        var family = auth.Families.Single(f => f.Code == code);
        return auth.Users.Single(u => u.FamilyId == family.Id && u.DisplayName == name).Id;
    });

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

public sealed record Parent(Browser Browser, string FamilyCode, string Name, string Password, string AuthenticatorKey, string[] RecoveryCodes);

/// <summary>One device: its own cookies.</summary>
public sealed partial class Browser(HttpClient http, CookieContainer cookies)
{
    public CookieContainer Cookies => cookies;

    /// <summary>The page the anti-forgery token is read from (it belongs to whoever is logged in on that page).</summary>
    public string TokenPage { get; set; } = "/konto/log-ind";

    /// <summary>Signed in to the admin area with these Entra app roles (see AdminSite).</summary>
    public Browser AsAdmin(string roles = "Admin")
    {
        http.DefaultRequestHeaders.Remove(TestAdminAuth.Header);
        http.DefaultRequestHeaders.Add(TestAdminAuth.Header, roles);
        TokenPage = "/admin";
        return this;
    }

    public async Task<Page> GetAsync(string url) => await ReadAsync(await http.GetAsync(url));

    public async Task<Page> PostAsync(string url, params (string Key, string Value)[] fields)
    {
        // The anti-forgery token belongs to whoever is logged in right now; the login page shows it to everyone.
        var page = await GetAsync(TokenPage);
        var token = TokenRegex().Match(page.Html).Groups[1].Value;
        var form = fields.Append(("__RequestVerificationToken", token)).Select(f => new KeyValuePair<string, string>(f.Item1, f.Item2));
        return await ReadAsync(await http.PostAsync(url, new FormUrlEncodedContent(form)));
    }

    /// <summary>Like the pages' own fetch() calls: the anti-forgery token in a header, and JSON back.</summary>
    public async Task<Page> FetchAsync(string url, HttpContent content)
    {
        var page = await GetAsync(TokenPage);
        using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = content };
        request.Headers.Add("RequestVerificationToken", TokenRegex().Match(page.Html).Groups[1].Value);
        request.Headers.Accept.ParseAdd("application/json");
        return await ReadAsync(await http.SendAsync(request));
    }

    /// <summary>On /konto/sikkerhed: scan the "QR code" (read the key), confirm a code, read the recovery codes.</summary>
    public async Task<(string Key, string[] RecoveryCodes)> SetUpAuthenticatorAsync()
    {
        var page = await GetAsync("/konto/sikkerhed");
        var key = KeyRegex().Match(page.Html).Groups[1].Value;
        Assert.NotEmpty(key);
        var confirm = await PostAsync("/konto/sikkerhed", ("code", Totp.Code(key)));
        Assert.Equal("/konto/gendannelseskoder", confirm.Location);
        var codes = RecoveryRegex().Matches((await GetAsync("/konto/gendannelseskoder")).Html).Select(m => m.Groups[1].Value).ToArray();
        Assert.Equal(10, codes.Length);
        return (key, codes);
    }

    /// <summary>Password, then the code from the authenticator app (or a recovery code).</summary>
    public async Task<Page> LoginParentAsync(string familyCode, string name, string password, string? authenticatorKey, string? recoveryCode = null)
    {
        var first = await PostAsync("/konto/log-ind", ("Mode", "voksen"), ("FamilyCode", familyCode), ("Name", name), ("Password", password));
        if (first.Location != "/konto/kode") return first;
        return await PostAsync("/konto/kode", ("code", recoveryCode ?? Totp.Code(authenticatorKey!)));
    }

    public Task<Page> LoginChildAsync(string memberId, string pictures) =>
        PostAsync("/konto/log-ind", ("Mode", "barn"), ("MemberId", memberId), ("Pictures", pictures));

    public async Task AddChildAsync(string name, string pictures = "1,2,3,4")
    {
        var r = await PostAsync("/familie/barn", ("name", name), ("grade", "5"), ("color", "#2563eb"), ("pictures", pictures));
        Assert.Equal("/familie#boern", r.Location);
    }

    private static async Task<Page> ReadAsync(HttpResponseMessage response) =>
        new(response.StatusCode, WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync()), response.Headers.Location?.OriginalString);

    [GeneratedRegex("name=\"rr-token\" content=\"([^\"]+)\"")]
    private static partial Regex TokenRegex();

    [GeneratedRegex("class=\"family-code\">([A-Z0-9-]+)<")]
    public static partial Regex FamilyCodeRegex();

    [GeneratedRegex("<code class=\"family-code\" style=\"font-size:1rem\">([a-z0-9 ]+)</code>")]
    private static partial Regex KeyRegex();

    [GeneratedRegex("<code class=\"family-code\" style=\"font-size:1.1rem\">([A-Z0-9-]+)</code>")]
    private static partial Regex RecoveryRegex();
}

/// <summary>What the authenticator app on the phone does (RFC 6238: HMAC-SHA1, 30 seconds, 6 digits).</summary>
public static class Totp
{
    public static string Code(string base32Key, DateTimeOffset? at = null)
    {
        var key = Base32(base32Key.Replace(" ", "").ToUpperInvariant());
        var counter = (at ?? DateTimeOffset.UtcNow).ToUnixTimeSeconds() / 30;
        var bytes = BitConverter.GetBytes(counter);
        if (BitConverter.IsLittleEndian) Array.Reverse(bytes);
        var hash = HMACSHA1.HashData(key, bytes);
        var offset = hash[^1] & 0x0f;
        var value = ((hash[offset] & 0x7f) << 24) | (hash[offset + 1] << 16) | (hash[offset + 2] << 8) | hash[offset + 3];
        return (value % 1_000_000).ToString("D6", System.Globalization.CultureInfo.InvariantCulture);
    }

    private static byte[] Base32(string input)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var bits = 0;
        var buffer = 0;
        var output = new List<byte>();
        foreach (var c in input.TrimEnd('='))
        {
            buffer = (buffer << 5) | alphabet.IndexOf(c);
            bits += 5;
            if (bits >= 8)
            {
                output.Add((byte)(buffer >> (bits - 8)));
                bits -= 8;
            }
        }
        return output.ToArray();
    }
}
