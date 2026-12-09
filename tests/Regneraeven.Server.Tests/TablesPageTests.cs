using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Regneraeven.Core.Progress;
using Regneraeven.Web.Data;
using Xunit;

namespace Regneraeven.Server.Tests;

/// <summary>Tabeller → "Øv en tabel" on the website: XP for a table and bonus gold for tables in a row.</summary>
public class TablesPageTests(Site site) : IClassFixture<Site>
{
    private async Task<(Browser Device, int ProfileId)> ChildAsync(string name)
    {
        var mor = await site.NewFamilyAsync();
        await mor.Browser.AddChildAsync(name, "1,2,3,4");
        var device = await site.NewApprovedDeviceAsync(mor);
        var memberId = site.MemberId(mor.FamilyCode, name);
        Assert.Equal("/", (await device.LoginChildAsync(memberId, "1,2,3,4")).Location);
        return (device, site.Db((app, _) => app.Profiles.Single(p => p.MemberId == memberId).Id));
    }

    private Profile ProfileOf(int id) => site.Db((app, _) => app.Profiles.AsNoTracking().Single(p => p.Id == id));

    private static int[] Answers(int table) => Enumerable.Range(1, 10).Select(i => i * table).ToArray();

    private static Task<Page> PractiseAsync(Browser b, int table, int[]? answers = null, double seconds = 40, bool spoken = false) =>
        b.FetchAsync("/tabeller/oevet", JsonContent.Create(new { table, answers = answers ?? Answers(table), seconds, spoken }));

    private static JsonElement Ok(Page page)
    {
        Assert.Equal(HttpStatusCode.OK, page.Status);
        return JsonDocument.Parse(page.Html).RootElement;
    }

    private static string Error(Page page)
    {
        Assert.Equal(HttpStatusCode.BadRequest, page.Status);
        return JsonDocument.Parse(page.Html).RootElement.GetProperty("error").GetString()!;
    }

    /// <summary>Moves the child's tables back in time – as if they were practised a little while ago.</summary>
    private void Earlier(int profileId, TimeSpan by) => site.Db((app, _) =>
    {
        foreach (var r in app.TableResults.Where(r => r.ProfileId == profileId)) r.At -= by;
        return app.SaveChanges();
    });

    [Fact]
    public async Task The_page_shows_the_practice_with_tables_in_a_row()
    {
        var (child, _) = await ChildAsync("Alma");
        var page = await child.GetAsync("/tabeller");
        Assert.Equal(HttpStatusCode.OK, page.Status);
        Assert.Contains("data-tables-data", page.Html);
        Assert.Contains("\"inARow\":0", page.Html);
        Assert.Contains("js/tables.js", page.Html);
        Assert.Contains("data-mic", page.Html);
    }

    [Fact]
    public async Task A_table_gives_xp_and_three_and_five_in_a_row_give_bonus_gold_once_a_day()
    {
        var (child, id) = await ChildAsync("Bjørk");
        var start = ProfileOf(id);

        int[] tables = [7, 8, 9, 6, 3, 4];
        var results = new List<JsonElement>();
        foreach (var t in tables)
        {
            results.Add(Ok(await PractiseAsync(child, t, spoken: t == 9)));
            Earlier(id, TimeSpan.FromSeconds(10));
        }

        Assert.Equal([1, 2, 3, 4, 5, 6], results.Select(r => r.GetProperty("inARow").GetInt32()));
        Assert.All(results, r => Assert.Equal(TablePractice.Xp, r.GetProperty("xp").GetInt32()));
        Assert.Equal([0, 0, 5, 0, 10, 0], results.Select(r => r.GetProperty("bonusGold").GetInt32()));
        Assert.Equal(2 + 5, results[2].GetProperty("goldAwarded").GetInt32());

        var p = ProfileOf(id);
        Assert.Equal(start.Xp + 6 * TablePractice.Xp, p.Xp);
        Assert.Equal(start.Gold + 6 * 2 + 5 + 10, p.Gold);
        Assert.Equal(p.Gold, results[^1].GetProperty("gold").GetInt32());

        var log = site.Db((app, _) => app.XpEvents.Where(x => x.ProfileId == id).ToList());
        Assert.Contains(log, x => x.Reason == "🔥 3 tabeller i træk" && x.Amount == 0 && x.Gold == 5);
        Assert.Contains(log, x => x.Reason == "Tabeller: 9-tabellen 🎤" && x.Amount == TablePractice.Xp);

        // After a long break the count starts over – and today's bonuses aren't given again.
        // (Just after midnight a long break would move the bonuses to yesterday, so that part waits.)
        if (DateTime.Now.TimeOfDay < TablePractice.MaxBreak + TimeSpan.FromMinutes(5)) return;
        Earlier(id, TablePractice.MaxBreak);
        var again = new List<JsonElement>();
        foreach (var t in new[] { 2, 5, 10 })
        {
            again.Add(Ok(await PractiseAsync(child, t)));
            Earlier(id, TimeSpan.FromSeconds(10));
        }
        Assert.Equal([1, 2, 3], again.Select(r => r.GetProperty("inARow").GetInt32()));
        Assert.All(again, r => Assert.Equal(0, r.GetProperty("bonusGold").GetInt32()));
        Assert.Equal([3, 5], again[^1].GetProperty("bonusesToday").EnumerateArray().Select(e => e.GetInt32()));

        Assert.Contains("\"inARow\":3", (await child.GetAsync("/tabeller")).Html);
    }

    [Fact]
    public async Task Only_the_first_ten_tables_a_day_give_xp()
    {
        var (child, id) = await ChildAsync("Cille");
        site.Db((app, _) =>
        {
            for (var k = 0; k < TablePractice.XpTablesPerDay; k++)
                app.TableResults.Add(new TableResult { ProfileId = id, Table = 2, InARow = 1, XpAwarded = TablePractice.Xp, At = DateTime.UtcNow.AddSeconds(-30) });
            return app.SaveChanges();
        });
        var before = ProfileOf(id);

        var r = Ok(await PractiseAsync(child, 7));
        Assert.Equal(0, r.GetProperty("xp").GetInt32());
        Assert.Equal(0, r.GetProperty("goldAwarded").GetInt32());
        Assert.Equal(before.Xp, ProfileOf(id).Xp);
    }

    [Fact]
    public async Task Results_that_cant_be_right_are_refused()
    {
        var (child, id) = await ChildAsync("Dino");
        var wrong = Answers(7);
        wrong[3] = 27;

        Assert.Equal("Den tabel kan man ikke øve her.", Error(await PractiseAsync(child, 13)));
        Assert.Equal("Resultatet ser forkert ud – prøv tabellen igen.", Error(await PractiseAsync(child, 7, wrong)));
        Assert.Equal("Det gik vist lidt for hurtigt – prøv tabellen igen.", Error(await PractiseAsync(child, 7, seconds: 2)));

        Ok(await PractiseAsync(child, 7));
        Assert.Equal("Det gik vist lidt for hurtigt – prøv tabellen igen.", Error(await PractiseAsync(child, 8)));
        Assert.Equal(1, site.Db((app, _) => app.TableResults.Count(r => r.ProfileId == id)));
    }
}
