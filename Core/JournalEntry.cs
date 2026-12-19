namespace StardewCompanion;

// The journal or Community checklist owns these visits. Resolve the queue
// before their key even if the event itself still needs a chest pickup.
internal sealed class JournalEntry
{
    private readonly string scene;
    private readonly string? exactKey;
    private readonly Trip visit;
    private EntryBlocks? blocks;
    private bool observed;
    internal string Map => visit.Map;
    internal bool Constrained => blocks != null;
    internal bool Ceremony => scene is TownCeremony.Center or TownCeremony.Joja;
    internal string Scene => scene;
    internal const string WizardKey = "112/n seenJunimoNote";

    // A second way to enter can change both the queue and the story path.
    internal static int Unique(string[]? keys, string id, string expected)
    {
        if (keys == null) return -1;
        int index = -1;
        string prefix = id + "/";
        for (int i = 0; i < keys.Length; i++)
        {
            string key = keys[i];
            if (key != id && !key.StartsWith(prefix, StringComparison.Ordinal)) continue;
            if (index >= 0 || key != expected) return -1;
            index = i;
        }
        return index;
    }

    internal static bool WizardReady(EventFacts facts, bool? green, bool recent) =>
        facts.Mail("seenJunimoNote") && !facts.Seen("112") && !recent && green == false && facts.Festival == false;

    internal JournalEntry(string scene, Trip visit, string? exactKey = null)
    {
        this.scene = scene;
        this.visit = visit;
        this.exactKey = exactKey;
    }

    internal int Position(string[] keys)
    {
        if (Ceremony) return Map == "Town" ? TownCeremony.Position(keys, scene) : -1;
        if (scene == "112") return Map == "WizardHouse" ? Unique(keys, scene, WizardKey) : -1;
        if (exactKey != null) return Array.IndexOf(keys, exactKey);
        string prefix = scene + "/";
        return Array.FindIndex(keys, key => key == scene || key.StartsWith(prefix, StringComparison.Ordinal));
    }

    internal void Capture(EventQueue queue)
    {
        blocks = queue.Blocks(scene);
        observed = true;
    }

    internal Page Resolve(Page page, TravelState state)
    {
        if (!page.Active || page.GuideOnly || page.History == History.Complete) return page;
        if (!observed) return Ceremony ? TownCeremony.Hold(page) :
            page with { State = State.Check, Uncertain = "Confirm this visit's entry conditions." };
        if (blocks == null) return page;
        var route = new Route(Map, page.State, "", Array.Empty<string>(), null, false)
        {
            Opens = visit.Open, Closes = visit.Close, RequiresPresence = visit.Note == RouteFacts.Moving
        };
        int ready = page.Needs?.Any(item => item.Collect > 0) == true
            ? blocks.AfterPickup(state, page with { Trip = visit }) : 0;
        var arrival = blocks.Arrival(route, state.Time, state.Origin, state.Access, specialty: visit, afterPickup: ready);
        if (arrival.State == State.Check && Ceremony) return TownCeremony.Hold(page);
        if (arrival.State == State.Check)
            return page with { State = State.Check, Uncertain = arrival.Uncertain, Body = page.Body + "\n" + arrival.Uncertain };
        page = page with { EntryBlocks = blocks, State = arrival.State };
        if (arrival.Window == "") return page;
        return page with
        {
            Body = page.Body + "\n" + arrival.Window,
            Steps = (page.Steps ?? Array.Empty<string>()).Prepend(arrival.Window).ToArray()
        };
    }
}
