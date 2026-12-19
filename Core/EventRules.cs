using System.Text;

namespace StardewCompanion;

internal sealed record EventFacts(int Year, string Season, int Day, int Time, uint Played, uint Earned, int? Money,
    bool Host, string? Spouse, Func<string, bool> Seen, Func<string, bool> Mail, Func<string, int?> Points,
    Func<string, int> Carried, Func<string, string> ItemName, Func<string, int> Shipped, Func<string, bool> HostMail,
    bool CenterDone)
{
    public int? FreeSlots { get; init; }
    public int? MineTrips { get; init; }
    public int? HouseLevel { get; init; }
    public int? Walnuts { get; init; }
    public bool? Joja { get; init; }
    public int? MostKills { get; init; }
    public bool? Male { get; init; }
    public bool? TroutDerby { get; init; }
    public bool? SquidFest { get; init; }
    public int? BaseFishing { get; init; }
    public string? PetChoice { get; init; }
    public Func<bool?>? HasPet { get; init; }
    public Func<bool?>? DoubleBed { get; init; }
    public Func<string,bool?>? Visible { get; init; }
    internal Cinema? Admission { get; init; }
    internal bool? IslandSun { get; init; }
    internal bool AtReef { get; init; }
    public bool? Festival { get; init; }
    public Func<string, bool>? Dating { get; init; }
    public Func<string, bool>? Answered { get; init; }
    public Func<string, bool>? Dialogue { get; init; }
    public Func<int, bool>? Note { get; init; }
    public Func<string, string, bool?>? Present { get; init; }
    public Func<string, string>? StockSummary { get; init; }
    public Func<string, string?>? EventLabel { get; init; }
    public Func<string, int, bool>? FestivalOn { get; init; }
    public Func<string, bool>? ActiveQuest { get; init; }
    public Func<string, bool>? AnyMail { get; init; }
    public Func<string, bool>? AnySeen { get; init; }
    public bool AtPondwood { get; init; }
    public bool? WednesdayShopping { get; init; }
    internal int JojaClose { get; init; } = 2200;
    internal bool EveningJellies { get; init; }
    internal bool MorrisSocialClosed { get; init; }
    public string? HotelGuest { get; init; }
}
internal sealed record Route(string Map, State State, string Description, string[] Links, string? Person, bool Safe)
{
    internal bool? RequiresHost { get; init; }
    internal string? RequiredScene { get; init; }
    internal RidgeLanding? Landing { get; init; }
    internal EntryBlocks? EntryBlocks { get; init; }
    internal bool ReserveSlot { get; init; }
    internal bool YearOne { get; init; }
    internal bool MorrisShop { get; init; }
    public int Opens { get; init; } = 600;
    public int Closes { get; init; } = 2600;
    public bool RequiresPresence { get; init; }
    public string Locked { get; init; } = "";
    public string Uncertain { get; init; } = "";
    public string Task { get; init; } = "";
    public string Window { get; init; } = "";
    public int? Days { get; init; }
    public int SeasonMask { get; init; } = 15;
    public bool HasProgressGate { get; init; }
    internal FarmOrder? FarmVisit { get; init; }
    public bool WaitingForDate { get; init; }
    public bool RequiresFestival { get; init; }
    public string[]? Relationships { get; init; }
}

internal static class EventRules
{
    // GameLocation.IsValidLocationEvent rejects bare branch labels. Its script parser
    // expands tokens, so only apply the key check and never call it on game scripts.
    public static bool IsEntryKey(string key)
    {
        if (string.IsNullOrEmpty(key) || key.Length > StoryCache.MaxKey) return false;
        int slash = key.IndexOf('/');
        var id = (slash < 0 ? key.AsSpan() : key.AsSpan(0, slash)).Trim();
        return id.Length is > 0 and <= 512 && !id.SequenceEqual("-1") && (slash >= 0 || int.TryParse(id, out _));
    }

    private static readonly string[] Week = { "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday" };
    private static readonly string[] Seasons = { "spring", "summer", "fall", "winter" };
    public static int? DaysUntil(int season, int day, int targetSeason, int targetDay)
    {
        if (day is < 1 or > 28 || season is < 0 or > 3 || targetDay is < 1 or > 28 || targetSeason is < 0 or > 3) return null;
        int days = (28 * (targetSeason - season) + targetDay - day + 112) % 112;
        return days <= 7 || targetSeason == season && targetDay >= day ? days : null;
    }

