using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Regneraeven.Web.Data;
using Regneraeven.Web.Services;

namespace Regneraeven.Server.Auth;

public sealed record FamilyChild(Member Member, Profile? Profile);

public sealed record FamilyModel(
    Family Family, Member Me, List<Member> Parents, List<FamilyChild> Children, string? NewJoinCode, string? NewFamilyCode,
    List<TrustedDevice> Devices, TrustedDevice? ThisDevice, int RecoveryCodesLeft);

/// <summary>
/// For parents (logged in with both factors): the family code, children (name, picture code, delete), approved devices,
/// another adult, own password and authenticator, delete the family.
/// </summary>
[Route("familie"), Authorize(Policy = FamilyController.ParentPolicy), AllowWithoutProfile]
public class FamilyController(AuthDb auth, AppDb app, UserManager<Member> users, SignInManager<Member> signIn, FamilyService families, DeviceService devices, CurrentProfile current) : Controller
{
    /// <summary>An adult logged in with password + authenticator code.</summary>
    public const string ParentPolicy = "Forælder";
    /// <summary>An adult logged in with at least the password (only for setting up the authenticator).</summary>
    public const string AdultPolicy = "Voksen";

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var me = await MeAsync();
        var family = await auth.Families.SingleAsync(f => f.Id == me.FamilyId);
        var members = await auth.Users.Where(m => m.FamilyId == me.FamilyId).OrderBy(m => m.CreatedAt).ToListAsync();
        var profiles = await app.Profiles.Where(p => p.FamilyId == me.FamilyId).ToListAsync();
        var children = members.Where(m => m.Kind == MemberKind.Child)
            .Select(m => new FamilyChild(m, profiles.FirstOrDefault(p => p.MemberId == m.Id)))
            .OrderBy(c => c.Member.DisplayName, StringComparer.CurrentCultureIgnoreCase).ToList();
        ViewData["Nav"] = "familie";
        return View(new FamilyModel(family, me, members.Where(m => m.Kind == MemberKind.Parent).ToList(), children,
            TempData["NewJoinCode"] as string, TempData["NewFamilyCode"] as string,
            await devices.ListAsync(me.FamilyId), await devices.CurrentAsync() is { } d && d.FamilyId == me.FamilyId ? d : null,
            await users.CountRecoveryCodesAsync(me)));
    }

    [HttpPost("barn")]
    public Task<IActionResult> AddChild(string? name, int grade, string? color, string? pictures) => Do(async me =>
    {
        var profile = await families.AddChildAsync(me, name, grade, color, pictures);
        TempData["Info"] = $"{profile.Name} er oprettet. Husk billedkoden! 🦊";
    }, "#boern");

    [HttpPost("barn/{id}/kode")]
    public Task<IActionResult> ResetCode(string id, string? pictures) => Do(async me =>
    {
        await families.ResetChildCodeAsync(me, id, pictures);
        TempData["Info"] = "Den nye billedkode er gemt.";
    }, "#boern");

    [HttpPost("barn/{id}/navn")]
    public Task<IActionResult> Rename(string id, string? name) => Do(async me =>
    {
        await families.RenameChildAsync(me, id, name);
        TempData["Info"] = "Navnet er ændret. Barnet logger nu ind med det nye navn.";
    }, "#boern");

    [HttpPost("barn/{id}/slet")]
    public Task<IActionResult> DeleteChild(string id, string? confirmName) => Do(async me =>
    {
        var child = await users.FindByIdAsync(id);
        if (child is null || child.FamilyId != me.FamilyId) throw new FamilyException("Barnet findes ikke.");
        if (!string.Equals(confirmName?.Trim(), child.DisplayName, StringComparison.CurrentCultureIgnoreCase))
            throw new FamilyException($"Skriv »{child.DisplayName}« for at bekræfte, at barnet skal slettes.");
        await families.DeleteChildAsync(me, id);
        current.Clear();
        TempData["Info"] = $"{child.DisplayName} er slettet.";
    }, "#boern");

    /// <summary>Approves the device the parent is using right now, so the children can log in on it.</summary>
    [HttpPost("enhed")]
    public Task<IActionResult> ApproveDevice(string? name) => Do(async me =>
    {
        var device = await devices.ApproveCurrentAsync(me, name);
        TempData["Info"] = $"»{device.Name}« er godkendt. Børnene kan nu logge ind her med deres billedkode.";
    }, "#enheder");

    [HttpPost("enhed/{id:int}/fjern")]
    public Task<IActionResult> RevokeDevice(int id) => Do(async me =>
    {
        await devices.RevokeAsync(me, id);
        TempData["Info"] = "Enheden er fjernet. Børn, der er logget ind på den, bliver logget ud inden for få minutter.";
    }, "#enheder");

    [HttpPost("gendannelseskoder")]
    public async Task<IActionResult> NewRecoveryCodes()
    {
        var me = await MeAsync();
        TempData["RecoveryCodes"] = string.Join(' ', await users.GenerateNewTwoFactorRecoveryCodesAsync(me, 10) ?? []);
        return Redirect("/konto/gendannelseskoder");
    }

    /// <summary>New phone: a new key for the authenticator app. The old app stops working once the new one is confirmed.</summary>
    [HttpPost("ny-authenticator")]
    public async Task<IActionResult> NewAuthenticator()
    {
        var me = await MeAsync();
        await users.ResetAuthenticatorKeyAsync(me);
        await signIn.SignInWithClaimsAsync(me, isPersistent: false, [new System.Security.Claims.Claim(SecurityClaims.AuthMethod, SecurityClaims.Mfa)]);
        TempData[AccountController.NewAuthenticatorFlag] = "1";
        return Redirect(RequireParentMfaFilter.SetupPath);
    }

    [HttpPost("voksen-kode")]
    public Task<IActionResult> CreateJoinCode() => Do(async me =>
    {
        TempData["NewJoinCode"] = Codes.Pretty(await families.CreateJoinCodeAsync(me));
    }, "#voksne");

    [HttpPost("adgangskode")]
    public Task<IActionResult> ChangePassword(string? currentPassword, string? newPassword) => Do(async me =>
    {
        await families.ChangePasswordAsync(me, currentPassword, newPassword);
        await signIn.SignInWithClaimsAsync(me, isPersistent: false, [new System.Security.Claims.Claim(SecurityClaims.AuthMethod, SecurityClaims.Mfa)]);
        TempData["Info"] = "Din adgangskode er skiftet.";
    }, "#mig");

    [HttpPost("slet")]
    public async Task<IActionResult> DeleteFamily(string? confirmCode)
    {
        var me = await MeAsync();
        var family = await auth.Families.SingleAsync(f => f.Id == me.FamilyId);
        if (Codes.Normalize(confirmCode) != family.Code)
        {
            TempData["Error"] = "Skriv familiekoden for at bekræfte, at hele familien skal slettes.";
            return Redirect("/familie#slet");
        }
        await families.DeleteFamilyAsync(me);
        await signIn.SignOutAsync();
        current.Clear();
        Response.Cookies.Delete(AccountController.FamilyCookie);
        return Redirect("/konto/log-ind?mode=voksen");
    }

    private async Task<Member> MeAsync() =>
        await users.GetUserAsync(User) ?? throw new UserFacingException("Log ind igen.");

    private async Task<IActionResult> Do(Func<Member, Task> action, string anchor)
    {
        try
        {
            await action(await MeAsync());
        }
        catch (FamilyException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return Redirect("/familie" + anchor);
    }
}
