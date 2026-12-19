using static StardewCompanion.TownCeremony;

namespace StardewCompanion;

internal static class CeremonyEntryChecks
{
    internal static void Run(Action<bool, string> check)
    {
        var flags = new HashSet<string>();
        var seen = new HashSet<string>();
        var host = new EventFacts(2, "winter", 4, 950, 170, 10000, 5000, true, null, seen.Contains,
            _ => false, _ => null, _ => 0, id => id, _ => 0, flags.Contains, true) { Festival = false, Joja = true };
        string[] repairs = ["FishTank", "BoilerRoom", "Pantry", "Vault", "CraftsRoom"];
        bool Can(string key, EventFacts who, bool? wet = false, bool? green = false, bool recent = false) =>
            Ready(key, key == JojaKey ? CommunityBranch.Joja : CommunityBranch.Open, who, wet, green, recent);
        var trip = new Trip("Town", Minutes: 20, Choice: "event:Town", Note: RouteFacts.Scene);
        var travel = new TravelState("Farm", 950, 4, new(), 10000);
        foreach (var (scene, key, id) in new[] { (Center, CenterKey, CenterTask), (Joja, JojaKey, JojaTask) })
        {
            var entry = new JournalEntry(scene, trip);
            var child = new Page(id, Subject.Bundles, "Visit", "Enter", State.Today, History.Incomplete,
                "Town", Action: "Enter", Trip: trip);
            check(entry.Ceremony && entry.Position(["1/", scene + "9/", key, "2/"]) == 2 &&
                entry.Position([key + "/H"]) == -1 && entry.Position([scene]) == -1 &&
                entry.Position([scene + "/", key]) == -1 && entry.Position([key, scene + "/J"]) == -1 &&
                entry.Position([key, " " + scene + " /H"]) == -1 &&
                entry.Position([key, key]) == -1 && entry.Position([]) == -1 &&
                new JournalEntry(scene, trip with { Map = "Forest" }).Position([key]) == -1,
                "one unchanged Town entrance " + scene);
            check(entry.Resolve(child, travel) is { State: State.Check, GuideOnly: true, Action: "", Trip: null },
                "unverified ceremony stays off the board even on restore " + scene);
            flags.Clear();
            if (scene == Joja) flags.Add(CommunityProgress.Membership);
            else
                foreach (string room in repairs.Append("Bulletin")) flags.Add("cc" + room);
            foreach (var path in Enum.GetValues<CommunityBranch>())
                check(Ready(key, path, host, false, false, false) == (path == (scene == Joja ? CommunityBranch.Joja : CommunityBranch.Open)),
                    "only the selected route " + scene + " " + path);
            check(!Can(key, host with { Host = false }) && !Can(key, host with { Festival = true }) &&
                !Can(key, host with { Festival = null }) && !Can(key, host, recent: true) && !Can(key, host, green: true) &&
                !Can(key, host, green: null) && !Can(key, host, wet: true) && !Can(key, host, wet: null) &&
                !Can(key + "/H", host), "host and day checks " + scene);
            foreach (string earlier in new[] { Center, Joja })
            {
                seen.Add(earlier);
                check(!Can(key, host), "retire after the host's own ceremony " + earlier);
                seen.Clear();
            }
            if (scene == Joja)
            {
                check(!Can(key, host with { Joja = false }) && !Can(key, host with { Joja = null }), "unfinished Joja projects");
                continue;
            }
            foreach (var gate in flags.ToArray())
            {
                flags.Remove(gate);
                check(!Can(key, host) && !Can(key, host with { Mail = _ => true, AnySeen = _ => true }),
                    "only a received host repair counts " + gate);
                flags.Add(gate);
            }
            foreach (string purchase in repairs.Select(r => "joja" + r).Append("JojaMember"))
            {
                flags.Add(purchase);
                check(!Can(key, host), "even one retained Joja payment prevents the Center ceremony " + purchase);
                flags.Remove(purchase);
            }
            check(Can(key, host with { AnySeen = _ => true }), "guest broadcast history cannot stand in for host attendance");
        }
        foreach (bool compact in new[] { false, true })
        foreach (bool allDay in new[] { false, true })
        {
            var queue = new EventQueue();
            var earlier = new Route("Town", State.Now, "", [], null, false) { Closes = allDay ? 2600 : 1130 };
            if (compact) queue.Observe("earlier", earlier);
            else queue.Consider("earlier", earlier, 950);
            var entry = new JournalEntry(Joja, trip);
            entry.Capture(queue);
            var page = entry.Resolve(new(JojaTask, Subject.Bundles, "Visit", "", State.Today, History.Incomplete,
                "Town", Action: "Visit", Trip: trip), travel);
            check(allDay ? !page.Active && page.GuideOnly : page.Active && !page.EntryAvailable(1130) && page.EntryAvailable(1140),
                "ceremony still honors Town queue " + compact + " " + allDay);
        }
    }
}
