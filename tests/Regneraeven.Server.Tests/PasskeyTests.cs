using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Regneraeven.Server.Auth;
using Xunit;

namespace Regneraeven.Server.Tests;

/// <summary>
/// What a phone or PC does with a passkey (WebAuthn): makes a key pair, gives the server the public key, and later signs
/// the server's challenge. Built by hand (P-256, "none" attestation) so the server's real checks run.
/// </summary>
public sealed class FakeAuthenticator
{
    private readonly ECDsa _key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
    private uint _counter;

    public byte[] CredentialId { get; } = RandomNumberGenerator.GetBytes(16);
    /// <summary>The user id the server gave when the passkey was made (sent back at login, like a real authenticator).</summary>
    public string? UserHandle { get; private set; }
    /// <summary>Whether the user proves who they are (fingerprint/PIN) – the server requires it.</summary>
    public bool VerifiesUser { get; set; } = true;

    /// <summary>navigator.credentials.create(): returns the JSON the browser posts to the server.</summary>
    public string Create(string optionsJson, string origin = Site.Origin)
    {
        var options = JsonNode.Parse(optionsJson)!;
        UserHandle = (string)options["user"]!["id"]!;
        var rpId = (string)options["rp"]!["id"]!;
        var p = _key.ExportParameters(false);
        var coseKey = Cbor.Map((Cbor.Int(1), Cbor.Int(2)), (Cbor.Int(3), Cbor.Int(-7)), (Cbor.Int(-1), Cbor.Int(1)),
            (Cbor.Int(-2), Cbor.Bytes(p.Q.X!)), (Cbor.Int(-3), Cbor.Bytes(p.Q.Y!)));
        var authData = Concat(AuthData(rpId, 0x40), new byte[16], [(byte)(CredentialId.Length >> 8), (byte)CredentialId.Length], CredentialId, coseKey);
        var attestation = Cbor.Map((Cbor.Text("fmt"), Cbor.Text("none")), (Cbor.Text("attStmt"), Cbor.Map()), (Cbor.Text("authData"), Cbor.Bytes(authData)));
        return Credential(new JsonObject
        {
            ["clientDataJSON"] = B64(ClientData("webauthn.create", options, origin)),
            ["attestationObject"] = B64(attestation),
            ["transports"] = new JsonArray("internal"),
        });
    }

    /// <summary>navigator.credentials.get(): signs the server's challenge.</summary>
    public string Get(string optionsJson, string origin = Site.Origin, bool tamper = false)
    {
        var options = JsonNode.Parse(optionsJson)!;
        var authData = AuthData((string)options["rpId"]!, 0);
        var clientData = ClientData("webauthn.get", options, origin);
        var signature = _key.SignData(Concat(authData, SHA256.HashData(clientData)), HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence);
        if (tamper) signature[^1] ^= 1;
        return Credential(new JsonObject
        {
            ["clientDataJSON"] = B64(clientData),
            ["authenticatorData"] = B64(authData),
            ["signature"] = B64(signature),
            ["userHandle"] = UserHandle,
        });
    }

    private string Credential(JsonObject response) => new JsonObject
    {
        ["id"] = B64(CredentialId),
        ["rawId"] = B64(CredentialId),
        ["type"] = "public-key",
        ["response"] = response,
        ["clientExtensionResults"] = new JsonObject(),
        ["authenticatorAttachment"] = "platform",
    }.ToJsonString();

    /// <summary>rpIdHash | flags (user present, user verified, + extra) | signature counter.</summary>
    private byte[] AuthData(string rpId, byte extraFlags)
    {
        _counter++;
        var flags = (byte)(0x01 | (VerifiesUser ? 0x04 : 0) | extraFlags);
        return Concat(SHA256.HashData(Encoding.UTF8.GetBytes(rpId)), [flags], [(byte)(_counter >> 24), (byte)(_counter >> 16), (byte)(_counter >> 8), (byte)_counter]);
    }

    private static byte[] ClientData(string type, JsonNode options, string origin) => Encoding.UTF8.GetBytes(new JsonObject
    {
        ["type"] = type,
        ["challenge"] = (string)options["challenge"]!,
        ["origin"] = origin,
        ["crossOrigin"] = false,
    }.ToJsonString());

    private static string B64(byte[] bytes) => WebEncoders.Base64UrlEncode(bytes);
    private static byte[] Concat(params byte[][] parts) => parts.SelectMany(b => b).ToArray();

