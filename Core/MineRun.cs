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
    internal Trip Visit { get; private init; }
    private Trip? ReportVisit { get; init; }
    internal string ReportNote => ReportVisit == null ? "" :
        $" Leave by {Rules.Time(Visit.Close)}. Check the map before returning to {RouteTravel.Label(ReportVisit.Map)}.";
    internal Hunt? Combat { get; private init; }
    internal ForestHunt? Forest { get; private init; }
    internal MineralOrder? Minerals { get; private init; }
    internal string Extraction => Minerals?.Instruction(Depth) ?? "";
    internal int? PreparingFloor => Combat?.Preparing == true || Minerals?.Preparing(Depth) == true ? Depth / 5 * 5 : null;
    private int Depth { get; init; }
    internal bool IsOrder => Combat?.IsOrder ?? Key is not ("20" or "30");
    internal bool IsCavern => Visit.Choice == Cavern;
    internal bool NeedsReturn => ReportVisit != null || Combat?.Wizard is { Days: 1, Delivered: false } ||
        Combat?.Drops?.Return == true || Minerals?.Return == true;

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

    internal MineRun? BeforeReport(TravelState state, Trip? report)
    {
        if (state.Partial || Forest != null || ReportVisit != null ||
            Combat is not { IsOrder: false, Report.Length: > 0 } ||
            report is not { Note: RouteFacts.Moving, Minutes: 10 } ||
            Visit.BeforeHandoff(report, state.Access) is not { } stop ||
            !RouteFacts.Fits(stop, state.Time, state.Gold, RouteTravel.Approach(state.Origin, stop, state.Access)))
            return null;
        return this with { Visit = stop, ReportVisit = report };
    }

    internal bool ReportFits(TravelAccess access) =>
        ReportVisit == null || Visit.BeforeHandoff(ReportVisit, access) == Visit;

    internal static MineRun? ForForest(Hunt hunt, ForestHunt sight, TravelState state, DaiaOrder.Access access,
        Func<Trip,Trip?> permit, Trip? cave) =>
        hunt.Monster == "Pepper Rex" && sight.Visit(state, access, permit, cave) is { } visit
            ? new(hunt.Id, hunt.Total, hunt.Killed, visit) { Combat = hunt, Forest = sight } : null;

    internal static MineRun? ForOfferings(Page order, ForestHunt sight) =>
        order.Trip is { Map: DaiaOrder.Forest, Choice: ForestHunt.Choice, Note: ForestHunt.Note } visit &&
        order.Current is >= 0 and < 34 && order.Target == 34 && order.Hidden &&
        order.Id.StartsWith("order:" + DaiaOrder.Key + ".", StringComparison.Ordinal)
            ? new(order.Id, 34, order.Current.Value, visit) { Forest = sight } : null;

    internal static MineRun? ForMineral(MineralOrder order, MineAccess access, int deepest, bool desert, int close) =>
        order.Visit(access, deepest, desert, close) is { } visit
            ? new(order.Id, order.Total, order.Collected, visit) { Minerals = order, Depth = deepest } : null;

    internal string[] Steps()
    {
        if (Forest != null && Combat != null)
            return new[] { Combat.Counter, DaiaOrder.Passage, Forest.Location, ForestHunt.Note };
        if (Minerals is { } job)
            return new[] { job.Counter + " " + Extraction, Visit.Note, job.Return ?
                "Keep the drops and leave time to reach the box today." :
                "Bring a weapon and pickaxe. Drops vary. Check your backpack and journal before leaving." };
        if (Combat is { Drops: { } drops } search)
            return new[] { search.Counter, Visit.Note, search.Advice, drops.Return ?
                "Leave time to reach the box today. Check the journal and backpack before leaving." :
                "Bring a weapon and pickaxe. Check each drop separately from the kill count." };
        if (Combat is { Wizard: { } wizardJob } wizard)
            return new[] { wizard.Counter, Visit.Note, wizard.Advice, wizardJob.Delivered ?
                "Check the kill counter before leaving." :
                "Keep a slot free and check your backpack before returning to the Wizard. Drops are random." };
        if (Combat is { } hunt) return new[] { hunt.Counter + ReportNote, Visit.Note, hunt.Advice,
            "Bring a weapon and pickaxe. Spawns vary. Recheck each counter before moving on." };
        string record = IsOrder ? $" Best recorded on this order • {Best}." : "";
        string goal = $"Aim for floor {Goal} in {(IsCavern ? "Skull Cavern" : "the dangerous Mines")}.{record}";
        return IsCavern ? new[] { goal, Visit.Note,
            "Bring a pickaxe. Use ladders or shafts and check each goal before leaving. A previous best isn't a starting floor." }
            : new[] { goal, Visit.Note, "Take a pickaxe and check your order after descending." };
    }

    internal static bool IsRun(Page page) =>
        page.Mine != null || page.Trip?.Choice is Cavern or Mountain or Hunt.Quarry or ForestHunt.Choice ||
        page.Trip?.Choice == "mine:descent" && (page.Remaining > 0 || page.Subject == Subject.Achievements);

    internal static bool Verified(Page p)
    {
        if (p.Mine is not { } run || p.Trip != run.Visit || p.Place != run.Visit.Map ||
            !p.Active || p.History != History.Incomplete || p.PriorCompletion || p.GuideOnly ||
            p.Action == "" || p.Days is > 0 || p.Seasonal is { Wait: > 0 } ||
            p.Needs is { Length: > 0 } || p.Options != 0 || p.Harvest != null || p.CartFor != "" ||
            p.DailyOffer || p.Title.StartsWith("Board •", StringComparison.Ordinal)) return false;
        if ((run.ReportVisit != null) != (p.Days == 0 && run.Combat is { IsOrder: false, Report.Length: > 0 }))
            return false;
        if (run.Forest != null && run.Combat == null)
            return p.Id == run.Key && p.Subject == Subject.Journal && p.Hidden && p.Remaining == 0 &&
                p.Current == run.Best && p.Target == run.Goal && p.Steps is { Length: > 0 };
        if (run.Combat != null) return run.Combat.Matches(p);
        if (run.Minerals != null) return run.Minerals.Matches(p);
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
        if ((!carriedPickaxe && Forest == null) || !visited || page.Trip != null || page.Mine != null ||
            Forest != null && Combat == null) return null;
        var route = page with { Mine = this, Trip = permit(Visit), Place = Visit.Map, Steps = Steps() };
        if (Combat?.IsGuild == true)
        {
            if (page.State != State.Reference || page.Subject != Subject.Achievements) return null;
            route = route with { State = State.Today, Action = page.Title };
        }
        return Verified(route) ? route : null;
    }

    // Both rows must have survived the user's filters and their own visit
    // checks. A longer run can carry shorter goals without a second trip.
    internal static bool CanShare(Page page) => page.Mine is { IsCavern: true } or { Combat: not null } or { Minerals: not null } or { Forest: not null } ||
        page.Trip?.Choice == "mine:descent";

    internal static bool Covers(Page lead, Page other)
    {
        // A last-day search owns the earlier departure. A regular floor
        // goal can still advance from that exact elevator checkpoint.
        if (other.Mine == null)
            return lead.Mine is { NeedsReturn: true } returning && lead.Id != other.Id &&
                returning.Visit is { Choice: "mine:descent" } reserved &&
                other.Trip is { Choice: "mine:descent" } floor && reserved.Area != null && reserved.Area == floor.Area &&
                reserved.Open >= floor.Open && reserved.Close <= floor.Close && reserved.Minutes == floor.Minutes &&
                Verified(lead) && SharedActions.Supported(other) && RouteFacts.Candidate(other);
        if (lead.Id == other.Id || other.Mine is not { } b || lead.Trip is not { } trip ||
            trip.Map != b.Visit.Map || trip.Choice != b.Visit.Choice ||
            trip.Minutes < b.Visit.Minutes || !Verified(other)) return false;
        // Only the planned stop can reserve a return journey. An attached
        // goal cannot add a second delivery or borrow a wider time window.
        if (b.NeedsReturn || trip.Close > b.Visit.Close) return false;
        if (trip.Choice == ForestHunt.Choice)
            return b.Combat != null && b.Forest != null && lead.Mine?.Forest == b.Forest && Verified(lead);
        if (trip.Choice == "mine:descent")
        {
            // Every counter must be possible at the actual start. Never
            // infer access from a match between two instruction strings.
            if (trip.Area is not { } area || area.First != area.Last ||
                !(b.Combat?.Overlaps(area.First, b.Depth) ?? b.Minerals?.Overlaps(area.First, b.Depth) ?? false))
                return false;
            return lead.Mine != null ? Verified(lead) : SharedActions.Supported(lead) &&
                RouteFacts.Candidate(lead) && trip.Open == b.Visit.Open && trip.Close == b.Visit.Close;
        }
        if (trip.Note != b.Visit.Note) return false;
        if (b.Combat != null || b.Minerals != null) return lead.Mine != null && Verified(lead);
        return lead.Mine is { IsCavern: true, Combat: null, Minerals: null } a && b.IsCavern &&
            a.Key != b.Key && a.Goal >= b.Goal && Verified(lead);
    }
}
