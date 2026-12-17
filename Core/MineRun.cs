namespace StardewCompanion;

// Order counters are the team's best qualifying floor, not an elevator
// unlock. Skull Cavern needs a fresh attempt each time we enter.
internal readonly record struct MineAccess(bool Key, bool Door, bool Festival, bool NoFood,
    int CavernDifficulty, int MineDifficulty, int OrderElevator)
{
    internal bool CavernOpen => Festival || Key && Door;
}

internal sealed record MineRun
{
    internal const string Cavern = "cavern:run";
    internal const string Mountain = "mine:order";
    internal string Key { get; }
    internal int Goal { get; }
    internal int Best { get; }
    internal Trip Visit { get; }
    internal Hunt? Combat { get; private init; }
    private int Depth { get; init; }
    internal bool IsOrder => Combat?.IsOrder ?? Key is not ("20" or "30");
    internal bool IsCavern => Visit.Choice == Cavern;

    private MineRun(string key, int goal, int best, Trip visit) =>
        (Key, Goal, Best, Visit) = (key, goal, best, visit);

    internal static MineRun? Quest(string id, MineAccess access, bool done, bool readNote, int deepest)
    {
        if (!access.CavernOpen || done || deepest < 0) return null;
        return id switch
        {
            "20" when deepest < 145 => Skull(id, 25, 0, access),
            "30" when readNote => Skull(id, 100, 0, access),
            _ => null
        };
    }

    internal static MineRun? Order(string key, string type, string rule, bool skull, int target,
        int best, int days, MineAccess access)
    {
        if (days is <= 0 or > 7 || best < 0 || best >= target || skull && !access.CavernOpen) return null;
        switch (key, type, rule, skull, target)
        {
            case ("DesertFestivalMarlon2", "DesertFestivalMarlon", "", true, 30)
                when access.Festival && days == 1:
            case ("QiChallenge5", "Qi", "SC_NO_FOOD", true, 100) when access.NoFood:
            case ("QiChallenge10", "Qi", "SC_HARD", true, 100) when access.CavernDifficulty > 0:
                return Skull(key, target, best, access);
            case ("QiChallenge9", "Qi", "MINE_HARD", false, 120)
                when access.MineDifficulty > 0 && access.OrderElevator is >= 0 and < 120 &&
                    access.OrderElevator / 5 == best / 5:
                // If the independent counter and elevator disagree about
                // the last checkpoint, wait for a synchronized observation.
                int lift = access.OrderElevator / 5 * 5;
                string start = lift == 0 ? "Start at the entrance." : $"Check the elevator for floor {lift}.";
                return new(key, target, best, new("Mine", Minutes: 120, Choice: Mountain,
                    Note: $"Dangerous Mines. {start} Aim for floor {lift + 5}. Recheck the elevator after each checkpoint."));
            default:
                return null;
        }
    }

    private static MineRun Skull(string key, int goal, int best, MineAccess access)
    {
        // Planning buffers, never a promise of success. The longer attempt
        // can cover a shorter target, never the reverse. Do errands first.
        int minutes = goal == 100 ? 600 : 240;
        return new(key, goal, best, CavernVisit(access, minutes));
    }

    internal static Trip CavernVisit(MineAccess access, int minutes)
    {
        string note = (access.NoFood ? "No eating or drinking in the cavern. " : "") +
            (access.CavernDifficulty > 0 ? "Dangerous cavern. " : "") +
            (access.Festival && !(access.Door && access.Key) ? "Festival access only. " : "") +
            "Prepare before entering. Allow time to get home.";
        return new("SkullCave", Minutes: minutes, Choice: Cavern, Note: note);
    }

    internal static MineRun? ForHunt(Hunt hunt, MineAccess access, int deepest, bool quarry, bool weapon, bool bomb)
    {
        if (!weapon || hunt.NeedsBomb && !bomb || hunt.Visit(access, deepest, quarry) is not { } visit) return null;
        return new(hunt.Id, hunt.Total, hunt.Killed, visit) { Combat = hunt, Depth = deepest };
    }

