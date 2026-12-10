using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Regneraeven.Core.Progress;
using Regneraeven.Core.Typing;
using Regneraeven.Web.Data;
using Xunit;

namespace Regneraeven.Server.Tests;

/// <summary>"Opgavesæt" on the website: a grown-up makes a set, the child does it and gets the bonus gold.</summary>
public class TaskSetPageTests(Site site) : IClassFixture<Site>
{
    private async Task<(Parent Parent, Browser Child, int ProfileId)> FamilyAsync(string name)
    {
        var mor = await site.NewFamilyAsync();
        await mor.Browser.AddChildAsync(name, "1,2,3,4");
        var device = await site.NewApprovedDeviceAsync(mor);
        var memberId = site.MemberId(mor.FamilyCode, name);
        Assert.Equal("/", (await device.LoginChildAsync(memberId, "1,2,3,4")).Location);
        var id = site.Db((app, _) => app.Profiles.Single(p => p.MemberId == memberId).Id);
        await mor.Browser.PostAsync($"/profiler/{id}/vaelg");
        return (mor, device, id);
    }

    private Profile ProfileOf(int id) => site.Db((app, _) => app.Profiles.AsNoTracking().Single(p => p.Id == id));

    private List<TaskSet> SetsOf(int id) => site.Db((app, _) => app.TaskSets.AsNoTracking().Where(s => s.ProfileId == id).ToList());

    /// <summary>Moves the sets and the tables back in time – the 3-seconds-between-tables check then lets the next one through.</summary>
    private void Earlier(int profileId, TimeSpan by) => site.Db((app, _) =>
    {
        foreach (var s in app.TaskSets.Where(s => s.ProfileId == profileId)) s.CreatedAt -= by;
        foreach (var r in app.TableResults.Where(r => r.ProfileId == profileId)) r.At -= by;
        return app.SaveChanges();
    });

    private static Task<Page> PractiseAsync(Browser b, int table) =>
        b.FetchAsync("/tabeller/oevet", JsonContent.Create(new { table, answers = Enumerable.Range(1, 10).Select(i => i * table).ToArray(), seconds = 40, spoken = false }));

    private static Task<Page> TypeAsync(Browser b, string lesson, int chars = 50, int errors = 0, double seconds = 60) =>
        b.FetchAsync($"/skriv/{lesson}/resultat", JsonContent.Create(new { chars, errors, seconds }));

    private static JsonElement Ok(Page page)
    {
        Assert.Equal(HttpStatusCode.OK, page.Status);
        return JsonDocument.Parse(page.Html).RootElement;
    }

    [Fact]
    public async Task A_parent_makes_all_tables_with_10_gold_and_the_child_gets_the_gold_after_the_last_table()
    {
        var (mor, child, id) = await FamilyAsync("Asta");
        var tables = Enumerable.Range(TablePractice.First, TablePractice.Last - TablePractice.First + 1).ToList();

        // The form: all tables, an empty topic row, 10 gold – and no title, so one is suggested.
        var fields = tables.Select(t => ("tables", t.ToString())).Concat([("topic", ""), ("count", "5"), ("bonus", "10"), ("title", "")]).ToArray();
        Assert.Equal("/opgavesaet", (await mor.Browser.PostAsync("/opgavesaet/ny", fields)).Location);
        var set = Assert.Single(SetsOf(id));
        Assert.Equal("Øv alle tabellerne", set.Title);
        Assert.Equal(10, set.BonusGold);

        var page = await child.GetAsync("/opgavesaet");
        Assert.Contains("Øv alle tabellerne", page.Html);
        Assert.Contains("0 af 11 klaret", page.Html);
        Assert.DoesNotContain("Lav opgavesættet", page.Html); // the form is for grown-ups
        Assert.Contains("🎯 Opgavesæt", (await child.GetAsync("/")).Html);

        Earlier(id, TimeSpan.FromHours(1));
        var start = ProfileOf(id);
        JsonElement last = default;
        foreach (var t in tables)
        {
            last = Ok(await PractiseAsync(child, t));
            if (t != tables[^1]) Assert.Empty(last.GetProperty("setsDone").EnumerateArray());
            Earlier(id, TimeSpan.FromSeconds(10));
        }

        var done = Assert.Single(last.GetProperty("setsDone").EnumerateArray());
        Assert.Equal("Øv alle tabellerne", done.GetProperty("title").GetString());
        Assert.Equal(10, done.GetProperty("gold").GetInt32());

        var p = ProfileOf(id);
        var tableGold = Math.Min(tables.Count, TablePractice.XpTablesPerDay) * 2 + 5 + 10; // gold with the XP (10 a day), and 3 and 5 in a row
        Assert.Equal(start.Gold + tableGold + 10, p.Gold);
        Assert.Equal(p.Gold, last.GetProperty("gold").GetInt32());
        Assert.NotNull(Assert.Single(SetsOf(id)).CompletedAt);
        Assert.Contains(site.Db((app, _) => app.XpEvents.Where(x => x.ProfileId == id).ToList()),
            x => x.Reason == "🎯 Opgavesæt: Øv alle tabellerne" && x.Gold == 10 && x.Amount == 0);

        // Done once: more tables don't pay again.
        Earlier(id, TimeSpan.FromMinutes(1));
        Assert.Empty(Ok(await PractiseAsync(child, 7)).GetProperty("setsDone").EnumerateArray());
        Assert.Contains("Klarede opgavesæt", (await child.GetAsync("/opgavesaet")).Html);
    }

