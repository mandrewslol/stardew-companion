namespace StardewCompanion;

// Ridgeside 2.5.17. The cliff opens ordinary friendship for this farmer.
// The Ninja House event itself only measures points and time.
internal static class KiwiStory
{
    internal const string Intro = "75160188", Two = "75160177", Four = "75160178",
        Six = "75160179", Eight = "75160180";
    internal const string SocialGate = "PLAYER_HAS_SEEN_EVENT Current " + Intro;
    internal const string Changed = "Confirm Kiwi's current entrance conditions.";
    internal const string Scroll = "The farm joined Joja before a personal scroll reading could be confirmed. " +
        "This path may be unavailable. Check for a Wizard invitation or a different introduction.";
    internal readonly record struct Progress(int? Points, bool? Social, bool Standard, bool Closed, bool HostReady);
    internal sealed record Scene(string Map, string Key, string Title, int Need, string? Prior, string Tip);
    private static readonly Dictionary<string, Scene> Visits = new(StringComparer.Ordinal)
    {
        [Intro] = new(RidgeCalendar.Cliff, Intro + "/e 112", "Meet Kiwi", 0, "112",
            "After your own visit to learn the Wizard's forest magic, ride the cable car to the Ridgeside cliff."),
        [Two] = new(DaiaOrder.Map, Two + "/f Kiwi 500/t 800 1100", "Kiwi • two hearts", 500, null,
            "Enter the Ninja House on the Ridge between 8 and 11 am at two hearts."),
        [Four] = new("BusStop", Four + "/f Kiwi 1000/e " + Two + "/w sunny", "Kiwi • four hearts", 1000, Two,
            "After the Ninja House visit, enter the Bus Stop on a dry day at four hearts."),
        [Six] = new("Town", Six + "/f Kiwi 1500/t 2000 2400/e " + Four + "/w sunny", "Kiwi • six hearts", 1500, Four,
            "After the Bus Stop visit, enter town on a dry night from 8 pm through midnight at six hearts. Either reply works."),
        [Eight] = new("WizardHouse", Eight + "/f Kiwi 2000/e " + Six, "Kiwi • eight hearts", 2000, Six,
            "After the town visit, enter the Wizard's Tower at eight hearts. Aim for 6 am through 10:50 pm.")
    };
    internal static readonly string[] Personal = Visits.Keys.ToArray();
    internal static Scene? Find(string id) => Visits.GetValueOrDefault(id);
    internal static bool Reference(Page page) => page is { Hidden: true, GuideOnly: true, Pack: "RSV", Subject: Subject.Events }
        && page.Id.StartsWith("event:", StringComparison.Ordinal) && Find(page.Id[6..]) != null;

    internal static bool Confirmed(string id, string map, int count, bool unparsed, string[]? keys)
    {
        if (count != 1 || unparsed) return false;
        if (id == "112") return map == "WizardHouse" && JournalEntry.Unique(keys, id, JournalEntry.WizardKey) >= 0;
        if (id == NinjaHouse.Reopen)
            return map == DaiaOrder.Ridge && JournalEntry.Unique(keys, id,
                NinjaHouse.Reopen + "/H/t 2000 2600/w sunny/n " + DaiaOrder.End) >= 0;
        return Find(id) is { } scene && scene.Map == map && JournalEntry.Unique(keys, id, scene.Key) >= 0;
    }

    internal static Route Verify(Route best, bool confirmed, bool access) => confirmed && access
        ? best : EventEntry.Check(best with { Safe = false, HasProgressGate = false, RequiredScene = null },
            confirmed ? "Confirm access to this entrance." : Changed);

    // Follow only an actual journal or checklist entry. The development
    // ceremony never advances the personal scroll reading.
    internal static string? WizardStep(CommunityBranch branch, string? step) => step switch
    {
        CommunityProgress.PersonalWizard when branch != CommunityBranch.Open => step,
        "community:next" or "community:Store" when branch == CommunityBranch.Open => step,
        _ => null
    };

