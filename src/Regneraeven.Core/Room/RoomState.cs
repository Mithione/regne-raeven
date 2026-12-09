using System.Text.Json;
using System.Text.Json.Serialization;

namespace Regneraeven.Core.Room;

/// <summary>
/// One thing in the room, in the room engine's coordinates (1200 × 800). Floor things: (X, Y) is where it stands;
/// wall things: its centre on the back wall (x ≥ 200) or the side wall (x &lt; 200). No X/Y = the thing's usual place.
/// </summary>
/// <param name="View">"side" or "front" (some things can be turned).</param>
/// <param name="On">Lamps and the like that are switched on.</param>
public sealed record RoomThing(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("x")] double? X = null,
    [property: JsonPropertyName("y")] double? Y = null,
    [property: JsonPropertyName("flip")] bool Flip = false,
    [property: JsonPropertyName("view")] string View = "side",
    [property: JsonPropertyName("on")] bool On = false);

/// <summary>"Mit værelse" as saved on the profile – the same shape as the room engine's getState(), plus the sound setting.</summary>
public sealed record RoomState(
    [property: JsonPropertyName("theme")] string Theme,
    [property: JsonPropertyName("items")] IReadOnlyList<RoomThing> Items,
    [property: JsonPropertyName("night")] bool Night = false,
    [property: JsonPropertyName("muted")] bool Muted = false)
{
    public const double Width = 1200, Height = 800;
    public const int MaxItems = 80;

    [JsonPropertyName("v")] public int Version { get; init; } = 3;

    /// <summary>
    /// Gold given back for the things from the old room (before themes). Set once by the database migration that brought
    /// in themes, shown to the child on the next visit, then cleared. Never taken from the browser.
    /// </summary>
    [JsonPropertyName("refund")] public int Refund { get; init; }

    public bool Contains(string id) => Items.Any(i => i.Id == id);
}

public static class RoomStates
{
    private static readonly JsonSerializerOptions Json = new() { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    /// <summary>A new room: the free theme with its rug, bed and fox, each at its usual place.</summary>
    public static RoomState Starter() => new(RoomCatalog.StarterTheme, [new("lg-rug"), new("lg-bed"), new("lg-fox")]);

    /// <summary>Reads the saved room. Anything else (nothing saved, the old room format, broken JSON) gives the starter room.</summary>
    public static RoomState Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return Starter();
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object
                || !doc.RootElement.TryGetProperty("v", out var v) || v.ValueKind != JsonValueKind.Number || v.GetInt32() < 3)
                return Starter();
            var state = JsonSerializer.Deserialize<RoomState>(json, Json);
            if (state is null) return Starter();
            // The migration only writes {"v":3,"refund":…}: the starter room with the refund to show.
            return state.Theme is null || state.Items is null ? Starter() with { Refund = Math.Max(0, state.Refund) } : state;
        }
        catch (Exception e) when (e is JsonException or FormatException or InvalidOperationException) { return Starter(); }
    }

    public static string Format(RoomState state) => JsonSerializer.Serialize(state, Json);

    /// <summary>
    /// Cleans a room from the browser: an owned theme, only owned things, each at most once, at most one fox,
    /// inside the room. Unknown things are dropped; the refund is never taken from the browser.
    /// </summary>
    public static RoomState Sanitize(RoomState? input, IReadOnlyCollection<string> bought, RoomState fallback)
    {
        if (input is null) return fallback with { Refund = 0 };
        var theme = RoomCatalog.FindTheme(input.Theme) is { } t && RoomCatalog.Owns(t, bought) ? t.Id
            : RoomCatalog.FindTheme(fallback.Theme) is { } f && RoomCatalog.Owns(f, bought) ? f.Id
            : RoomCatalog.StarterTheme;
        var seen = new HashSet<string>();
        var hasFox = false;
        var items = new List<RoomThing>();
        foreach (var p in input.Items ?? [])
        {
            if (p?.Id is null || items.Count >= RoomState.MaxItems || !seen.Add(p.Id)) continue;
            if (RoomCatalog.FindItem(p.Id) is not { } item || !RoomCatalog.Owns(item, bought)) continue;
            if (item.Kind == RoomItemKind.Fox)
            {
                if (hasFox) continue;
                hasFox = true;
            }
            items.Add(new RoomThing(item.Id, Clamp(p.X, RoomState.Width), Clamp(p.Y, RoomState.Height), p.Flip, p.View == "front" ? "front" : "side", p.On));
        }
        return new RoomState(theme, items, input.Night, input.Muted);
    }

    private static double? Clamp(double? v, double max) => v is { } d && double.IsFinite(d) ? Math.Clamp(Math.Round(d), 0, max) : null;
}
