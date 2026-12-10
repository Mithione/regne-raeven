using System.Globalization;
using Regneraeven.Core.Topics;
using Regneraeven.Core.Typing;

namespace Regneraeven.Core.Progress;

public enum TaskSetGoalKind
{
    /// <summary>Practise a table under Tabeller → "Øv en tabel".</summary>
    Table,
    /// <summary>Finish a 10-finger lesson with at least one star.</summary>
    Typing,
    /// <summary>Solve a number of tasks in a topic in the game (daily tasks or training).</summary>
    Topic,
}

/// <summary>One goal in a task set. <see cref="Key"/> is the table number, the lesson id or the topic slug.</summary>
public sealed record TaskSetGoal(TaskSetGoalKind Kind, string Key, int Count = 1)
{
    /// <summary>How the goal is stored: "tabel:7", "skriv:fj" or "emne:broeker:5".</summary>
    public string Code => Kind switch
    {
        TaskSetGoalKind.Table => $"tabel:{Key}",
        TaskSetGoalKind.Typing => $"skriv:{Key}",
        _ => $"emne:{Key}:{Count.ToString(CultureInfo.InvariantCulture)}",
    };

    public string Icon => Kind switch { TaskSetGoalKind.Table => "🔢", TaskSetGoalKind.Typing => "⌨️", _ => TopicCatalog.FromSlug(Key)?.Icon ?? "🎮" };

    public string Name => Kind switch
    {
        TaskSetGoalKind.Table => $"Øv {Key}-tabellen",
        TaskSetGoalKind.Typing => $"10-finger: {TypingCourse.Find(Key)?.Title ?? Key}",
        _ => $"Løs {Count} {(Count == 1 ? "opgave" : "opgaver")} med {TopicCatalog.FromSlug(Key)?.Name.ToLowerInvariant() ?? Key}",
    };

    /// <summary>Where the child does it.</summary>
    public string Link => Kind switch
    {
        TaskSetGoalKind.Table => "/tabeller#oev",
        TaskSetGoalKind.Typing => $"/skriv/{Uri.EscapeDataString(Key)}",
        _ => "/spil",
    };
}

/// <summary>What the child has done since a task set was made.</summary>
/// <param name="Tables">Tables practised (right) under "Øv en tabel".</param>
/// <param name="Lessons">10-finger lessons finished with at least one star.</param>
/// <param name="Solved">Game tasks solved per topic.</param>
public sealed record TaskSetActivity(IReadOnlySet<int> Tables, IReadOnlySet<string> Lessons, IReadOnlyDictionary<Topic, int> Solved)
{
    public static readonly TaskSetActivity None = new(new HashSet<int>(), new HashSet<string>(), new Dictionary<Topic, int>());
}

public sealed record GoalProgress(TaskSetGoal Goal, int Done)
{
    public bool IsDone => Done >= Goal.Count;
}

/// <summary>
/// "Opgavesæt": a grown-up puts together goals for a child – tables to practise, 10-finger lessons and game tasks in a
/// topic – with bonus gold when all of them are done. Only what the child does after the set was made counts.
/// </summary>
public static class TaskSets
{
    public const int MaxGoals = 40;
    public const int MaxBonusGold = 100;
    public const int MaxTopicCount = 20;
    public const int MaxTitle = 60;
    /// <summary>Open sets per child – more than this is hard to keep track of.</summary>
    public const int MaxOpen = 10;

    /// <summary>"tabel:2;tabel:3;skriv:fj;emne:broeker:5"</summary>
    public static string Format(IEnumerable<TaskSetGoal> goals) => string.Join(';', goals.Select(g => g.Code));