    [Fact]
    public async Task A_10_finger_lesson_gives_xp_every_time_and_can_finish_a_set()
    {
        var (mor, child, id) = await FamilyAsync("Bertil");
        await mor.Browser.PostAsync("/opgavesaet/ny", ("title", "Skriv lidt"), ("lessons", "fj"), ("bonus", "15"));
        var start = ProfileOf(id);

        // Too many errors: no stars, no XP, and the set isn't done.
        var bad = Ok(await TypeAsync(child, "fj", errors: 20));
        Assert.Equal(0, bad.GetProperty("stars").GetInt32());
        Assert.Equal(0, bad.GetProperty("xp").GetInt32());
        Assert.Empty(bad.GetProperty("setsDone").EnumerateArray());

        // Two stars the first time: XP for the new stars, and the set is done.
        var first = Ok(await TypeAsync(child, "fj"));
        Assert.Equal(2, first.GetProperty("stars").GetInt32());
        Assert.Equal(2 * TypingScore.XpPerStar(1), first.GetProperty("xp").GetInt32());
        Assert.Equal(15, Assert.Single(first.GetProperty("setsDone").EnumerateArray()).GetProperty("gold").GetInt32());

        // The same again: practice XP for every star.
        var again = Ok(await TypeAsync(child, "fj"));
        Assert.Equal(2 * TypingScore.PracticeXpPerStar, again.GetProperty("xp").GetInt32());
        Assert.True(again.GetProperty("practice").GetBoolean());

        var p = ProfileOf(id);
        Assert.Equal(start.Xp + 16 + 4, p.Xp);
        Assert.Equal(start.Gold + 4 + 15 + 1, p.Gold);
    }

    [Fact]
    public async Task Only_a_grown_up_makes_and_deletes_sets()
    {
        var (mor, child, id) = await FamilyAsync("Cosmo");

        await child.PostAsync("/opgavesaet/ny", ("tables", "7"), ("bonus", "100"));
        Assert.Empty(SetsOf(id));

        await mor.Browser.PostAsync("/opgavesaet/ny", ("tables", "7"), ("bonus", "500"));
        Assert.Empty(SetsOf(id)); // too much gold
        await mor.Browser.PostAsync("/opgavesaet/ny", ("bonus", "5"));
        Assert.Empty(SetsOf(id)); // nothing to do

        await mor.Browser.PostAsync("/opgavesaet/ny", ("tables", "7"), ("topic", "broeker"), ("count", "3"), ("bonus", "5"));
        var set = Assert.Single(SetsOf(id));
        Assert.Equal("tabel:7;emne:broeker:3", set.Goals);
        Assert.Contains("Lav opgavesættet", (await mor.Browser.GetAsync("/opgavesaet")).Html);

        await child.PostAsync($"/opgavesaet/{set.Id}/slet");
        Assert.Single(SetsOf(id));
        Assert.Equal("/opgavesaet", (await mor.Browser.PostAsync($"/opgavesaet/{set.Id}/slet")).Location);
        Assert.Empty(SetsOf(id));
    }
}

/// <summary>The database migration that made themes free: gold back for bought themes, the things stay.</summary>
public class FreeThemesMigrationTests
{
    [Fact]
    public void Gold_for_bought_themes_is_given_back_and_bought_things_stay()
    {
        var file = Path.Combine(Path.GetTempPath(), $"regneraeven-migration-{Guid.NewGuid():N}.db");
        var options = new DbContextOptionsBuilder<AppDb>().UseSqlite($"Data Source={file}").Options;
        try
        {
            int ida, bo;
            using (var db = new AppDb(options))
            {
                db.GetInfrastructure().GetRequiredService<IMigrator>().Migrate("20261209083424_TablePractice");
                var a = new Profile { Name = "Ida", Gold = 10 };
                var b = new Profile { Name = "Bo", Gold = 7 };
                db.Profiles.AddRange(a, b);
                db.SaveChanges();
                db.RoomPurchases.AddRange(
                    new RoomPurchase { ProfileId = a.Id, ItemId = "nordisk", Price = 150 },
                    new RoomPurchase { ProfileId = a.Id, ItemId = "scifi", Price = 200 },
                    new RoomPurchase { ProfileId = a.Id, ItemId = "sf-robot", Price = 50 },
                    new RoomPurchase { ProfileId = b.Id, ItemId = "pet-dog", Price = 250 });
                db.SaveChanges();
                (ida, bo) = (a.Id, b.Id);

                db.Database.Migrate();
            }

            using (var db = new AppDb(options))
            {
                Assert.Equal(360, db.Profiles.Single(p => p.Id == ida).Gold);
                Assert.Equal(7, db.Profiles.Single(p => p.Id == bo).Gold);
                Assert.Equal(["pet-dog", "sf-robot"], db.RoomPurchases.Select(r => r.ItemId).OrderBy(x => x).ToList());
                var log = Assert.Single(db.XpEvents);
                Assert.Equal((ida, 0, 350), (log.ProfileId, log.Amount, log.Gold));
                Assert.True(log.At > DateTime.UtcNow.AddMinutes(-5));
                Assert.Empty(db.TaskSets);
            }
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            File.Delete(file);
        }
    }
}