    internal string[] Steps()
    {
        if (Combat is { Wizard: { } job } wizard)
            return new[] { wizard.Counter, Visit.Note, wizard.Advice, job.Delivered ?
                "Check the kill counter before leaving." :
                "Keep a slot free and check your backpack before returning to the Wizard. Drops are random." };
        if (Combat is { } hunt) return new[] { hunt.Counter, Visit.Note, hunt.Advice,
            "Bring a weapon and pickaxe. Spawns vary. Recheck each counter before moving on." };
        string record = IsOrder ? $" Best recorded on this order • {Best}." : "";
        string goal = $"Aim for floor {Goal} in {(IsCavern ? "Skull Cavern" : "the dangerous Mines")}.{record}";
        return IsCavern ? new[] { goal, Visit.Note,
            "Bring a pickaxe. Use ladders or shafts and check each goal before leaving. A previous best isn't a starting floor." }
            : new[] { goal, Visit.Note, "Take a pickaxe and check your order after descending." };
    }

    internal static bool IsRun(Page page) =>
        page.Mine != null || page.Trip?.Choice is Cavern or Mountain or Hunt.Quarry ||
        page.Trip?.Choice == "mine:descent" && page.Remaining > 0;

    internal static bool Verified(Page p)
    {
        if (p.Mine is not { } run || p.Trip != run.Visit || p.Place != run.Visit.Map ||
            !p.Active || p.History != History.Incomplete || p.PriorCompletion || p.GuideOnly ||
            p.Action == "" || p.Days is > 0 || p.Seasonal is { Wait: > 0 } ||
            p.Needs is { Length: > 0 } || p.Options != 0 || p.Harvest != null || p.CartFor != "" ||
            p.DailyOffer || p.Title.StartsWith("Board •", StringComparison.Ordinal)) return false;
        if (run.Combat != null) return run.Combat.Matches(p);
        if (!run.IsOrder)
            return p.Id == "quest:" + run.Key && p.Remaining == 0 && p.Current == null && p.Target == null &&
                (run.Key == "30" ? p.Hidden && p.Subject == Subject.Secrets : p.Subject == Subject.Journal);
        string prefix = "order:" + run.Key + ".";
        return p.Subject == Subject.Journal && p.Id.StartsWith(prefix, StringComparison.Ordinal) &&
            int.TryParse(p.Id.AsSpan(prefix.Length), out _) && p.Current == 0 && p.Target == 1 &&
            p.Remaining == run.Goal - run.Best && (run.Key != "DesertFestivalMarlon2" || p.Days == 0);
    }

    internal Page? Route(Page page, bool carriedPickaxe, bool visited, Func<Trip, Trip?> permit)
    {
        if (!carriedPickaxe || !visited || page.Trip != null || page.Mine != null) return null;
        var route = page with { Mine = this, Trip = permit(Visit), Place = Visit.Map, Steps = Steps() };
        return Verified(route) ? route : null;
    }

    // Both rows must have survived the user's filters and their own visit
    // checks. A longer run can carry shorter goals without a second trip.
    internal static bool CanShare(Page page) => page.Mine is { IsCavern: true } or { Combat: not null } ||
        page.Trip?.Choice == "mine:descent";

    internal static bool Covers(Page lead, Page other)
    {
        if (lead.Id == other.Id || other.Mine is not { } b || lead.Trip is not { } trip ||
            trip.Map != b.Visit.Map || trip.Choice != b.Visit.Choice ||
            trip.Minutes < b.Visit.Minutes || !Verified(other)) return false;
        if (b.Combat?.Wizard != null && trip.Close > b.Visit.Close) return false;
        if (trip.Note != b.Visit.Note)
        {
            // Two hunts can use different default elevators. Only the
            // chosen elevator must serve both targets and be unlocked.
            return trip.Choice == "mine:descent" && lead.Mine is { Combat: { } primary } job &&
                b.Combat is { } second && Verified(lead) && second.Overlaps(primary.Checkpoint(job.Depth), b.Depth);
        }
        if (b.Combat != null)
        {
            if (lead.Mine != null) return Verified(lead);
            return trip.Choice == "mine:descent" && SharedActions.Supported(lead) && RouteFacts.Candidate(lead) &&
                trip.Open == b.Visit.Open && trip.Close == b.Visit.Close;
        }
        return lead.Mine is { IsCavern: true, Combat: null } a && b.IsCavern &&
            a.Key != b.Key && a.Goal >= b.Goal && Verified(lead);
    }
}
