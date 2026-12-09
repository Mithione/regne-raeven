namespace Regneraeven.Core.Room;

/// <summary>What kind of thing it is. The drawings and how things behave live in wwwroot/js/room (the room engine).</summary>
public enum RoomItemKind
{
    /// <summary>Stands on the floor (furniture, plants, rugs).</summary>
    Floor,
    /// <summary>Hangs on the back wall or the side wall.</summary>
    Wall,
    /// <summary>The theme's fox. Comes with the theme – one fox in the room at a time.</summary>
    Fox,
    /// <summary>An animal that walks around, eats and sleeps.</summary>
    Pet,
    /// <summary>A bed, bowl, toy or climbing tree for an animal.</summary>
    PetGear,
}

/// <summary>A room style: walls, floor, window – and its fox. Bought once, then it can be switched to at any time.</summary>
public sealed record RoomTheme(string Id, string Name, int Price, string Description)
{
    public bool IsFree => Price == 0;
}

/// <param name="Group">The theme the thing belongs to, or <see cref="RoomCatalog.PetsGroup"/>.</param>
public sealed record RoomItem(string Id, string Name, int Price, string Group, RoomItemKind Kind)
{
    public bool IsFree => Price == 0;
}

/// <summary>
/// Gold (guld) and "Mit værelse". Gold is earned together with XP and spent on themes, things and animals – XP is never
/// spent. Only gold from tasks, never real money. Ids are stored in RoomPurchases and in the saved room: don't rename.
/// Names and prices must match the room engine's files (a test checks it).
/// </summary>
public static class RoomCatalog
{
    /// <summary>Gold for an XP award: 1 gold per 4 XP, rounded up (0 XP = 0 gold).</summary>
    public static int GoldFor(int xp) => xp <= 0 ? 0 : (xp + 3) / 4;

    /// <summary>The free theme every child starts with.</summary>
    public const string StarterTheme = "legende";

    /// <summary>The group of animals and their things (not a theme).</summary>
    public const string PetsGroup = "pets";

    public static readonly IReadOnlyList<RoomTheme> Themes =
    [
        new("legende", "Legende", 0, "Runde former og glade farver."),
        new("nordisk", "Nordisk", 150, "Lyst træ, salvie og hyggelys en vinteraften."),
        new("scifi", "Sci-fi", 200, "Rumstation med raketseng, robot og udsigt til rummet."),
        new("sport", "Sport", 200, "Banegulv, mål, basketkurv og udsigt til stadion."),
        new("girlie", "Lyserød drøm", 200, "Lyserøde vægge, himmelseng, makeupbord og masser af hjerter."),
    ];

    private static RoomItem Floor(string group, string id, string name, int price) => new(id, name, price, group, RoomItemKind.Floor);
    private static RoomItem Wall(string group, string id, string name, int price) => new(id, name, price, group, RoomItemKind.Wall);
    private static RoomItem Fox(string group, string id, string name) => new(id, name, 0, group, RoomItemKind.Fox);

