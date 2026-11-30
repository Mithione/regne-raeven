using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using QRCoder;
using Regneraeven.Web;

namespace Regneraeven.Server.Auth;

/// <summary>Claims added at login, on top of <see cref="RegneraevenClaims"/>.</summary>
public static class SecurityClaims
{
    /// <summary>Set by ASP.NET Identity when the login included the second factor (authenticator code or recovery code).</summary>
    public const string AuthMethod = "amr";
    public const string Mfa = "mfa";

    /// <summary>A child's login: hash of the approved device's token – the session only works together with that device cookie.</summary>
    public const string Device = "rr:device";

    public static bool IsParent(this ClaimsPrincipal user) => user.HasClaim(RegneraevenClaims.Kind, RegneraevenClaims.Parent);
    public static bool IsChild(this ClaimsPrincipal user) => user.HasClaim(RegneraevenClaims.Kind, RegneraevenClaims.Child);
    public static bool HasMfa(this ClaimsPrincipal user) => user.HasClaim(AuthMethod, Mfa);
}

/// <summary>Approved devices: the children's second factor.</summary>
public class DeviceService(AuthDb auth, UserManager<Member> users, IHttpContextAccessor http, TimeProvider clock)
{
    public const string CookieName = "rr.device";

    /// <summary>Browsers keep cookies for at most ~400 days; the cookie is renewed every time a child logs in.</summary>
    public static readonly TimeSpan CookieLifetime = TimeSpan.FromDays(400);

    private HttpContext Http => http.HttpContext ?? throw new InvalidOperationException("No request.");
    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    public static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    /// <summary>The token in this browser's device cookie (null if none).</summary>
    public string? CurrentToken => Http.Request.Cookies[CookieName] is { Length: >= 32 and <= 100 } t ? t : null;

    /// <summary>The approved device this request comes from, or null.</summary>
    public async Task<TrustedDevice?> CurrentAsync()
    {
        if (CurrentToken is not { } token) return null;
        var hash = Hash(token);
        return await auth.TrustedDevices.FirstOrDefaultAsync(d => d.TokenHash == hash);
    }

    /// <summary>Approves this browser for the parent's family (replaces an earlier approval of it).</summary>
    public async Task<TrustedDevice> ApproveCurrentAsync(Member parent, string? name)
    {
        if (parent.Kind != MemberKind.Parent) throw new FamilyException("Det kan kun en voksen gøre.");
        var clean = string.Join(' ', (name ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (clean.Length == 0) clean = "Enhed";
        if (clean.Length > 40) clean = clean[..40];

        if (await CurrentAsync() is { } old) auth.TrustedDevices.Remove(old);
        var token = Base64Url(RandomNumberGenerator.GetBytes(32));
        var device = new TrustedDevice { FamilyId = parent.FamilyId, TokenHash = Hash(token), Name = clean, CreatedBy = parent.Id };
        auth.TrustedDevices.Add(device);
        await auth.SaveChangesAsync();
        WriteCookie(token);
        return device;
    }

    /// <summary>Called when a child logs in on the device: remembers when, and keeps the cookie alive.</summary>
    public async Task TouchAsync(TrustedDevice device)
    {
        device.LastUsedAt = Now;
        await auth.SaveChangesAsync();
        if (CurrentToken is { } token) WriteCookie(token);
    }

    public Task<List<TrustedDevice>> ListAsync(string familyId) =>
        auth.TrustedDevices.Where(d => d.FamilyId == familyId).OrderBy(d => d.CreatedAt).ToListAsync();

    /// <summary>
    /// Removes the approval. Children logged in on that device are logged out within a few minutes
    /// (all the family's children get a new security stamp – simple and safe, they just log in again).
    /// </summary>
    public async Task RevokeAsync(Member parent, int deviceId)
    {
        if (parent.Kind != MemberKind.Parent) throw new FamilyException("Det kan kun en voksen gøre.");
        var device = await auth.TrustedDevices.FirstOrDefaultAsync(d => d.Id == deviceId && d.FamilyId == parent.FamilyId)
            ?? throw new FamilyException("Enheden findes ikke.");
        auth.TrustedDevices.Remove(device);
        await auth.SaveChangesAsync();
        foreach (var child in await auth.Users.Where(u => u.FamilyId == parent.FamilyId && u.Kind == MemberKind.Child).ToListAsync())
            await users.UpdateSecurityStampAsync(child);
    }

    private void WriteCookie(string token) => Http.Response.Cookies.Append(CookieName, token, new CookieOptions
    {
        HttpOnly = true,
        Secure = Http.Request.IsHttps,
        SameSite = SameSiteMode.Lax,
        IsEssential = true,
        Expires = clock.GetUtcNow() + CookieLifetime,
    });

    private static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}

/// <summary>Authenticator app (TOTP): the QR code and the key to type in by hand.</summary>
public static class Authenticator
{
    public const string Issuer = "Regneræven";

    /// <summary>"abcd efgh ..." – easier to type than one long string.</summary>
    public static string FormatKey(string key) =>
        string.Join(' ', Enumerable.Range(0, (key.Length + 3) / 4).Select(i => key.Substring(i * 4, Math.Min(4, key.Length - i * 4)))).ToLowerInvariant();

    public static string Uri(string key, string accountName) =>
        $"otpauth://totp/{System.Uri.EscapeDataString(Issuer)}:{System.Uri.EscapeDataString(accountName)}?secret={key}&issuer={System.Uri.EscapeDataString(Issuer)}&digits=6";

    /// <summary>A PNG data URI, made on the server (the key never goes to another service).</summary>
    public static string QrDataUri(string uri)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(uri, QRCodeGenerator.ECCLevel.M);
        var png = new PngByteQRCode(data).GetGraphic(6);
        return "data:image/png;base64," + Convert.ToBase64String(png);
    }

    /// <summary>"123 456" → "123456"; recovery codes "abcde fghij" → "ABCDE-FGHIJ".</summary>
    public static string NormalizeCode(string? code)
    {
        var raw = new string((code ?? "").Where(char.IsAsciiLetterOrDigit).ToArray()).ToUpperInvariant();
        return raw.Length == 10 && !raw.All(char.IsAsciiDigit) ? raw[..5] + "-" + raw[5..] : raw;
    }
}

/// <summary>
/// A parent who logged in with only a password (just signed up, or joined) must set up the authenticator app
/// before anything else. Everything outside /konto sends them to the setup page.
/// </summary>
public sealed class RequireParentMfaFilter : IAsyncAuthorizationFilter
{
    public const string SetupPath = "/konto/sikkerhed";

