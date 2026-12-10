using Regneraeven.Core.Room;

namespace Regneraeven.Core.Tests;

public class RoomStateTests
{
    private static readonly string[] Nothing = [];

    [Fact]
    public void A_new_room_is_the_free_theme_with_a_rug_a_bed_and_the_fox()
    {
        var room = RoomStates.Starter();
        Assert.Equal(RoomCatalog.StarterTheme, room.Theme);
        Assert.Equal(["lg-rug", "lg-bed", "lg-fox"], room.Items.Select(i => i.Id));
        Assert.All(room.Items, i => Assert.Null(i.X)); // the room engine puts them at their usual places
        // Everything in it is owned without buying anything, so it survives cleaning.
        Assert.Equal(room, RoomStates.Sanitize(room, Nothing, room), new StateComparer());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("[1,2]")]
    [InlineData("""{"Wall":"mint","Bed":"trae"}""")] // the first room format
    [InlineData("""{"wall":"mint","bedding":"hvidt","items":[{"id":"simpel","x":630,"y":440}],"v":2}""")] // free placing
    [InlineData("""{"v":"3"}""")]
    public void Anything_but_the_new_format_gives_the_starter_room(string? json)
    {
        var room = RoomStates.Parse(json);
        Assert.Equal(RoomStates.Starter(), room, new StateComparer());
        Assert.Equal(0, room.Refund);
    }

    [Fact]
    public void The_migration_leaves_a_refund_in_a_starter_room()
    {
        var room = RoomStates.Parse("""{"v":3,"refund":340}""");
        Assert.Equal(340, room.Refund);
        Assert.Equal(RoomStates.Starter(), room, new StateComparer());
    }

    [Fact]
    public void Round_trips_as_json()
    {
        var room = new RoomState("scifi", [new("sf-bed", 440, 622, Flip: true, View: "front"), new("sf-lamp", On: true), new("lg-poster", 120, 260)], Night: true, Muted: true);
        var json = RoomStates.Format(room);
        Assert.DoesNotContain("null", json); // things at their usual place are written without x/y
        Assert.Contains("\"flip\":true", json);
        Assert.Equal(room, RoomStates.Parse(json), new StateComparer());
    }

    [Fact]
    public void Sanitize_keeps_only_owned_things_once_inside_the_room()
    {
        var bought = new[] { "scifi", "sf-bed", "pet-cat" };
        var input = new RoomState("scifi",
        [
            new("sf-bed", 5000, -40, View: "upside-down"),
            new("sf-bed", 10, 10),          // twice
            new("sf-robot", 800, 640),      // not bought
            new("guldbord", 100, 100),      // from the old room
            new("pet-cat"),
            new("lg-fox", 600, 700),
            new("sf-fox", 610, 700),        // a second fox
            new("lg-rug", 650.4, 665.6, Flip: true),
        ], Night: true, Muted: true) { Refund = 999 };

        var clean = RoomStates.Sanitize(input, bought, RoomStates.Starter());

        Assert.Equal("scifi", clean.Theme);
        Assert.Equal(["sf-bed", "pet-cat", "lg-fox", "lg-rug"], clean.Items.Select(i => i.Id));
        Assert.Equal(new RoomThing("sf-bed", 1200, 0), clean.Items[0]);
        Assert.Equal(new RoomThing("lg-rug", 650, 666, Flip: true), clean.Items[3]);
        Assert.Null(clean.Items[1].X);
        Assert.True(clean.Night);
        Assert.True(clean.Muted);
        Assert.Equal(0, clean.Refund); // never from the browser
    }

    [Fact]
    public void Sanitize_takes_any_theme_since_they_are_free_and_falls_back_on_unknown_ones()
    {
        var saved = new RoomState("nordisk", []);
        Assert.Equal("girlie", RoomStates.Sanitize(new RoomState("girlie", []), Nothing, saved).Theme);
        Assert.Equal("nordisk", RoomStates.Sanitize(new RoomState("slot", []), Nothing, saved).Theme);
        Assert.Equal("nordisk", RoomStates.Sanitize(new RoomState(null!, null!), Nothing, saved).Theme);
        Assert.Equal("legende", RoomStates.Sanitize(new RoomState(null!, null!), Nothing, new RoomState("slot", [])).Theme);
        Assert.Empty(RoomStates.Sanitize(new RoomState(null!, null!), Nothing, saved).Items);
        Assert.Equal("nordisk", RoomStates.Sanitize(null, Nothing, saved).Theme);
    }

    [Fact]
    public void Every_thing_fits_in_one_room_at_the_same_time()
    {
        var everything = RoomCatalog.Items.Select(i => i.Id).ToList();
        var input = new RoomState("legende", RoomCatalog.Items.Where(i => i.Kind != RoomItemKind.Fox).Select(i => new RoomThing(i.Id)).ToList());
        Assert.True(input.Items.Count <= RoomState.MaxItems);
        Assert.Equal(input.Items.Count, RoomStates.Sanitize(input, everything, RoomStates.Starter()).Items.Count);
    }

    /// <summary>Records with lists compare the lists by reference; compare the contents instead.</summary>
    private sealed class StateComparer : IEqualityComparer<RoomState>
    {
        public bool Equals(RoomState? a, RoomState? b) =>
            a is not null && b is not null && a.Theme == b.Theme && a.Night == b.Night && a.Muted == b.Muted && a.Items.SequenceEqual(b.Items);

        public int GetHashCode(RoomState s) => s.Theme.GetHashCode();
    }
}
