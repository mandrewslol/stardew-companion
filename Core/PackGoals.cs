namespace StardewCompanion;

// Cross-player outcomes which a single event, quest or order page does not
// establish. All are reference-only, including when the player reveals them.
internal static class PackGoals
{
    public const string Falls = "Custom_Ridgeside_RidgeFalls";
    public const string Summit = "Custom_Ridgeside_SummitFarm";
    public const string Grove = "Custom_EnchantedGrove";
    public const string ShrineId = "pack:RSV:shrine";
    public const string Prefix = "Rafseazz.RSVCP_";

    private static Page Guide(string pack, string id, string title, string place, IEnumerable<string> paragraphs,
        History status, int? current, int target, IEnumerable<string> links) =>
        new("pack:" + pack + ":" + id, Subject.Unlocks, title, string.Join("\n\n", paragraphs),
            History: status, Place: place, Source: pack, Hidden: true, Links: links.Distinct().ToArray(),
            GuideOnly: true, Pack: pack, Current: current, Target: target, Catalogue: true);

    // RSV 2.5.17. The retrieval flags reset on the first day of a season.
    // Only matching pedestals and the host's opened-portal flag prove progress.
    internal sealed record Offering(int X, int Y, string Item, string Flag, string How);
    internal static readonly Offering[] Offerings =
    {
        new(13, 47, "Moose_Statue", "MooseStatue", "Use a hoe on Ridgeside Cliff at [80, 22]."),
        new(12, 45, "Relic_Fox_Mask", "FoxMask", "Enter the Ridge. Stay within two steps of [18, 10] for twelve consecutive ten-minute clock changes."),
        new(12, 43, "Sapphire_Pearl", "Sapphire", "In Ridgeside Village, land the fishing bobber in the two-by-two pool area from [60, 54] to [61, 55]."),
        new(13, 41, "Ancient_Music_Box", "MusicBox", "Use an axe at [14, 3] on the third floor of the Log Cabin Hotel."),
        new(15, 41, "Everfrost_Stone", "EverFrost", "Use an axe at [5, 3] in Alissa's shed at Nightingale Orchard Farm."),
        new(17, 41, "Village_Hero_Sculpture", "HeroStatue", "Use a fishing rod at [145, 69] in Ridgeside Village."),
        new(18, 43, "Pale_Candelabrum", "Candelabrum", "Use a watering can at [11, 7] in the Phantom Greenhouse."),
        new(18, 45, "Elven_Comb", "ElvenComb", "Use a hoe on the Hike Trail at [63, 40]."),
        new(17, 47, "Opal_Halo", "OpalHalo", "Use a hoe at the Cable Car Station at [23, 6].")
    };

    public static Page Shrine(bool opened, bool playerUnlocked, Func<Offering, bool?> matched,
        Func<string, bool> mail, Func<string, int> stock, Func<string, string> name)
    {
        var links = new List<string> { "quest:72860003", "event:75160259", "event:75160256", "event:75160262" };
        int complete = 0, unknown = 0;
        var lines = new List<string>();
        foreach (var offering in Offerings)
        {
            string id = Prefix + offering.Item;
            links.Add("item:(O)" + id);
            if (offering.Flag is "MooseStatue" or "ElvenComb" or "OpalHalo")
                links.Add("secret:RSV:" + offering.Flag);
            bool? placed = opened ? true : matched(offering);
            if (placed == true) complete++;
            if (placed == null) unknown++;
            string state = placed == true ? "Matched" : placed == null ? "Pedestal unconfirmed" : "Not matched";
            string line = $"[{offering.X}, {offering.Y}] {name(id)} • {state}";
            if (placed != true)
            {
                int owned = stock(id);
                line += "\n" + (owned > 0 ? $"{owned} in known stock. Bring one to Ridge Falls." :
                    mail("RSV." + offering.Flag) ? "Your seasonal pickup flag is set. Check storage before trying again next season." :
                    offering.How);
            }
            lines.Add(line);
        }
        var intro = new List<string>
        {
            opened ? "The host's portal is open. The offering sequence is complete." :
                $"Ridge Falls • {complete}/9 pedestals matched." +
                (unknown > 0 ? $" {unknown} unconfirmed. Visit the shrine to check the display." :
                    complete == 9 ? " The host should return and wait for the opening scene." : ""),
            "At Ridge Falls place one relic on each pedestal at the coordinates below. The host triggers the opening when all nine match.",
        };
        if (!opened)
            intro.Add((playerUnlocked ? "Your relic hunt has started." :
                "The hunt checks your own story progress. The host starts the linked evening scene. Your record does not confirm it yet.") +
                " Each heading gives the pedestal tile. The line beneath it explains where to find the relic or shows its pickup status.");
        return Guide("RSV", "shrine", "Ridge Falls • nine shrine offerings", Falls, intro.Concat(lines),
            opened || complete == 9 ? History.Complete : unknown > 0 ? History.Unknown : History.Incomplete,
            unknown > 0 ? null : complete, 9, links);
    }

