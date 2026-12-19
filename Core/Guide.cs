namespace StardewCompanion;

internal enum Subject
{
    Journal, Calendar, People, Bundles, Farm, Buildings, Storage, Items, Fishing, Shipping,
    Museum, Cooking, Crafting, Events, Unlocks, Skills, Achievements, Perfection, Secrets
}
internal enum State { Now, Today, Blocked, Check, Reference }
internal enum History { Unknown, Incomplete, Complete }
internal enum View { All, Outstanding, Missing, Review, Complete, Optional, Today, Here, New, Pinned, Now, Waiting, Check, Dismissed }

internal sealed record Page(string Id, Subject Subject, string Title, string Body, State State = State.Reference,
    History History = History.Unknown, string Place = "", string Source = "Game data",
    bool Hidden = false, string[]? Links = null, string Item = "", string Action = "", string Hint = "",
    int? Days = null, string[]? Steps = null, Requirement[]? Needs = null, int Options = 0,
    SeasonWindow? Seasonal = null, bool PriorCompletion = false, long Remaining = 0, int Yield = 1,
    Supply? Supply = null, int? Distance = null, bool GuideOnly = false, string[]? Relationships = null,
    string Uncertain = "", string Locked = "", bool RecipeAccess = true,
    string Pack = "", int? Current = null, int? Target = null, int? Weight = null, bool Catalogue = false,
    string CartFor = "", Trip? Trip = null)
{
    // Only inputs with a verified way to start gathering today. This is
    // independent of whether the final handoff is ready or its venue is open.
    public Requirement[]? GatherToday { get; init; }
    internal PlantStart? PlantingStart { get; init; }
    internal PlantStart[]? PlantingStarts { get; init; }
    internal CatchSeason? CatchSeason { get; init; }
    internal int? DueIn { get; init; }
    internal HarvestSpot? Harvest { get; init; }
    internal FieldHunt? Hunt { get; init; }
    internal SeedRun? Seeds { get; init; }
    internal MineRun? Mine { get; init; }
    internal GiftVisit? Gift { get; init; }
    internal HandoffSet? Handoffs { get; init; }
    internal int HandoffIndex { get; init; }
    internal CastSet? Casts { get; init; }
    internal int CastIndex { get; init; }
    internal string? RequiresEvent { get; init; }
    internal string[]? GoalSteps { get; init; }
    internal string? BundleRoom { get; init; }
    internal bool ClaireWindow { get; init; }
    internal bool FinalDonationHeld { get; init; }
    internal bool OptionalGoal { get; init; }
    internal bool Excluded { get; init; }
    internal int RouteValue { get; init; }
    internal int Counters => Handoffs?.Count(this) ?? 1;
    internal EntryBlocks? EntryBlocks { get; init; }
    internal int EntryStart(int minute) => EntryBlocks?.Next(minute) ?? minute;
    internal bool EntryAvailable(int clock) => RouteFacts.ValidClock(clock) &&
        EntryStart(RouteFacts.Minutes(clock)) == RouteFacts.Minutes(clock);
    internal int VolcanoSteps { get; init; }
    // Early Help Wanted previews have no itinerary yet. Acceptance reuses
    // the posting's key, so preserve the distinction before and after routing.
    public bool DailyOffer => Id.StartsWith("board:", StringComparison.Ordinal) &&
        (Trip?.Choice == "board:daily" || Title.StartsWith("Help wanted •", StringComparison.Ordinal));
    public bool Posting => DailyOffer || Subject == Subject.Journal &&
        (Trip?.Choice.StartsWith("board:", StringComparison.Ordinal) == true ||
        Id.StartsWith("order:", StringComparison.Ordinal) && Title.StartsWith("Board •", StringComparison.Ordinal));
    public bool Active => Locked == "" && Uncertain == "" && State is State.Now or State.Today;
    public string Label => History == History.Complete && !Active ? "Done" :
        Locked != "" ? "Locked" : Uncertain != "" ? "Check" : State switch
    {
        State.Now => "Now",
        State.Today => "Today",
        State.Blocked => "Waiting",
        State.Check => "Check",
        _ => History == History.Incomplete ? "Missing" : "Guide"
    };
    public bool Contains(string word) =>
        Title.Contains(word, StringComparison.OrdinalIgnoreCase) ||
        Body.Contains(word, StringComparison.OrdinalIgnoreCase) ||
        Place.Contains(word, StringComparison.OrdinalIgnoreCase) ||
        Source.Contains(word, StringComparison.OrdinalIgnoreCase) ||
        Subject.ToString().Contains(word, StringComparison.OrdinalIgnoreCase);
}

