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
    internal const string CartOrder = "RSV.UntimedSpecialOrder.FixMinecart";

    // Consume these callbacks during the scan. No page retains a player or a team.
    internal sealed record Personal(Func<string, bool> Seen, Func<string, bool> Mail,
        Func<string, bool> ActiveQuest, bool BadlandsDate = false, bool MarriedToZinnia = false);
    internal sealed record Ridge(bool Host, Func<string, bool> Seen, Func<string, string?> Journal,
        bool OddJobsWaiting);

    // Hints explain why there is no trip. An empty array explicitly means
    // the player needs to wait or check manually, not follow a reference link.
    private static Page Via(Page page, string hint, params string[] steps) => page.History == History.Complete
        ? page : page with { Hint = hint, GoalSteps = steps };

    private static Page Guide(string pack, string id, string title, string place, IEnumerable<string> paragraphs,
        History status, int? current, int target, IEnumerable<string> links) =>
        new("pack:" + pack + ":" + id, Subject.Unlocks, title, string.Join("\n\n", paragraphs),
            History: status, Place: place, Source: pack, Hidden: true, Links: links.Distinct().ToArray(),
            GuideOnly: true, Pack: pack, Current: current, Target: target, Catalogue: true);

    // Shared benefit, personal story. A later letter or the decision to
    // change the vineyard is never required to unlock the price change.
    internal static Page? StarfruitMastery(CommunityBranch branch, ApplesStory.Progress progress)
    {
        if (branch != CommunityBranch.Open || !progress.Unlocked || !progress.Loaded) return null;
        const string visit = "event:" + ApplesStory.Mastery;
        bool done = progress.SharedMastery;
        var page = Guide("SVE", "starfruit", "Starfruit Mastery", Vineyard.Original, new[]
        {
            done ? "A farmer has already seen the qualifying vineyard scene." :
                "Any farmer can unlock this. Start the eight-heart story with Apples in Forest West, then continue through ten hearts.",
            "After the return from Junimo Woods, ordinary Starfruit has a base price of 825g once the change applies.",
            "The farmhouse news, the roommate item and vineyard restoration are separate. None is needed for the price change."
        }, done ? History.Complete : History.Incomplete, done ? 1 : 0, 1, new[] { visit });
        return Via(page with { OptionalGoal = true }, "Check your friendship with Apples and the original vineyard entrance.", visit);
    }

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
        Func<string, bool> mail, Func<string, int> stock, Func<string, string> name, bool host = false)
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
        var page = Guide("RSV", "shrine", "Ridge Falls • nine shrine offerings", Falls, intro.Concat(lines),
            opened || complete == 9 ? History.Complete : unknown > 0 ? History.Unknown : History.Incomplete,
            unknown > 0 ? null : complete, 9, links);
        if (!host) return Via(page, "The farm host leads the shrine quest. Check the pedestals together at Ridge Falls.");
        // The quest resolves its own start or the live shrine guide. Only
        // that guide can confirm a safe search or placement at this point.
        return Via(page, playerUnlocked
            ? "Check the active shrine quest, the pedestals and your tools. Seasonal pickup flags reset on day one."
            : "Follow the host's Ridge story to the evening meeting before hunting for relics.", "quest:72860003");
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
        Func<string, bool> busy, Func<string, int, string> need, bool houseNoticeWaiting = false, Ridge? ridge = null)
    {
        bool done = hostMail("RSV." + upgrade.Flag);
        var links = new List<string> { "event:75160263", "order-guide:" + CartOrder, "person:Ian" };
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
        var page = Guide("RSV", upgrade.Flag, "Summit Farm • " + upgrade.Title, Summit, lines,
            done ? History.Complete : History.Incomplete, done ? 1 : 0, 1, links);
        if (done || ridge == null) return page;
        if (!ridge.Host) return Via(page, "The farm host handles Summit renovations and the required mail.");
        bool needsHouse = !house && !hostMail("RSV.SummitHouseRedone");
        if (houseNoticeWaiting && !hostMail("RSV.SummitHouseRedone"))
            return Via(page, "Check the host's mailbox for the Summit house notice before ordering another renovation.");
        if (busy("RSV." + upgrade.Timer) || busy("RSV.ActiveConstruction"))
            return Via(page, "Wait for construction to finish and check the host's mail.");
        if (needsHouse)
            return Via(page, "Upgrade the Summit house first at Odd Jobs Services.", "pack:RSV:SummitHouseRedone");

        var next = new List<string>();
        var blockers = new List<string>();
        if (!hostMail("RSV.FixedMinecart"))
        {
            string? order = ridge.Journal(CartOrder);
            if (order == "finished:" + CartOrder)
            {
                if (!ridge.Seen("75160191")) next.Add("event:75160191");
                blockers.Add("Check the minecart follow-up and wait for the repair marker.");
            }
            else
            {
                next.Add(order ?? "order-guide:" + CartOrder);
                blockers.Add("Check the Ridgeside minecart repair order.");
            }
        }
        if (!hostMail("OddJobsNotice"))
        {
            if (ridge.OddJobsWaiting || ridge.Seen("75160263"))
            {
                if (ridge.OddJobsWaiting) next.Add(DayLetter.ByMail["OddJobsNotice"].Id);
                blockers.Add("Check the host's mailbox for the Odd Jobs notice.");
            }
            else if (!hostMail("RSV.Opened_Portal") && !ridge.Seen("75160256"))
            {
                next.Add(ShrineId);
                blockers.Add("Match the shrine offerings and let the host's opening scene play.");
            }
            else
            {
                string? flames = ridge.Journal(SpiritRoute.Order);
                if (flames != null && flames != "finished:" + SpiritRoute.Order) next.Add(flames);
                blockers.Add("Check the host's Spirit Realm order and cleanse all five flames.");
            }
        }
        return Via(page, blockers.Count > 0 ? string.Join(" ", blockers) :
            "Check the listed materials and gold, then visit the staffed Odd Jobs counter in Ian's house. Staffing is unconfirmed.",
            next.ToArray());
    }

    // SVE EnchantedGrove.json illuminates each point from any farmer's
    // history. Alternative map patches can represent the same connection.
    public static Page Nexus(CommunityBranch branch, bool anyMember, Func<string, bool> seen, Personal? player = null)
    {
        // The vineyard map checks any farmer's membership. Choosing a route
        // requires agreement between the farm's decision and this farmer.
        bool joja = branch == CommunityBranch.Joja;
        bool center = seen("191393");
        // Open includes new farms that can still join Joja. The community
        // entrance requires the ceremony, not merely a lack of membership.
        bool decided = joja ? anyMember && !center : branch == CommunityBranch.Open && !anyMember && center;
        bool sameBranch = decided && (player == null || joja == player.Mail(CommunityProgress.Membership));
        string hold = branch switch
        {
            CommunityBranch.Joining => "Wait for the farm's membership change to take effect.",
            CommunityBranch.Check => "The farm's route is unclear. Check the host's progress.",
            CommunityBranch.Open when !center => "Check again after the farm chooses a town route.",
            _ => "Check your own Joja membership against the farm's route."
        };
        bool communityVineyard = seen("908075") || seen("7776012");
        bool jojaVineyard = anyMember && seen("908090");
        bool vineyard = communityVineyard || jojaVineyard;
        bool woods = seen("908077"), emporium = seen("908091");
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
        if (!sameBranch || (joja ? communityVineyard : jojaVineyard))
            Point("Aurora Vineyard", vineyard, hold);
        else if (joja)
            Point("Aurora Vineyard", vineyard, "Visit the refurbished vineyard after the Backwoods scene.", "908090");
        else
            Point("Aurora Vineyard", vineyard, "Meet Apples and revisit Aurora Vineyard after the Backwoods scene.", "908075", "7776012");
        Point("Sprite Spring", seen("908076"), "Explore Sprite Spring, then revisit the inner spring after the Backwoods scene.",
            "1111200", "908076");
        if (!sameBranch || (joja ? woods : emporium))
            Point(woods == emporium ? "Town connection" : woods ? "Junimo Woods" : "Joja Emporium", woods || emporium, hold);
        else if (joja)
            Point("Joja Emporium", emporium, "After the Emporium milestone and Backwoods scene, enter town.", "5553214", "908091");
        else
            Point("Junimo Woods", woods, "Follow the Junimo story and revisit Junimo Woods after the Backwoods scene.", "1000037", "908077");
        Point("Crimson Badlands", seen("908078"), "Enter the farm from 6 AM to midnight. Confirm your own visits, including Marlon's story. Day 28 in years 3 through 35 also works after your Backwoods scene.", "908078","1337098");
        rows.Insert(0, $"{lit}/7 warp lights confirmed across the farm. Each connection counts once. " +
            "Different farmers may have seen different scenes. Follow the linked scene guides for personal prerequisites.");
        var page = Guide("SVE", "nexus", "Enchanted Grove • warp network", Grove, rows,
            lit == 7 ? History.Complete : History.Incomplete, lit, 7, links);
        if (player == null || lit == 7) return page;

        // Lights belong to the farm. The farmhouse accepts another farmer's
        // Backwoods visit. Other connections still have personal requirements.
        var next = new List<string>();
        void Scene(string id)
        {
            if (!player.Seen(id)) next.Add("event:" + id);
        }
        if (seen("908072") && !seen("908074")) Scene("908074");
        if (!player.Seen("908072"))
        {
            // If only the shared farmhouse light is missing, don't replay the introduction.
            if (lit == 6 && !seen("908074"))
                return Via(page, "Check the farmhouse connection after the Backwoods scene.", next.ToArray());
            if (player.Seen("908071")) Scene("908072");
            else if (player.Seen("908070")) Scene("908071");
            else if (EventRules.Grove(player.Seen, player.Mail)) Scene("908070");
            else
            {
                Scene("7502582");
                Scene("8050109");
                Scene("6951319");
                if (!player.Mail("galaxySword"))
                    return Via(page, "The grove introduction still needs your Galaxy discovery. Check the Wizard's four requirements.",
                        next.ToArray());
            }
            return Via(page, "Check your own Wizard invitation, tower visit and Backwoods scene.", next.ToArray());
        }

        if (!seen("908073")) Scene("908073");
        if (!seen("908076")) Scene(seen(ForestVisits.FirstSpring) ? "908076" : ForestVisits.FirstSpring);
        if (sameBranch)
        {
            if (!vineyard)
                Scene(joja ? "908090" : "908075");
            if (!emporium && !woods)
            {
                string introduction = joja ? "5553214" : ForestVisits.FirstWoods;
                Scene(!player.Seen(introduction) ? introduction : joja ? "908091" : "908077");
            }
        }
        if (!seen(Badlands.Unlock))
        {
            // A late-season fallback supersedes the normal personal chain.
            // A teammate's light alone cannot satisfy that chain.
            // The shorter list is common to both routes. On an unresolved
            // farm those visits alone cannot establish access.
            var required = Badlands.Required(joja || !sameBranch);
            if (player.BadlandsDate || sameBranch && required.All(player.Seen)) Scene(Badlands.Unlock);
            else
                foreach (string id in required)
                    Scene(id switch
                    {
                        "908076" when !seen(ForestVisits.FirstSpring) && !player.Seen(id) => ForestVisits.FirstSpring,
                        "908077" when !player.Seen(ForestVisits.FirstWoods) && !player.Seen(id) => ForestVisits.FirstWoods,
                        _ => id
                    });
        }
        return Via(page, !sameBranch ? hold :
            "Check the remaining lights and your personal story scenes. The Badlands also have a day 28 route in years 3 through 35.",
            next.Distinct().ToArray());
    }

    // AGE's SeedShop listings use PLAYER_HAS_MAIL Any. Buying a seed from
    // another source or completing a personal scene is not a shop unlock.
    public static Page? GuildSeeds(string id, string? condition, bool unlocked, int price, Personal? player = null)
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
        var page = Guide("AGE", id, "Pierre's seed stock • " + title, "SeedShop", lines,
            unlocked ? History.Complete : History.Incomplete, unlocked ? 1 : 0, 1,
            new[] { "item:(O)" + id, "item:(O)" + result, slime ? "event:9280017" : "event:8280009",
                slime ? "person:Silly" : "person:Zinnia" }) with { OptionalGoal = true };
        if (unlocked || player == null) return page;
        if (player.Seen(slime ? "9280017" : "8280009"))
            return Via(page, "Your scene is recorded. Check for the shared shop unlock before buying seeds.");

        // The journal owns active handoffs and suppresses their duplicate events.
        // Never choose a guild branch or suggest a marriage for the player.
        string Scene(string scene, string quest) => player.ActiveQuest(quest) ? "quest:" + quest : "event:" + scene;
        if (!slime)
        {
            if (player.Seen("8280008"))
                return Via(page, "Check Zinnia's farm visit between 6 AM and 5 PM.", "event:8280009");
            if (!player.MarriedToZinnia)
                return Via(page, "Zinnia's Flower Paradise visit is on her marriage path. Another farmer can unlock these seeds.");
            return Via(page, "Check Zinnia's marriage quest and bring Life Essence to Flower Paradise.",
                player.Seen("8280007") ? Scene("8280008", "8280007") : "event:8280007");
        }
        if (player.Mail("choseGabriel"))
            return Via(page, "Your guild choice does not confirm Silly's path. Another farmer can unlock these seeds.");
        if (!player.Mail("choseZinnia"))
            return Via(page, "Wait for your guild research decision. The Slime Heart unlock depends on Silly's path.");
        string? step = player.Seen("9280016") ? Scene("9280017", "928000112") :
            player.Seen("9280015") ? Scene("9280016", "928000102") :
            player.Seen("9280014") ? Scene("9280015", "92800092") :
            player.Seen("9280013") ? "event:9280014" :
            player.ActiveQuest("92800082") ? "quest:92800082" :
            player.ActiveQuest("92800072") ? "quest:92800072" : null;
        return step == null ? Via(page, "Check your guild research journal for Silly's next request.") :
            Via(page, "Check Silly's story and friendship. The final visit needs eight hearts and sunny weather.", step);
    }
}