    // Annual calendar dates can outlive the short forecast when tracked. A missed
    // entry window is not an invitation to return later on the same day.
    public static SeasonWindow? CalendarWindow(int season, int day, int targetSeason, int targetDay,
        bool closed = false, bool preview = true)
    {
        if (season is < 0 or > 3 || day is < 1 or > 28 || targetSeason is < 0 or > 3 || targetDay is < 1 or > 28)
            return null;
        int wait = (28 * (targetSeason - season) + targetDay - day + 112) % 112;
        if (wait == 0 && !closed) return null;
        var window = SeasonWindow.Dated(season, day, wait == 0 ? 112 : wait);
        return window == null ? null : window with { Preview = preview };
    }

    // Candidate dates and pairing verified against the installed 1.6.15 bookseller
    // calendar. The caller supplies an isolated calendar draw, never gameplay RNG.
    private static readonly int[][] BookDates =
    {
        new[] { 11, 12, 21, 22, 25 },
        new[] { 9, 12, 18, 25, 27 },
        new[] { 4, 7, 8, 9, 12, 19, 22, 25 },
        new[] { 5, 11, 12, 19, 22, 24 }
    };
    public static int[] BookDays(int season, Func<int, int> draw)
    {
        var days = BookDates[season];
        int i = draw(days.Length);
        int a = days[i], b = days[(i + days.Length / 2) % days.Length];
        return new[] { Math.Min(a, b), Math.Max(a, b) };
    }

    public static SeasonWindow? Seasonal(IEnumerable<Route> routes, Route best, int season, int day)
    {
        if (best.State is State.Now or State.Today) return null;
        if (SeasonWindow.Dated(season, day, best.Days) is { } exact) return exact;
        // A single alternative available in this season is enough. A season
        // alone never predicts weather, entry permissions or other story gates.
        int mask = 0;
        foreach (var route in routes) mask |= route.SeasonMask;
        return SeasonWindow.FromMask(mask, season, day, preview: false);
    }

    public static string ActivePlaces(IEnumerable<Route> variants, Func<string, bool> visited)
    {
        if (variants is IReadOnlyList<Route> { Count: 1 } list)
            return list[0].State is State.Now or State.Today && visited(list[0].Map) ? list[0].Map : "";
        return string.Join("|", variants.Where(r => r.State is State.Now or State.Today && visited(r.Map))
            .Select(r => r.Map).Distinct());
    }

    private static int SeasonIndex(string name)
    {
        for (int i = 0; i < Seasons.Length; i++)
            if (Seasons[i].Equals(name, StringComparison.OrdinalIgnoreCase)) return i;
        return -1;
    }

    // Parse each day once for the current check and all seven forecast days.
    // Ignore out-of-range numbers before shifting to avoid wrapping onto valid days.
    private static bool TryDays(string[] names, bool weekday, out int mask)
    {
        mask = 0;
        foreach (string name in names)
        {
            if (weekday)
            {
                int i = 0;
                for (; i < Week.Length; i++)
                    if (name.Equals(Week[i], StringComparison.OrdinalIgnoreCase) ||
                        name.AsSpan().Equals(Week[i].AsSpan(0, 3), StringComparison.OrdinalIgnoreCase)) break;
                if (i == Week.Length) return false;
                mask |= 1 << i;
            }
            else
            {
                if (!int.TryParse(name, out int day)) return false;
                if (day is >= 1 and <= 28) mask |= 1 << day;
            }
        }
        return names.Length > 0;
    }

    // Most routes have at most a few links and one focus character. Keep
    // first-occurrence order without a hash set for the common case.
    private static string[] Unique(List<string> values)
    {
        if (values.Count > 8) return values.Distinct().ToArray();
        int count = 0;
        for (int i = 0; i < values.Count; i++)
            if (values.IndexOf(values[i], 0, count) < 0) values[count++] = values[i];
        if (count < values.Count) values.RemoveRange(count, values.Count - count);
        return values.ToArray();
    }

    internal static void AddMissingSteps(string description, List<string> steps)
    {
        var text = description.AsSpan();
        int remaining = 3;
        while (remaining > 0 && !text.IsEmpty)
        {
            int end = text.IndexOf('\n');
            var line = end < 0 ? text : text[..end];
            if (line.StartsWith("Check   ", StringComparison.CurrentCulture) ||
                line.StartsWith("Needed   ", StringComparison.CurrentCulture))
            {
                steps.Add(line.ToString());
                remaining--;
            }
            if (end < 0) break;
            text = text[(end + 1)..];
        }
    }

    public static Route Best(IEnumerable<Route> variants, Func<string, bool> visited, int season = -1)
    {
        Route Accessible(Route r) => visited(r.Map) ? r : r.State is State.Now or State.Today
            ? EventEntry.Check(r, "Entry to this location is unconfirmed.") : r.Days == null ? r : r with { Days = null };
        if (variants is IReadOnlyList<Route> { Count: 1 } list) return Accessible(list[0]);
        (int, int, bool, bool, bool) Rank(Route r) =>
            (r.State switch { State.Now => 0, State.Today => 1, _ when r.Days > 0 => 2, State.Check => 3, _ => 4 },
             r.Days ?? int.MaxValue, r.Uncertain.Length == 0, r.Locked.Length > 0,
             season >= 0 && (r.SeasonMask & (1 << season)) == 0);
        Route? best = null;
        foreach (var variant in variants)
        {
            var route = Accessible(variant);
            if (best == null || Rank(route).CompareTo(Rank(best)) < 0) best = route;
        }
        return best ?? throw new InvalidOperationException("No event routes.");
    }

