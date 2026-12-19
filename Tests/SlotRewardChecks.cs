namespace StardewCompanion;

internal static class SlotRewardChecks
{
    private const string Garden = "1000010/f Leah 70/t 700 1600/w sunny/z winter/z fall/z summer/u 21 22 23 24 25 26 27 28/y 1";
    private const string VineyardKey = "8185290/w sunny/c 1/t 600 1500/z winter/z fall/y 1/f Sophia 50";
    private const string Schedule = "6951321/w sunny/c 1/t 600 1000";
    private const string Town = "9280017/e 9280016/t 600 2000/f Silly 2000/w sunny";
    private const string Boxes = "75160333/w sunny/H/c 3/f Lorenzo 250";

    internal static void Run(Action<bool,string> check)
    {
        var morning = new EventFacts(1, "spring", 23, 800, 23, 0, 0, true, null,
            id => id is "6951319" or "65360187" or "9280016" or "75160063" or "75160453" or "7776001",
            _ => false, _ => 2500, _ => 0, id => id, _ => 0, _ => false, false)
            { FreeSlots = 3, Festival = false, Dating = _ => true };
        Route Read(string key, string map, EventFacts? data = null)
        {
            var f = data ?? morning;
            var clauses = key.Split('/');
            var entry = EventRules.Read(f, map, clauses[1..], false)!;
            return EventEntry.Apply(f, clauses[0], entry, false, true, true, true);
        }
        SlotRewards? Reward(string key, string map, EventFacts? f = null, bool guild = true, bool ridge = true) =>
            SlotRewards.Observe(key.Split('/')[0], key, Read(key, map, f), guild, ridge);
        var garden = Reward(Garden, "Town")!;
        var market = Reward(Town, "Town")!;
        var boxes = Reward(Boxes, "Farm")!;
        var letter = Reward(Schedule, "Farm")!;
        var intro = Reward(VineyardKey, ExpandedFish.River)!;
        check(garden?.Stacks == 1 && market?.Stacks == 2 && boxes?.Stacks == 3 && letter?.Stacks == 1 &&
            intro?.Stacks == 1 && Reward("65360188/c 1", "Farm")?.Stacks == 1 &&
            Reward("7776002/t 600 1700/w sunny/c 1", ForestVisits.West)?.Stacks == 1,
            "exact live crossing rewards count possible stacks");
        check(Reward("75160064/H/f Aguar 2000/t 600 1000/e 75160063/w sunny/c 1", "Farm")?.Stacks == 1 &&
            Reward("75160455/e 75160453/D Bryle/f Bryle 2500/t 600 1200/c 3", "Farm")?.Stacks == 3 &&
            Reward("75160446/D Irene/u 15/z summer/z fall/z winter", "Farm", morning with { Day = 15 })?.Stacks == 1 &&
            Reward("75160446/D Irene/u 2/z spring/z summer/z winter", "Farm", morning with { Day = 2, Season = "fall" })?.Stacks == 1,
            "Ridgeside seasonal variants and multiple dialogue items");
        check(Reward(Boxes, "Farm", morning with { Host = false }) == null &&
            Reward(Boxes, "Farm", morning with { FreeSlots = 2 }) == null &&
            Reward(Boxes, "Farm", ridge: false) == null && Reward(Town, "Town", guild: false) == null &&
            Reward(Town, "Town", morning with { Seen = _ => false }) == null &&
            Reward(Garden, "Town", morning with { Year = 2 }) == null &&
            Reward(Garden + "/H", "Town") == null && Reward(Garden, "Farm") == null &&
            Reward("6663501/k 191393/y 1/w sunny/t 900 1600/f MorrisTod 500", "Town") == null,
            "respect gate, variant, story and pack identity, exclude later conversation rewards");

        var sophia = FirstYear.Arrival(Read(VineyardKey, ExpandedFish.River), morning, "8185290", VineyardKey,
            true, "JojaMart", default);
        var forest = new Route(ForestVisits.West, State.Now, "", [], null, false)
            { HasProgressGate = true, Days = 0, ReserveSlot = true };
        var held = SlotRewards.Protect(sophia, [garden!], 1, "JojaMart", 800, default);
        check(held is { State: State.Check, ReserveSlot: false, HasProgressGate: false } &&
            !held.Uncertain.Contains("Leah") && !held.Uncertain.Contains("Bean") &&
            !EventRules.Suggest(morning, "8185290", held with { State = State.Now, Uncertain = "", Days = 0 }, true, true, true, true),
            "a hidden Town pickup protects the final slot without leaking the story or allowing a reveal to bypass");
        foreach (string origin in new[] { "Forest", "Town", "Farm", "Custom_SophiaHouse", ExpandedFish.River })
            check(SlotRewards.Protect(sophia, [garden!], 1, origin, 800, default) == sophia, "no Town crossing from " + origin);
        check(SlotRewards.Protect(sophia, [garden!], 2, "JojaMart", 800, default) == sophia &&
            SlotRewards.Protect(sophia, [market!, garden!], 2, "JojaMart", 800, default) == held &&
            SlotRewards.Protect(sophia, [garden!, market!], 3, "JojaMart", 800, default) == sophia,
            "one Town entry can consume two slots but never two scenes");
        check(SlotRewards.Protect(forest, [letter!], 1, "FarmHouse", 1000, default).Uncertain == SlotRewards.Warning &&
            SlotRewards.Protect(forest, [letter!], 1, "FarmHouse", 1010, default) == forest &&
            SlotRewards.Protect(forest, [boxes!], 3, "FarmHouse", 800, default).Uncertain == SlotRewards.Warning &&
            SlotRewards.Protect(forest, [boxes!], 4, "FarmHouse", 800, default) == forest,
            "an immediate Farm entry counts at closing and three slots can be used on the way to Forest West");
        foreach (string door in new[] { "FarmHouse", "Greenhouse", "FarmCave", "Shed", "Coop", "Barn" })
        {
            var atDoor = Read(Schedule, "Farm", morning with { Time = 1000, FreeSlots = 1 });
            var crossing = new EventQueue().Consider("6951321", atDoor, 1000);
            var risk = SlotRewards.Observe("6951321", Schedule, crossing, false, false);
            check(risk != null && EventEntry.Window(crossing, door, 1000, default).State == State.Blocked &&
                SlotRewards.Protect(forest, [risk], 1, door, 1000, default).Uncertain == SlotRewards.Warning &&
                SlotRewards.Protect(forest, [risk], 1, door, 1010, default) == forest,
                "instant crossing can precede estimated arrival from " + door);
        }
        check(SlotRewards.Protect(letter!.Visit, [intro!], 1, "Custom_SophiaHouse", 800, default).Uncertain == SlotRewards.Warning &&
            SlotRewards.Protect(letter.Visit, [boxes!], 1, "FarmHouse", 800, default) == letter.Visit,
            "a vineyard crossing can consume room before the farm, the destination queue owns the final entrance");
        var apples = Reward("7776002/t 600 1700/w sunny/c 1", ForestVisits.West)!;
        var wand = Read("65360188/c 1", "Farm");
        foreach (string origin in new[] { Vineyard.Original, Vineyard.Restored, ForestVisits.Spring })
            check(SlotRewards.Protect(wand, [apples], 1, origin, 1700, default).Uncertain == SlotRewards.Warning &&
                SlotRewards.Protect(wand, [apples], 1, origin, 1710, default) == wand,
                "Forest West final crossing from " + origin);
        var earlier = garden! with { Visit = garden!.Visit with { EntryBlocks = new([(480,510)]) } };
        check(SlotRewards.Protect(sophia, [earlier], 1, "JojaMart", 800, default) == sophia &&
            SlotRewards.Protect(sophia, [earlier], 1, "JojaMart", 810, default).Uncertain == SlotRewards.Warning,
            "competing scene covers the full crossing until a possible arrival at 08:30");
        for (int tick = 360; tick <= 1020; tick += 10)
        {
            int clock = tick / 60 * 100 + tick % 60;
            bool overlaps = tick <= 960 && tick + 20 >= 420;
            check((SlotRewards.Protect(forest, [garden!], 1, "JojaMart", clock, default) != forest) == overlaps,
                "door crossing interval " + clock);
        }
    }
}
