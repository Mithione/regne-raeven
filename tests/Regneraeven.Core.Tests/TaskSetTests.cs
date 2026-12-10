using Regneraeven.Core.Progress;
using Regneraeven.Core.Topics;

namespace Regneraeven.Core.Tests;

public class TaskSetTests
{
    private static readonly int[] AllTables = Enumerable.Range(TablePractice.First, TablePractice.Last - TablePractice.First + 1).ToArray();

    [Fact]
    public void Goals_are_built_from_the_form_without_unknown_or_doubled_ones()
    {
        var goals = TaskSets.Build([7, 3, 7, 13, 1], ["dk", "fj", "findes-ikke", "fj"],
            [("broeker", 3), ("BROEKER", 4), ("tekststykke", 2), ("procent", 0), (null, 5), ("plus", 99)]);

        Assert.Equal(["tabel:3", "tabel:7", "skriv:fj", "skriv:dk", "emne:broeker:7", "emne:plus:20"], goals.Select(g => g.Code));
    }

    [Fact]
    public void Goals_survive_being_stored_and_unknown_ones_are_left_out()
    {
        var goals = TaskSets.Build([2, 12], ["fj"], [("ligninger", 5)]);
        var stored = TaskSets.Format(goals);
        Assert.Equal("tabel:2;tabel:12;skriv:fj;emne:ligninger:5", stored);
        Assert.Equal(goals, TaskSets.Parse(stored));
        Assert.Equal(goals, TaskSets.Parse(stored + ";tabel:99;skriv:gammel;emne:x:1;noget;emne:plus:-1;tabel:2"));
        Assert.Empty(TaskSets.Parse(null));
    }

    [Fact]
    public void Goals_have_danish_names_and_links()
    {
        var goals = TaskSets.Build([7], ["fj"], [("broeker", 1), ("procent", 5)]);
        Assert.Equal(["Øv 7-tabellen", "10-finger: Pegefingrene: f og j", "Løs 1 opgave med brøker", "Løs 5 opgaver med procent"], goals.Select(g => g.Name));
        Assert.Equal(["/tabeller#oev", "/skriv/fj", "/spil", "/spil"], goals.Select(g => g.Link));
    }

    [Fact]
    public void A_title_is_suggested_when_none_is_written()
    {
        Assert.Equal("Øv alle tabellerne", TaskSets.SuggestTitle(TaskSets.Build(AllTables, [], [])));
        Assert.Equal("Øv 3-, 4- og 7-tabellen", TaskSets.SuggestTitle(TaskSets.Build([7, 4, 3], [], [])));
        Assert.Equal("Øv 8-tabellen", TaskSets.SuggestTitle(TaskSets.Build([8], [], [])));
        Assert.Equal("10-finger-træning", TaskSets.SuggestTitle(TaskSets.Build([], ["fj", "dk"], [])));
        Assert.Equal("Opgavesæt", TaskSets.SuggestTitle(TaskSets.Build([8], ["fj"], [])));
    }

    [Fact]
    public void Progress_counts_tables_lessons_and_solved_tasks()
    {
        var goals = TaskSets.Build([3, 4], ["fj"], [("broeker", 3)]);
        var some = new TaskSetActivity(new HashSet<int> { 3, 9 }, new HashSet<string> { "dk" }, new Dictionary<Topic, int> { [Topic.Broeker] = 2 });

        var progress = TaskSets.Progress(goals, some);
        Assert.Equal([true, false, false, false], progress.Select(p => p.IsDone));
        Assert.Equal(2, progress[3].Done);
        Assert.Equal(50, TaskSets.Percent(progress)); // 3 of 6 tasks
        Assert.False(TaskSets.IsDone(progress));

        var all = new TaskSetActivity(new HashSet<int> { 3, 4 }, new HashSet<string> { "fj" }, new Dictionary<Topic, int> { [Topic.Broeker] = 5 });
        var done = TaskSets.Progress(goals, all);
        Assert.True(TaskSets.IsDone(done));
        Assert.Equal(100, TaskSets.Percent(done));
        Assert.Equal(3, done[3].Done); // never more than the goal

        Assert.False(TaskSets.IsDone(TaskSets.Progress([], all))); // an empty set is never done
    }
}