    // Only the cliff introduction grants social access. Later visits and
    // shop rewards are independent of the Great Friends score.
    internal static string[]? Friendship(Progress? read, int required, Page? intro) =>
        read is { Standard: true, Social: false } p && (p.Points ?? 0) < required &&
        intro is { Id: "event:" + Intro, Hidden: true, Pack: "RSV", Subject: Subject.Events,
            OptionalGoal: false, History: not History.Complete, Excluded: false } ? new[] { intro.Id } : null;

    internal static Page Guide(Page page, string id, Progress? read, Func<string, bool> confirmed,
        Func<string, bool> seen, bool missed, string? wizard, string? reopen)
    {
        if (page is not { Hidden: true, Subject: Subject.Events, Pack: "RSV", Excluded: false } ||
            page.Id != "event:" + id || Find(id) is not { } scene) return page;
        bool recorded = page.History == History.Complete || seen(id);
        page = page with { Relationships = id == Intro ? null : new[] { "Kiwi" }, GoalSteps = null };
        if (read is not { } p || !confirmed(id))
            return recorded ? page : page with { RequiresEvent = null, Hint = Changed, GuideOnly = true, History = History.Unknown };

        string tip = recorded ? "" : scene.Tip;
        string? next = null;
        bool lost = false;
        if (!recorded)
        {
            bool shortOfPoints = scene.Need > 0 && (p.Points ?? 0) < scene.Need;
            bool needIntro = shortOfPoints && p.Points is not < 0 && p.Standard && p.Social == false && !seen(Intro);
            lost = missed && confirmed("112") && confirmed(Intro) && !seen("112") &&
                (id == Intro || needIntro);
            if (lost) tip = Scroll;
            else if (id == Intro && !seen("112"))
            {
                if (confirmed("112"))
                {
                    next = wizard;
                    tip = "Follow your Wizard invitation if available. " + tip;
                }
                else tip = "Check how to learn forest magic on this farm.";
            }
            else if (scene.Prior != null && !seen(scene.Prior))
            {
                if (confirmed(scene.Prior)) next = "event:" + scene.Prior;
                else tip = Changed;
            }
            else if (needIntro && confirmed(Intro))
            {
                next = "event:" + Intro;
                tip = "Meet Kiwi on the cliff to unlock friendship. " + tip;
            }
            else if (shortOfPoints)
            {
                if (p.Social == true && p.Points is not < 0) next = "person:Kiwi";
                else tip = "Check whether your farmer can socialize with Kiwi. " + tip;
            }
            else if (id == Two && p.Closed)
            {
                if (p.HostReady && confirmed(NinjaHouse.Reopen)) next = reopen;
                tip = next != null ? "Reopen the Ninja House by entering the Ridge on a dry night from 8 pm. " + tip :
                    "Wait for the host's Ridge visit and check that the Ninja House door has reopened.";
                page = page with { State = State.Check, GuideOnly = true, Trip = null, Uncertain = tip, Locked = "" };
            }
            // The generic friendship explanation suggests gifts even when
            // social access is still closed. Keep the real point threshold.
            if (lost || shortOfPoints && p.Social != true)
                page = page with { State = State.Blocked, GuideOnly = true, Action = "", Steps = null,
                    Locked = "", Uncertain = "", Trip = null, RequiresEvent = null,
                    Body = (scene.Need > 0 ? $"Friendship target • {scene.Need:N0} points\n" : "") + "Event ID • " + id };
        }
        if (id == Eight && !lost)
            tip = (tip + " The optional knife trade at the Mystic Falls of Sacrifice needs this visit, 2,500 current points and 50 Spiritual Essence.").Trim();
        var links = page.Links ?? Array.Empty<string>();
        return page with
        {
            Body = tip.Length == 0 ? page.Body : tip + "\n\n" + page.Body,
            Links = next == null || links.Contains(next) ? links : links.Append(next).ToArray(),
            OptionalGoal = page.OptionalGoal || lost, GoalSteps = next == null ? null : new[] { next },
            RequiresEvent = next != null && page.RequiresEvent == next ? next : null,
            Hint = !recorded && page.GuideOnly && page.Locked == "" && page.Uncertain == "" ? tip : page.Hint,
            Action = recorded || page.GuideOnly ? page.Action : scene.Title,
            Steps = recorded || page.GuideOnly ? page.Steps : (page.Steps ?? Array.Empty<string>()).Prepend(tip).ToArray()
        };
    }
}
