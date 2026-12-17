namespace StardewCompanion;

// These journal entries end in NPC interactions. A later pickup, door
// or scene must not keep an already removed conversation on the list.
internal sealed record PassageVisit(string Map, int Close, string[] Steps)
{
    internal Trip Trip => new(Map, Close: Close, Minutes: 20, Note: "Confirm the character is still here.");

    internal static PassageVisit? Find(string quest, string person, string map, bool access, bool done,
        int close, bool met, bool expanded, string here)
    {
        if (!access || done || !RouteFacts.ValidClock(close) || close < 620) return null;
        if (quest == "28" && person == "Krobus" && map is "Sewer" or "FarmHouse")
        {
            var steps = new List<string>();
            if (map == "Sewer" && here != map)
                steps.Add("Use the sewer cover in southern Pelican Town. If you just unlocked it, use it again.");
            if (!met) steps.Add("Introduce yourself to Krobus first.");
            steps.Add("Talk to Krobus about the talisman. Speak again if another conversation starts first.");
            return new(map, close, steps.ToArray());
        }
        if (quest != "27" || person != "Henchman" || map != SwampRoute.Swamp) return null;
        var trail = new List<string>();
        if (expanded) trail.AddRange(SwampRoute.Directions(here, map));
        else if (here != map) trail.Add("Use the portal in the cave at the northeast end of the railroad.");
        trail.Add("Hold one Void Mayonnaise and give it to the guard blocking the path to the hut.");
        return new(map, close, trail.ToArray());
    }
}
