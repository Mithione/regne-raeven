using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Regneraeven.Core.Progress;
using Regneraeven.Web.Data;
using Regneraeven.Web.Models;
using Regneraeven.Web.Services;

namespace Regneraeven.Web.Controllers;

/// <summary>Tabeller: look up tables, and practise one – typed or said out loud – for XP and bonus gold.</summary>
public class TablesController(AppDb db, CurrentProfile current, GameService game, TaskSetService sets, TimeProvider clock) : Controller
{
    [HttpGet("tabeller")]
    public async Task<IActionResult> Index()
    {
        var p = await current.RequireAsync();
        var now = clock.GetUtcNow().UtcDateTime;
        var last = await LastAsync(p.Id);
        var today = await TodayAsync(p.Id);
        return View(new TablesModel(
            TablePractice.Current(last?.At, last?.InARow ?? 0, now),
            today.Count(r => r.XpAwarded > 0),
            today.Where(r => r.GoldBonus > 0).Select(r => r.InARow).ToList()));
    }

    /// <summary>The answers to 1·n … 10·n in that order, how long it took, and whether the microphone was used.</summary>
    public sealed record PracticeBody(int Table, int[]? Answers, double Seconds, bool Spoken);

    [HttpPost("tabeller/oevet")]
    public async Task<IActionResult> Practised([FromBody] PracticeBody body)
    {
        var p = await current.RequireAsync();
        if (!TablePractice.IsTable(body.Table)) throw new UserFacingException("Den tabel kan man ikke øve her.");
        if (!TablePractice.AllRight(body.Table, body.Answers))
            throw new UserFacingException("Resultatet ser forkert ud – prøv tabellen igen.");

        var now = clock.GetUtcNow().UtcDateTime;
        var last = await LastAsync(p.Id);
        if (body.Seconds < TablePractice.MinSeconds || (last is not null && now - last.At < TimeSpan.FromSeconds(TablePractice.MinSeconds)))
            throw new UserFacingException("Det gik vist lidt for hurtigt – prøv tabellen igen.");
        var today = await TodayAsync(p.Id);
        var xpTablesToday = today.Count(r => r.XpAwarded > 0);
        var givenToday = today.Where(r => r.GoldBonus > 0).Select(r => r.InARow).ToList();

        var inARow = TablePractice.InARow(last?.At, last?.InARow ?? 0, now);
        var xp = TablePractice.XpFor(xpTablesToday);
        var bonus = TablePractice.BonusFor(inARow, givenToday);

        var levelBefore = Leveling.FromXp(p.Xp).Level;
        var goldBefore = p.Gold;
        game.Award(p, xp, $"Tabeller: {body.Table}-tabellen{(body.Spoken ? " 🎤" : "")}");
        if (bonus is not null)
        {
            game.AwardGold(p, bonus.Gold, $"🔥 {bonus.InARow} tabeller i træk");
            givenToday.Add(bonus.InARow);
        }
        db.TableResults.Add(new TableResult
        {
            ProfileId = p.Id, Table = body.Table, Spoken = body.Spoken, Seconds = (int)Math.Min(body.Seconds, 3600),
            InARow = inARow, XpAwarded = xp, GoldBonus = bonus?.Gold ?? 0, At = now,
        });
        await db.SaveChangesAsync();
        var setsDone = await sets.CheckAsync(p);

        var info = Leveling.FromXp(p.Xp);
        return Json(new
        {
            xp,
            setsDone,
            inARow,
            bonusGold = bonus?.Gold ?? 0,
            bonusesToday = givenToday,
            xpTablesToday = xpTablesToday + (xp > 0 ? 1 : 0),
            gold = p.Gold,
            goldAwarded = p.Gold - goldBefore,
            level = info.Level,
            levelPercent = info.Percent,
            titleName = CurrentProfile.ShownTitle(p).Name,
            levelUp = GameService.LevelUpBetween(levelBefore, info.Level),
        });
    }

    private Task<TableResult?> LastAsync(int profileId) =>
        db.TableResults.Where(r => r.ProfileId == profileId).OrderByDescending(r => r.At).FirstOrDefaultAsync();

    /// <summary>Today's tables (the day as the clock on this computer/server counts it, like the daily tasks).</summary>
    private Task<List<TableResult>> TodayAsync(int profileId)
    {
        var local = clock.GetLocalNow();
        var startOfToday = new DateTimeOffset(local.Date, local.Offset).UtcDateTime;
        return db.TableResults.Where(r => r.ProfileId == profileId && r.At >= startOfToday).ToListAsync();
    }
}
