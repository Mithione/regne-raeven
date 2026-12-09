namespace Regneraeven.Core.Progress;

/// <summary>Bonus gold for practising <see cref="InARow"/> tables in a row.</summary>
public sealed record TableBonus(int InARow, int Gold);

/// <summary>
/// "Øv en tabel" under Tabeller: XP for every table filled in right – typed or said out loud – and bonus
/// gold for tables practised in a row (one after another, without a long break in between).
/// </summary>
public static class TablePractice
{
    /// <summary>The tables you can practise: 2 to 12, each with 1·n … 10·n.</summary>
    public const int First = 2, Last = 12, Rows = 10;

    /// <summary>XP for a finished table – for the first <see cref="XpTablesPerDay"/> tables a day (then just practice).</summary>
    public const int Xp = 5;
    public const int XpTablesPerDay = 10;

    /// <summary>A longer break than this between two tables starts the count over.</summary>
    public static readonly TimeSpan MaxBreak = TimeSpan.FromMinutes(10);

    /// <summary>Bonus gold at 3 and at 5 tables in a row – each once a day.</summary>
    public static readonly IReadOnlyList<TableBonus> Bonuses = [new(3, 5), new(5, 10)];

    /// <summary>Ten answers can't be typed or said faster than this.</summary>
    public const double MinSeconds = 3;

    public static bool IsTable(int table) => table is >= First and <= Last;

    /// <summary>The answers to 1·n … 10·n, in that order, and all of them right.</summary>
    public static bool AllRight(int table, IReadOnlyList<int>? answers) =>
        answers is { Count: Rows } && answers.Select((a, i) => a == (i + 1) * table).All(ok => ok);

    /// <summary>How many in a row this table makes: one more than the last one, unless the break was too long.</summary>
    public static int InARow(DateTime? lastAt, int lastInARow, DateTime now) =>
        lastAt is { } last && now >= last && now - last <= MaxBreak ? lastInARow + 1 : 1;

    /// <summary>The count to show right now: the last run, if it is still going.</summary>
    public static int Current(DateTime? lastAt, int lastInARow, DateTime now) => InARow(lastAt, lastInARow, now) - 1;

    /// <summary>XP for this table, given how many tables already gave XP today.</summary>
    public static int XpFor(int xpTablesToday) => xpTablesToday < XpTablesPerDay ? Xp : 0;

    /// <summary>The bonus for reaching <paramref name="inARow"/> – unless it was already given today.</summary>
    public static TableBonus? BonusFor(int inARow, IEnumerable<int> givenToday) =>
        Bonuses.FirstOrDefault(b => b.InARow == inARow && !givenToday.Contains(b.InARow));
}