internal sealed class Preferences
{
    // A direct choice is required on every load, even with older preference files.
    internal bool SecretsEnabled { get; set; }
    public HashSet<string> Pins { get; set; } = new();
    public HashSet<string> Dismissed { get; set; } = new();
    public List<string> TaskIds { get; set; } = new();
    public HashSet<string> Snoozed { get; set; } = new();
    public HashSet<string> ShownChecks { get; set; } = new(StringComparer.Ordinal);
    public HashSet<string> HiddenSubjects { get; set; } = new();
    // Older farms had an empty mask even if nobody had used the cogwheel.
    public bool CategoriesConfigured { get; set; }
    public HashSet<string> FocusedPeople { get; set; } = new(StringComparer.Ordinal);
    public bool PanelVisible { get; set; } = true;
    public bool CartAlerts { get; set; } = true;
    public bool Walkthrough { get; set; }
    public bool WheelPaging { get; set; } = true;
    public int? PanelX { get; set; }
    public int? PanelY { get; set; }
    public int PanelRows { get; set; } = 4;
    public int ForecastDays { get; set; } = 7;
    public bool Collapsed { get; set; }
    internal bool Valid()
    {
        static bool ValidIds(IEnumerable<string>? ids) => ids != null && !ids.Any(string.IsNullOrWhiteSpace);
        return ValidIds(TaskIds) && ValidIds(Pins) && ValidIds(Dismissed) && ValidIds(Snoozed) &&
            ValidIds(ShownChecks) && ValidIds(HiddenSubjects) && ValidIds(FocusedPeople);
    }
    public void Pin(string id)
    {
        if (!Pins.Remove(id)) Pins.Add(id);
        Dismissed.Remove(id);
    }
    public void Dismiss(string id)
    {
        if (!Dismissed.Remove(id)) Dismissed.Add(id);
        Pins.Remove(id);
    }
}

