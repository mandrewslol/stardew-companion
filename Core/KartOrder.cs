namespace StardewCompanion;

internal readonly record struct Arcade(string Map, int X, int Y, bool Placed = false);

internal static class KartOrder
{
    internal const string Key = "QiChallenge3", Choice = "arcade:endless", Cabinet = "(BC)159";
    internal const string Door = "LockedDoorWarp 14 24 Saloon 1200 2400";
    internal const int Goal = 50000;
    internal const string RulesText = "Play Junimo Kart in Endless mode. Reach 50,000 in a single run while this order is active. " +
        "Only the best submitted run counts. Scores from before acceptance and separate attempts cannot be added.";
    private const string Tactics = "Prioritize safe landings. Fruit gives 1,000 points each. " +
        "All three in a stage earn another 5,000. Coins give 30 each.";
    internal static readonly Arcade Saloon = new("Saloon", 35, 17);
    internal static bool SaloonReady(bool key, bool inside, bool unique, bool exit, string? door, string? action) =>
        key && unique && action == "Arcade_Minecart" && (inside || exit && door == Door);
    internal static bool Counter(string? type, string? tag, int target, int best, int days) =>
        type == "Qi" && tag == "placeholder" && target == Goal && best is >= 0 and <= Goal && days > 0;
    internal static bool Attempt(Page page) =>
        page.Subject == Subject.Journal && page.Id.StartsWith("order:" + Key + ".", StringComparison.Ordinal) &&
        page.Active && !page.PriorCompletion && !page.GuideOnly && page.History == History.Incomplete &&
        page.Current is >= 0 and < Goal && page.Target == Goal && page.Trip?.Choice == Choice;

    internal static Page Plan(Page journal, int best, int days, TravelState state, IEnumerable<Arcade> machines,
        bool key, Func<Trip, Trip?> permit)
    {
        if (days < 1 || best is < 0 or > Goal || journal.History != History.Incomplete ||
            journal.PriorCompletion || journal.Locked != "" || journal.Uncertain != "") return journal;
        var page = journal with { Current = best, Target = Goal, Days = days == 1 ? 0 : null,
            Body = journal.Body + $"\n\n{RulesText}\n\n{Tactics}\nBest on this order • {best:N0}/50,000",
            GuideOnly = true, State = State.Check, Trip = null };
        if (best == Goal) return page with { Body = page.Body + "\nTarget reached. Check the journal for confirmation." };
        int finish = int.MaxValue;
        Page? selected = null;
        foreach (var site in machines)
        {
            if (site.Placed ? site.Map != state.Origin && site.Map != "FarmHouse" : !key || site != Saloon) continue;
            string where = site.Placed ? $"Use the placed Junimo Kart cabinet at ({site.X}, {site.Y})." :
                "Enter the Stardrop Saloon from noon to midnight. Use the cabinet on the right in the arcade room.";
            var trip = permit(new(site.Map, Minutes: 20, Choice: Choice, Note: where));
            if (trip == null) continue;
            var candidate = page with { Trip = trip, State = State.Today, GuideOnly = false, Place = site.Map,
                Body = page.Body + "\n" + where, Action = "Try Junimo Kart • Endless",
                Hint = $"Best {best:N0}/50,000", Steps = new[] { where, RulesText, Tactics,
                    "Let the run end and check the journal. In multiplayer, watch the time outside the game." } };
            if (RoutePlanner.Plan(state, new[] { candidate }) is not { } plan || plan.Path.Finish >= finish) continue;
            finish = plan.Path.Finish;
            selected = candidate;
        }
        return selected ?? page with { Body = page.Body + "\n" + (key ?
            "Check the Saloon cabinet and opening hours, or a placed cabinet." :
            "The Saloon cabinet needs the Skull Key from floor 120 of the Mines. A placed cabinet also works.") };
    }
}