    public Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var user = context.HttpContext.User;
        if (user.Identity?.IsAuthenticated == true && user.IsParent() && !user.HasMfa()
            && !context.ActionDescriptor.EndpointMetadata.OfType<AllowWithoutMfaAttribute>().Any())
        {
            context.Result = new RedirectResult(SetupPath);
        }
        return Task.CompletedTask;
    }
}

/// <summary>Pages a parent can use before the authenticator is set up (login, setup, log out).</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class AllowWithoutMfaAttribute : Attribute;

/// <summary>How long logins last, and the checks done on every request.</summary>
public static class LoginCookie
{
    /// <summary>A child stays logged in on an approved device for weeks; an adult for a short while (parent mode).</summary>
    public static readonly TimeSpan ChildSession = TimeSpan.FromDays(30);
    public static readonly TimeSpan ParentSession = TimeSpan.FromHours(2);

    public static void Configure(CookieAuthenticationOptions o)
    {
        o.LoginPath = "/konto/log-ind";
        o.AccessDeniedPath = "/"; // e.g. a child opening the family page
        o.Cookie.Name = "rr.auth";
        o.Cookie.SameSite = SameSiteMode.Lax;
        o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        o.ExpireTimeSpan = ChildSession;
        o.SlidingExpiration = true;

        // Every way of logging in ends here, so the session length is decided in one place.
        o.Events.OnSigningIn = context =>
        {
            var parent = context.Principal?.IsParent() == true;
            var now = context.Properties.IssuedUtc ?? DateTimeOffset.UtcNow;
            // Children: a cookie that survives closing the browser. Adults: gone when the browser closes, and after 2 hours without use.
            context.Properties.IsPersistent = !parent;
            context.Properties.ExpiresUtc = now + (parent ? ParentSession : ChildSession);
            return Task.CompletedTask;
        };

        // A parent page refused because the authenticator isn't set up yet → straight to the setup page.
        var accessDenied = o.Events.OnRedirectToAccessDenied;
        o.Events.OnRedirectToAccessDenied = context =>
        {
            var user = context.HttpContext.User;
            if (user.IsParent() && !user.HasMfa())
            {
                context.Response.Redirect(RequireParentMfaFilter.SetupPath);
                return Task.CompletedTask;
            }
            return accessDenied(context);
        };

        o.Events.OnValidatePrincipal = async context =>
        {
            // A child's session only works in the browser that holds the approved device's cookie.
            if (context.Principal is { } user && user.IsChild())
            {
                var token = context.HttpContext.Request.Cookies[DeviceService.CookieName];
                var expected = user.FindFirst(SecurityClaims.Device)?.Value;
                if (token is null || expected is null || !CryptographicOperations.FixedTimeEquals(
                        Encoding.ASCII.GetBytes(DeviceService.Hash(token)), Encoding.ASCII.GetBytes(expected)))
                {
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
                    return;
                }
            }
            // Then Identity's own check: a changed password/picture code or a removed device ends the session.
            await SecurityStampValidator.ValidatePrincipalAsync(context);
        };
    }

    /// <summary>When Identity re-reads the user (every few minutes), keep how the user logged in.</summary>
    public static void KeepLoginClaims(SecurityStampValidatorOptions o)
    {
        o.ValidationInterval = TimeSpan.FromMinutes(5);
        o.OnRefreshingPrincipal = context =>
        {
            var identity = context.NewPrincipal?.Identities.FirstOrDefault();
            if (identity is null || context.CurrentPrincipal is null) return Task.CompletedTask;
            foreach (var type in new[] { SecurityClaims.AuthMethod, SecurityClaims.Device })
            {
                if (identity.HasClaim(c => c.Type == type)) continue;
                foreach (var claim in context.CurrentPrincipal.FindAll(type)) identity.AddClaim(new Claim(type, claim.Value));
            }
            return Task.CompletedTask;
        };
    }
}