    /// <summary>Just enough CBOR for an attestation object and a COSE key.</summary>
    private static class Cbor
    {
        public static byte[] Int(long v) => v >= 0 ? Head(0, (ulong)v) : Head(1, (ulong)(-1 - v));
        public static byte[] Bytes(byte[] b) => [.. Head(2, (ulong)b.Length), .. b];
        public static byte[] Text(string s) { var b = Encoding.UTF8.GetBytes(s); return [.. Head(3, (ulong)b.Length), .. b]; }
        public static byte[] Map(params (byte[] Key, byte[] Value)[] entries) =>
            [.. Head(5, (ulong)entries.Length), .. entries.SelectMany(e => e.Key.Concat(e.Value))];

        private static byte[] Head(int major, ulong v) => v switch
        {
            < 24 => [(byte)((major << 5) | (int)v)],
            <= byte.MaxValue => [(byte)((major << 5) | 24), (byte)v],
            _ => [(byte)((major << 5) | 25), (byte)(v >> 8), (byte)v],
        };
    }
}

public static class PasskeyBrowser
{
    /// <summary>On the family page: "Tilføj adgangsnøgle".</summary>
    public static async Task<Page> AddPasskeyAsync(this Browser browser, FakeAuthenticator authenticator, string name = "Min telefon")
    {
        var options = await browser.PostAsync("/familie/adgangsnoegle/muligheder");
        Assert.Equal(HttpStatusCode.OK, options.Status);
        return await browser.PostAsync("/familie/adgangsnoegle", ("credential", authenticator.Create(options.Html)), ("name", name));
    }

    /// <summary>On the login page: "Log ind med adgangsnøgle".</summary>
    public static async Task<Page> LoginWithPasskeyAsync(this Browser browser, FakeAuthenticator authenticator, bool tamper = false, string origin = Site.Origin)
    {
        var options = await browser.PostAsync("/konto/adgangsnoegle/muligheder");
        Assert.Equal(HttpStatusCode.OK, options.Status);
        return await browser.PostAsync("/konto/adgangsnoegle", ("credential", authenticator.Get(options.Html, origin, tamper)));
    }
}

public class PasskeyTests(AdminSite site) : IClassFixture<AdminSite>
{
    [Fact]
    public void The_database_has_the_passkey_table()
    {
        Assert.NotNull(site.Db((_, auth) => auth.Model.FindEntityType(typeof(IdentityUserPasskey<string>))));
        Assert.NotNull(new AuthDbDesignFactory().CreateDbContext([]).Model.FindEntityType(typeof(IdentityUserPasskey<string>)));
    }

    [Fact]
    public async Task A_parent_can_add_a_passkey_and_log_in_with_it_instead_of_password_and_code()
    {
        var mor = await site.NewFamilyAsync("Nøglemor");
        var phone = new FakeAuthenticator();
        Assert.Equal("/familie#mig", (await mor.Browser.AddPasskeyAsync(phone, "Mors iPhone")).Location);
        var family = await mor.Browser.GetAsync("/familie");
        Assert.Contains("Adgangsnøglen »Mors iPhone« er klar", family.Html);
        Assert.Contains("<b>Mors iPhone</b>", family.Html);

        var b = site.NewBrowser();
        var login = await b.LoginWithPasskeyAsync(phone);
        Assert.Equal("/profiler", login.Location);
        // Both factors: the parent pages open straight away.
        Assert.Equal(HttpStatusCode.OK, (await b.GetAsync("/familie")).Status);
        // And the family code is remembered for the password form next time.
        Assert.Contains(mor.FamilyCode, (await site.NewBrowser(b.Cookies).GetAsync("/konto/log-ind?mode=voksen")).Html);
    }

    [Fact]
    public async Task A_passkey_login_needs_a_valid_signature_the_right_site_and_user_verification()
    {
        var mor = await site.NewFamilyAsync("Streng");
        var phone = new FakeAuthenticator();
        await mor.Browser.AddPasskeyAsync(phone);

        Assert.Contains("Adgangsnøglen virkede ikke", (await site.NewBrowser().LoginWithPasskeyAsync(phone, tamper: true)).Html);
        Assert.Contains("Adgangsnøglen virkede ikke", (await site.NewBrowser().LoginWithPasskeyAsync(phone, origin: "https://fupraeven.example")).Html);
        // Rubbish, with and without asking for a challenge first.
        foreach (var rubbish in new[] { "{\"nonsens\":true}", "ikke json", "" })
        {
            Assert.Contains("Adgangsnøglen virkede ikke", (await site.NewBrowser().PostAsync("/konto/adgangsnoegle", ("credential", rubbish))).Html);
            var b = site.NewBrowser();
            await b.PostAsync("/konto/adgangsnoegle/muligheder");
            Assert.Contains("Adgangsnøglen virkede ikke", (await b.PostAsync("/konto/adgangsnoegle", ("credential", rubbish))).Html);
            Assert.Equal("/familie#mig", (await mor.Browser.PostAsync("/familie/adgangsnoegle", ("credential", rubbish))).Location);
        }
        // A challenge is used once: replaying a signed answer fails.
        var replayBrowser = site.NewBrowser();
        var options = (await replayBrowser.PostAsync("/konto/adgangsnoegle/muligheder")).Html;
        var answer = phone.Get(options);
        Assert.Equal("/profiler", (await replayBrowser.PostAsync("/konto/adgangsnoegle", ("credential", answer))).Location);
        Assert.Contains("Adgangsnøglen virkede ikke", (await site.NewBrowser().PostAsync("/konto/adgangsnoegle", ("credential", answer))).Html);

        phone.VerifiesUser = false; // only "user present", no PIN/fingerprint
        Assert.Contains("Adgangsnøglen virkede ikke", (await site.NewBrowser().LoginWithPasskeyAsync(phone)).Html);

        // A passkey the site never saw.
        Assert.Contains("Adgangsnøglen virkede ikke", (await site.NewBrowser().LoginWithPasskeyAsync(new FakeAuthenticator())).Html);
    }

