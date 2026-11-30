using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Regneraeven.Web.Data;
using Regneraeven.Web.Services;

namespace Regneraeven.Server.Auth;

public sealed class LoginForm
{
    /// <summary>"barn" (picture code on an approved device) or "voksen" (password + authenticator).</summary>
    public string? Mode { get; set; }
    /// <summary>Child: the chosen child on the approved device.</summary>
    public string? MemberId { get; set; }
    /// <summary>Child: picture numbers from the picture pad, e.g. "3,7,11,2".</summary>
    public string? Pictures { get; set; }
    /// <summary>Adult.</summary>
    public string? FamilyCode { get; set; }
    public string? Name { get; set; }
    public string? Password { get; set; }
    public string? ReturnUrl { get; set; }

    public bool IsChild => Mode != "voksen";
}

public sealed record DeviceChild(Member Member, Profile? Profile);

public sealed record LoginModel(LoginForm Form, TrustedDevice? Device, List<DeviceChild> Children);

public sealed record TwoFactorModel(string? ReturnUrl, string? Error);

public sealed record SecuritySetupModel(string Key, string QrDataUri, bool AlreadyEnabled, string? Error);

public sealed class RegisterForm
{
    public string? Name { get; set; }
    public string? Password { get; set; }
    public string? InviteCode { get; set; }
}

public sealed class ResetForm
{
    public string? FamilyCode { get; set; }
    public string? Name { get; set; }
    public string? ResetCode { get; set; }
    public string? Password { get; set; }
}

public sealed class JoinForm
{
    public string? JoinCode { get; set; }
    public string? Name { get; set; }
    public string? Password { get; set; }
}

