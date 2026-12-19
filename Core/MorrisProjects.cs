namespace StardewCompanion;

// The order hook checks all farmers. Its reward and the two visits in
// the election key belong to the farmer who is trying to start the event.
internal sealed record MorrisProjects(bool Host, bool ProjectsDone, bool Theater, bool Funded,
    int? Points, bool SocialClosed, bool Built, bool RewardPending, bool Started, bool Updated,
    bool Completed, bool Verified, bool TeamActive, string? Attempt)
{
    internal const string Desk = CommunityProgress.DeskScene, Election = "6665291", News = "6666291";
    internal const string Request = "order-guide:" + Townhouse.Order;
    private const string Person = "person:MorrisTod";
    private const string HostOnly = "Only the host can start this Farm visit.";
    private const string Reward = "Wait for your personal townhouse reward. It is recorded silently. Check the Farm visit again after the next update.";
    private const string CheckOrder = "Check the Iron Bar request in your journal. The order or its counters could not be confirmed.";
    private const string Team = "The team has the Iron Bar request. Check your participation in the journal before delivering anything.";
    private const string WaitOrder = "A farmer already started the request. Check the journal after the scene ends or the next day.";

    internal static bool Known(string id) => id is Desk or Election or News or Townhouse.Offer or Townhouse.Start or Townhouse.Update;
    internal static bool Matches(string id, string map, string key) => id switch
    {
        Desk => map == "Town" && key == Desk + "/J/w sunny/t 1000 1800/f MorrisTod 2000",
        Election => map == "Farm" && key == Election + "/f MorrisTod 2500/e 6665290/e 6663408/y 2/w sunny/H",
        News => map == "Farm" && key == News + "/w sunny/t 600 800/k 6665291",
        _ => Known(id) && key.StartsWith(id + "/", StringComparison.Ordinal) && Townhouse.Matches(map, key)
    };

    // Check the effective key after it has taken its place in the entry
    // queue. A changed or stale entry can still block another scene.
    internal static Route Arrival(Route row, EventFacts facts, string id, string key, bool installed,
        CommunityBranch branch, string origin, TravelAccess access)
    {
        if (!installed || !Matches(id, row.Map, key)) return Emporium.Unverified(row);
        if (id == Election) return Emporium.Arrival(row, facts, id, key, true, branch, origin, access);
        row = row with { Safe = false };
        Route Hold(string reason) => EventEntry.Check(row with { HasProgressGate = false, RequiredScene = null }, reason);
        if (id == Townhouse.Start && facts.JojaClose is not (2000 or 2200))
            return Hold("Confirm the JojaMart entrance.");
        if (id is Desk or News && branch != CommunityBranch.Joja)
            return Hold("Confirm the farm's Joja membership first.");
        if (id == Desk && facts.Seen("191393"))
            return Hold("The Community Center celebration closes this visit.");
        if (id == News)
        {
            if (!facts.Seen(Desk)) return Hold("See Morris's eight-heart visit in Town first.");
            if (facts.Seen(Election)) return Hold("This morning announcement has passed.");
            row = row with { HasProgressGate = true };
        }
        return EventEntry.Window(row, origin, facts.Time, access);
    }

    internal static bool Reference(Page page) => page is { GuideOnly: true, Hidden: true, Subject: Subject.Events,
        Pack: "SVE", Excluded: false, OptionalGoal: true, Hint.Length: > 0 } &&
        page.Id.StartsWith("event:", StringComparison.Ordinal) && Known(page.Id[6..]);

    internal static bool Counter(string? target, string? tag, string? item, int current, int maximum) =>
        target == "MorrisTod" && tag == "item_iron_bar" && item == "(O)335" && maximum == 60 && current is >= 0 and <= 60;

    // Personal completion can outlive a missing team record. Neither an
    // earlier scene nor the data file's RequiredTags proves an active order.
    private (string? Step, string Advice) Delivery(bool offered)
    {
        if (Built) return (null, "Your reward is recorded. Enter the Farm when the construction update is available.");
        if (RewardPending || Completed || Updated) return (null, Reward);
        if (!Verified) return (null, CheckOrder);
        if (TeamActive)
        {
            if (Attempt == null) return (null, Team);
            return OrderSelection.AttemptKey(Attempt) == Townhouse.Order
                ? (Attempt, "Deliver only the Iron Bars still needed by the active request. Check the journal for credit.")
                : (null, CheckOrder);
        }
        if (Started) return (null, WaitOrder);
        if (!Host && !offered) return (null, "Wait for the host to start the Iron Bar request at JojaMart.");
        return ("event:" + Townhouse.Start, "After Morris shares his plans on the Farm, enter JojaMart to start the Iron Bar request.");
    }

    internal Page Guide(Page page, CommunityBranch branch, Func<string, bool> seen,
        IReadOnlyDictionary<string, History> repairs, HashSet<string>? changed = null)
    {
        if (page is not { Pack: "SVE", Hidden: true, Excluded: false } || page.History == History.Complete) return page;
        bool order = page is { Id: Request, Subject: Subject.Journal, GuideOnly: true };
        if (!order && (page.Subject != Subject.Events || !page.Id.StartsWith("event:", StringComparison.Ordinal) ||
            !Known(page.Id[6..]) || seen(page.Id[6..]))) return page;
        page = page with { RequiresEvent = null, GoalSteps = null, OptionalGoal = true };
        if (branch != CommunityBranch.Joja || changed?.Contains(page.Id) == true) return page;
        var steps = new List<string>();
        void Add(string step)
        {
            if (changed?.Contains(step) != true && !steps.Contains(step)) steps.Add(step);
        }
        void Projects()
        {
            if (ProjectsDone || seen("502261")) return;
            foreach (var (flag, state) in repairs)
                if (state == History.Incomplete) Add("project:" + flag);
        }
        void Cinema()
        {
            if (Theater || Funded) return;
            if (!ProjectsDone) Projects();
            else if (!seen("502261")) Add("community:JojaCelebration");
            else Add("project:theater");
        }

        string id = order ? Request : page.Id[6..];
        int hearts = id switch { Desk => 8, Election => 10, Townhouse.Offer => 5, _ => 0 };
        string tip;
        if (!Host && id is Election or Townhouse.Offer) tip = HostOnly;
        else
        {
            if (hearts > 0 && !SocialClosed && Points is int points && points < hearts * 250) Add(Person);
            switch (id)
            {
                case Desk:
                    Projects();
                    tip = "Finish the Joja projects and reach eight hearts with Morris. Enter Town on a dry day from 10 am through 6 pm. Either reply works.";
                    break;
                case News:
                    if (!seen(Election) && !seen(Desk)) Add("event:" + Desk);
                    tip = "This morning visit is optional. It does not unlock the theater or the election.";
                    break;
                case Election:
                    if (!seen(Desk)) Add("event:" + Desk);
                    Cinema();
                    if (!seen(Townhouse.Update)) Add("event:" + Townhouse.Update);
                    tip = "From year two, enter the Farm as host on a dry day with ten hearts with Morris. You need your own Town visit, the Joja theater and your own townhouse update.";
                    break;
                case Townhouse.Offer:
                    Cinema();
                    tip = Townhouse.Advice(id);
                    break;
                case Townhouse.Start:
                    if (Host && !seen(Townhouse.Offer)) Add("event:" + Townhouse.Offer);
                    tip = !Host && !seen(Townhouse.Offer) ? "The earlier Farm visit must be in your own history." : Townhouse.Advice(id);
                    break;
                default:
                    var (step, advice) = Delivery(seen(Townhouse.Offer));
                    if (step != null && (!order || step == "event:" + Townhouse.Start)) Add(step);
                    tip = advice;
                    break;
            }
            if (id is Election or Townhouse.Offer && !Theater && Funded)
                tip = "The theater is already funded. Wait for your Joja theater record. " + tip;
        }
        return page with
        {
            Body = page.Body.Contains(tip, StringComparison.Ordinal) ? page.Body : tip + "\n\n" + page.Body,
            Hint = page.GuideOnly ? tip : page.Hint,
            GoalSteps = steps.Count == 0 ? null : steps.ToArray(),
            Links = steps.Concat(page.Links ?? Array.Empty<string>()).Distinct().ToArray(),
            Relationships = hearts > 0 ? new[] { "MorrisTod" } : page.Relationships
        };
    }
}