    public static bool Grove(Func<string, bool> seen, Func<string, bool> mail) =>
        mail("galaxySword") && seen("7502582") && seen("8050109") && seen("6951319");

    // Only classify the current entry variants. The event body, broadcasts
    // and a different farmer's history cannot establish personal completion.
    internal static bool? HostOnlyForGuest(bool host, IReadOnlyList<Route> variants, bool partial)
    {
        if (host) return false;
        if (partial || variants.Count == 0) return null;
        bool? required = true;
        for (int i = 0; i < variants.Count; i++) required &= variants[i].RequiresHost;
        return required;
    }

    // Keep the guide's complete conditions and possible next dates separate from
    // the much narrower set of trips worth proactively suggesting.
    public static bool Suggest(EventFacts facts, string id, Route route, bool visited,
        bool sve, bool rsv, bool age)
    {
        if (!visited || !facts.Host && route.RequiresHost == true || facts.Seen(id) ||
            route.Task != "" || route.Locked != "" || route.Uncertain != "" ||
            route.State is State.Reference or State.Check)
            return false;
        if (route.State == State.Blocked && (!route.WaitingForDate || route.Days is not (>= 1 and <= 7)))
            return false;
        if (!route.RequiresFestival)
        {
            if (route.Days is > 0)
            {
                int season = Array.IndexOf(Seasons, facts.Season);
                int offset = facts.Day - 1 + route.Days.Value;
                if (season < 0 || facts.FestivalOn?.Invoke(Seasons[(season + offset / 28) % 4], offset % 28 + 1) != false)
                    return false;
            }
            else if (facts.Festival != false && !(facts.EveningJellies && facts.Season == "summer" && facts.Day == 28 &&
                (route.YearOne && facts.Year == 1 && FirstYear.Daytime(id) || route.MorrisShop && id == MorrisStory.Shop)))
                return false;
        }

        // The Community Center and development guide owns these specific steps.
        if (id is "611439" or "112" or "191393" or "502261") return false;
        // Even if another patch adds a conventional gate to a silent or
        // repeatable key, only its own handler can establish a real task.
        if (StorySources.Events.TryGetValue(id, out var source) && source.Script) return false;
        if (FarmOrder.Scene(id)) return sve && route.FarmVisit != null && route.HasProgressGate;

        // Content Patcher When clauses live outside the key. Recheck selected
        // installed pack gates even if the corresponding asset is still cached.
        if (sve && id == "908070")
            return Grove(facts.Seen, facts.Mail) && route.Map == (facts.Spouse == "Wizard" ? "FarmHouse" : "Farm");
        if (age)
        {
            switch (id)
            {
                case "9280002": return facts.ActiveQuest?.Invoke("9280002") == true;
                case "9280006": return facts.ActiveQuest?.Invoke("9280005") == true && facts.Carried("supert_SlimeGem") > 0;
                // The wing can accept a Soul before the farm issues the
                // journal request. Prefer the farm first so its one-time
                // decision remains available to close the request.
                case "9280007": return facts.Seen("9280006") && !facts.Seen("9280008") && route.Map == "Farm";
                case "9280008": return facts.ActiveQuest?.Invoke("9280006") == false &&
                    facts.Seen("9280006") && facts.Seen("9280007") && facts.Carried("supert_SlimeSoul") > 0;
                case "9280009": case "9280010": return facts.Seen("9280008") && route.HasProgressGate;
                case "9280018": return facts.ActiveQuest?.Invoke("92800091") == true;
                case "9280021": return facts.ActiveQuest?.Invoke("928000151") == true && facts.Seen("9280020");
                case "8280021": return facts.ActiveQuest?.Invoke("8280021") == true;
            }
        }
        // Bare keys and anonymous time-only hooks may be scripted transitions.
        // These introductions have known entry locations in the installed packs.
        return route.HasProgressGate || sve && id == "6951319" && route.Map == "Caldera" ||
            rsv && (id == "75160186" && facts.Host || id == "75160187" && route.Map == "Custom_Ridgeside_RidgeForest");
    }

    // Parse a small allowlist. Never run a precondition or read a script body.
    public static Route? Read(EventFacts facts, string map, string[] conditions, bool? rain) =>
        ReadParsed(facts, map, StoryCache.Tokenize(conditions), rain);

