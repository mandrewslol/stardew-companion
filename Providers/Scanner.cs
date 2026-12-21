using StardewModdingAPI;
using StardewValley;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private readonly IModHelper helper;
    private readonly Farmer p;
    private readonly bool full;
    private HashSet<string> requiredItems = new(StringComparer.Ordinal);
    // Farmer.Money calls FarmerTeam.GetMoney, which may create a multiplayer wallet.
    private readonly int? funds;
    private readonly Dictionary<string, string[]> eventCache;
    private readonly StoryCache storyCache;
    private readonly Action<string, Exception> warn;
    private readonly List<GameLocation> locations = new();
    private readonly int time = Game1.timeOfDay, day = Game1.dayOfMonth;
    private readonly string season = Game1.currentSeason;
    public readonly List<Page> Pages = new();
    // Only fully omitted optional rows or explicit Check rows use this flag.
    // They affect coverage, but cannot provide positive evidence for a route.
    // Provider faults and incomplete routing inputs still set Partial.
    public bool SkippedRecords { get; private set; }
    public bool Partial { get; private set; }

    public Scanner(IModHelper helper, Farmer p, Dictionary<string, string[]> eventCache, Action<string, Exception> warn,
        Preferences preferences, bool full, CartStock cartStock, StoryCache stories)
    {
        this.full = full;
        prefs = preferences;
        storyCache = stories;
        cart = cartStock;
        this.helper = helper;
        this.p = p;
        funds = Wallet(p);
        this.eventCache = eventCache;
        this.warn = warn;
    }
    internal static int? Wallet(Farmer player) => !player.team.useSeparateWallets.Value ? player.team.money.Value :
        player.team.individualMoney.TryGetValue(player.UniqueMultiplayerID, out var wallet) ? wallet.Value : null;

    private void Error(string section, Exception e)
    {
        Partial = true;
        warn(section, e);
    }
    private void Try(string section, Action action)
    {
        try { action(); }
        catch (Exception e) { Error(section, e); }
    }
    private T Data<T>(string key) where T : notnull => helper.GameContent.Load<T>("Data/" + key);
    private Dictionary<string, string> Strings(string key) => Data<Dictionary<string, string>>(key);
    private bool Has(string mail) => p.mailReceived.Contains(mail);
    private string Balance => funds is int gold ? $"{gold:N0}g" : "unknown funds";
    private bool Mod(string id) => helper.ModRegistry.IsLoaded(id);

    // A scanner lasts one scan. Remember missing components too, without
    // treating a loaded mod as proof of a supported content version.
    private readonly Dictionary<string, string?> modVersions = new(StringComparer.Ordinal);
    private string? ModVersion(string id)
    {
        if (!modVersions.TryGetValue(id, out var version))
            modVersions[id] = version = helper.ModRegistry.Get(id)?.Manifest.Version.ToString();
        return version;
    }

    private const string ExpandedVersion = "1.15.11", RidgeVersion = "2.5.17";
    private bool ExpandedRoutesInstalled() => ModVersion("FlashShifter.StardewValleyExpandedCP") == ExpandedVersion;
    private bool ExpandedStoryInstalled() => ExpandedRoutesInstalled() && ModVersion("FlashShifter.SVECode") == ExpandedVersion;
    private bool ShrineInstalled() => ModVersion("Rafseazz.RidgesideVillage") == RidgeVersion &&
        ModVersion("Rafseazz.RSVCP") == RidgeVersion;
    private string? GuildVersion => ModVersion("supert.adventureguildexpanded");
    private bool GuildInstalled() => GuildVersion == "2.3.2";
    private bool FarmTypeManagerInstalled() => ModVersion("Esca.FarmTypeManager") == "1.26.1";
    private bool ExpandedForageInstalled() => ModVersion("FlashShifter.SVE-FTM") == ExpandedVersion;
    private bool FieldSpawns() => ExpandedForageInstalled() && FarmTypeManagerInstalled();

    private static string Label(string? text, string fallback)
    {
        try { return DisplayText.Read(text, fallback, key => Game1.content.LoadString(key)); }
        catch { return fallback; }
    }
    private readonly Dictionary<string, string> displayNames = new(StringComparer.Ordinal);
    private string Name(string id)
    {
        if (displayNames.TryGetValue(id, out var value)) return value;
        return displayNames[id] = ReadName(id);
    }
    private static string ReadName(string id)
    {
        string q = Rules.ObjectId(id);
        if (q.StartsWith("(O)") && Game1.objectData.TryGetValue(q[3..], out var obj) && obj != null)
            return Label(obj.DisplayName, obj.Name ?? id);
        if (q.StartsWith("(BC)") && Game1.bigCraftableData.TryGetValue(q[4..], out var big) && big != null)
            return Label(big.DisplayName, big.Name ?? id);
        if (q.StartsWith("(T)") && Game1.toolData.TryGetValue(q[3..], out var tool) && tool != null)
            return Label(tool.DisplayName, tool.Name ?? id);
        if (q.StartsWith("(W)") && Game1.weaponData.TryGetValue(q[3..], out var weapon) && weapon != null)
            return Label(weapon.DisplayName, weapon.Name ?? id);
        if (q.StartsWith("(S)") && Game1.shirtData.TryGetValue(q[3..], out var shirt) && shirt != null)
            return Label(shirt.DisplayName, shirt.Name ?? id);
        if (q.StartsWith("(P)") && Game1.pantsData.TryGetValue(q[3..], out var pants) && pants != null)
            return Label(pants.DisplayName, pants.Name ?? id);
        return id;
    }
    private static string Origin(string key)
    {
        if (key.Contains("FlashShifter", StringComparison.OrdinalIgnoreCase) || key.Contains("SVE_")) return "SVE";
        if (key.Contains("Ridgeside", StringComparison.OrdinalIgnoreCase) || key.Contains("RSV") || key.Contains("Rafseazz")) return "RSV";
        if (key.StartsWith("supert", StringComparison.OrdinalIgnoreCase) || key.StartsWith("928000")) return "AGE";
        return "Game data";
    }
    private static string Clean(string? s) => (s ?? "").Replace('^', ' ').Replace('\r', ' ').Trim();
    private static string Place(string location) => location.Replace("Custom_Ridgeside_", "").Replace("Custom_", "").Replace('_', ' ');
    private void Add(string id, Subject subject, string title, string body, State state = State.Reference,
        History history = History.Unknown, string place = "", bool hidden = false, string[]? links = null,
        string item = "", string? source = null, string action = "", string hint = "",
        int? days = null, string[]? steps = null, Requirement[]? needs = null, int options = 0,
        SeasonWindow? seasonal = null, bool priorCompletion = false, long remaining = 0,
        int yieldCount = 1, Supply? supply = null, int? distance = null, bool guideOnly = false,
        string[]? relationships = null, string uncertain = "", string locked = "", bool recipeAccess = true,
        string pack = "", int? current = null, int? target = null, int? weight = null, bool catalogue = false,
        EntryBlocks? entryBlocks = null, string? requiresEvent = null,
        string[]? goalSteps = null, string? bundleRoom = null, bool optionalGoal = false, CatchSeason? catchSeason = null,
        bool unlocks = false, bool startsProcess = false, bool inProgress = false)
    {
        if (string.IsNullOrWhiteSpace(title)) return;
        Pages.Add(new(id, subject, Clean(title), Clean(body), state, history, place, source ?? Origin(id.Split(':', 2).Last()),
            hidden, links, item, action, hint, days, steps, needs, options, seasonal, priorCompletion, remaining,
            yieldCount, supply, distance, guideOnly, relationships, uncertain, locked, recipeAccess,
            pack, current, target, weight, catalogue)
        {
            EntryBlocks = entryBlocks, RequiresEvent = requiresEvent, GoalSteps = goalSteps, BundleRoom = bundleRoom,
            OptionalGoal = optionalGoal, CatchSeason = catchSeason,
            Unlocks = unlocks, StartsProcess = startsProcess, InProgress = inProgress
        });
    }

    // Read the player's location when each provider needs it. Only the
    // final publication in Travel detaches stock from the scanner.
    private static string CurrentOrigin => RouteFacts.Origin(Game1.currentLocation?.Name ?? "");
    private TravelState VisitState(string here, TravelAccess access, bool partial = false, int? freeSlots = null) =>
        new(here, time, day, stock, funds, Access: access, Partial: partial) { FreeSlots = freeSlots };

    public TravelState Travel(string origin)
    {
        stock.Detach();
        var access = ReadTravelAccess();
        return new(RouteFacts.Origin(origin), time, day, stock, funds, Mod("FlashShifter.StardewValleyExpandedCP"),
            Partial, access, season, Game1.year) { GuildTally = guildTally, Community = communityBranch,
                FreeSlots = Math.Max(0, p.MaxItems - p.Items.Count(i => i != null)) };
    }
    internal bool FirstPanel { get; set; }
    private Page? earlyOffer;
    internal IEnumerable<Page> ReadyRows()
    {
        if (earlyOffer != null) { yield return earlyOffer; yield break; }
        foreach (var page in Pages)
        {
            if (journalEntries?.ContainsKey(page.Id) == true || page.Id == starfruitRequest) continue;
            if (page.Trip?.Choice == FestivalBoard.Choice) yield return page;
            else if (offerIds.Contains(page.Id))
            {
                // Only the review is ready. Do not advise on the delivery
                // before the inventory and seasonal checks are complete.
                yield return page with { Needs = null, Remaining = 0, Steps = new[] {
                    "Review the posting before accepting. Check its deadline and supplies." } };
            }
            else if (!requests.ContainsKey(page.Id) && !fishAttempts.ContainsKey(page.Id))
                yield return page;
        }
    }
    public IEnumerable<int> Run()
    {
        if (FirstPanel)
        {
            Try("posting", () => earlyOffer = OpeningOffer());
            if (earlyOffer != null) yield return ScanScope.ReadyRows;
            earlyOffer = null;
        }
        // Traverse only existing references. Don't ask a building to resolve or load an interior.
        var visited = new HashSet<GameLocation>(ReferenceEqualityComparer.Instance);
        void Include(GameLocation? location)
        {
            if (location != null && visited.Add(location)) locations.Add(location);
        }
        Include(Game1.currentLocation);
        try { foreach (var location in Game1.locations) Include(location); }
        catch (Exception ex) { stock.Complete = false; Error("locations", ex); }
        for (int i = 0; i < locations.Count; i++)
        {
            try
            {
                foreach (var building in locations[i].buildings) Include(building?.indoors?.Value);
            }
            catch (Exception ex) { stock.Complete = false; Error("interiors", ex); }
            if (i % 32 == 31) yield return 0;
        }
        IEnumerable<int> ResolveEntries()
        {
            if (journalEntries == null) yield break;
            var travel = VisitState(CurrentOrigin, partial: Partial,
                access: journalEntries.Values.Any(entry => entry.Constrained) ? ReadTravelAccess() : default);
            for (int i = 0; i < Pages.Count; i++)
                if (journalEntries.TryGetValue(Pages[i].Id, out var entry))
                    Pages[i] = entry.Resolve(Pages[i], travel);
        }
        IEnumerable<int> ReviewExpandedPaths()
        {
            if (!ExpandedRoutesInstalled()) yield break;
            var host = Game1.MasterPlayer;
            bool center = communityBranch == CommunityBranch.Open && Utility.HasAnyPlayerSeenEvent("191393");
            bool layoutUnlocked = host.eventsSeen.Contains(ExpandedFish.Election);
            Func<string, bool> seen = p.eventsSeen.Contains;
            Func<string, bool> mail = Has;
            string vineyardOrder = journalOrders.GetValueOrDefault(Vineyard.Order, Vineyard.OrderPage);
            bool starfruit = ExpandedStoryInstalled();
            var morris = communityBranch == CommunityBranch.Joja ? ReadMorrisProjects() : null;
            string applesOrder = journalOrders.GetValueOrDefault(StarfruitOrder.Key, "order-guide:" + StarfruitOrder.Key);
            bool applesDone = p.team.completedSpecialOrders.Contains(StarfruitOrder.Key);
            bool applesReward = Has(StarfruitStory.Reward);
            var path = new ExpandedPath(center, communityBranch == CommunityBranch.Joja,
                p.eventsSeen.Contains("191393"),
                p.eventsSeen.Contains("7775927") || host.eventsSeen.Contains("7775927"),
                MorrisSocialGate(),
                !Context.IsMainPlayer, p.mailReceived.Contains(CommunityProgress.Membership));
            var promotion = confirmedMorrisShop && !seen(FirstYear.Promotion) && changedMorris?.Contains(MorrisStory.TownPage) != true
                ? Pages.FirstOrDefault(entry => entry.Id == MorrisStory.TownPage) : null;
            for (int i = 0; i < Pages.Count; i++)
                if (Pages[i].Subject is Subject.Events or Subject.People or Subject.Calendar || Pages[i].Id == MorrisProjects.Request)
                {
                    if (Pages[i].Id == MorrisProjects.Request)
                    {
                        var request = Pages[i] with { GoalSteps = null };
                        Pages[i] = morris?.Guide(request, communityBranch, seen, communityRepairs, changedMorris) ?? request;
                        continue;
                    }
                    if (changedMorris?.Contains(Pages[i].Id) == true) continue;
                    var page = Emporium.Guide(path.Review(Pages[i]), communityBranch, !path.Farmhand,
                        layoutUnlocked, path.PersonalJoja, seen);
                    if (morris != null) page = morris.Guide(page, communityBranch, seen, communityRepairs, changedMorris);
                    if (firstYear is { } year && confirmedMorrisShop && page.Id == MorrisStory.ShopPage)
                        page = MorrisStory.Review(page, promotion, seen(FirstYear.Promotion), year.Morris, !year.SocialClosed);
                    page = Vineyard.Guide(page, communityBranch, !path.Farmhand, seen, mail, vineyardOrder);
                    if (applesScan is { } apples)
                        page = ApplesStory.Guide(page, communityBranch, apples, seen);
                    if (victorPoints is { } points)
                        page = VictorStory.Guide(page, seen, points.Victor, points.Olivia);
                    if (claire != null)
                        page = claire.Guide(page, firstYear?.Claire);
                    Pages[i] = starfruit ? StarfruitStory.Guide(page, communityBranch, !path.Farmhand, seen,
                        applesReward, applesOrder, applesDone) : page;
                }
        }
        // The compact item index starts from live requirements, including
        // boat repairs, puzzle supplies and island projects.
        var providers = full
            ? new Func<IEnumerable<int>>[] { World, Journal, Calendar, People, Bundles, Buildings, Collections, Recipes,
                Events, ResolveEntries, Progress, ExpansionSecrets, Secrets, StoryCatalogue, PackGoals, Walnuts, WorldGoals, Perfection,
                AchievementPages, ReviewExpandedPaths, TravelingCart, ApplySeasons, FieldVisits, SeedVisits, CavernVisits, Routes }
            : new Func<IEnumerable<int>>[] { World, Journal, Calendar, Bundles, Buildings, Events, ResolveEntries,
                Progress, ExpansionSecrets, Secrets, StoryCatalogue, WorldGoals, Collections, Recipes,
                ReviewExpandedPaths, TravelingCart, ApplySeasons, FieldVisits, SeedVisits, CavernVisits, Routes };
        foreach (var provider in providers)
        {
            IEnumerator<int> work;
            try { work = provider().GetEnumerator(); }
            catch (Exception ex) { Error(provider.Method.Name, ex); continue; }
            try
            {
                while (true)
                {
                    try { if (!work.MoveNext()) break; }
                    catch (Exception ex) { Error(provider.Method.Name, ex); break; }
                    yield return work.Current;
                }
            }
            finally
            {
                try { work.Dispose(); }
                catch (Exception ex) { Error(provider.Method.Name, ex); }
            }
        }
    }
}
