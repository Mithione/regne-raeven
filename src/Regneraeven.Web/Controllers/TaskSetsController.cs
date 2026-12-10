using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Regneraeven.Core.Progress;
using Regneraeven.Web.Data;
using Regneraeven.Web.Models;
using Regneraeven.Web.Services;

namespace Regneraeven.Web.Controllers;

/// <summary>
/// "Opgavesæt": a grown-up puts together tables, 10-finger lessons and game tasks for the child, with bonus gold when
/// everything is done. The child sees the sets and how far it is.
/// </summary>
[Route("opgavesaet")]
public class TaskSetsController(AppDb db, CurrentProfile current, TaskSetService sets) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var p = await current.RequireAsync();
        return View(new TaskSetsModel(p, await sets.OpenAsync(p), await sets.FinishedAsync(p), current.IsParent));
    }

    /// <summary>The grown-up's form: tables, lessons, up to <see cref="TaskSetsModel.TopicRows"/> topics with a count, bonus gold.</summary>
    [HttpPost("ny"), ParentOnly]
    public async Task<IActionResult> Create(string? title, int[]? tables, string[]? lessons, string[]? topic, int[]? count, int bonus)
    {
        var p = await current.RequireAsync();
        var topics = (topic ?? []).Select((slug, i) => ((string?)slug, count is not null && i < count.Length ? count[i] : 0));
        var goals = TaskSets.Build(tables ?? [], lessons ?? [], topics);
        var set = await sets.CreateAsync(p, title, goals, bonus);
        TempData["Info"] = $"Opgavesættet »{set.Title}« er lavet til {p.Name}.";
        return Redirect("/opgavesaet");
    }

    [HttpPost("{id:int}/slet"), ParentOnly]
    public async Task<IActionResult> Delete(int id)
    {
        var p = await current.RequireAsync();
        var set = await db.TaskSets.FirstOrDefaultAsync(s => s.Id == id && s.ProfileId == p.Id)
            ?? throw new UserFacingException("Opgavesættet findes ikke.");
        db.TaskSets.Remove(set);
        await db.SaveChangesAsync();
        TempData["Info"] = $"Opgavesættet »{set.Title}« er slettet.";
        return Redirect("/opgavesaet");
    }
}