    /// <summary>Reads stored goals. Goals that no longer exist (or were never valid) are left out.</summary>
    public static IReadOnlyList<TaskSetGoal> Parse(string? stored)
    {
        var goals = new List<TaskSetGoal>();
        foreach (var code in (stored ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = code.Split(':');
            var goal = parts switch
            {
                ["tabel", var n] when int.TryParse(n, NumberStyles.None, CultureInfo.InvariantCulture, out var t) => Table(t),
                ["skriv", var id] => Typing(id),
                ["emne", var slug, var c] when int.TryParse(c, NumberStyles.None, CultureInfo.InvariantCulture, out var count) => Topic(slug, count),
                _ => null,
            };
            if (goal is not null && !goals.Contains(goal)) goals.Add(goal);
        }
        return goals;
    }

    public static TaskSetGoal? Table(int table) =>
        TablePractice.IsTable(table) ? new(TaskSetGoalKind.Table, table.ToString(CultureInfo.InvariantCulture)) : null;

    public static TaskSetGoal? Typing(string? lessonId) =>
        TypingCourse.Find(lessonId ?? "") is { } lesson ? new(TaskSetGoalKind.Typing, lesson.Id) : null;

    public static TaskSetGoal? Topic(string? slug, int count) =>
        TopicCatalog.FromSlug(slug) is { InGame: true } t && count is >= 1 and <= MaxTopicCount ? new(TaskSetGoalKind.Topic, t.Slug, count) : null;

    /// <summary>Builds the goals from a grown-up's form: unknown or doubled ones are dropped, the same topic is added up.</summary>
    public static IReadOnlyList<TaskSetGoal> Build(IEnumerable<int> tables, IEnumerable<string> lessons, IEnumerable<(string? Slug, int Count)> topics)
    {
        var goals = new List<TaskSetGoal>();
        goals.AddRange(tables.Order().Select(Table).OfType<TaskSetGoal>().Distinct());
        goals.AddRange(lessons.Select(Typing).OfType<TaskSetGoal>().Distinct()
            .OrderBy(g => TypingCourse.IndexOf(TypingCourse.Find(g.Key)!)));
        goals.AddRange(topics
            .Where(t => t.Count > 0 && TopicCatalog.FromSlug(t.Slug) is { InGame: true })
            .GroupBy(t => TopicCatalog.FromSlug(t.Slug)!.Slug)
            .Select(g => Topic(g.Key, Math.Min(MaxTopicCount, g.Sum(t => t.Count))))
            .OfType<TaskSetGoal>());
        return goals.Take(MaxGoals).ToList();
    }

    /// <summary>A title when the grown-up didn't write one, e.g. "Øv alle tabellerne" or "Øv 3-, 4- og 7-tabellen".</summary>
    public static string SuggestTitle(IReadOnlyList<TaskSetGoal> goals)
    {
        var tables = goals.Where(g => g.Kind == TaskSetGoalKind.Table).ToList();
        if (tables.Count == goals.Count && tables.Count > 0)
        {
            if (tables.Count == TablePractice.Last - TablePractice.First + 1) return "Øv alle tabellerne";
            if (tables.Count == 1) return tables[0].Name;
            var keys = tables.Select(t => t.Key).ToList();
            return $"Øv {string.Join("-, ", keys[..^1])}- og {keys[^1]}-tabellen";
        }
        if (goals.Count == 1) return goals[0].Name;
        if (goals.All(g => g.Kind == TaskSetGoalKind.Typing)) return "10-finger-træning";
        return "Opgavesæt";
    }

    public static IReadOnlyList<GoalProgress> Progress(IReadOnlyList<TaskSetGoal> goals, TaskSetActivity done) =>
        goals.Select(g => new GoalProgress(g, g.Kind switch
        {
            TaskSetGoalKind.Table => done.Tables.Contains(int.Parse(g.Key, CultureInfo.InvariantCulture)) ? 1 : 0,
            TaskSetGoalKind.Typing => done.Lessons.Contains(g.Key) ? 1 : 0,
            _ => Math.Min(g.Count, done.Solved.GetValueOrDefault(TopicCatalog.FromSlug(g.Key)!.Topic)),
        })).ToList();

    /// <summary>A set is done when it has goals and every one of them is done.</summary>
    public static bool IsDone(IReadOnlyList<GoalProgress> progress) => progress.Count > 0 && progress.All(p => p.IsDone);

    /// <summary>How far the child is, in percent, counting each task (a topic goal of 5 counts 5).</summary>
    public static int Percent(IReadOnlyList<GoalProgress> progress)
    {
        var total = progress.Sum(p => p.Goal.Count);
        return total == 0 ? 0 : 100 * progress.Sum(p => Math.Min(p.Done, p.Goal.Count)) / total;
    }
}
