namespace StardewCompanion;

// These hooks ship in SVE's code module. Their definitions and map edits
// ship separately. Keep them outside the common story index and totals.
internal sealed record FarmOrder(string Key, string Title, bool Frontier, string Requester,
    string Prior, string StartMap, string StartKey, string EndKey, string Flag,
    string Guide, FarmOrder.Line[] Lines, FarmOrder.Box? Deposit = null)
{
    internal sealed record Line(string Tag, int Count);
    internal sealed record Box(string Name, string Map, string Indicator, int X, int Y);
    internal const string BoxScene = "1337422";
    internal const string Offer = "8033858", Town = "8033758", Tunnel = "1337440";
    internal const string Deed = "FlashShifter.StardewValleyExpandedCP_Property_Deed";
    private const string Land = "On a dry day, enter the farmhouse as host by 10 pm. The offer can appear after 268 days or earlier with the movie theater, island resort and Clint's railroad follow-up. ";
    internal string Start { get; } = StartKey.Split('/')[0];
    internal string End { get; } = EndKey.Split('/')[0];
    internal string EndMap => Key == "CamillaBridge" ? "FarmHouse" : "Farm";
    internal string Module => Frontier ? "FrontierFarm" : "GrandpasFarm";
    internal string Tags => Key switch
    {
        "Lewis2" => "event_8033758, !event_6665293, !event_8033861",
        "Morris" => "event_8033758, event_6663408, !event_8033861",
        _ => "event_" + Prior + ", !event_" + End
    };
    internal static readonly IReadOnlyDictionary<string, FarmOrder> ByKey = new FarmOrder[]
    {
        new("Robin4", "Robin's bridge", false, "Robin", "2554908", "ScienceHouse",
            "2554928/e 2554908/k 2554909/t 900 1800/H", "2554909/t 600 1150/H", "BridgeBuilt",
            "After visiting the repaired shed, enter the farm by 6 pm as host. Visit Robin's shop from 9 am to 6 pm. Donate 900 stone at her box. After the repair, return to the farm by 11:50 am as host.",
            new Line[] { new("item_stone", 900) }, new("RobinChest", "ScienceHouse", "3 19.2", 3, 19)),
        new("Clint3", "Clint's commission", false, "Clint", "2554910", "Blacksmith",
            "2551994/e 2554910/k 2554911/H", "2554911/H", "GoldenStatueCommission",
            "After the bridge visit, have the host enter the blacksmith's shop in year two or later. Enter again to start the order. Donate 30 gold bars at the shelf. After the commission, return to the farm as host.",
            new Line[] { new("item_gold_bar", 30) }, new("ClintShelf", "Blacksmith", "13 16.4", 13, 16)),
        new("Lewis2", "Farm expansion with Lewis", false, "Lewis", "8033758", "ManorHouse",
            "8033859/e 8033758/H", "8033861/t 600 1100/H", "DeedOfLand",
            Land + "If you accept on the Community Center path, enter town and the mayor's manor as host. Check the manor ledger for the property deed. Deliver it to Lewis. Return to the farm by 11 am as host.",
            new Line[] { new("item_property_deed", 1) }),
        new("Morris", "Farm expansion with Morris", false, "MorrisTod", "8033758", "JojaMart",
            "9033859/e 8033758/H", "8033861/t 600 1000/H", "DeedOfLand",
            Land + "If you accept on the Joja path, enter town and JojaMart as host. Check the Joja ledger for the property deed. Deliver it to Morris. Return to the farm by 10 am as host.",
            new Line[] { new("item_property_deed", 1) }),
        new("GilMinecarts", "Gil's minecarts", true, "Gil", "1337429", "AdventureGuild",
            "1337430/e 1337429/H", "1337431/t 600 1150/H", "FunctionalMinecarts",
            "Once the minecarts work, visit the farm and the Adventurer's Guild as host. Donate 24 iron bars and 24 copper bars at the farm box near [145, 38]. After the repair, return to the farm by 11:50 am as host.",
            new Line[] { new("item_iron_bar", 24), new("item_copper_bar", 24) },
            new("GilMinecartsChest", "Farm", "145 38.2", 145, 39)),
        new("DwarfCaveShortcut", "The Dwarf's shortcut", true, "Dwarf", "1337437", "Mine",
            "1337438", "1337439/t 600 2600/H", "DesertTunnel",
            "Meet Sandy, restore the bus and reach two hearts with the Dwarf. Enter the farm from 8 pm as host, then visit the Mines. Give the Dwarf 36 diamonds. Return to the farm as host for the tunnel visits.",
            new Line[] { new("item_diamond", 36) }),
        new("CamillaBridge", "Camilla's bridge", true, "Camilla", "1337426", "FarmHouse",
            "1337426/t 600 2600/w sunny", "1337427/t 600 2600", "MagicBridgeRefurbish",
            "After arriving at the desert railway, enter the farmhouse on a sunny day. Enter again for Camilla's visit before using the farm box near [10, 40]. Donate 20 void souls, 25 red slime eggs, 10 monster fruit, 40 swamp essence, 1 snatcher worm, 30 cinder shards, 15 iridium bars and 100 hardwood. Return to the farmhouse after the repair.",
            new Line[] { new("item_void_soul", 20), new("item_red_slime_egg", 25), new("item_monster_fruit", 10),
                new("item_swamp_essence", 40), new("item_snatcher_worm", 1), new("item_cinder_shard", 30),
                new("item_iridium_bar", 15), new("item_hardwood", 100) }, new("CamillaBridgeChest", "Farm", "10 40.2", 10, 41))
    }.ToDictionary(o => o.Key, StringComparer.Ordinal);

    internal static bool Ledger(string shop, string? item) =>
        shop is "FlashShifter.StardewValleyExpandedCP_LewisLedger" or "FlashShifter.StardewValleyExpandedCP_MorrisLedger"
        && (item == Deed || item == "(O)" + Deed);

    internal bool Layout(int farm, string? id) => Frontier ? farm == 7 && id == "FrontierFarm" : farm == 0;

    internal bool Branch(Func<string,bool> seen) => Key switch
    {
        "Lewis2" => seen("191393") && !seen("6665293") && !seen("6663408"),
        "Morris" => seen("6663408") && !seen("191393"),
        _ => true
    };

    internal bool Counter(int index, string? tag, int count, int current, string? recipient, string? box, string? map) =>
        index >= 0 && index < Lines.Length && Lines[index].Tag == tag && Lines[index].Count == count &&
        current >= 0 && current <= count && recipient == (Deposit == null ? Requester : null) &&
        box == Deposit?.Name && map == Deposit?.Map;

    private bool Exclusive(Func<string,bool> anySeen, Func<string,bool> completed) =>
        (Key != "Lewis2" || !completed("Morris") && !anySeen("9033859")) &&
        (Key != "Morris" || !completed("Lewis2") && !anySeen("8033859"));

    internal bool Active(Func<string,bool> anySeen, Func<string,bool> completed) =>
        anySeen(Start) && !anySeen(End) && !completed(Key) && Exclusive(anySeen, completed) &&
        (Key != "CamillaBridge" || anySeen(BoxScene));

    internal IEnumerable<string> Visits()
    {
        if (Flag == "DeedOfLand") yield return Offer;
        if (Prior != Start) yield return Prior;
        yield return Start;
        if (Key == "CamillaBridge") yield return BoxScene;
        yield return End;
        if (Key == "DwarfCaveShortcut") yield return Tunnel;
    }

    private static readonly HashSet<string> Scenes = new(ByKey.Values.SelectMany(o => o.Visits()));
    internal static bool Scene(string id) => Scenes.Contains(id);

    internal string Step(string id) => id switch
    {
        BoxScene => "Meet Camilla before using the donation box",
        Offer => "Consider the optional land offer",
        Town => "Visit town after accepting the offer",
        Tunnel => "Return for the tunnel opening",
        _ when id == Start => "Start the order",
        _ when id == End => "Check the follow-up",
        _ => "Meet about the project"
    };

    // Only the outer Content Patcher gates are repeated here. EventRules
    // checks the clock, host, years, dialogue, friendship and weather.
    private bool Introduction(EventFacts f, string id, string map, string key) => id switch
    {
        "2554908" => map == "Farm" && key == "2554908/t 600 1800/H" && f.Seen("2554907"),
        "2554910" => map == "Blacksmith" && f.Seen("2554909") &&
            key is "2554910/y 2/k 6663408/H" or "2554910/y 2/e 6663408/H",
        "1337429" => map == "Farm" && key == "1337429/t 600 2600/H" && f.Mail("ccBoilerRoom"),
        "1337437" => map == "Farm" && key == "1337437/e 67/A cc_Bus/f Dwarf 500/t 2000 2600/H",
        Offer => map == "FarmHouse" && !f.Mail("PlayerWillExpandFarm") && !f.Seen(Town) &&
            (key == "8033858/t 600 2200/j 268/w sunny/H" ||
            key == "8033858/t 600 2200/w sunny/H" && f.Seen("8050109") && f.Mail("Island_Resort") &&
            (Key == "Lewis2" ? f.Mail("ccMovieTheater") : f.Mail("ccMovieTheaterJoja") && f.Seen("502261"))),
        Town => map == "Town" && key == "8033758/" && f.Mail("PlayerWillExpandFarm"),
        _ => false
    };

    internal bool Visit(EventFacts f, string id, string map, string key, Func<string,bool> completed, bool open)
    {
        if (f.AnySeen is not { } any || f.Seen(id) || !Branch(f.Seen) || !Exclusive(any, completed)) return false;
        if (id == Tunnel)
            return Key == "DwarfCaveShortcut" && map == "Farm" && key == "1337440/t 600 2600/H" &&
                !open && completed(Key) && f.Mail(Flag) && any(End) && !any(id);
        if (any(End)) return false;
        if (id == End)
            return map == EndMap && key == EndKey && completed(Key) && f.Mail(Flag) && any(Start) && !open;
        if (completed(Key) || f.Mail(Flag)) return false;
        if (Key == "CamillaBridge" && id == BoxScene)
            return open && !any(BoxScene) && f.Seen(Start) && map == "FarmHouse" &&
                key is "1337422/e 1337426/t 600 1800/w sunny" or "1337422/e 1337426/t 1810 2600/w sunny";
        if (open || any(Start)) return false;
        if (id != Start)
            return (id == Prior || id == Offer && Flag == "DeedOfLand") && !any(id) && Introduction(f, id, map, key);
        return map == StartMap && key == StartKey &&
            f.Seen(Key == "CamillaBridge" ? Badlands.Arrival : Prior) &&
            (Flag != "DeedOfLand" || f.Mail("PlayerWillExpandFarm"));
    }
}
