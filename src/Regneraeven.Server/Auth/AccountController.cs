using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Regneraeven.Web.Services;

namespace Regneraeven.Server.Auth;

public sealed class LoginForm
{
    /// <summary>"barn" (picture code) or "voksen" (password).</summary>
    public string? Mode { get; set; }
    public string? FamilyCode { get; set; }
    public string? Name { get; set; }
    public string? Password { get; set; }
    /// <summary>Picture numbers from the picture pad, e.g. "3,7,11,2".</summary>
    public string? Pictures { get; set; }
    public string? ReturnUrl { get; set; }

    public bool IsChild => Mode != "voksen";
}

public sealed class RegisterForm
{
    public string? Name { get; set; }
    public string? Password { get; set; }
    public string? InviteCode { get; set; }
}

public sealed class JoinForm
{
    public string? JoinCode { get; set; }
    public string? Name { get; set; }
    public string? Password { get; set; }
}

/// <summary>Log in (children with a picture code, adults with a password), create a family, join a family, log out.</summary>
[Route("konto"), AllowWithoutProfile]
public class AccountController(
    SignInManager<Member> signIn,
    UserManager<Member> users,
    FamilyService families,
    IConfiguration config,
    CurrentProfile current,
    TimeProvider clock) : Controller
{
    /// <summary>Remembers the family code on this device, so children only type their name and pictures.</summary>
    public const string FamilyCookie = "rr.family";

    /// <summary>A child stays logged in on the device for weeks; an adult for a short while (parent mode).</summary>
    public static readonly TimeSpan ChildSession = TimeSpan.FromDays(30);
    public static readonly TimeSpan ParentSession = TimeSpan.FromHours(2);

    private const string LoginFailed = "Forkert familiekode, navn eller kode.";

    private string? InviteCode => config["Registration:InviteCode"] is { Length: > 0 } c ? c : null;

    [HttpGet("log-ind"), AllowAnonymous]
    public IActionResult Login(string? returnUrl, string? mode) => View(new LoginForm
    {
        ReturnUrl = returnUrl,
        Mode = mode == "voksen" ? "voksen" : "barn",
        FamilyCode = Request.Cookies[FamilyCookie] is { } code ? Codes.Pretty(Codes.Normalize(code)) : null,
    });

    [HttpPost("log-ind"), AllowAnonymous, EnableRateLimiting(RateLimits.Login)]
    public async Task<IActionResult> Login(LoginForm form)
    {
        var secret = form.IsChild
            ? PicturePassword.Parse(form.Pictures) is { } pictures ? PicturePassword.ToSecret(pictures) : null
            : form.Password;
        var member = await families.FindForLoginAsync(form.FamilyCode, form.Name);

        if (member is null || string.IsNullOrEmpty(secret))
        {
            // Same work as a real check, so the answer time doesn't reveal whether the family/name exists.
            users.PasswordHasher.VerifyHashedPassword(new Member(), DummyHash, secret ?? "");
            return LoginError(form, LoginFailed);
        }

        var result = await signIn.CheckPasswordSignInAsync(member, secret, lockoutOnFailure: true);
        if (result.IsLockedOut) return LoginError(form, "For mange forkerte forsøg. Prøv igen om et kvarter – eller bed en voksen om en ny billedkode.");
        if (!result.Succeeded) return LoginError(form, LoginFailed);

        var isParent = member.Kind == MemberKind.Parent;
        var now = clock.GetUtcNow();
        await signIn.SignInAsync(member, new AuthenticationProperties
        {
            // Children: a cookie that survives closing the browser. Adults: gone when the browser closes, and after 2 hours without use.
            IsPersistent = !isParent,
            IssuedUtc = now,
            ExpiresUtc = now + (isParent ? ParentSession : ChildSession),
        });
        member.LastLoginAt = now.UtcDateTime;
        await users.UpdateAsync(member);
        current.Clear();

        RememberFamily(Codes.Normalize(form.FamilyCode));

        if (Url.IsLocalUrl(form.ReturnUrl)) return LocalRedirect(form.ReturnUrl!);
        return Redirect(isParent ? "/profiler" : "/");
    }

    [HttpGet("opret"), AllowAnonymous]
    public IActionResult Register() => View(new RegisterForm());

    [HttpPost("opret"), AllowAnonymous, EnableRateLimiting(RateLimits.Login)]
    public async Task<IActionResult> Register(RegisterForm form)
    {
        if (InviteCode is { } code && !string.Equals(form.InviteCode?.Trim(), code, StringComparison.OrdinalIgnoreCase))
            return FormError(form, "Invitationskoden er forkert.");
        try
        {
            var (family, parent) = await families.CreateFamilyAsync(form.Name, form.Password);
            await SignInParentAsync(parent);
            RememberFamily(family.Code);
            TempData["NewFamilyCode"] = Codes.Pretty(family.Code);
            return Redirect("/familie");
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
            await SignInParentAsync(parent);
            TempData["Info"] = "Velkommen i familien! 🦊";
            return Redirect("/familie");
        }
        catch (FamilyException ex)
        {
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

    private async Task SignInParentAsync(Member parent)
    {
        var now = clock.GetUtcNow();
        await signIn.SignInAsync(parent, new AuthenticationProperties { IsPersistent = false, IssuedUtc = now, ExpiresUtc = now + ParentSession });
        current.Clear();
    }

    private void RememberFamily(string code) => Response.Cookies.Append(FamilyCookie, code, new CookieOptions
    {
        HttpOnly = true, Secure = Request.IsHttps, SameSite = SameSiteMode.Strict, IsEssential = true, Expires = clock.GetUtcNow().AddYears(1),
    });

    private ViewResult LoginError(LoginForm form, string error)
    {
        ViewData["Error"] = error;
        form.Password = null;
        form.Pictures = null;
        return View(nameof(Login), form);
    }

    private ViewResult FormError(object form, string error)
    {
        ViewData["Error"] = error;
        return View(form);
    }

    private static readonly string DummyHash = new PasswordHasher<Member>().HashPassword(new Member(), Guid.NewGuid().ToString());
}
