using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Regneraeven.Core.Room;
using Regneraeven.Web.Data;
using Xunit;

namespace Regneraeven.Server.Tests;

/// <summary>"Mit værelse" on the website: buying with gold and saving the room, for a logged-in child.</summary>
public class RoomPageTests(Site site) : IClassFixture<Site>
{
    private async Task<(Browser Device, string MemberId)> ChildAsync(string name)
    {
        var mor = await site.NewFamilyAsync();
        await mor.Browser.AddChildAsync(name, "1,2,3,4");
        var device = await site.NewApprovedDeviceAsync(mor);
        var memberId = site.MemberId(mor.FamilyCode, name);
        Assert.Equal("/", (await device.LoginChildAsync(memberId, "1,2,3,4")).Location);
        return (device, memberId);
    }

    private Profile ProfileOf(string memberId) => site.Db((app, _) => app.Profiles.AsNoTracking().Single(p => p.MemberId == memberId));

    private void Change(string memberId, Action<Profile> change) => site.Db((app, _) =>
    {
        change(app.Profiles.Single(p => p.MemberId == memberId));
        return app.SaveChanges();
    });

    private static Task<Page> BuyAsync(Browser b, string id) =>
        b.FetchAsync("/vaerelse/koeb", new FormUrlEncodedContent([new("id", id)]));

    private static string Error(Page page) => JsonDocument.Parse(page.Html).RootElement.GetProperty("error").GetString()!;

    [Fact]
    public async Task A_new_child_gets_the_starter_room()
    {
        var (child, _) = await ChildAsync("Rumle");
        var page = await child.GetAsync("/vaerelse");
        Assert.Equal(HttpStatusCode.OK, page.Status);
        Assert.Contains("data-room-data", page.Html);
        Assert.Contains("\"theme\":\"legende\"", page.Html);
        Assert.Contains("\"lg-fox\"", page.Html);
        Assert.Contains("js/room/engine.js", page.Html);
    }

    [Fact]
    public async Task Themes_are_free_things_cost_gold_and_the_room_is_saved_with_only_owned_things()
    {
        var (child, memberId) = await ChildAsync("Tulle");
        Assert.Contains("\"nordisk\"", (await child.GetAsync("/vaerelse")).Html); // every theme is owned from the start

        Assert.Equal("Temaerne og deres ræve er gratis – vælg dem bare.", Error(await BuyAsync(child, "nordisk")));
        Assert.Equal("Temaerne og deres ræve er gratis – vælg dem bare.", Error(await BuyAsync(child, "sf-fox")));

        var poor = await BuyAsync(child, "nd-bed");
        Assert.Equal(HttpStatusCode.BadRequest, poor.Status);
        Assert.Equal("Du mangler 70 guld. Løs flere opgaver! 🦊", Error(poor));

        Change(memberId, p => p.Gold = 100);
        var bought = await BuyAsync(child, "nd-bed");
        Assert.Equal(HttpStatusCode.OK, bought.Status);
        var r = JsonDocument.Parse(bought.Html).RootElement;
        Assert.Equal(30, r.GetProperty("gold").GetInt32());
        Assert.Contains("nd-bed", r.GetProperty("owned").EnumerateArray().Select(e => e.GetString()));

        Assert.Equal("Den har du allerede.", Error(await BuyAsync(child, "nd-bed")));
        Assert.Equal("Den ting findes ikke i butikken.", Error(await BuyAsync(child, "guldbord")));

        var room = """
            {"v":3,"theme":"nordisk","night":true,"muted":true,"refund":500,
             "items":[{"id":"nd-fox","x":690,"y":700,"flip":true,"view":"side","on":false},{"id":"sf-robot","x":800,"y":640},{"id":"nd-bed"},{"id":"lg-bed"}]}
            """;
        var saved = await child.FetchAsync("/vaerelse/indret", new StringContent(room, Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.OK, saved.Status);

        var p = ProfileOf(memberId);
        Assert.Equal(30, p.Gold);
        var state = RoomStates.Parse(p.Room);
        Assert.Equal("nordisk", state.Theme);
        Assert.Equal(["nd-fox", "nd-bed", "lg-bed"], state.Items.Select(i => i.Id)); // the robot isn't bought
        Assert.True(state.Items[0].Flip);
        Assert.True(state.Night);
        Assert.True(state.Muted);
        Assert.Equal(0, state.Refund);
        Assert.Equal(70, site.Db((app, _) => app.RoomPurchases.Single(x => x.ProfileId == p.Id && x.ItemId == "nd-bed").Price));
    }

    [Fact]
    public async Task The_refund_for_the_old_room_is_shown_once()
    {
        var (child, memberId) = await ChildAsync("Viggo");
        Change(memberId, p => p.Room = """{"v":3,"refund":120}""");

        Assert.Contains("Du har fået 120 guld tilbage", (await child.GetAsync("/vaerelse")).Html);
        Assert.DoesNotContain("guld tilbage", (await child.GetAsync("/vaerelse")).Html);
        Assert.Equal("legende", RoomStates.Parse(ProfileOf(memberId).Room).Theme);
    }
}

/// <summary>The database migration that brought themes: gold back for the old room's things, and a new start.</summary>
public class RoomMigrationTests
{
    [Fact]
    public void Gold_for_the_old_rooms_things_is_given_back_and_the_room_starts_over()
    {
        var file = Path.Combine(Path.GetTempPath(), $"regneraeven-migration-{Guid.NewGuid():N}.db");
        var options = new DbContextOptionsBuilder<AppDb>().UseSqlite($"Data Source={file}").Options;
        try
        {
            int ida, bo;
            using (var db = new AppDb(options))
            {
                // The database as it was before themes, with a child who bought things and one who didn't.
                db.GetInfrastructure().GetRequiredService<IMigrator>().Migrate("20261130095836_Families");
                var a = new Profile { Name = "Ida", Gold = 10, Room = """{"wall":"mint","bedding":"hvidt","items":[],"v":2}""" };
                var b = new Profile { Name = "Bo", Gold = 7, Room = """{"Wall":"hvid"}""" };
                db.Profiles.AddRange(a, b);
                db.SaveChanges();
                db.RoomPurchases.AddRange(
                    new RoomPurchase { ProfileId = a.Id, ItemId = "mint", Price = 40 },
                    new RoomPurchase { ProfileId = a.Id, ItemId = "trae", Price = 80 });
                db.SaveChanges();
                (ida, bo) = (a.Id, b.Id);

                db.Database.Migrate();
            }

            using (var db = new AppDb(options))
            {
                var a = db.Profiles.Single(p => p.Id == ida);
                var b = db.Profiles.Single(p => p.Id == bo);
                Assert.Equal(130, a.Gold);
                Assert.Equal(120, RoomStates.Parse(a.Room).Refund);
                Assert.Equal(7, b.Gold);
                Assert.Null(b.Room);
                Assert.Empty(db.RoomPurchases);
            }
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            File.Delete(file);
        }
    }
}