    [Fact]
    public async Task A_removed_passkey_no_longer_works()
    {
        var mor = await site.NewFamilyAsync("Fjerner");
        var phone = new FakeAuthenticator();
        await mor.Browser.AddPasskeyAsync(phone);
        var id = Microsoft.AspNetCore.WebUtilities.WebEncoders.Base64UrlEncode(phone.CredentialId);
        Assert.Contains(id, (await mor.Browser.GetAsync("/familie")).Html);

        Assert.Equal("/familie#mig", (await mor.Browser.PostAsync("/familie/adgangsnoegle/slet", ("id", id))).Location);
        Assert.Contains("Adgangsnøglen er fjernet", (await mor.Browser.GetAsync("/familie")).Html);
        Assert.Contains("Adgangsnøglen virkede ikke", (await site.NewBrowser().LoginWithPasskeyAsync(phone)).Html);
    }

    [Fact]
    public async Task Passkeys_can_only_be_added_by_a_parent_logged_in_with_both_factors_and_only_for_themselves()
    {
        // Password only (authenticator not set up yet) → the setup page first.
        var b = site.NewBrowser();
        await b.PostAsync("/konto/opret", ("Name", "Halvvejs"), ("Password", "lang-nok-kode"), ("InviteCode", "raev"));
        Assert.Equal("/konto/sikkerhed", (await b.PostAsync("/familie/adgangsnoegle/muligheder")).Location);

        // A child can't.
        var mor = await site.NewFamilyAsync("Mor med barn");
        await mor.Browser.AddChildAsync("Lille");
        var device = await site.NewApprovedDeviceAsync(mor);
        await device.LoginChildAsync(site.MemberId(mor.FamilyCode, "Lille"), "1,2,3,4");
        Assert.NotEqual(HttpStatusCode.OK, (await device.PostAsync("/familie/adgangsnoegle/muligheder")).Status);

        // A passkey made for one parent can't be saved by another.
        var far = await site.NewFamilyAsync("Anden forælder");
        var options = (await mor.Browser.PostAsync("/familie/adgangsnoegle/muligheder")).Html;
        var credential = new FakeAuthenticator().Create(options);
        await far.Browser.PostAsync("/familie/adgangsnoegle/muligheder"); // far's own challenge
        Assert.Equal("/familie#mig", (await far.Browser.PostAsync("/familie/adgangsnoegle", ("credential", credential))).Location);
        Assert.Contains("Adgangsnøglen blev ikke gemt", (await far.Browser.GetAsync("/familie")).Html);
        Assert.Equal(0, site.Db((_, auth) => auth.UserPasskeys.Count(p => p.UserId == site.MemberId(far.FamilyCode, "Anden forælder"))));
    }

    [Fact]
    public async Task An_administrator_reset_removes_the_adults_passkeys()
    {
        var mor = await site.NewFamilyAsync("Mistet telefon", "gammel-kode-123");
        var phone = new FakeAuthenticator();
        await mor.Browser.AddPasskeyAsync(phone);

        var admin = site.NewBrowser().AsAdmin();
        await admin.PostAsync($"/admin/nulstil/{site.MemberId(mor.FamilyCode, "Mistet telefon")}");
        var code = System.Text.RegularExpressions.Regex.Match((await admin.GetAsync("/admin")).Html, "Nulstillingskode til Mistet telefon[^:]*: ([A-Z0-9-]{12})").Groups[1].Value;
        var reset = await site.NewBrowser().PostAsync("/konto/nulstil", ("FamilyCode", mor.FamilyCode), ("Name", "Mistet telefon"), ("ResetCode", code), ("Password", "ny-kode-12345"));
        Assert.Equal("/konto/sikkerhed", reset.Location);

        Assert.Contains("Adgangsnøglen virkede ikke", (await site.NewBrowser().LoginWithPasskeyAsync(phone)).Html);
    }
}
