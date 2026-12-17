namespace StardewCompanion;

internal static class SpiritRoute
{
    internal const string Map = "Custom_Ridgeside_RSVSpiritRealm", Order = "RSV.UntimedSpecialOrder.SpiritRealmFlames";
    internal const string Guide = "secret:rsv:flames", Choice = "rsv:flames", Tag = "rsv_nonexistent_tag";
    internal const string Local = "rsv:islands", CheckPortal = "rsv:portal";
    internal const string Entrance = "MagicWarp Custom_Ridgeside_RSVSpiritRealm 45 78";
    internal const string Approach = "Cross the western bridge on the Ridge. At Ridge Falls, walk through the open portal at (15, 44).";
    internal const string Finish = "75160263/H/n RSVnonexistentMailFlag";
    internal static bool Scene(string id) => id is "75160200" or "75160202";
    internal static bool Allowed(Trip trip, string id, bool inside) =>
        trip.Entry ? !inside && id is "event:75160200" or "event:75160202" :
            trip.Choice == (inside ? Local : Choice) && id == Guide;
    internal static bool Ready(bool owner, bool active, bool seen, bool portal, bool ended, int count, int mask) =>
        owner && active && seen && portal && !ended && count is >= 0 and < 5 && mask is >= 0 and < SpiritPath.All &&
        System.Numerics.BitOperations.PopCount((uint)mask) == count;

    internal static bool Actions(int mask, Func<int, string?> tile)
    {
        foreach (var (pad, landing) in SpiritPath.Gates)
            if (tile(pad) != $"RSVTeleport {Map} {landing % 100} {landing / 100}") return false;
        foreach (int exit in SpiritPath.Exits)
            if (tile(exit) != $"RSVTeleport {RidgeShrine.Falls} 15 44") return false;
        for (int i = 0; i < SpiritPath.Fires.Length; i++)
            if (tile(SpiritPath.Fires[i]) != ((mask & (1 << i)) == 0 ? "RSVCorruptedFire" : null)) return false;
        return true;
    }

    internal static Page GuidePage(string task, int count) =>
        new(Guide, Subject.Secrets, "Spirit Realm • Corrupted flames",
            $"{count}/5 cleansed. {Approach}\n\nUse the action button beside a teleporter or a flame. " +
            "The five flames are on separate islands. The final one triggers a scene. Return to Ridge Falls afterward.",
            History: History.Incomplete, Hidden: true, GuideOnly: true, Source: "RSV", Pack: "RSV",
            Links: new[] { task, "event:75160256", "event:75160263", "event:75160264" }, Current: count, Target: 5);

    internal static Page Visit(Page guide, string here, bool portal, SpiritPath.Step[]? path, Func<Trip, Trip?> permit)
    {
        bool inside = here == Map, approach = !inside && !portal;
        if (approach && here == RidgeShrine.Falls || inside && path is not { Length: > 0 }) return guide;
        string destination = approach ? RidgeShrine.Falls : Map;
        var steps = new List<string>();
        int minutes = 20;
        string action;
        if (inside)
        {
            int cost = 0;
            steps.Add("Use each pad from beside it. Directions start at your last position, then at each landing.");
            foreach (var step in path!)
            {
                cost += step.Cost;
                if (step.Flame >= 0)
                {
                    steps.Add($"Cleanse the flame {step.Direction} at {SpiritPath.Point(step.Target)}.");
                    break;
                }
                steps.Add($"Use the pad {step.Direction} at {SpiritPath.Point(step.Target)} to reach {SpiritPath.Point(step.Landing)}.");
            }
            var flames = path!.Where(s => s.Flame >= 0).ToArray();
            if (flames.Length == 0 || flames.Length != 5 - guide.Current) return guide;
            minutes = 10 + ((cost + 34) / 35) * 10;
            action = "Cleanse the " + SpiritPath.Names[flames[0].Flame] + " flame";
            steps.Add(flames.Length == 1 ? "Let the scene play, then return to Ridge Falls." :
                "Next islands • " + string.Join(" → ", flames.Skip(1).Select(s => SpiritPath.Names[s.Flame])));
        }
        else
        {
            action = approach ? "Check the portal at Ridge Falls" : "Enter the Spirit Realm";
            steps.Add(Approach);
            steps.Add("After entering, check the next teleporter. Another scene may play first.");
        }
        var visit = permit(new(destination, Close: 2400, Minutes: minutes,
            Choice: inside ? Local : approach ? CheckPortal : Choice,
            Note: inside ? "Follow the marked teleporters." : Approach));
        if (visit == null) return guide;
        return guide with { Trip = visit, Place = destination, GuideOnly = false, Action = action,
            State = State.Today, Steps = steps.ToArray(), Hint = $"{guide.Current}/5 cleansed",
            Body = guide.Body + "\n\n" + string.Join("\n", steps) };
    }
}