internal sealed class Index
{
    // A followed goal can be concealed again before a branch closes. Keep
    // only the closed IDs so publication can stop following it privately.
    private readonly HashSet<string>? excluded;
    internal bool Excludes(string id) => excluded?.Contains(id) == true;
    private readonly HashSet<string>? gatedRooms;
    internal bool NeedsOpenRoom(string room) => gatedRooms?.Contains(room) == true;
    private readonly List<Page> panelSecrets = new();
    private bool visibleSpoilers;
    private static bool ConcealedGuild(Page page) => page.Hidden && page.Subject == Subject.Achievements &&
        page.Id.StartsWith("slay:", StringComparison.Ordinal);
    private Index? withSecrets, withoutSecrets, beforeTheater;
    private Dictionary<string, List<Page>>? backlinks;
    private readonly System.Globalization.CompareInfo culture = System.Globalization.CultureInfo.CurrentCulture.CompareInfo;
    private static int CompareTitle(Page a, Page b)
    {
        int title = string.Compare(a.Title, b.Title, StringComparison.CurrentCultureIgnoreCase);
        return title != 0 ? title : string.CompareOrdinal(a.Id, b.Id);
    }
    public readonly Dictionary<string, Page> Pages;
    public readonly Page[] Ordered;
    public readonly HashSet<string> New = new();
    public int DayOfMonth { get; }
    public string Here { get; }
    public Index(IEnumerable<Page> pages, bool reveal, Index? previous = null, Subject? only = null, bool visibilityChange = false,
        int dayOfMonth = 28, string here = "", Index? ordering = null)
    {
        DayOfMonth = dayOfMonth;
        Here = here;
        Pages = new(pages.TryGetNonEnumeratedCount(out int count) ? count : 0, StringComparer.Ordinal);
        foreach (var page in pages)
        {
            if (page.Excluded) (excluded ??= new(StringComparer.Ordinal)).Add(page.Id);
            // Keep only the gate for known repair rooms. Never copy hidden
            // titles, links or entries into the unrevealed index.
            if (page is { Subject: Subject.Bundles, Hidden: true, GuideOnly: true, History: History.Incomplete,
                    Place: "CommunityCenter", GoalSteps.Length: 1, BundleRoom: "Vault" or "Pantry" or "BoilerRoom",
                    Locked: "", Uncertain: "" } && page.GoalSteps[0] == "community:open" &&
                page.Id.StartsWith("bundle:", StringComparison.Ordinal))
                (gatedRooms ??= new(StringComparer.Ordinal)).Add(page.BundleRoom);
            if (page.Subject == Subject.Secrets || page.Hidden && page.RequiresEvent != null ||
                KiarraStory.Reference(page) || KiwiStory.Reference(page) || TownCeremony.Reference(page) || Cinema.Personal(page) ||
                page.Hidden && page.Subject == Subject.Events && page.Pack == "SVE" &&
                    (Emporium.Reference(page) || MorrisProjects.Reference(page) || Vineyard.Reference(page) || StarfruitStory.Reference(page) || ApplesStory.Reference(page) ||
                    VictorStory.Reference(page) || FirstYear.Reference(page) || ClaireStory.Reference(page) ||
                    page.Id == MorrisStory.ShopPage && page.GuideOnly && page.OptionalGoal ||
                    page.Id == "event:" + ExpandedFish.Beach && page.GoalSteps != null ||
                    page.Id is "event:69069247" or "event:1054932" && page.GuideOnly &&
                        page.State == State.Reference && page.Hint != "") ||
                ConcealedGuild(page) && page.Active && page.History == History.Incomplete && !page.GuideOnly &&
                (page.Mine?.Combat?.IsGuild == true || page.Id == Volcano.Flames) ||
                page.Hidden && !page.GuideOnly &&
                page.Subject is Subject.Events or Subject.Fishing or Subject.Journal && page.Action.Length > 0 &&
                (page.History == History.Incomplete || page.Subject == Subject.Events && page.History == History.Unknown))
                panelSecrets.Add(page);
            if ((!page.Hidden && page.Subject != Subject.Secrets) || reveal && (only == null || only == page.Subject))
            {
                visibleSpoilers |= page.Subject == Subject.Secrets || page.Hidden && page.Subject == Subject.Journal ||
                    ConcealedGuild(page) || Cinema.Personal(page);
                Pages[page.Id] = page;
            }
        }
        foreach (var (id, page) in Pages)
        {
            if (page.Links is { Length: > 0 } links && CleanLinks(id, links) is { } filtered)
                Pages[id] = page with { Links = filtered };
            if (page.Active && previous != null && (previous.New.Contains(id) ||
                !visibilityChange && (!previous.Pages.TryGetValue(id, out var old) || !old.Active))) New.Add(id);
        }
        Ordered = Sort(ordering ?? previous);
    }

    // Reuse ordering, never the previous page or its links. Re-sort only
    // additions and renamed rows, then merge them with the ordered survivors.
    private Page[] Sort(Index? prior)
    {
        if (prior == null || !prior.culture.Equals(culture) || Pages.Count < 64 ||
            prior.Ordered.Length > Pages.Count * 3)
        {
            var fresh = Pages.Values.ToArray();
            Array.Sort(fresh, CompareTitle);
            return fresh;
        }
        var result = new Page[Pages.Count];
        int kept = 0;
        foreach (var old in prior.Ordered)
            if (Pages.TryGetValue(old.Id, out var current) && old.Title == current.Title)
                result[kept++] = current;
        if (kept == result.Length) return result;
        if (kept < result.Length / 2)
        {
            Pages.Values.CopyTo(result, 0);
            Array.Sort(result, CompareTitle);
            return result;
        }
        var changed = new Page[result.Length - kept];
        int count = 0;
        foreach (var current in Pages.Values)
            if (!prior.Pages.TryGetValue(current.Id, out var old) || old.Title != current.Title)
                changed[count++] = current;
        Array.Sort(changed, CompareTitle);
        for (int i = result.Length - 1; count > 0; i--)
            result[i] = kept > 0 && CompareTitle(result[kept - 1], changed[count - 1]) > 0
                ? result[--kept] : changed[--count];
        return result;
    }

