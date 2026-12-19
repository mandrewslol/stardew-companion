namespace StardewCompanion;

internal static class StoryOrderChecks
{
    internal static void Run(Action<bool, string> check)
    {
        var host = new HashSet<string>();
        var mail = new HashSet<string>();
        var guest = new HashSet<string>();
        var open = new StoryOrders(true, true, CommunityBranch.Open,
            scene => host.Contains(scene) || guest.Contains(scene), host.Contains, mail.Contains);
        const string sve = MonsterCrops.Type;
        var joja = open with { Branch = CommunityBranch.Joja };
        host.Add(Emporium.Offer);
        guest.Add(Vineyard.Town);
        check(joja.Start(Vineyard.Order, sve, true) == null, "an offer and another farmer's visit cannot confirm acceptance");
        host.Add(Vineyard.Town);
        check(joja.Start(Vineyard.Order, sve, true) == Vineyard.Start, "the host's Town event can stand on its own");
        host.Clear();
        guest.Clear();
        mail.Add(Vineyard.Consent);
        check(joja.Start(Vineyard.Order, sve, true) == Vineyard.Start && joja.Start(Vineyard.Order, sve, false) == null &&
            open.Start(Vineyard.Order, sve, true) == null, "an affirmative answer links only the host on the right path");
        mail.Add(Vineyard.Reward);
        check(joja.Start(Vineyard.Order, sve, true) == null, "a recorded deed reward prevents a second start");
        mail.Clear();
        guest.Add("191393");
        check(open.Start("Apples", sve, true) == null, "a guest's ceremony does not unlock the host's first Apples event");
        guest.Clear();
        host.Add("191393");
        check(open.Start("Apples", sve, true) == "7775926" && open.Start("Apples", sve, false) == null &&
            joja.Start("Apples", sve, true) == null, "only the host can start the Apples request on the Community Center path");
        host.Clear();
        foreach (string key in new[] { "Clint2", "Robin3", "Apples", "MarlonFay2", "MorrisTod2",
                     "MorrisTod3", "Lance", "Krobus", "LegendaryTrio", "HenchmanHouseRepaired" })
        {
            string start = StoryRules.OrderStart(key)!, end = StoryRules.OrderEnd(key)!;
            check(StoryRules.OrderTags(key) != null && open.Start(key, sve, true) == (key is Vineyard.Order or "Apples" ? null : start) &&
                open.Closed(key, sve, false, false) == null, "open before the creation hook " + key);
            guest.Add(start);
            check(open.Start(key, sve, true) == null && open.Closed(key, sve, false, false) == null,
                "an earlier team start does not imply completion " + key);
            guest.Add(end);
            check(open.Closed(key, sve, false, false) == StoryOrders.Past &&
                open.Closed(key, sve, true, false) == null && open.Closed(key, sve, false, true) == null &&
                open.Closed(key, "", false, false) == null &&
                (open with { Expanded = false }).Closed(key, sve, false, false) == null,
                "only a verified one-time hook can close an unrecorded order " + key);
            guest.Clear();
        }
        foreach (string key in new[] { "MorrisTod2", "MorrisTod3", "Apples" })
        {
            guest.Clear();
            if (key != "Apples") guest.Add("191393");
            var other = key == "Apples" ? joja : open;
            check(other.Closed(key, sve, false, false) == StoryOrders.Other &&
                other.Closed(key, sve, false, true) == null &&
                (other with { Branch = CommunityBranch.Check }).Closed(key, sve, false, false) == null,
                "exclude the alternative only after the choice " + key);
            host.Add(StoryRules.OrderStart(key)!);
            check(other.Closed(key, sve, false, false) == null, "preserve a conflicting actual start " + key);
            host.Clear();
            guest.Add(key == "Apples" ? "77759294" : "6663406");
            check(other.Closed(key, sve, false, false) == null, "contradictory story evidence needs review " + key);
        }
        guest.Clear();
        const string prefix = "RSV.UntimedSpecialOrder.";
        const string type = "RSVNonexistent";
        var village = new List<(string Key, string Type, string? Reward, string? End)>
        {
            (prefix + "FixMinecart", type, "RSV.FixedMinecart", "75160191"),
            (prefix + "FixGreenhouse", type, "RSV.FixedGreenhouse", null),
            (prefix + "HauntedGH", type, "RSV.HauntedGHFix", "75160270"),
            (DaiaOrder.Key, DaiaOrder.Type, "RSV.CompleteDaiaQuest", "75160255"),
            (SpiritRoute.Order, "QF:RSVNonexistent", null, "75160263")
        };
        foreach (string color in new[] { "Red", "Orange", "Yellow", "Green", "Blue", "Purple", "Gray" })
            village.Add((prefix + "ColorCrystal" + color, type, "RSV.Complete" + color + "Crystal", "75160258"));
        foreach (var (key, kind, flag, end) in village)
        {
            if (end != null) guest.Add(end);
            check(StoryRules.OrderTags(key) != null && StoryRules.OrderEnd(key) == end &&
                open.Start(key, kind, true) == StoryRules.OrderStart(key) && open.Start(key, kind, false) == null &&
                open.Closed(key, kind, false, false) == null, "guest history cannot close a host project " + key);
            if (end != null)
            {
                host.Add(end);
                check(open.Closed(key, kind, false, false) == StoryOrders.Past, "host follow-up " + key);
                host.Clear();
            }
            if (flag == null) continue;
            mail.Add(flag);
            check(open.Closed(key, kind, false, false) == StoryOrders.Past &&
                open.Closed(key, kind, true, false) == null && open.Closed(key, kind, false, true) == null &&
                open.Closed(key, "RSVTownSO", false, false) == null &&
                (open with { Ridge = false }).Closed(key, kind, false, false) == null,
                "verified specific host reward, no live order or repeat " + key);
            foreach (var other in village.Where(v => v.Key != key))
                check(open.Closed(other.Key, other.Type, false, false) == null, "one host reward cannot close another order");
            mail.Clear();
        }
        host.Add("75160258");
        check(open.Closed(prefix + "ColorCrystalUnknown", type, false, false) == null &&
            open.Start(prefix + "ColorCrystalUnknown", type, true) == null &&
            open.Closed("Olivia", sve, false, false) == null, "unknown colors and rotating orders have no closure rule");
    }
}
