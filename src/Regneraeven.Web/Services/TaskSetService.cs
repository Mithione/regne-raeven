using Microsoft.EntityFrameworkCore;
using Regneraeven.Core.Progress;
using Regneraeven.Web.Data;

namespace Regneraeven.Web.Services;

/// <summary>A task set with how far the child is.</summary>
public sealed record TaskSetView(TaskSet Set, IReadOnlyList<GoalProgress> Goals)
{
    public int Percent => TaskSets.Percent(Goals);
    public int GoalsDone => Goals.Count(g => g.IsDone);
}

/// <summary>A task set the child just finished – shown with the result of what finished it.</summary>
public sealed record TaskSetDone(string Title, int Gold);

/// <summary>"Opgavesæt": progress from tables, 10-finger lessons and game tasks done after the set was made, and the bonus.</summary>
public class TaskSetService(AppDb db, GameService game, TimeProvider clock)
{
    public async Task<List<TaskSetView>> OpenAsync(Profile p)
    {
        var sets = await db.TaskSets.Where(s => s.ProfileId == p.Id && s.CompletedAt == null).OrderBy(s => s.CreatedAt).ToListAsync();
        return await WithProgressAsync(p, sets);
    }

    public Task<List<TaskSet>> FinishedAsync(Profile p, int count = 10) =>
        db.TaskSets.Where(s => s.ProfileId == p.Id && s.CompletedAt != null).OrderByDescending(s => s.CompletedAt).Take(count).ToListAsync();

    /// <summary>
    /// Pays the bonus for every open set that is now done, and saves. Called after the child practised a table,
    /// finished a 10-finger lesson or answered a game task.
    /// </summary>
    public async Task<List<TaskSetDone>> CheckAsync(Profile p)
    {
        var done = new List<TaskSetDone>();
        foreach (var view in await OpenAsync(p))
        {
            if (!TaskSets.IsDone(view.Goals)) continue;
            view.Set.CompletedAt = clock.GetUtcNow().UtcDateTime;
            game.AwardGold(p, view.Set.BonusGold, $"🎯 Opgavesæt: {view.Set.Title}");
            done.Add(new TaskSetDone(view.Set.Title, view.Set.BonusGold));
        }
        if (done.Count > 0) await db.SaveChangesAsync();
        return done;
    }

    private async Task<List<TaskSetView>> WithProgressAsync(Profile p, List<TaskSet> sets)
    {
        if (sets.Count == 0) return [];
        var since = sets.Min(s => s.CreatedAt);
        var tables = await db.TableResults.Where(r => r.ProfileId == p.Id && r.At >= since)
            .Select(r => new { r.Table, r.At }).ToListAsync();
        var lessons = await db.TypingResults.Where(r => r.ProfileId == p.Id && r.At >= since && r.Stars >= 1)
            .Select(r => new { r.LessonId, r.At }).ToListAsync();
        var solved = await db.GameTasks.Where(t => t.ProfileId == p.Id && t.Status == GameTaskStatus.Solved && t.FinishedAt >= since)
            .Select(t => new { t.Topic, At = t.FinishedAt!.Value }).ToListAsync();

        return sets.Select(s =>
        {
            var activity = new TaskSetActivity(
                tables.Where(r => r.At >= s.CreatedAt).Select(r => r.Table).ToHashSet(),
                lessons.Where(r => r.At >= s.CreatedAt).Select(r => r.LessonId).ToHashSet(),
                solved.Where(t => t.At >= s.CreatedAt).GroupBy(t => t.Topic).ToDictionary(g => g.Key, g => g.Count()));
            return new TaskSetView(s, TaskSets.Progress(TaskSets.Parse(s.Goals), activity));
        }).ToList();
    }

    /// <summary>A grown-up makes a set for the child.</summary>
    public async Task<TaskSet> CreateAsync(Profile p, string? title, IReadOnlyList<TaskSetGoal> goals, int bonusGold)
    {
        if (goals.Count == 0) throw new UserFacingException("Vælg mindst én ting, der skal laves – fx en tabel.");
        if (bonusGold is < 0 or > TaskSets.MaxBonusGold) throw new UserFacingException($"Bonussen kan være 0–{TaskSets.MaxBonusGold} guld.");
        if (await db.TaskSets.CountAsync(s => s.ProfileId == p.Id && s.CompletedAt == null) >= TaskSets.MaxOpen)
            throw new UserFacingException($"{p.Name} har allerede {TaskSets.MaxOpen} opgavesæt i gang. Slet et, før du laver et nyt.");
        title = (title ?? "").Trim();
        if (title.Length == 0) title = TaskSets.SuggestTitle(goals);
        var set = new TaskSet
        {
            ProfileId = p.Id,
            Title = title.Length > TaskSets.MaxTitle ? title[..TaskSets.MaxTitle] : title,
            Goals = TaskSets.Format(goals),
            BonusGold = bonusGold,
            CreatedAt = clock.GetUtcNow().UtcDateTime,
        };
        db.TaskSets.Add(set);
        await db.SaveChangesAsync();
        return set;
    }
}