    // Most link lists are short, distinct and already visible. Reuse those arrays.
    // Never mutate a source page because a later reveal reuses the same snapshot.
    private string[]? CleanLinks(string id, string[] links)
    {
        if (links.Length <= 10)
        {
            int i = 0;
            for (; i < links.Length; i++)
                if (links[i] == id || !Pages.ContainsKey(links[i]) ||
                    Array.IndexOf(links, links[i], 0, i) >= 0) break;
            if (i == links.Length) return null;
            var kept = new string[links.Length];
            Array.Copy(links, kept, i);
            int count = i;
            for (i++; i < links.Length; i++)
                if (links[i] != id && Pages.ContainsKey(links[i]) && Array.IndexOf(kept, links[i], 0, count) < 0)
                    kept[count++] = links[i];
            if (count == 0) return Array.Empty<string>();
            Array.Resize(ref kept, count);
            return kept;
        }
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var valid = new List<string>();
        foreach (string link in links)
            if (link != id && Pages.ContainsKey(link) && seen.Add(link)) valid.Add(link);
        return valid.Count == links.Length ? null : valid.ToArray();
    }
    // Only merge explicitly selected secret tasks. Guide searches and unrelated
    // spoiler categories continue using the original, filtered index.
    internal Index ForTasks(bool secrets, bool protectClaire = false)
    {
        if (!visibleSpoilers && (!secrets || panelSecrets.Count == 0)) return this;
        // Keep the opt-in limit out of the ordinary guide and its cached
        // task view. Changing a filter can release it without a rescan.
        bool reserve = secrets && protectClaire && panelSecrets.Exists(p => p.ClaireWindow &&
            p.Id == ClaireStory.VisitPage && !p.Excluded && p.History != History.Complete);
        if (reserve && beforeTheater != null) return beforeTheater;
        if (!reserve && secrets && withSecrets != null) return withSecrets;
        if (!secrets && withoutSecrets != null) return withoutSecrets;
        var ordinary = Ordered.Where(p => p.Subject != Subject.Secrets && !(p.Hidden && p.Subject == Subject.Journal) &&
            !ConcealedGuild(p) && !Cinema.Personal(p));
        var rows = secrets ? ordinary.Concat(panelSecrets) : ordinary;
        var tasks = new Index(reserve ? rows.Select(TaskBoard.ReserveDonation) : rows, true, dayOfMonth: DayOfMonth, here: Here, ordering: this);
        if (reserve) beforeTheater = tasks;
        else if (secrets) withSecrets = tasks;
        else withoutSecrets = tasks;
        return tasks;
    }
    public IEnumerable<Page> Filter(Preferences prefs, View view, Subject? subject, string query, string here, bool includeDismissed = false)
    {
        query = query.Trim().TrimEnd('?');
        string ask = query.ToLowerInvariant();
        bool local = ask is "what can i do here" or "what can i do here today";
        bool today = ask is "what can i do today" or "what can i do here today";
        bool missing = ask is "what am i missing" or "what's missing";
        if (local || today || missing) query = "";
        var question = GuideQuestion.Parse(ask);
        if (question != null) query = question.Value.Term;
        HashSet<string>? gifts = null;
        if (question?.Kind == Question.Gifts)
        {
            // A hidden or dismissed item must never be usable as an oracle for someone's favorites.
            var candidates = Ordered.Where(item => item.Subject == Subject.Items && !prefs.Dismissed.Contains(item.Id) &&
                GuideQuestion.Matches(item.Title, query)).ToArray();
            var exact = candidates.Where(item => string.Equals(item.Title, query, StringComparison.OrdinalIgnoreCase)).ToArray();
            gifts = (exact.Length == 0 ? candidates : exact).Select(item => item.Id).ToHashSet();
            query = "";
        }
        string[] words = query.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        string?[] singular = new string?[words.Length];
        for (int i = 0; i < words.Length; i++)
            if (words[i].Length > 3 && words[i].EndsWith('s')) singular[i] = words[i][..^1];
        foreach (var p in Ordered)
        {
            if (subject != null && p.Subject != subject || (!includeDismissed || view == View.Dismissed) &&
                prefs.Dismissed.Contains(p.Id) != (view == View.Dismissed)) continue;
            if (question is { } q && !q.Allows(p, gifts)) continue;
            if (today && !p.Active || missing && p.History != History.Incomplete ||
                local && !IsHere(p, here)) continue;
            bool match = view switch
            {
                View.Today => p.Active,
                View.Here => IsHere(p, here),
                View.Now => p.Active && p.State == State.Now,
                View.Waiting => p.State == State.Blocked || p.Locked != "",
                View.New => New.Contains(p.Id),
                View.Pinned => prefs.Pins.Contains(p.Id),
                View.Outstanding => p.History != History.Complete,
                View.Review => p.History == History.Unknown,
                View.Missing => p.History == History.Incomplete,
                View.Complete => p.History == History.Complete,
                View.Optional => CompletionCatalogue.Goal(p) && CompletionCatalogue.Optional(p),
                View.Check => p.Locked == "" && (p.State == State.Check || p.Uncertain != ""),
                _ => true
            };
            if (!match) continue;
            bool fits = true;
            for (int i = 0; i < words.Length; i++)
                if (question is { Kind: not Question.Storage } ?
                    !p.Title.Contains(words[i], StringComparison.OrdinalIgnoreCase) &&
                    !(singular[i] is string term && p.Title.Contains(term, StringComparison.OrdinalIgnoreCase)) :
                    !p.Contains(words[i]) && !(singular[i] is string one && p.Contains(one)))
                { fits = false; break; }
            if (fits) yield return p;
        }
    }
    internal static bool IsHere(Page p, string here)
    {
        if (here.Length == 0) return false;
        var places = p.Place.AsSpan();
        int split;
        while ((split = places.IndexOf('|')) >= 0)
        {
            if (places[..split].Equals(here.AsSpan(), StringComparison.OrdinalIgnoreCase)) return true;
            places = places[(split + 1)..];
        }
        return places.Equals(here.AsSpan(), StringComparison.OrdinalIgnoreCase);
    }