    // IanShop and SummitRenovateMenu check the host's mail. Construction
    // dialogue timers, inventory and house access alone never mean finished.
    internal sealed record Renovation(string Flag, string Timer, string Title, int Price, (string Id, int Amount)[] Materials);
    internal static readonly Renovation[] Upgrades =
    {
        new("SummitHouseRedone", "HouseCT", "Summit house", 150000, new[] { ("388", 500), ("709", 500), ("390", 250) }),
        new("ClimateControlled", "ClimateCT", "Climate control", 2000000, new[] { ("495", 100), ("496", 100), ("497", 100) }),
        new("SummitSprinklers", "SprinklerCT", "Sprinkler system", 1000000, new[] { ("645", 25), ("371", 50) }),
        new("SummitOreArea", "OreCT", "Ore area", 250000, new[] { ("709", 150), ("286", 50), ("337", 10) })
    };

    public static Page SummitUpgrade(Renovation upgrade, Func<string, bool> hostMail,
        Func<string, bool> busy, Func<string, int, string> need, bool houseNoticeWaiting = false)
    {
        bool done = hostMail("RSV." + upgrade.Flag);
        var links = new List<string> { "event:75160263", "order-guide:RSV.UntimedSpecialOrder.FixMinecart", "person:Ian" };
        var lines = new List<string>();
        bool house = upgrade == Upgrades[0];
        if (!house) links.Add("pack:RSV:SummitHouseRedone");
        if (done) lines.Add("The farm host has the renovation completion marker.");
        else if (houseNoticeWaiting && !hostMail("RSV.SummitHouseRedone"))
            lines.Add("The summit house notice is in the host's mailbox. Read it before ordering another renovation.");
        else if (busy("RSV." + upgrade.Timer)) lines.Add("This renovation is under construction.");
        else
        {
            if (!hostMail("OddJobsNotice")) lines.Add("The host needs the Odd Jobs notice after cleansing the Spirit Realm.");
            if (!hostMail("RSV.FixedMinecart")) lines.Add("Complete the Ridgeside minecart repair order first.");
            if (!house && !hostMail("RSV.SummitHouseRedone")) lines.Add("Upgrade the summit house before choosing other renovations.");
            if (busy("RSV.ActiveConstruction")) lines.Add("Wait for the current renovation to finish.");
        }
        lines.Add("The host can visit the staffed counter at Odd Jobs Services in Ian's house and choose Summit Farm renovations. " +
            $"Bring {upgrade.Price:N0}g and the materials below. Allow two days.");
        foreach (var material in upgrade.Materials)
        {
            links.Add("item:(O)" + material.Id);
            lines.Add(need(material.Id, material.Amount));
        }
        return Guide("RSV", upgrade.Flag, "Summit Farm • " + upgrade.Title, Summit, lines,
            done ? History.Complete : History.Incomplete, done ? 1 : 0, 1, links);
    }

