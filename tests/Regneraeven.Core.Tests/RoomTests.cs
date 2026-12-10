using System.Text.RegularExpressions;
using Regneraeven.Core.Room;

namespace Regneraeven.Core.Tests;

public partial class RoomTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(4, 1)]
    [InlineData(5, 2)]
    [InlineData(50, 13)]
    [InlineData(100, 25)]
    public void Gold_is_a_quarter_of_xp_rounded_up(int xp, int gold) => Assert.Equal(gold, RoomCatalog.GoldFor(xp));

    [Fact]
    public void Catalog_is_consistent()
    {
        var themes = RoomCatalog.Themes;
        var items = RoomCatalog.Items;
        var ids = themes.Select(t => t.Id).Concat(items.Select(i => i.Id)).ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.All(ids, id => Assert.InRange(id.Length, 3, 24)); // RoomPurchase.ItemId max length

        Assert.NotNull(RoomCatalog.FindTheme(RoomCatalog.StarterTheme));
        foreach (var theme in themes)
        {
            var own = RoomCatalog.InGroup(theme.Id).ToList();
            Assert.InRange(own.Count, 6, 20);
            var fox = Assert.Single(own, i => i.Kind == RoomItemKind.Fox);
            Assert.True(fox.IsFree);
        }
        Assert.All(items, i => Assert.True(i.Group == RoomCatalog.PetsGroup || RoomCatalog.FindTheme(i.Group) is not null, i.Id));
        Assert.All(items.Where(i => i.Kind != RoomItemKind.Fox && i.Group != RoomCatalog.StarterTheme), i => Assert.InRange(i.Price, 10, 1000));
        Assert.Equal(4, items.Count(i => i.Kind == RoomItemKind.Pet));
    }

    [Fact]
    public void Buying_checks_owned_gold_and_free_themes()
    {
        var bought = new List<string>();
        Assert.Equal((RoomCatalog.BuyCheck.Free, "Nordisk", 0), RoomCatalog.CanBuy("nordisk", 0, bought)); // themes are free
        Assert.Equal(RoomCatalog.BuyCheck.Free, RoomCatalog.CanBuy("nd-fox", 999, bought).Check);          // and so are their foxes
        Assert.Equal(RoomCatalog.BuyCheck.AlreadyOwned, RoomCatalog.CanBuy("lg-bed", 999, bought).Check); // free starter thing
        Assert.Equal(RoomCatalog.BuyCheck.Unknown, RoomCatalog.CanBuy("guldbord", 999, bought).Check); // from the old room
        Assert.Equal(RoomCatalog.BuyCheck.Unknown, RoomCatalog.CanBuy(null, 999, bought).Check);
        Assert.Equal((RoomCatalog.BuyCheck.NotEnoughGold, "Hund", 250), RoomCatalog.CanBuy("pet-dog", 249, bought));
        Assert.Equal((RoomCatalog.BuyCheck.Ok, "Hund", 250), RoomCatalog.CanBuy("pet-dog", 250, bought));

        bought.Add("pet-dog");
        Assert.Equal(RoomCatalog.BuyCheck.AlreadyOwned, RoomCatalog.CanBuy("pet-dog", 999, bought).Check);
        // Things from any theme can be bought – children may mix.
        Assert.Equal(RoomCatalog.BuyCheck.Ok, RoomCatalog.CanBuy("sf-robot", 50, bought).Check);
    }

    [Fact]
    public void Every_theme_and_fox_is_owned_from_the_start_but_things_must_be_bought()
    {
        var owned = RoomCatalog.Owned([]).ToHashSet();
        Assert.Subset(owned, RoomCatalog.Themes.Select(t => t.Id).ToHashSet());
        Assert.Subset(owned, RoomCatalog.Items.Where(i => i.Kind == RoomItemKind.Fox).Select(i => i.Id).ToHashSet());
        Assert.Subset(owned, new HashSet<string> { "lg-bed", "lg-rug" });
        Assert.DoesNotContain("sf-robot", owned);
        Assert.DoesNotContain("pet-cat", owned);
        Assert.Contains("sf-robot", RoomCatalog.Owned(["sf-robot"]));
    }

    /// <summary>The room engine's files draw the things and show their names; the server decides prices. They must agree.</summary>
    [Fact]
    public void Catalog_matches_the_room_engine_files()
    {
        var folder = Path.Combine(RepoRoot(), "src", "Regneraeven.Web", "wwwroot", "js", "room");
        var files = Directory.GetFiles(Path.Combine(folder, "themes"), "*.js").Append(Path.Combine(folder, "pets.js")).ToList();
        var seenThemes = new List<string>();
        var seenItems = new List<string>();
        foreach (var file in files)
        {
            var js = File.ReadAllText(file);
            var head = SourceRegex().Match(js);
            Assert.True(head.Success, file);
            var group = head.Groups["id"].Value;
            if (head.Groups["kind"].Value == "Theme")
            {
                var theme = RoomCatalog.FindTheme(group);
                Assert.NotNull(theme);
                Assert.Equal(theme.Name, head.Groups["name"].Value);
                Assert.False(head.Groups["price"].Success, $"{group}: themes are free – no price in the room engine's file");
                seenThemes.Add(group);
            }
            else Assert.Equal(RoomCatalog.PetsGroup, group);

            foreach (Match m in ItemRegex().Matches(js))
            {
                var item = RoomCatalog.FindItem(m.Groups["id"].Value);
                Assert.True(item is not null, $"{m.Groups["id"].Value} in {Path.GetFileName(file)} is missing in RoomCatalog");
                Assert.Equal((group, m.Groups["name"].Value, int.Parse(m.Groups["price"].Value)), (item.Group, item.Name, item.Price));
                seenItems.Add(item.Id);
            }
        }
        Assert.Equal(RoomCatalog.Themes.Select(t => t.Id).Order(), seenThemes.Order());
        Assert.Equal(RoomCatalog.Items.Select(i => i.Id).Order(), seenItems.Order());
    }

    private static string RepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "Regneraeven.sln"))) return dir.FullName;
        throw new InvalidOperationException("Fandt ikke Regneraeven.sln over " + AppContext.BaseDirectory);
    }

    [GeneratedRegex("""register(?<kind>Theme|Pack)\(\{\s*id\s*:\s*["'](?<id>[a-z]+)["']\s*,\s*name\s*:\s*["'](?<name>[^"']+)["']\s*,\s*(?:price\s*:\s*(?<price>\d+))?""")]
    private static partial Regex SourceRegex();

    [GeneratedRegex("""\bid\s*:\s*["'](?<id>[a-z]+-[a-z]+)["']\s*,\s*name\s*:\s*["'](?<name>[^"']+)["']\s*,\s*(?:cat\s*:\s*["'][^"']*["']\s*,\s*)?price\s*:\s*(?<price>\d+)""")]
    private static partial Regex ItemRegex();
}