    public static Route? ReadParsed(EventFacts facts, string map, StoryCache.Clause[] conditions, bool? rain)
    {
        if (conditions == null || conditions.Length > StoryCache.MaxClauses) return null;
        var details = new StringBuilder(96);
        var links = new List<string>();
        string? requiredScene = null;
        bool otherBlock = false;
        bool? result = true;
        bool ordinary = true;
        bool hostOnly = false, guestOnly = false, unknown = false;
        bool progressGate = false, waitingForDate = false, requiresFestival = false, requiresPresence = false;
        int earliest = 600, latest = 2600;
        string task = "";
        // Dates in the next seven mornings which still satisfy all known gates.
        // Weather, character movement and other variable checks aren't forecast.
        int seasonIndex = SeasonIndex(facts.Season);
        int seasonMask = 15;
        int future = seasonIndex >= 0 ? 0x7f : 0;
        string? person = null;
        List<string>? relationships = null;
        foreach (var clause in conditions)
        {
            string cmd = clause.Command;
            if (string.IsNullOrEmpty(cmd) || clause.Arguments is not { Length: <= StoryCache.MaxArgs }) return null;
            if (cmd == "x" || cmd.Equals("SendMail", StringComparison.OrdinalIgnoreCase)) return null;
            var rest = clause.Arguments;
            string arg = rest.Length > 0 ? rest[0] : "";
            bool negate = clause.Negated;
            int dateValue = 0;
            bool? ok = null;
            bool later = false;
            bool missingScene = false;
            string line = "Additional event condition needs verification.";
            if (negate || cmd is not ("f" or "Friendship" or "t" or "Time" or "w" or "Weather" or
                "Season" or "NotSeason" or "z" or "d" or "DayOfWeek" or "NotDayOfWeek" or "y" or "Year")) ordinary = false;
            switch (cmd)
            {
                case "g": case "Gender":
                    if (rest.Length!=1 || arg is not ("male" or "female")) break;
                    ok=facts.Male.HasValue ? facts.Male.Value==(arg=="male") : null;
                    line="Farmer variant • "+arg+".";
                    break;
                case "G": case "GameStateQuery": case "gameStateQuery":
                    // Never call the query registry. Only these installed
                    // expressions below have reviewed, side-effect-free reads.
                    if (rest.SequenceEqual(MarlonSupplies.Query))
                    {
                        ok=facts.MostKills is int n && n>=0 ? n>=MarlonSupplies.Goal : null;
                        line="One farmer needs 1,000 monster defeats. Highest individual count • "+
                            (facts.MostKills?.ToString() ?? "?")+".";
                        if (!negate) progressGate=true;
                    }
                    else if (rest.Length==2 && arg=="!IS_PASSIVE_FESTIVAL_TODAY" && rest[1]=="SquidFest")
                    {
                        ok=!facts.SquidFest;
                        line="Visit the beach outside SquidFest.";
                        if (ok==false) waitingForDate=true;
                        future=0;
                    }
                    else if (rest.SequenceEqual(DerbyQuery))
                    {
                        ok=facts.Season=="summer" && facts.Day is >=17 and <=19 ? false : !facts.TroutDerby;
                        line="Outside the Trout Derby and Summer 17–19.";
                        if (ok==false) waitingForDate=true;
                        future=0;
                    }
                    break;
                case "h": case "MissingPet":
                    if (rest.Length!=1 || arg is not ("cat" or "dog")) break;
                    if (facts.PetChoice is {Length:>0} choice)
                        ok=choice.Equals(arg,StringComparison.OrdinalIgnoreCase) ? !facts.HasPet?.Invoke() : false;
                    line=$"Choose a {arg} at the start and have no pet on the farm or in any farmhouse.";
                    future=0;
                    break;
                case "B": case "SpouseBed":
                    if (rest.Length!=0) break;
                    if (facts.Spouse is "Penny" or "Elliott") ok=facts.DoubleBed?.Invoke();
                    line="Place a double bed in your farmhouse.";
                    future=0;
                    break;
                case "v": case "NpcVisible":
                    if (rest.Length!=1 || arg!="Abigail") break;
                    if (!negate) (relationships ??= new()).Add(arg);
                    links.Add("person:"+arg);
                    ok=facts.Visible?.Invoke(arg);
                    line="Abigail must be visible somewhere in the valley.";
                    future=0;
                    break;
                case "U": case "NotUpcomingFestival":
                    if (rest.Length!=1 || arg!="8") break;
                    ok=HomeVisit.ClearWeek(facts);
                    line="No festival today or in the next seven days.";
                    future=0;
                    break;
                case "Skill":
                    if (rest.Length!=2 || arg!="Fishing" || rest[1]!="1") break;
                    ok=facts.BaseFishing is int fishing && fishing>=0 ? (fishing>=1)!=negate : null;
                    line=negate ? "Only available before Fishing level 1." : "Base Fishing level 1 or higher.";
                    negate=false;
                    future=0;
                    break;
                case "f":
                case "Friendship":
                    if (rest.Length == 0 || rest.Length % 2 != 0) break;
                    ok = true;
                    List<string>? friends = rest.Length > 2 ? new(rest.Length / 2) : null;
                    for (int j = 0; j < rest.Length; j += 2)
                    {
                        if (!int.TryParse(rest[j + 1], out int target) || target < 0)
                        {
                            ordinary = false;
                            if (ok != false) ok = null;
                            continue;
                        }
                        int? points = facts.Points(rest[j]);
                        if (points == null) ordinary = false;
                        ok &= points != null && points >= target;
                        if (!negate && points is int have && have < target && task == "")
                            task = rest[j] == "MorrisTod" && facts.MorrisSocialClosed ? MorrisStory.Closed :
                                $"Gain {target - have} points with {rest[j]}";
                        person ??= rest[j];
                        (relationships ??= new()).Add(rest[j]);
                        links.Add("person:" + rest[j]);
                        string friend = $"{rest[j]} • {points ?? 0}/{target} points ({target / 250m:0.###} hearts needed)";
                        if (friends == null) line = friend;
                        else friends.Add(friend);
                    }
                    if (friends is { Count: > 0 }) line = string.Join(", ", friends);
                    if (!negate && ok == false) line += rest.Length == 2 && rest[0] == "MorrisTod" && facts.MorrisSocialClosed
                        ? ". " + MorrisStory.Closed : ". Talk and give gifts to build friendship.";
                    break;
                case "t":
                case "Time":
                    if (rest.Length != 2 || !int.TryParse(arg, out int start) || !int.TryParse(rest[1], out int end)) break;
                    if (start < 0 || end < start || start % 100 >= 60 || end % 100 >= 60) break;
                    line = $"Enter between {Rules.Time(start)} and {Rules.Time(end)}.";
                    ok = facts.Time >= start && facts.Time <= end;
                    if (!negate)
                    {
                        earliest = Math.Max(earliest, start);
                        latest = Math.Min(latest, end);
                        if (facts.Time < start) { later = true; ok = true; }
                        if (facts.Time > end) line += " Today's window has passed.";
                    }
                    break;
                case "w":
                case "Weather":
                    ok = arg switch { "rainy" => rain, "sunny" => !rain, _ => null };
                    line = arg == "sunny" ? "No rain." : "Weather • " + arg;
                    break;
                case "e":
                case "SawEvent":
                case "k":
                case "NotSawEvent":
                    if (rest.Length == 0) break;
                    bool prior = (cmd is "e" or "SawEvent") != negate;
                    progressGate |= prior;
                    negate = false; // The description and test both use the effective condition.
                    bool anySeen = false;
                    foreach (string key in rest)
                        if (facts.Seen(key)) { anySeen = true; break; }
                    ok = anySeen == prior;
                    if (prior && !anySeen && rest.Length == 1 && StoryCache.ValidId(arg) &&
                        (requiredScene == null || requiredScene == arg))
                    {
                        missingScene = true;
                        requiredScene = arg;
                    }
                    string requirement = prior ? "See first • " : "Must remain unseen • ";
                    string[]? labels = rest.Length == 1 ? null : new string[rest.Length];
                    for (int j = 0; j < rest.Length; j++)
                    {
                        string id = rest[j];
                        string label = facts.EventLabel?.Invoke(id) is string title ? $"{title} ({id})" : $"event {id}";
                        if (prior && DayLetter.ByMarker.TryGetValue(id,out var notice))
                        {
                            label=notice.Title+". "+notice.Advice;
                            links.Add(notice.Id);
                            if (notice.Person!="") (relationships ??= new()).Add(notice.Person);
                        }
                        if (labels == null) line = requirement + label;
                        else labels[j] = label;
                        links.Add("event:" + id);
                    }
                    if (labels != null) line = requirement + string.Join(prior ? " or " : ", ", labels);
                    break;
                case "n":
                case "LocalMail":
                case "l":
                case "NotLocalMail":
                case "Hn":
                case "Hl":
                case "HostMail":
                case "NotHostMail":
                case "*n":
                case "*l":
                case "HostOrLocalMail":
                case "NotHostOrLocalMail":
                    if (rest.Length != 1) break;
                    bool requires = cmd is "n" or "LocalMail" or "Hn" or "HostMail" or "*n" or "HostOrLocalMail";
                    bool mail = cmd switch
                    {
                        "Hn" or "Hl" or "HostMail" or "NotHostMail" => facts.HostMail(arg),
                        "*n" or "*l" or "HostOrLocalMail" or "NotHostOrLocalMail" => facts.HostMail(arg) || facts.Mail(arg),
                        _ => facts.Mail(arg)
                    };
                    ok = mail == requires;
                    if (requires && !negate && DayLetter.ByMail.TryGetValue(arg,out var letter))
                    {
                        line="Requires "+letter.Title+". "+letter.Advice;
                        links.Add(letter.Id);
                        if (letter.Person!="") (relationships ??= new()).Add(letter.Person);
                    }
                    else line = (requires ? "Requires " : "Excludes ") + FlagLabel(arg);
                    break;
                case "z":
                case "NotSeason":
                case "Season":
                    // In 1.6.15 Preconditions.Season always reads argument 1
                    // (IL_0005), even when a key supplies several values.
                    int index = SeasonIndex(arg);
                    if (index < 0) break;
                    dateValue = index;
                    int listed = 1 << index;
                    seasonMask &= (cmd == "Season") != negate ? listed : 15 ^ listed;
                    ok = (index == seasonIndex) == (cmd == "Season");
                    line = (cmd == "Season" ? "During " : "Outside ") + arg;
                    break;
                case "d":
                case "NotDayOfWeek":
                case "DayOfWeek":
                    if (!TryDays(rest, true, out dateValue)) break;
                    ok = ((dateValue & (1 << (facts.Day % 7))) != 0) == (cmd == "DayOfWeek");
                    line = (cmd == "DayOfWeek" ? "Visit on " : "Avoid ") + string.Join(", ", rest);
                    break;
                case "i":
                case "HasItem":
                    if (rest.Length != 1) break;
                    ok = facts.Carried(arg) > 0;
                    if (!negate && ok == false && task == "") task = "Bring " + facts.ItemName(arg);
                    line = ("Carry " + facts.ItemName(arg) + ". " + facts.StockSummary?.Invoke(arg)).TrimEnd();
                    links.Add("stock:" + Rules.ObjectId(arg)); links.Add("item:" + Rules.ObjectId(arg));
                    links.Add("craft:" + arg);
                    break;
                case "u": case "DayOfMonth":
                    if (!TryDays(rest, false, out dateValue)) break;
                    ok = (dateValue & (1 << facts.Day)) != 0;
                    line = "Day of the month • " + string.Join(", ", rest);
                    break;
                case "F": case "NotFestivalDay": case "FestivalDay":
                    if (rest.Length != 0) break;
                    bool festival = cmd == "FestivalDay";
                    ok = festival ? facts.Festival : !facts.Festival;
                    line = festival ? "Festival day." : "Choose a day without a festival.";
                    break;
                case "c": case "FreeInventorySlots":
                    if (rest.Length != 1 || !int.TryParse(arg, out int slots)) break;
                    ok = facts.FreeSlots is int free ? free >= slots : null;
                    line = $"Leave {slots} free backpack " + (slots == 1 ? "slot." : "slots.");
                    links.Add("bag");
                    break;
                case "b": case "ReachedMineBottom":
                    int trips = 1;
                    if (rest.Length > 1 || rest.Length == 1 && !int.TryParse(arg, out trips)) break;
                    ok = facts.MineTrips is int count ? count >= trips : null;
                    line = $"Reach the bottom of the mines • {facts.MineTrips?.ToString() ?? "?"}/{trips}.";
                    break;
                case "L": case "InUpgradedHouse":
                    int level = 2;
                    if (rest.Length > 1 || rest.Length == 1 && !int.TryParse(arg, out level)) break;
                    ok = map != "FarmHouse" ? null : facts.HouseLevel is int house ? house >= level : null;
                    line = $"Enter your farmhouse after upgrade {level}.";
                    break;
                case "N": case "GoldenWalnuts":
                    if (rest.Length != 1 || !int.TryParse(arg, out int walnuts)) break;
                    ok = facts.Walnuts is int found ? found >= walnuts : null;
                    line = $"Golden walnuts found • {facts.Walnuts?.ToString() ?? "?"}/{walnuts}.";
                    break;
                case "J": case "JojaBundlesDone":
                    ok = facts.Joja;
                    line = "Complete the Joja development projects.";
                    break;
                case "S": case "SawSecretNote":
                    if (rest.Length != 1 || !int.TryParse(arg, out int note)) break;
                    ok = facts.Note?.Invoke(note);
                    line = $"Read secret note {note}.";
                    break;
                case "q": case "ChoseDialogueAnswers":
                    if (rest.Length == 0) break;
                    ok = facts.Answered == null ? null : rest.All(facts.Answered);
                    line = "Requires specific earlier dialogue choices.";
                    break;
                case "A": case "NotActiveDialogueEvent": case "ActiveDialogueEvent":
                    if (rest.Length != 1) break;
                    bool active = cmd == "ActiveDialogueEvent";
                    ok = active ? facts.Dialogue?.Invoke(arg) : !facts.Dialogue?.Invoke(arg);
                    line = active ? $"While the {arg} conversation is active." : $"Outside the {arg} conversation.";
                    break;
                case "p": case "NpcVisibleHere": case "D": case "Dating":
                    if (rest.Length != 1) break;
                    bool dating = cmd is "D" or "Dating";
                    requiresPresence |= !dating;
                    if (dating) (relationships ??= new()).Add(arg);
                    ok = dating ? facts.Dating?.Invoke(arg) : facts.Present?.Invoke(map, arg);
                    person ??= arg;
                    links.Add("person:" + arg);
                    line = dating ? $"Date {arg}." : $"Enter while {arg} is here. Schedules can change.";
                    break;
                case "a": case "Tile":
                    if (rest.Length == 0 || rest.Length % 2 != 0 || !rest.All(x => int.TryParse(x, out _))) break;
                    line = "Use an entrance that lands on tile " + string.Join(" or ", rest.Chunk(2).Select(x => $"({x[0]}, {x[1]})")) + ".";
                    break;
                case "y":
                case "Year":
                    if (!int.TryParse(arg, out int year)) break;
                    dateValue = year;
                    ok = year == 1 ? facts.Year == 1 : facts.Year >= year;
                    line = year == 1 ? "Year one only." : $"Year {year} or later.";
                    break;
                case "j":
                case "DaysPlayed":
                    if (!int.TryParse(arg, out int days)) break;
                    dateValue = days;
                    ok = facts.Played > days; line = $"More than {days} days played.";
                    break;
                case "m":
                case "EarnedMoney":
                case "M":
                case "HasMoney":
                    if (!int.TryParse(arg, out int gold)) break;
                    bool earned = cmd is "m" or "EarnedMoney";
                    ok = earned ? facts.Earned >= gold : facts.Money is int balance ? balance >= gold : null;
                    line = (earned ? "Earn a total of " : "Have ") + gold + "g.";
                    break;
                case "H": case "IsHost":
                    if (rest.Length != 0) break;
                    if (negate) guestOnly = true;
                    else hostOnly = true;
                    ok = facts.Host; line = "Host player."; break;
                case "s":
                case "Shipped":
                    if (rest.Length == 0 || rest.Length % 2 != 0) break;
                    var shipments = new List<string>();
                    ok = true;
                    for (int j = 0; j < rest.Length; j += 2)
                    {
                        if (!int.TryParse(rest[j + 1], out int quantity)) { ok = null; break; }
                        int sent = facts.Shipped(rest[j]);
                        if (sent < quantity) ok = false;
                        shipments.Add($"Ship {facts.ItemName(rest[j])} • {sent}/{quantity}");
                        links.Add("item:" + Rules.ObjectId(rest[j]));
                    }
                    line = string.Join(", ", shipments); break;
                case "C":
                case "CommunityCenterOrWarehouseDone":
                    ok = facts.CenterDone; line = "Finish the community or warehouse route."; break;
                case "X":
                case "NotCommunityCenterOrWarehouseDone":
                    ok = !facts.CenterDone; line = "Before completing the community or warehouse route."; break;
                case "o":
                case "NotSpouse":
                case "O":
                case "Spouse":
                    if (rest.Length != 1) break;
                    bool positive = cmd is "O" or "Spouse";
                    if (positive != negate) (relationships ??= new()).Add(arg);
                    ok = (facts.Spouse == arg) == positive; line = (positive ? "Spouse • " : "Spouse other than ") + arg; break;
                case "r": case "Random": line = "Random chance. No guaranteed trigger."; break;
            }
            if (negate) { ok = !ok; line = "Reverse condition • " + line; }
            if (ok != true && !missingScene) otherBlock = true;
            if (ok == false && cmd is "u" or "DayOfMonth" or "d" or "DayOfWeek" or "NotDayOfWeek" or
                "z" or "Season" or "NotSeason" or "j" or "DaysPlayed" or "y" or "Year" or "F" or
                "NotFestivalDay" or "FestivalDay")
                waitingForDate = true;
            if (cmd is "F" or "NotFestivalDay" or "FestivalDay")
                requiresFestival |= (cmd == "FestivalDay") != negate;
            if (!negate && cmd is "f" or "Friendship" or "i" or "HasItem" or
                "n" or "LocalMail" or "Hn" or "HostMail" or "*n" or "HostOrLocalMail" or
                "S" or "SawSecretNote" or "q" or "ChoseDialogueAnswers" or "D" or "Dating" or
                "O" or "Spouse" or "C" or "CommunityCenterOrWarehouseDone" or "J" or "JojaBundlesDone" or
                "b" or "ReachedMineBottom" or "N" or "GoldenWalnuts" or "L" or "InUpgradedHouse" or
                "m" or "EarnedMoney" or "s" or "Shipped" or "j" or "DaysPlayed")
                progressGate = true;
            if (ok == null) future = 0;
            if (future != 0)
            {
                switch (cmd)
                {
                    case "t": case "Time":
                        if (negate) future = 0;
                        break;
                    case "u": case "DayOfMonth": case "d": case "NotDayOfWeek": case "DayOfWeek":
                    case "z": case "NotSeason": case "Season": case "y": case "Year": case "j": case "DaysPlayed":
                    case "F": case "NotFestivalDay": case "FestivalDay":
                        future = FilterDates(facts, seasonIndex, future, cmd, dateValue, negate);
                        break;
                    case "w": case "Weather": case "p": case "NpcVisibleHere": case "A":
                    case "ActiveDialogueEvent": case "NotActiveDialogueEvent":
                        future = 0;
                        break;
                    default:
                        if (ok != true) future = 0;
                        break;
                }
            }
            if (ok == null) { ordinary = false; unknown = true; }
            result &= ok;
            if (details.Length > 0) details.Append('\n');
            details.Append(later ? "Later   " : ok == true ? "Met   " : ok == false ? "Needed   " : "Check   ").Append(line);
        }
        if (earliest > latest) { result = false; future = 0; }
        var state = result switch { false => State.Blocked, null => State.Check, true => earliest > facts.Time ? State.Today : State.Now };
        int? upcoming = state is State.Now or State.Today ? 0 : null;
        if (state == State.Blocked && future != 0)
            for (int n = 1; n <= 7; n++)
                if ((future & (1 << (n - 1))) != 0) { upcoming = n; break; }
        return new(map, state, details.ToString(), Unique(links),
            person, ordinary && person != null && state != State.Check)
        {
            Days = upcoming,
            RequiresHost = unknown || hostOnly && guestOnly ? null : hostOnly,
            RequiredScene = otherBlock || earliest > latest ? null : requiredScene,
            Opens = earliest,
            Closes = latest,
            RequiresPresence = requiresPresence,
            HasProgressGate = progressGate,
            WaitingForDate = waitingForDate,
            RequiresFestival = requiresFestival,
            Relationships = relationships == null ? null : Unique(relationships),
            SeasonMask = seasonMask,
            Task = task,
            Window = earliest == 600 && latest == 2600 ? "" : $"{Rules.Time(earliest)} - {Rules.Time(latest)}"
        };
    }

