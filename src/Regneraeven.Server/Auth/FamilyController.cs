using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Regneraeven.Web.Data;
using Regneraeven.Web.Services;

namespace Regneraeven.Server.Auth;

public sealed record FamilyChild(Member Member, Profile? Profile);

public sealed record FamilyModel(Family Family, Member Me, List<Member> Parents, List<FamilyChild> Children, string? NewJoinCode, string? NewFamilyCode);

/// <summary>For parents: the family code, children (name, picture code, delete), another adult, own password, delete the family.</summary>
[Route("familie"), Authorize(Policy = FamilyController.ParentPolicy), AllowWithoutProfile]
public class FamilyController(AuthDb auth, AppDb app, UserManager<Member> users, SignInManager<Member> signIn, FamilyService families, CurrentProfile current) : Controller
{
    public const string ParentPolicy = "Forælder";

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
            TempData["NewJoinCode"] as string, TempData["NewFamilyCode"] as string));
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

    [HttpPost("voksen-kode")]
    public Task<IActionResult> CreateJoinCode() => Do(async me =>
    {
        TempData["NewJoinCode"] = Codes.Pretty(await families.CreateJoinCodeAsync(me));
    }, "#voksne");

    [HttpPost("adgangskode")]
    public Task<IActionResult> ChangePassword(string? currentPassword, string? newPassword) => Do(async me =>
    {
        await families.ChangePasswordAsync(me, currentPassword, newPassword);
        await signIn.RefreshSignInAsync(me);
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
