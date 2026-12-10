using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Regneraeven.Core.Room;
using Regneraeven.Web.Data;
using Regneraeven.Web.Models;
using Regneraeven.Web.Services;

namespace Regneraeven.Web.Controllers;

/// <summary>
/// "Mit værelse": themes, things and animals. The room engine (wwwroot/js/room) draws the room and lets the child move,
/// flip, turn and box things; the page saves the room here. Themes are free; things and animals are paid with gold from
/// tasks – never real money.
/// </summary>
[Route("vaerelse")]
public class RoomController(AppDb db, CurrentProfile current) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var p = await current.RequireAsync();
        var bought = await BoughtAsync(p);
        var stored = RoomStates.Parse(p.Room);
        var state = RoomStates.Sanitize(stored, bought, RoomStates.Starter());
        if (stored.Refund > 0)
        {
            // Shown once: the gold for the old room's things was given back when themes came.
            p.Room = RoomStates.Format(state);
            await db.SaveChangesAsync();
        }
        return View(new RoomModel(p, RoomCatalog.Owned(bought).ToList(), state, stored.Refund));
    }

    /// <summary>Buys a thing or an animal (called by the page). The page puts it in the room afterwards.</summary>
    [HttpPost("koeb")]
    public async Task<IActionResult> Buy(string? id)
    {
        var p = await current.RequireAsync();
        var bought = await BoughtAsync(p);
        var (check, name, price) = RoomCatalog.CanBuy(id, p.Gold, bought);
        switch (check)
        {
            case RoomCatalog.BuyCheck.Unknown: throw new UserFacingException("Den ting findes ikke i butikken.");
            case RoomCatalog.BuyCheck.AlreadyOwned: throw new UserFacingException("Den har du allerede.");
            case RoomCatalog.BuyCheck.Free: throw new UserFacingException("Temaerne og deres ræve er gratis – vælg dem bare.");
            case RoomCatalog.BuyCheck.NotEnoughGold: throw new UserFacingException($"Du mangler {price - p.Gold} guld. Løs flere opgaver! 🦊");
        }
        p.Gold -= price;
        db.RoomPurchases.Add(new RoomPurchase { ProfileId = p.Id, ItemId = id!, Price = price });
        bought.Add(id!);
        await db.SaveChangesAsync();
        return Json(new { ok = true, gold = p.Gold, owned = RoomCatalog.Owned(bought), message = $"Du har købt {name} for {price} guld! 🎉" });
    }

    /// <summary>Saves the room after the child has changed something (called by the page while it plays).</summary>
    [HttpPost("indret")]
    public async Task<IActionResult> Save([FromBody] RoomState? state)
    {
        var p = await current.RequireAsync();
        var bought = await BoughtAsync(p);
        var saved = RoomStates.Sanitize(RoomStates.Parse(p.Room), bought, RoomStates.Starter());
        p.Room = RoomStates.Format(RoomStates.Sanitize(state, bought, saved));
        await db.SaveChangesAsync();
        return Json(new { ok = true });
    }

    private async Task<HashSet<string>> BoughtAsync(Profile p) =>
        (await db.RoomPurchases.Where(r => r.ProfileId == p.Id).Select(r => r.ItemId).ToListAsync()).ToHashSet();
}