/// <summary>
/// Logging in:
///  - a child chooses itself and taps its picture code – only on a device a parent has approved (second factor);
///  - an adult types family code, name, password and a code from the authenticator app (second factor) – or uses a passkey.
/// Also: create a family, join a family, set up the authenticator, parent mode, log out.
/// </summary>
[Route("konto"), AllowWithoutProfile, AllowWithoutMfa]
public class AccountController(
    SignInManager<Member> signIn,
    UserManager<Member> users,
    FamilyService families,
    DeviceService devices,
    AuthDb auth,
    AppDb app,
    IConfiguration config,
    CurrentProfile current,
    TimeProvider clock) : Controller
{
    /// <summary>Remembers the family code on this device for the adults.</summary>
    public const string FamilyCookie = "rr.family";

    private const string LoginFailed = "Forkert familiekode, navn eller adgangskode.";
    private const string DeviceNotApproved = "Denne enhed er ikke godkendt til børn endnu. En voksen logger ind og godkender den under »👪 Familie«.";

    private string? InviteCode => config["Registration:InviteCode"] is { Length: > 0 } c ? c : null;
    private bool RegistrationOpen => config.GetValue("Registration:Open", false);

    [HttpGet("log-ind"), AllowAnonymous]
    public async Task<IActionResult> Login(string? returnUrl, string? mode)
    {
        var device = await devices.CurrentAsync();
        var form = new LoginForm
        {
            ReturnUrl = returnUrl,
            // On a device that isn't approved, children can't log in anyway – start on the adult tab.
            Mode = mode == "voksen" || (mode is null && device is null) ? "voksen" : "barn",
            FamilyCode = await RememberedFamilyCodeAsync(device),
        };
        return View(await LoginModelAsync(form, device));
    }

    [HttpPost("log-ind"), AllowAnonymous, EnableRateLimiting(RateLimits.Login)]
    public Task<IActionResult> Login(LoginForm form) => form.IsChild ? ChildLoginAsync(form) : AdultLoginAsync(form);

    private async Task<IActionResult> ChildLoginAsync(LoginForm form)
    {
        var device = await devices.CurrentAsync();
        if (device is null) return await LoginErrorAsync(form, null, DeviceNotApproved);

        var member = form.MemberId is { Length: > 0 } id ? await users.FindByIdAsync(id) : null;
        if (member is null || member.FamilyId != device.FamilyId || member.Kind != MemberKind.Child)
            return await LoginErrorAsync(form, device, "Tryk på dit navn først.");
        if (PicturePassword.Parse(form.Pictures) is not { } pictures)
            return await LoginErrorAsync(form, device, $"Tryk på dine {PicturePassword.Length} billeder.");

        var result = await signIn.CheckPasswordSignInAsync(member, PicturePassword.ToSecret(pictures), lockoutOnFailure: true);
        if (result.IsLockedOut) return await LoginErrorAsync(form, device, "For mange forkerte forsøg. Prøv igen om et kvarter – eller bed en voksen om en ny billedkode.");
        if (!result.Succeeded) return await LoginErrorAsync(form, device, "Det var ikke de rigtige billeder. Prøv igen.");

        var token = devices.CurrentToken!;
        await signIn.SignInWithClaimsAsync(member, isPersistent: true, [new Claim(SecurityClaims.Device, DeviceService.Hash(token))]);
        await devices.TouchAsync(device);
        await LoggedInAsync(member);
        return Redirect(Url.IsLocalUrl(form.ReturnUrl) ? form.ReturnUrl! : "/");
    }

    private async Task<IActionResult> AdultLoginAsync(LoginForm form)
    {
        var member = await families.FindForLoginAsync(form.FamilyCode, form.Name);
        if (member is null || member.Kind != MemberKind.Parent || string.IsNullOrEmpty(form.Password))
        {
            // Same work as a real check, so the answer time doesn't reveal whether the family/name exists.
            users.PasswordHasher.VerifyHashedPassword(new Member(), DummyHash, form.Password ?? "");
            return await LoginErrorAsync(form, await devices.CurrentAsync(), LoginFailed);
        }

        // With the authenticator set up, this only sets a short "password OK" cookie and asks for the code next.
        var result = await signIn.PasswordSignInAsync(member, form.Password, isPersistent: false, lockoutOnFailure: true);
        if (result.IsLockedOut) return await LoginErrorAsync(form, await devices.CurrentAsync(), "For mange forkerte forsøg. Prøv igen om et kvarter.");
        if (!result.Succeeded && !result.RequiresTwoFactor) return await LoginErrorAsync(form, await devices.CurrentAsync(), LoginFailed);

        RememberFamily(Codes.Normalize(form.FamilyCode));
        if (result.RequiresTwoFactor) return Redirect("/konto/kode" + ReturnQuery(form.ReturnUrl));
        // Password only: an adult who never finished setting up the authenticator app.
        await LoggedInAsync(member);
        return Redirect(RequireParentMfaFilter.SetupPath);
    }

    /// <summary>Passkey login, step 1: a fresh challenge for the browser (any of the site's passkeys may answer it).</summary>
    [HttpPost("adgangsnoegle/muligheder"), AllowAnonymous, EnableRateLimiting(RateLimits.Login)]
    public async Task<IActionResult> PasskeyOptions() =>
        Content(await signIn.MakePasskeyRequestOptionsAsync(null), "application/json");

    /// <summary>
    /// Passkey login, step 2: the signed answer from the phone/PC. A passkey is something the adult has (the device) and
    /// something they know or are (PIN, fingerprint, face – the browser is told to require it), so it counts as both factors.
    /// </summary>
    [HttpPost("adgangsnoegle"), AllowAnonymous, EnableRateLimiting(RateLimits.Login)]
    public async Task<IActionResult> PasskeyLogin(string? credential, string? returnUrl)
    {
        var form = new LoginForm { Mode = "voksen", ReturnUrl = returnUrl, FamilyCode = Request.Cookies[FamilyCookie] is { } c ? Codes.Pretty(Codes.Normalize(c)) : null };
        PasskeyAssertionResult<Member>? result = null;
        if (!string.IsNullOrEmpty(credential))
        {
            try { result = await signIn.PerformPasskeyAssertionAsync(credential); }
            catch (InvalidOperationException) { } // no passkey login in progress (an old page, or the challenge cookie expired)
        }
        if (result is not { Succeeded: true, User: { Kind: MemberKind.Parent } member })
            return await LoginErrorAsync(form, await devices.CurrentAsync(), "Adgangsnøglen virkede ikke. Prøv igen, eller log ind med adgangskode og kode fra appen.");
        if (await users.IsLockedOutAsync(member) || !await signIn.CanSignInAsync(member))
            return await LoginErrorAsync(form, await devices.CurrentAsync(), "For mange forkerte forsøg. Prøv igen om et kvarter.");

        await users.AddOrUpdatePasskeyAsync(member, result.Passkey); // remembers the new signature counter
        await users.ResetAccessFailedCountAsync(member);
        await signIn.SignInWithClaimsAsync(member, isPersistent: false, [new Claim(SecurityClaims.AuthMethod, SecurityClaims.Mfa)]);
        await LoggedInAsync(member);
        if (await auth.Families.Where(f => f.Id == member.FamilyId).Select(f => f.Code).FirstOrDefaultAsync() is { } code) RememberFamily(code);
        return Redirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "/profiler");
    }

    [HttpGet("kode"), AllowAnonymous]
    public async Task<IActionResult> TwoFactor(string? returnUrl) =>
        await signIn.GetTwoFactorAuthenticationUserAsync() is null
            ? Redirect("/konto/log-ind?mode=voksen")
            : View(new TwoFactorModel(returnUrl, null));

    [HttpPost("kode"), AllowAnonymous, EnableRateLimiting(RateLimits.Login)]
    public async Task<IActionResult> TwoFactor(string? code, string? returnUrl)
    {
        if (await signIn.GetTwoFactorAuthenticationUserAsync() is not { } member) return Redirect("/konto/log-ind?mode=voksen");
        var clean = Authenticator.NormalizeCode(code);
        var result = clean.Length == 6 && clean.All(char.IsAsciiDigit)
            ? await signIn.TwoFactorAuthenticatorSignInAsync(clean, isPersistent: false, rememberClient: false)
            : await signIn.TwoFactorRecoveryCodeSignInAsync(clean);
        if (result.IsLockedOut) return View(new TwoFactorModel(returnUrl, "For mange forkerte forsøg. Prøv igen om et kvarter."));
        if (!result.Succeeded) return View(new TwoFactorModel(returnUrl, "Forkert kode. Brug den nyeste kode fra appen."));

        await LoggedInAsync(member);
        if (clean.Contains('-'))
            TempData["Warn"] = $"Du har brugt en gendannelseskode. Der er {await users.CountRecoveryCodesAsync(member)} tilbage – lav nye under »👪 Familie«.";
        return Redirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "/profiler");
    }

    /// <summary>Set up (or change) the authenticator app. A new adult comes here right after signing up.</summary>
    [HttpGet("sikkerhed"), Authorize(Policy = FamilyController.AdultPolicy)]
    public async Task<IActionResult> Security()
    {
        var me = await MeAsync();
        // Once set up, the key is only shown again after "Ny authenticator-app" on the family page made a new one.
        if (me.TwoFactorEnabled && TempData.Peek(NewAuthenticatorFlag) is null) return Redirect("/familie#mig");
        return View(await SecurityModelAsync(me, null));
    }

    /// <summary>Set by the family page when it made a new authenticator key.</summary>
    public const string NewAuthenticatorFlag = "NewAuthenticator";

    [HttpPost("sikkerhed"), Authorize(Policy = FamilyController.AdultPolicy), EnableRateLimiting(RateLimits.Login)]
    public async Task<IActionResult> Security(string? code)
    {
        var me = await MeAsync();
        var clean = Authenticator.NormalizeCode(code);
        if (!await users.VerifyTwoFactorTokenAsync(me, users.Options.Tokens.AuthenticatorTokenProvider, clean))
            return View(await SecurityModelAsync(me, "Koden passer ikke. Tjek at uret på telefonen er rigtigt, og brug den nyeste kode."));

        TempData.Remove(NewAuthenticatorFlag);
        if (!me.TwoFactorEnabled)
        {
            await users.SetTwoFactorEnabledAsync(me, true);
            TempData["RecoveryCodes"] = string.Join(' ', await users.GenerateNewTwoFactorRecoveryCodesAsync(me, 10) ?? []);
        }
        else
        {
            TempData["Info"] = "Den nye authenticator-app er klar.";
        }
        // From now on the session counts as logged in with two factors.
        await signIn.SignInWithClaimsAsync(me, isPersistent: false, [new Claim(SecurityClaims.AuthMethod, SecurityClaims.Mfa)]);
        return Redirect(TempData.Peek("RecoveryCodes") is null ? "/familie#mig" : "/konto/gendannelseskoder");
    }

    /// <summary>Shows new recovery codes once.</summary>
    [HttpGet("gendannelseskoder"), Authorize(Policy = FamilyController.ParentPolicy)]
    public IActionResult RecoveryCodes() =>
        TempData["RecoveryCodes"] is string codes ? View(codes.Split(' ', StringSplitOptions.RemoveEmptyEntries)) : Redirect("/familie");

    /// <summary>Parent mode on a child's device: the child is logged out, and an adult logs in (with the second factor).</summary>
    [HttpPost("voksen")]
    public async Task<IActionResult> ParentMode()
    {
        await signIn.SignOutAsync();
        current.Clear();
        return Redirect("/konto/log-ind?mode=voksen");
    }

    [HttpGet("opret"), AllowAnonymous]
    public IActionResult Register() => View(new RegisterForm());

    [HttpPost("opret"), AllowAnonymous, EnableRateLimiting(RateLimits.Login)]
    public async Task<IActionResult> Register(RegisterForm form)
    {
        try
        {
            var invite = await families.CheckInviteAsync(form.InviteCode, InviteCode, RegistrationOpen);
            var (family, parent) = await families.CreateFamilyAsync(form.Name, form.Password);
            if (invite is not null) await families.MarkUsedAsync(invite);
            await signIn.SignInAsync(parent, isPersistent: false);
            await LoggedInAsync(parent);
            RememberFamily(family.Code);
            TempData["NewFamilyCode"] = Codes.Pretty(family.Code);
            return Redirect(RequireParentMfaFilter.SetupPath);
        }
        catch (FamilyException ex)
        {
            return FormError(form, ex.Message);
        }
    }

    [HttpGet("deltag"), AllowAnonymous]
    public IActionResult Join() => View(new JoinForm());

    [HttpPost("deltag"), AllowAnonymous, EnableRateLimiting(RateLimits.Login)]
    public async Task<IActionResult> Join(JoinForm form)
    {
        try
        {
            var parent = await families.JoinFamilyAsync(form.JoinCode, form.Name, form.Password);
            await signIn.SignInAsync(parent, isPersistent: false);
            await LoggedInAsync(parent);
            TempData["Info"] = "Velkommen i familien! 🦊 Sæt nu en authenticator-app op.";
            return Redirect(RequireParentMfaFilter.SetupPath);
        }
        catch (FamilyException ex)
        {
            return FormError(form, ex.Message);
        }
    }

    /// <summary>An adult with a reset code from the administrator: new password, then a new authenticator app.</summary>
    [HttpGet("nulstil"), AllowAnonymous]
    public IActionResult Reset() => View(new ResetForm { FamilyCode = Request.Cookies[FamilyCookie] is { } c ? Codes.Pretty(Codes.Normalize(c)) : null });

    [HttpPost("nulstil"), AllowAnonymous, EnableRateLimiting(RateLimits.Login)]
    public async Task<IActionResult> Reset(ResetForm form)
    {
        try
        {
            var parent = await families.ResetParentAsync(form.FamilyCode, form.Name, form.ResetCode, form.Password);
            await signIn.SignInAsync(parent, isPersistent: false);
            await LoggedInAsync(parent);
            TempData["Info"] = "Din nye adgangskode er gemt. Sæt nu en authenticator-app op igen.";
            return Redirect(RequireParentMfaFilter.SetupPath);
        }
        catch (FamilyException ex)
        {
            form.Password = null;
            return FormError(form, ex.Message);
        }
    }

    [HttpPost("log-ud"), Authorize]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        current.Clear();
        return Redirect("/konto/log-ind");
    }

    private async Task<Member> MeAsync() => await users.GetUserAsync(User) ?? throw new UserFacingException("Log ind igen.");

    private async Task<SecuritySetupModel> SecurityModelAsync(Member me, string? error)
    {
        var key = await users.GetAuthenticatorKeyAsync(me);
        if (string.IsNullOrEmpty(key))
        {
            await users.ResetAuthenticatorKeyAsync(me);
            key = (await users.GetAuthenticatorKeyAsync(me))!;
        }
        var family = await auth.Families.SingleAsync(f => f.Id == me.FamilyId);
        var uri = Authenticator.Uri(key, $"{me.DisplayName} ({Codes.Pretty(family.Code)})");
        return new SecuritySetupModel(Authenticator.FormatKey(key), Authenticator.QrDataUri(uri), me.TwoFactorEnabled, error);
    }

    private async Task LoggedInAsync(Member member)
    {
        member.LastLoginAt = clock.GetUtcNow().UtcDateTime;
        await users.UpdateAsync(member);
        current.Clear();
    }

    private async Task<string?> RememberedFamilyCodeAsync(TrustedDevice? device)
    {
        if (Request.Cookies[FamilyCookie] is { } code) return Codes.Pretty(Codes.Normalize(code));
        if (device is null) return null;
        return await auth.Families.Where(f => f.Id == device.FamilyId).Select(f => f.Code).FirstOrDefaultAsync() is { } c ? Codes.Pretty(c) : null;
    }

    private async Task<LoginModel> LoginModelAsync(LoginForm form, TrustedDevice? device)
    {
        var children = new List<DeviceChild>();
        if (device is not null)
        {
            // An approved device belongs to the family, so it may show who can log in on it.
            var members = await auth.Users.Where(u => u.FamilyId == device.FamilyId && u.Kind == MemberKind.Child).ToListAsync();
            var profiles = await app.Profiles.Where(p => p.FamilyId == device.FamilyId).ToListAsync();
            children = members.Select(m => new DeviceChild(m, profiles.FirstOrDefault(p => p.MemberId == m.Id)))
                .OrderBy(c => c.Member.DisplayName, StringComparer.CurrentCultureIgnoreCase).ToList();
        }
        return new LoginModel(form, device, children);
    }

    private void RememberFamily(string code) => Response.Cookies.Append(FamilyCookie, code, new CookieOptions
    {
        HttpOnly = true, Secure = Request.IsHttps, SameSite = SameSiteMode.Strict, IsEssential = true, Expires = clock.GetUtcNow().AddYears(1),
    });

    private async Task<IActionResult> LoginErrorAsync(LoginForm form, TrustedDevice? device, string error)
    {
        ViewData["Error"] = error;
        form.Password = null;
        form.Pictures = null;
        return View(nameof(Login), await LoginModelAsync(form, device));
    }

    private ViewResult FormError(object form, string error)
    {
        ViewData["Error"] = error;
        return View(form);
    }

    private static string ReturnQuery(string? returnUrl) =>
        string.IsNullOrEmpty(returnUrl) ? "" : "?returnUrl=" + Uri.EscapeDataString(returnUrl);

    private static readonly string DummyHash = new PasswordHasher<Member>().HashPassword(new Member(), Guid.NewGuid().ToString());
}