    internal const string Derby="!IS_PASSIVE_FESTIVAL_TODAY TroutDerby, !SEASON_DAY summer 17 summer 18 summer 19";
    private static readonly string[] DerbyQuery=Derby.Split(' ');

    private static int FilterDates(EventFacts facts, int season, int future, string cmd, int value, bool negate)
    {
        if (cmd is "F" or "NotFestivalDay" or "FestivalDay" && facts.FestivalOn == null) return 0;
        bool inverted = negate != (cmd is "d" or "NotDayOfWeek" or "z" or "NotSeason" or "F" or "NotFestivalDay");
        for (int i = 0; i < 7 && future != 0; i++)
        {
            int offset = facts.Day + i;
            int next = season + offset / 28;
            int day = offset % 28 + 1;
            bool match = cmd switch
            {
                "u" or "DayOfMonth" => (value & (1 << day)) != 0,
                "d" or "DayOfWeek" or "NotDayOfWeek" => (value & (1 << (day % 7))) != 0,
                "z" or "Season" or "NotSeason" => value == next % 4,
                "y" or "Year" => value == 1 ? facts.Year + next / 4 == 1 : facts.Year + next / 4 >= value,
                "j" or "DaysPlayed" => facts.Played + i + 1 > value,
                _ => facts.FestivalOn!(Seasons[next % 4], day)
            };
            if (match == inverted) future &= ~(1 << i);
        }
        return future;
    }

    private static string FlagLabel(string flag) => flag switch
    {
        "RSV.FixedMinecart" => "the Ridgeside minecart repair.",
        "RSV.CompleteDaiaQuest" => "completion of Daia's request.",
        "RSV.HauntedGHFix" => "the haunted greenhouse repair.",
        "guildMember" => "membership in the Adventurer's Guild.",
        "slimeHutchBuilt" => "a completed Slime Hutch.",
        "sillyExists" => "the earlier slime research decision.",
        "understandSilly" => "the Wizard's help with communication.",
        "choseZinnia" => "Zinnia's research path.",
        "GabrielStory" => "Gabriel's letter.",
        "ZinniaDiscovery" => "Zinnia's discovery letter.",
        _ => "progress flag " + flag
    };
}
