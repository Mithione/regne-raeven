using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Regneraeven.Server.Auth;
using Regneraeven.Web.Services;

namespace Regneraeven.Server.Admin;

/// <summary>For the administrator (Entra ID, app role "Admin"): invitations, reset codes for adults, delete families.</summary>
[Route("admin"), Authorize(Policy = AdminSetup.Policy), AllowWithoutProfile, AllowWithoutMfa]
public class AdminController(AdminService admin) : Controller
{
    private string Me => AdminSetup.Who(User);

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        ViewData["Admin"] = User.Identity?.Name ?? Me;
        return View(await admin.OverviewAsync());
    }

    [HttpPost("invitation")]
    public Task<IActionResult> CreateInvite(string? note) => Do(async () =>
    {
        var code = await admin.CreateInviteAsync(Me, note);
        TempData["NewCode"] = $"Invitationskode{(string.IsNullOrWhiteSpace(note) ? "" : $" ({note.Trim()})")}: {Codes.Pretty(code)} – gyldig i {AdminService.InviteLifetime.TotalDays:0} dage, virker én gang på /konto/opret.";
    }, "#invitationer");

    [HttpPost("invitation/{id:int}/slet")]
    public Task<IActionResult> DeleteInvite(int id) => Do(() => admin.DeleteInviteAsync(Me, id), "#invitationer");

    [HttpPost("nulstil/{memberId}")]
    public Task<IActionResult> CreateReset(string memberId) => Do(async () =>
    {
        var (code, parent) = await admin.CreateResetAsync(Me, memberId);
        TempData["NewCode"] = $"Nulstillingskode til {parent.DisplayName}: {Codes.Pretty(code)} – gyldig i {AdminService.ResetLifetime.TotalHours:0} timer. "
            + "Giv den til personen (fx på telefon), og bed dem gå til /konto/nulstil.";
    }, "#familier");

    [HttpPost("familie/{id}/slet")]
    public Task<IActionResult> DeleteFamily(string id, string? confirmCode) => Do(async () =>
    {
        await admin.DeleteFamilyAsync(Me, id, confirmCode);
        TempData["Info"] = "Familien er slettet.";
    }, "#familier");

    [HttpPost("log-ud")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(AdminSetup.CookieScheme);
        return Redirect("/");
    }

    /// <summary>Signed in with Entra, but without the Admin role.</summary>
    [HttpGet("ingen-adgang"), AllowAnonymous]
    public IActionResult Denied() => Content("Du har ikke adgang til admin-delen. Bed om rollen »Admin« på app-registreringen i Entra ID.", "text/plain; charset=utf-8");

    private async Task<IActionResult> Do(Func<Task> action, string anchor)
    {
        try
        {
            await action();
        }
        catch (FamilyException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return Redirect("/admin" + anchor);
    }
}
