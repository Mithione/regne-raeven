using Regneraeven.Core.Progress;

namespace Regneraeven.Core.Tests;

public class TablePracticeTests
{
    private static readonly DateTime Now = new(2026, 12, 9, 15, 0, 0, DateTimeKind.Utc);

    private static int[] Answers(int table) => Enumerable.Range(1, TablePractice.Rows).Select(i => i * table).ToArray();

    [Theory]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(12, true)]
    [InlineData(13, false)]
    public void Only_the_tables_on_the_page_can_be_practised(int table, bool ok) => Assert.Equal(ok, TablePractice.IsTable(table));

    [Fact]
    public void All_ten_answers_must_be_right_and_in_order()
    {
        Assert.True(TablePractice.AllRight(7, Answers(7)));
        Assert.False(TablePractice.AllRight(7, Answers(6)));
        Assert.False(TablePractice.AllRight(7, Answers(7).Take(9).ToArray()));
        Assert.False(TablePractice.AllRight(7, Answers(7).Reverse().ToArray()));
        Assert.False(TablePractice.AllRight(7, null));
        var oneWrong = Answers(7);
        oneWrong[4] = 36;
        Assert.False(TablePractice.AllRight(7, oneWrong));
    }

    [Fact]
    public void Tables_count_in_a_row_until_the_break_gets_too_long()
    {
        Assert.Equal(1, TablePractice.InARow(null, 0, Now));
        Assert.Equal(3, TablePractice.InARow(Now.AddMinutes(-2), 2, Now));
        Assert.Equal(3, TablePractice.InARow(Now - TablePractice.MaxBreak, 2, Now));
        Assert.Equal(1, TablePractice.InARow(Now - TablePractice.MaxBreak - TimeSpan.FromSeconds(1), 2, Now));
        Assert.Equal(1, TablePractice.InARow(Now.AddMinutes(1), 2, Now)); // a clock that went backwards

        Assert.Equal(2, TablePractice.Current(Now.AddMinutes(-2), 2, Now));
        Assert.Equal(0, TablePractice.Current(Now.AddHours(-1), 4, Now));
        Assert.Equal(0, TablePractice.Current(null, 0, Now));
    }

    [Fact]
    public void Bonus_gold_comes_at_three_and_five_in_a_row_once_a_day()
    {
        Assert.Null(TablePractice.BonusFor(2, []));
        Assert.Equal(new TableBonus(3, 5), TablePractice.BonusFor(3, []));
        Assert.Null(TablePractice.BonusFor(4, [3]));
        Assert.Equal(new TableBonus(5, 10), TablePractice.BonusFor(5, [3]));
        Assert.Null(TablePractice.BonusFor(6, [3, 5]));
        Assert.Null(TablePractice.BonusFor(3, [3])); // a second run the same day
    }

    [Fact]
    public void Xp_for_the_first_ten_tables_a_day()
    {
        Assert.Equal(TablePractice.Xp, TablePractice.XpFor(0));
        Assert.Equal(TablePractice.Xp, TablePractice.XpFor(TablePractice.XpTablesPerDay - 1));
        Assert.Equal(0, TablePractice.XpFor(TablePractice.XpTablesPerDay));
    }
}
