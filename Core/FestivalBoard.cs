namespace StardewCompanion;

// The festival presents two seeded alternatives from three definitions.
// Reading one is an appointment. It cannot supply a hunt or descent counter.
internal static class FestivalBoard
{
    internal const string Type = "DesertFestivalMarlon", Map = "DesertFestival";
    internal const string Choice = "board:" + Type, Intro = "Desert_Festival_Marlon";
    internal const string Speak = "Speak to Marlon beside the cavern entrance.";
    internal const string Again = "If he introduces himself, speak to him again.";
    internal const string Decide = "Review both sides. Accepting one closes the board for your team today.";

    internal static bool Available(string key, int slot, bool taken, bool completed, bool active, bool counter,
        string season, int day, int time) => key is Hunt.Festival or "DesertFestivalMarlon2" or "DesertFestivalMarlon3" &&
        slot is 0 or 1 && !taken && !completed && active && counter && season == "spring" &&
        day is >= 15 and <= 17 && RouteFacts.ValidClock(time) && time is >= 1000 and <= 2540;

    internal sealed record Job(string Title, bool Bomb = false);

    internal static Job? Task(string key, string? selected, string? observed, int goal)
    {
        if (selected != observed) return null;
        return (key, observed, goal) switch
        {
            (Hunt.Festival, "Mummy", 10) => new("Defeat 10 mummies", true),
            (Hunt.Festival, "Serpent", 10) => new("Defeat 10 serpents"),
            (Hunt.Festival, "Sludge", 10) => new("Defeat 10 purple slimes"),
            ("DesertFestivalMarlon2", "true", 30) => new("Reach Skull Cavern floor 30"),
            ("DesertFestivalMarlon3", "item_omni_geode", 12) => new("Collect 12 new Omni Geodes"),
            ("DesertFestivalMarlon3", "item_iridium_ore", 15) => new("Collect 15 new Iridium Ore"),
            _ => null
        };
    }

    // The main valley and desert have no ordinary walking connection.
    // End the valley itinerary at the bus. Replan after the actual ride.
    internal static Trip? Visit(TravelState state, bool introduced, int? ticket, int until)
    {
        string note = introduced ? Speak : Speak + " " + Again;
        Trip visit;
        if (GroupStops.Desert(state.Origin))
            visit = new("Desert", 1000, 2550, introduced ? 10 : 20, Choice, Note: note);
        else
        {
            if (ticket is null or < 0 or > 1000000 || !RouteFacts.ValidClock(until)) return null;
            visit = new("BusStop", 1000, Math.Min(2430, until), 20, Choice, ticket.Value,
                "Take the bus to the Desert Festival. " + note);
        }
        return RouteFacts.Fits(visit, state.Time, state.Gold,
            RouteTravel.TravelMinutes(state.Origin, visit.Map, state.Access)) ? visit : null;
    }

    internal static Page Review(string key, int seed, Job task, Trip? visit)
    {
        string[] steps = { visit?.Note ?? Speak + " " + Again, Decide,
            task.Title + " before the day ends. Start only after accepting.",
            task.Bomb ? "Take a weapon, pickaxe and bombs to finish downed mummies." :
            "Pack a pickaxe, a weapon and supplies before entering the cavern." };
        return new("order:" + key + "." + seed, Subject.Journal, "Board • " + task.Title, string.Join("\n", steps),
            visit == null ? State.Check : State.Today, History.Incomplete, Place: visit?.Map ?? "Desert",
            Action: visit == null ? "" : "Review • " + task.Title, Hint: "Marlon • Desert Festival", Days: 0,
            Steps: steps, GuideOnly: visit == null, Pack: "Base", Trip: visit);
    }
}