    // Include pages pointing here (e.g. a journal request for an item) without
    // changing the direction of the prerequisite graph or indexing hidden nodes.
    public IEnumerable<Page> Neighbors(string id, Preferences prefs, bool includeDismissed = false)
    {
        if (!Pages.TryGetValue(id, out var page)) yield break;
        if (backlinks == null)
        {
            backlinks = new(StringComparer.Ordinal);
            foreach (var entry in Ordered)
            {
                if (entry.Links == null) continue;
                foreach (string key in entry.Links)
                {
                    if (!backlinks.TryGetValue(key, out var from)) backlinks[key] = from = new();
                    from.Add(entry);
                }
            }
        }
        var neighbors = new List<Page>();
        if (backlinks.TryGetValue(id, out var inbound)) neighbors.AddRange(inbound);
        if (page.Links is { Length: > 0 })
        {
            foreach (string key in page.Links)
                if (Pages.TryGetValue(key, out var target) && target.Links?.Contains(id) != true)
                    neighbors.Add(target);
            neighbors.Sort(CompareTitle);
        }
        foreach (var other in neighbors)
            if (includeDismissed || !prefs.Dismissed.Contains(other.Id)) yield return other;
    }
}

internal static class Rules
{
    public static bool Board(string type, Func<string, bool> seen, bool qi, long daysPlayed) => type switch
    {
        "" => daysPlayed >= 58,
        "RSVTownSO" => seen("75160207"),
        "RSVNinjaSO" => seen("75160264"),
        "Qi" => qi,
        _ => false
    };
    public static State Window(int time, int open, int close, bool? access = true) =>
        time >= close || access == false ? State.Blocked : access == null ? State.Check :
        time < open ? State.Today : State.Now;
    public static string Time(int t) => $"{(t / 100 % 12) switch { 0 => 12, var h => h }}:{t % 100:00} {(t % 2400 >= 1200 ? "pm" : "am")}";
    public static string Quality(int q) => q switch { 1 => "silver", 2 => "gold", 4 => "iridium", _ => "normal" };
    public static string ObjectId(string id) => id.StartsWith('(') || id.StartsWith('-') ? id : "(O)" + id;

    public static (State State, string Action) Delivery(int need, int bag, int? stored, string where, State window)
    {
        if (window == State.Blocked) return (State.Blocked, "Closed or inaccessible. Check the next opening.");
        int missing = need - bag;
        if (missing > 0)
        {
            if (stored == null) return (State.Check, $"Carry {missing} more. Storage coverage is incomplete.");
            if (missing > stored) return (State.Blocked, $"Find {missing - stored} more beyond known stock.");
            return (window == State.Check ? State.Check : State.Now, $"Retrieve {missing} from {where}." +
                (window == State.Check ? " Confirm destination access." : ""));
        }
        return (window, window == State.Now ? "Deliver now." : window == State.Today ?
            "Ready to deliver when the destination opens." : "You have enough. Check destination access and hours.");
    }
}