    public static readonly IReadOnlyList<RoomItem> Items =
    [
        // Legende (the starting room: the rug, the bed and the fox are free)
        Floor("legende", "lg-rug", "Rundt tæppe", 0),
        Floor("legende", "lg-lamp", "Gulvlampe", 35),
        Floor("legende", "lg-bed", "Seng", 0),
        Floor("legende", "lg-dresser", "Kommode", 45),
        Floor("legende", "lg-plant", "Glad plante", 20),
        Fox("legende", "lg-fox", "Ræven"),
        Wall("legende", "lg-poster", "Plakat 1+2=3", 30),
        Wall("legende", "lg-wallshelf", "Hylde med pokal", 45),
        Wall("legende", "lg-starframe", "Stjernebillede", 25),

        // Nordisk
        Floor("nordisk", "nd-rug", "Berbertæppe", 35),
        Floor("nordisk", "nd-tree", "Figentræ i kurv", 40),
        Floor("nordisk", "nd-shelf", "Stigereol", 55),
        Floor("nordisk", "nd-desk", "Skrivebord med laptop", 70),
        Floor("nordisk", "nd-bed", "Egetræsseng", 70),
        Floor("nordisk", "nd-chair", "Stol med fåreskind", 35),
        Floor("nordisk", "nd-beanbag", "Sækkestol i fløjl", 40),
        Fox("nordisk", "nd-fox", "Teenage-ræven"),
        Wall("nordisk", "nd-poster", "Bjergplakat", 35),
        Wall("nordisk", "nd-leafframe", "Bladtegning", 20),
        Wall("nordisk", "nd-pegboard", "Pegboard", 40),

        // Sci-fi
        Floor("scifi", "sf-rug", "Planettæppe", 35),
        Floor("scifi", "sf-lamp", "Lavalampe", 40),
        Floor("scifi", "sf-bed", "Raketseng", 90),
        Floor("scifi", "sf-desk", "Kommandopult", 80),
        Floor("scifi", "sf-chair", "Kaptajnstol", 45),
        Floor("scifi", "sf-robot", "Robotven", 50),
        Floor("scifi", "sf-telescope", "Teleskop", 45),
        Wall("scifi", "sf-rocketposter", "Raketplakat", 35),
        Wall("scifi", "sf-solarmap", "Solsystem-kort", 40),
        Fox("scifi", "sf-fox", "Rum-ræven"),

        // Sport
        Floor("sport", "sp-rug", "Fodboldbane-tæppe", 35),
        Floor("sport", "sp-bed", "Fodboldseng", 70),
        Floor("sport", "sp-balls", "Boldkurv", 40),
        Floor("sport", "sp-goal", "Fodboldmål", 60),
        Floor("sport", "sp-locker", "Omklædningsskab", 55),
        Floor("sport", "sp-beanbag", "Fodbold-sækkestol", 40),
        Wall("sport", "sp-hoop", "Basketkurv", 60),
        Wall("sport", "sp-jersey", "Trøje i ramme", 40),
        Wall("sport", "sp-score", "Resultattavle", 45),
        Wall("sport", "sp-trophies", "Pokalhylde", 50),
        Fox("sport", "sp-fox", "Sports-ræven"),

        // Lyserød drøm
        Floor("girlie", "gl-rug", "Hjertetæppe", 40),
        Floor("girlie", "gl-lamp", "Frynselampe", 45),
        Floor("girlie", "gl-bed", "Himmelseng", 90),
        Floor("girlie", "gl-vanity", "Makeupbord", 80),
        Floor("girlie", "gl-pouf", "Pelspuf", 30),
        Floor("girlie", "gl-egg", "Hængestol", 70),
        Floor("girlie", "gl-rack", "Tøjstativ", 55),
        Floor("girlie", "gl-unicorn", "Enhjørning", 45),
        Wall("girlie", "gl-neon", "Neonhjerte", 60),
        Wall("girlie", "gl-butterfly", "Sommerfugle i ramme", 35),
        Wall("girlie", "gl-cloud", "Skyhylde", 40),
        Wall("girlie", "gl-dream", "Drømmefanger", 30),
        Wall("girlie", "gl-garland", "Pomponkæde", 25),
        Fox("girlie", "gl-fox", "Prinsesse-ræven"),

        // Animals and their things
        new("pet-dog", "Hund", 250, PetsGroup, RoomItemKind.Pet),
        new("pet-cat", "Kat", 220, PetsGroup, RoomItemKind.Pet),
        new("pet-rabbit", "Kanin", 180, PetsGroup, RoomItemKind.Pet),
        new("pet-fish", "Akvarium med fisk", 160, PetsGroup, RoomItemKind.Pet),
        new("eq-dogbed", "Hundekurv", 70, PetsGroup, RoomItemKind.PetGear),
        new("eq-dogbowl", "Madskål til hund", 30, PetsGroup, RoomItemKind.PetGear),
        new("eq-ball", "Hundebold", 20, PetsGroup, RoomItemKind.PetGear),
        new("eq-catbed", "Kattekurv", 60, PetsGroup, RoomItemKind.PetGear),
        new("eq-cattree", "Kradsetræ", 90, PetsGroup, RoomItemKind.PetGear),
        new("eq-catbowl", "Madskål til kat", 30, PetsGroup, RoomItemKind.PetGear),
        new("eq-hutch", "Kaninhus", 80, PetsGroup, RoomItemKind.PetGear),
        new("eq-rabbitbowl", "Gulerodsskål", 25, PetsGroup, RoomItemKind.PetGear),
    ];

    public static RoomTheme? FindTheme(string? id) => Themes.FirstOrDefault(t => t.Id == id);

    public static RoomItem? FindItem(string? id) => Items.FirstOrDefault(i => i.Id == id);

    public static IEnumerable<RoomItem> InGroup(string group) => Items.Where(i => i.Group == group);

    public static bool Owns(RoomTheme theme, IReadOnlyCollection<string> bought) => theme.IsFree || bought.Contains(theme.Id);

    /// <summary>A theme's fox is owned with the theme; everything else when it is free or bought.</summary>
    public static bool Owns(RoomItem item, IReadOnlyCollection<string> bought) =>
        item.Kind == RoomItemKind.Fox
            ? FindTheme(item.Group) is { } theme && Owns(theme, bought)
            : item.IsFree || bought.Contains(item.Id);

    /// <summary>Every theme and thing the child owns (including the free ones and the foxes of owned themes).</summary>
    public static IEnumerable<string> Owned(IReadOnlyCollection<string> bought) =>
        Themes.Where(t => Owns(t, bought)).Select(t => t.Id).Concat(Items.Where(i => Owns(i, bought)).Select(i => i.Id));

    public enum BuyCheck { Ok, Unknown, AlreadyOwned, ComesWithTheme, NotEnoughGold }

    /// <summary>Whether a theme or a thing (by id) can be bought, and its name and price.</summary>
    public static (BuyCheck Check, string Name, int Price) CanBuy(string? id, int gold, IReadOnlyCollection<string> bought)
    {
        if (FindTheme(id) is { } theme)
            return (Owns(theme, bought) ? BuyCheck.AlreadyOwned : gold < theme.Price ? BuyCheck.NotEnoughGold : BuyCheck.Ok, theme.Name, theme.Price);
        if (FindItem(id) is { } item)
            return (item.Kind == RoomItemKind.Fox ? BuyCheck.ComesWithTheme
                    : Owns(item, bought) ? BuyCheck.AlreadyOwned
                    : gold < item.Price ? BuyCheck.NotEnoughGold
                    : BuyCheck.Ok, item.Name, item.Price);
        return (BuyCheck.Unknown, "", 0);
    }
}