    // SVE EnchantedGrove.json illuminates each point from any farmer's
    // history. Alternative map patches can represent the same connection.
    public static Page Nexus(bool joja, Func<string, bool> seen)
    {
        var links = new List<string> { "sve:grove", "event:908070", "event:908071" };
        var rows = new List<string>();
        int lit = 0;
        void Point(string name, bool active, string how, params string[] events)
        {
            if (active) lit++;
            rows.Add(name + (active ? " • light unlocked" : " • not confirmed\n" + how));
            links.AddRange(events.Select(id => "event:" + id));
        }
        Point("Wizard's Tower", seen("908072"), "After the Wizard's invitation, visit his tower, then the Backwoods.", "908072");
        Point("Adventurer Summit", seen("908073"), "After the Backwoods scene, enter the Adventurer's Guild.", "908073");
        Point("Farm", seen("908074"), "Return to the farmhouse after the Backwoods scene. The destination can vary by farm configuration.", "908074");
        Point("Aurora Vineyard", seen("908075") || seen("7776012") || joja && seen("908090"),
            joja ? "Visit the refurbished vineyard after the Backwoods scene." :
                "Meet Apples and revisit Aurora Vineyard after the Backwoods scene.",
            joja ? new[] { "908090" } : new[] { "908075", "7776012" });
        Point("Sprite Spring", seen("908076"), "Explore Sprite Spring, then revisit the inner spring after the Backwoods scene.",
            "1111200", "908076");
        Point(joja ? "Joja Emporium" : "Junimo Woods", seen("908091") || seen("908077"),
            joja ? "After the Emporium milestone and Backwoods scene, enter town." :
                "Follow the Junimo story and revisit Junimo Woods after the Backwoods scene.",
            joja ? new[] { "5553214", "908091" } : new[] { "1000037", "908077" });
        Point("Crimson Badlands", seen("908078"), "Enter the farm from 6 AM to midnight. Confirm your own visits, including Marlon's story. Day 28 in years 3 through 35 also works after your Backwoods scene.", "908078","1337098");
        rows.Insert(0, $"{lit}/7 warp lights confirmed across the farm. Each connection counts once. " +
            "Different farmers may have seen different scenes. Follow the linked scene guides for personal prerequisites.");
        return Guide("SVE", "nexus", "Enchanted Grove • warp network", Grove, rows,
            lit == 7 ? History.Complete : History.Incomplete, lit, 7, links);
    }

    // AGE's SeedShop listings use PLAYER_HAS_MAIL Any. Buying a seed from
    // another source or completing a personal scene is not a shop unlock.
    public static Page? GuildSeeds(string id, string? condition, bool unlocked, int price)
    {
        bool slime = id == "supert_SlimeHeartSeeds";
        if (!slime && id != "supert_ZinniaSeeds") return null;
        if (condition != (slime ? "PLAYER_HAS_MAIL Any slimeSeeds" : "PLAYER_HAS_MAIL Any zinniaSeeds")) return null;
        string title = slime ? "Slime Heart" : "Zinnia";
        string result = slime ? "supert_SlimeHeart" : "supert_Zinnia";
        string[] lines =
        {
            unlocked ? "The shared shop requirement is met. Check Pierre's stock during opening hours." :
                "No farmer has the shop unlock marker yet. This is a branch-dependent reward.",
            slime ? "Follow Silly's story to eight hearts. Look for the sunny town scene from 6 AM to 8 PM." :
                "Follow Zinnia's story and look for the farm visit from 6 AM to 5 PM.",
            "A farmer earning this unlock adds the seeds to Pierre's shop for everyone." +
                (price > 0 ? $" Listed price • {price:N0}g." : ""),
            slime ? "Plant in any season. Allow seven growing days at base speed." :
                "Plant in spring or summer. Allow four growing days at base speed."
        };
        return Guide("AGE", id, "Pierre's seed stock • " + title, "SeedShop", lines,
            unlocked ? History.Complete : History.Incomplete, unlocked ? 1 : 0, 1,
            new[] { "item:(O)" + id, "item:(O)" + result, slime ? "event:9280017" : "event:8280009",
                slime ? "person:Silly" : "person:Zinnia" });
    }
}
