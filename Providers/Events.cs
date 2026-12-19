using StardewValley;
using StardewModdingAPI;
using System.Text;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private MarlonSupplies? guildTally;
    private bool singleTroutVisit;
    private ApplesStory.Progress? applesScan;
    private ClaireStory? claire;

    private ApplesStory.Progress ReadApples()
    {
        p.friendshipData.TryGetValue("Apples", out var friend);
        bool unlocked = p.eventsSeen.Contains(StarfruitStory.Unlock) || Game1.MasterPlayer.eventsSeen.Contains(StarfruitStory.Unlock);
        bool active = unlocked && Game1.characterData.ContainsKey("Apples");
        bool slot = active && p.eventsSeen.Contains("7776001") && !p.eventsSeen.Contains(ApplesStory.Meeting) &&
            p.MaxItems > p.Items.Count(item => item != null);
        return new(unlocked, active, friend?.Points, friend?.Status == FriendshipStatus.Friendly,
            slot ? 1 : 0, active && Utility.HasAnyPlayerSeenEvent(ApplesStory.Mastery));
    }

    internal bool ApplesChanged()
    {
        if (applesScan is not { } before) return false;
        try { return before != ReadApples(); }
        catch (Exception ex) { Error("friendship visits", ex); return true; }
    }

    private IEnumerable<int> Events()
    {
        if (!full && journalEntries == null) yield break;
        // A repaired minecart or boat doesn't grant access to every map in that region.
        bool Visited(string map) => p.locationsVisited.Contains(map) || Game1.currentLocation?.Name == map;
        bool sve = Mod("FlashShifter.StardewValleyExpandedCP");
        bool expandedVisits = full && sve && ExpandedRoutesInstalled();
        bool meetingToday = false;
        if (full && (Game1.year == 1 || expandedVisits))
            firstYear = ReadFirstYear();
        if (expandedVisits)
        {
            applesScan = ReadApples();
            victorPoints = ReadFriendship();
            // HasFlag matches exact IDs, including plain queued letters.
            // A silent overnight repair has a different, suffixed ID.
            claire = new(p.eventsSeen.Contains, communityBranch,
                Has(Cinema.Built) || p.mailForTomorrow.Contains(Cinema.Built) || p.mailbox.Contains(Cinema.Built) ||
                Game1.worldStateIDs?.Contains(Cinema.Built) == true, SilentMail(Cinema.Built), Utility.HasAnyPlayerSeenEvent("191393"));
        }
        bool rsv = Mod("Rafseazz.RSVCP");
        if (rsv && p.mailReceived.Contains(RidgeVisits.Booked))
        {
            var guest = RidgeVisits.Guest(p.mailReceived, Game1.year, season, day);
            if (guest != null && npcs.ContainsKey(guest)) hotelGuest = guest;
            entrances.Remove(RidgeVisits.Hall);
        }
        bool age = Mod("supert.adventureguildexpanded");
        var activeQuests = p.questLog.Where(q => q != null && !q.destroy.Value && !q.completed.Value)
            .Select(q => q.id.Value).ToHashSet(StringComparer.Ordinal);
        var festivalDates = Strings("Festivals/FestivalDates");
        var facts = new EventFacts(Game1.year, season, day, time, p.stats.DaysPlayed, p.totalMoneyEarned, funds,
            Context.IsMainPlayer, p.spouse, p.eventsSeen.Contains, Has,
            who => p.friendshipData.TryGetValue(who, out var f) ? f.Points : null, id => stock.Bag(id), Name,
            id => p.basicShipped.TryGetValue(id, out int qty) ? qty : 0, Game1.MasterPlayer.mailReceived.Contains,
            Game1.MasterPlayer.eventsSeen.Contains("191393") || Game1.MasterPlayer.eventsSeen.Contains("502261") ||
            Game1.MasterPlayer.hasCompletedCommunityCenter())
        {
            FreeSlots = Math.Max(0, p.MaxItems - p.Items.Count(i => i != null)),
            HotelGuest = hotelGuest,
            JojaClose = sve ? JojaClose() : 2200,
            EveningJellies = expandedVisits && firstYear?.Jellies == true,
            MorrisSocialClosed = expandedVisits && firstYear?.SocialClosed == true,
            MineTrips = p.timesReachedMineBottom,
            HouseLevel = p.homeLocation.Value == "FarmHouse" ? p.HouseUpgradeLevel : null,
            Walnuts = Game1.netWorldState.Value.GoldenWalnutsFound,
            Joja = Utility.hasFinishedJojaRoute(),
            Male=p.netGender.Value==Gender.Male,
            TroutDerby=Game1.netWorldState.Value.activePassiveFestivals.Contains("TroutDerby"),
            SquidFest=Game1.netWorldState.Value.activePassiveFestivals.Contains("SquidFest"),
            BaseFishing=p.fishingLevel.Value,
            PetChoice=p.whichPetType,
            HasPet=FarmPet,
            DoubleBed=HomeBed,
            Visible=name=>npcs.TryGetValue(name,out var npc) && npcMaps.ContainsKey(name) ? !npc.IsInvisible : null,
            MostKills=sve ? MarlonSupplies.Highest(Game1.getAllFarmers().Select(f=>f.stats.Get(MarlonSupplies.Stat))) : null,
            Festival = festivalDates.ContainsKey(season + day),
            FestivalOn = (s, d) => festivalDates.ContainsKey(s + d),
            Dating = who => p.friendshipData.TryGetValue(who, out var f) && f.IsDating(),
            Answered = p.DialogueQuestionsAnswered.Contains,
            Dialogue = p.activeDialogueEvents.ContainsKey,
            Note = p.secretNotesSeen.Contains,
            ActiveQuest = activeQuests.Contains,
            AnyMail = id => Game1.getAllFarmers().Any(f => f.mailReceived.Contains(id)),
            AnySeen = id => Utility.HasAnyPlayerSeenEvent(id),
            AtPondwood = Pondwood.Local(Game1.currentLocation?.Name ?? ""),
            AtReef = Reef.Local(Game1.currentLocation?.Name ?? ""),
            WednesdayShopping = Utility.HasAnyPlayerSeenEvent("191393"),
            Present = (map, who) => firstLocation.TryGetValue(map, out var location)
                ? location.characters.Any(npc => npc?.Name == who && !npc.IsInvisible) : null,
            StockSummary = id => stock.Summary(id),
            EventLabel = id => EventName(id, sve, rsv, age).Name
        };
        var routes = new Dictionary<string, List<Route>>(full ? 512 : 0, StringComparer.Ordinal);
        bool tightBag = expandedVisits && facts.FreeSlots is > 0 and <= SlotRewards.Limit;
        bool guildRewards = tightBag && age && helper.ModRegistry.Get("supert.adventureguildexpanded")?.Manifest.Version.ToString() == "2.3.2";
        bool ridgeRewards = tightBag && rsv && ShrineInstalled();
        List<SlotRewards>? rewards = null;
        // Only bounded live keys reach this scan. Retain the affected ID
        // when parsing skips an alternative, never the discarded condition.
        HashSet<string>? unparsed = null;
        void SkipVariant(string key)
        {
            if (!full) return;
            int slash = key.IndexOf('/');
            string id = (slash < 0 ? key : key[..slash]).Trim();
            if (id == FirstYear.Claire) unreadableClaire = true;
            if (ClaireStory.Title(id) != null) claire?.Invalidate(id);
            ChangedMorris(id);
            (unparsed ??= new(StringComparer.Ordinal)).Add(id);
        }
        var letters = new Dictionary<string, (bool Ready, EntryBlocks? Blocks)>(StringComparer.Ordinal);
        string sceneOrigin = RouteFacts.Origin(Game1.currentLocation?.Name ?? "");
        // Two entries for one event can have entirely different prerequisites.
        // Preserve the exact trigger selected by Best, including the NPC names
        // on presence clauses (the displayed person may be someone else).
        var triggers = new Dictionary<Route, StoryCache.Clause[]>(ReferenceEqualityComparer.Instance);
        Trip? summit=null;
        Func<string, string[]> split = Event.SplitPreconditions;
        // The exact indexed entrance can justify a first visit. Keep the
        // original visit check for spoilers and for every other variant.
        bool Confirmed(string map) => map == DaiaOrder.Map ? NinjaEntry() : map == SpiritRoute.Map ? SpiritEntrance() :
            Visited(map) && (!Interiors.Known(map) || InteriorAccess(map));
        Func<string, bool> visited = Confirmed;
        Func<string, bool> FirstVisit(string example) =>
            map => map == example ? InteriorAccess(map) : Confirmed(map);
        // Presence for an entrance scene does not require walking up to the
        // character. Only use this after confirming the event's own door.
        int SceneWindow(string person, string map, int end) => Interiors.Known(map) && InteriorAccess(map)
            ? ObservedWindow(person, map, end) : PersonWindow(person, map, end);
        Func<string, bool> activeQuest = activeQuests.Contains;
        var body = new StringBuilder(512);
        void DescribeRoute(Route r, Func<string, bool> access)
        {
            body.Append("Enter ").Append(EventPlace(r.Map)).Append('.');
            if (!access(r.Map)) body.Append(" Access unconfirmed.");
            if (r.Description.Length > 0) body.Append('\n').Append(r.Description);
        }
        var requests = journalEntries?.Values.ToLookup(request => request.Map, StringComparer.Ordinal);
        IEnumerable<string> maps = full ? firstLocation.Keys : requests!.Select(group => group.Key).Where(firstLocation.ContainsKey);
        foreach (string map in maps)
        {
            if (!StoryCache.ValidId(map)) continue;
            try
            {
                if (!eventCache.ContainsKey(map))
                {
                    var asset = helper.GameContent.ParseAssetName("Data/Events/" + map);
                    eventCache[map] = helper.GameContent.DoesAssetExist<Dictionary<string, string>>(asset)
                        ? helper.GameContent.Load<Dictionary<string, string>>(asset).Keys.Where(EventRules.IsEntryKey).ToArray()
                        : Array.Empty<string>();
                }
            }
            catch (Exception ex) { Error("event assets", ex); }
            if (!eventCache.TryGetValue(map, out var keys) || keys.Length == 0) { yield return 0; continue; }
            var pending = requests != null && requests.Contains(map)
                ? requests[map].Select(request => (Request: request, Index: request.Position(keys))).ToArray() : null;
            int last = full ? keys.Length : pending!.Max(match => match.Index);
            if (last < 0) continue;
            bool? rain = null, green = null;
            try { (rain, green, _) = LocalWeather(map); }
            catch (Exception ex) { Error("event weather", ex); }
            var queue = new EventQueue();
            void ReadEntry(string key)
            {
                var entry = storyCache.Scene(key, split);
                string id = entry.Id;
                if (string.IsNullOrEmpty(id)) { SkipVariant(key); return; }
                if (sve && entry.Placeholder || rsv && entry.Script)
                {
                    if (sve && MorrisProjects.Known(id)) SkipVariant(key);
                    return;
                }
                if (map is "Farm" or "FarmHouse" && StoryLetter.TryGet("event:"+id,out var letter))
                {
                    if (!full) return;
                    // A letter never occupies the scene slot itself. An earlier
                    // eligible scene can prevent the mail condition being reached.
                    bool ready=map==letter.Place && key==letter.Key &&
                        !Game1.eventsSeenSinceLastLocationChange.Contains(id);
                    if (!letters.TryAdd(id, (ready, ready ? queue.Blocks(id) : null))) letters[id] = default;
                    return;
                }
                // The base scene checks the exact landing coordinates. Only
                // replace that clause when the live farm warp reaches them.
                bool winter = id == TownVisit.Winter && map == "BusStop";
                bool viaFarm = winter && key == TownVisit.WinterKey && WinterLanding();
                var route = rsv && RidgeLanding.For(id) is { } landing
                    ? RidgeLanding.Read(facts,map,key,rain,LandingAccess(landing))
                    : rsv && RidgeCalendar.Visits.ContainsKey(id)
                    ? RidgeCalendar.Read(facts,map,key,rain,ShrineInstalled())
                    : EventRules.ReadParsed(facts, map, viaFarm ? entry.Conditions[1..] : entry.Conditions, rain);
                if (route == null) { SkipVariant(key); return; }
                if (viaFarm) route = route with { Description = TownVisit.Approach + "\n" + route.Description };
                if (winter && !viaFarm && (!sve || key != TownVisit.WinterExpanded))
                    route = EventEntry.Check(route, "Confirm the winter entrance on this map.");
                if (!facts.Seen(id))
                {
                    if (sve && id==Cinema.Scene)
                    {
                        admission=map==Cinema.Map && key==Cinema.Scene+"/" && ExpandedRoutesInstalled()
                            ? TheaterVisit() : new Cinema(null,null,"Confirm the changed theater scene.",true);
                        route=EventEntry.Apply(facts with { Admission=admission },id,route,green,true,rsv,age);
                    }
                    else if (sve && id==Reef.Invite)
                    {
                        string? weather=LocalWeather("IslandWest").Name;
                        route=EventEntry.Apply(facts with { IslandSun=weather==null ? null : weather=="Sun" },
                            id,route,green,true,rsv,age);
                    }
                    else route = EventEntry.Apply(facts, id, route, green, sve, rsv, age);
                    if (expandedVisits && id == Emporium.Meeting &&
                        !Game1.eventsSeenSinceLastLocationChange.Contains(id))
                        meetingToday |= Emporium.CanTrigger(facts, communityBranch, key, route);
                    if (victorPoints.HasValue && VictorStory.Known(id))
                        storyRisk |= VictorStory.Risk(id, key, route, facts);
                    if (claire != null && ClaireStory.Title(id) != null)
                        claire.Observe(id, key, route, facts.Festival == false);
                    if (rsv && (map == RidgeShrine.Falls || id == RidgePond.Intro))
                        route = RidgePond.Arrival(route, id, key, ShrineInstalled(), sceneOrigin, time, ReadTravelAccess());
                    if (sve && id is ExpandedFish.Farm or ExpandedFish.Town &&
                        (!ExpandedRoutesInstalled() || !ExpandedFish.Matches(id, map, key)))
                        route = EventEntry.Check(route with { Safe = false, HasProgressGate = false, RequiredScene = null },
                            "Confirm the changed fishing story conditions.");
                    if (sve && id==MarlonSupplies.Scene)
                    {
                        if (key!=id+"/"+MarlonSupplies.Gate || !ExpandedRoutesInstalled() || map!="Town")
                            route=EventEntry.Check(route with {Safe=false},"Confirm the changed town visit.");
                        else if (facts.Host && facts.MostKills is int high && high<MarlonSupplies.Goal &&
                            !facts.Seen(MarlonSupplies.End) && !Has(MarlonSupplies.Reward) &&
                            p.stats.Get(MarlonSupplies.Stat) is uint count && count<=high)
                            guildTally=new((int)count,high);
                    }
                    if (sve && id==Volcano.Scene)
                    {
                        summit=map==Volcano.Map && key==Volcano.Scene+"/" ? SummitVisit() : null;
                        route=route with { Safe=false, HasProgressGate=true };
                        if (summit==null && route.State is State.Now or State.Today)
                            route=EventEntry.Check(route,"Check the volcano entrance, equipment and remaining time on Ginger Island.");
                    }
                    if (sve && (Reef.Place(id)!=null || Reef.Entry(map)))
                    {
                        if (!ExpandedRoutesInstalled() || !Reef.Matches(map,id,key))
                            route=EventEntry.Check(route with { Safe=false },"Confirm this reef event and its entrance.");
                        else if (route.State is State.Now or State.Today)
                        {
                            if (!ReefAccess(map))
                                route=EventEntry.Check(route,"Check the rune and doors. Resolve any pending reef visit first.");
                            else route=EventEntry.Window(route,RouteFacts.Origin(Game1.currentLocation?.Name ?? ""),time,ReadTravelAccess());
                        }
                    }
                    if (sve && (id == Townhouse.Visit || map == Townhouse.Map && !MorrisProjects.Known(id)))
                    {
                        if (!ExpandedRoutesInstalled() || !Townhouse.Matches(map,key))
                            route=EventEntry.Check(route with { Safe=false },"Confirm the townhouse story and its entrance.");
                        else if (route.State is State.Now or State.Today)
                            route=EventEntry.Window(route,RouteFacts.Origin(Game1.currentLocation?.Name ?? ""),time,ReadTravelAccess());
                    }
                    if (sve && id is LegendaryTrio.Invite or LegendaryTrio.Meeting or LegendaryTrio.Return)
                    {
                        if (!ExpandedRoutesInstalled() || !LegendaryTrio.Matches(map,key) ||
                            id==LegendaryTrio.Meeting && !TrioDoor())
                            route=EventEntry.Check(route with { Safe=false },"Confirm the Guild visit and its entrance.");
                        else if (id==LegendaryTrio.Meeting)
                            route=EventEntry.Window(route,RouteFacts.Origin(Game1.currentLocation?.Name ?? ""),time,ReadTravelAccess());
                    }
                    if (sve && (Highlands.Place(id) != null || id is Highlands.Intro or Highlands.Reward) &&
                        (!ExpandedRoutesInstalled() || !Highlands.Matches(map,key)))
                        route = EventEntry.Check(route with { Safe = false }, "Confirm the changed Highlands visit.");
                    if (sve && Highlands.Place(id) != null && route.State is State.Now or State.Today && !Armed())
                        route = EventEntry.Check(route, Highlands.Gear);
                    if (sve && id is Badlands.Unlock or Badlands.Arrival or Badlands.Treasure or "908074" &&
                        (!ExpandedRoutesInstalled() || !Badlands.Matches(map,key)))
                        route = EventEntry.Check(route with { Safe = false }, "Confirm the changed grove visit.");
                    if (sve && id == Badlands.Treasure && route.State is State.Now or State.Today && !Armed())
                        route = EventEntry.Check(route, Badlands.Gear);
                    if (sve && (ForestVisits.Parent(map) != null || ForestVisits.Place(id) != null) &&
                        (!ExpandedRoutesInstalled() || !ForestVisits.Matches(map, id, key)))
                        route = EventEntry.Check(route with { Safe = false }, "Confirm the changed forest entrance and event.");
                    if (sve && (Pondwood.Local(map) || Pondwood.Place(id) != null || id == Pondwood.Unlock) &&
                        (!ExpandedRoutesInstalled() || !Pondwood.Matches(map,id,key)))
                        route = EventEntry.Check(route with { Safe = false }, "Confirm the changed train visit.");
                    else if (sve && (Pondwood.Local(map) || ForestVisits.Parent(map) != null ||
                        map is Badlands.Rail or Badlands.Cave or Highlands.Field or Highlands.Prison) &&
                        route.State is State.Now or State.Today)
                        route = EventEntry.Window(route, RouteFacts.Origin(Game1.currentLocation?.Name ?? ""), time, ReadTravelAccess());
                    if (rsv && (RidgeVisits.Scene(map) != null || RidgeVisits.Directions(id) != null) &&
                        (!ShrineInstalled() || !RidgeVisits.Matches(map, id, key)))
                        route = EventEntry.Check(route with { Safe = false }, "Confirm the changed Ridgeside event and entrance.");
                    if (HomeVisit.Visits.TryGetValue(id,out var homeVisit) && homeVisit.Map!=map)
                        route=EventEntry.Check(route with {Safe=false},"Confirm the changed scene location.");
                    if (StoryEntrance.Visits.TryGetValue(id,out var opening) && !opening.Matches(map,key))
                        route=EventEntry.Check(route with {Safe=false,HasProgressGate=false},"Confirm the changed entrance condition.");
                    if (ExpandedFollowUp.Visits.TryGetValue(id, out var followUp) &&
                        (!sve || !ExpandedRoutesInstalled() || !followUp.Matches(map, key, season)))
                        route = EventEntry.Check(route with { Safe = false, HasProgressGate = false, ReserveSlot = false, RequiredScene = null },
                            "Confirm the installed Expanded visit and season.");
                    if (full && sve && FarmOrder.Scene(id) && FarmVisit(facts, id, map, key) is { } farm)
                        route = route with { FarmVisit = farm, Safe = false, HasProgressGate = true };
                    if ((route.Landing!=null || homeVisit!=null || opening!=null || followUp!=null && !route.ReserveSlot || route.FarmVisit!=null ||
                        rsv && RidgeCalendar.Visits.ContainsKey(id)) && route.State is State.Now or State.Today)
                        route=EventEntry.Window(route,RouteFacts.Origin(Game1.currentLocation?.Name ?? ""),time,ReadTravelAccess());
                    if (Game1.eventsSeenSinceLastLocationChange.Contains(id) && route.State is State.Now or State.Today)
                        route = EventEntry.Check(route, "Leave the area before checking this scene again.");
                    else
                    {
                        if (!full)
                        {
                            queue.Observe(id, route);
                            return;
                        }
                        route = queue.Consider(id, route, time, id == Cinema.Scene && admission?.Stop == Cinema.Buy);
                        if (tightBag && SlotRewards.Observe(id, key, route, guildRewards, ridgeRewards) is { } reward)
                            (rewards ??= new()).Add(reward);
                        if (route.EntryBlocks is { } blocks)
                        {
                            var special = id == Volcano.Scene ? summit : id == Cinema.Scene ? admission?.Stop : null;
                            if (route.RequiresPresence)
                                special = GroupHints.Scene(route, entry.Conditions, SceneWindow, facts.Carried, out _);
                            var access = ReadTravelAccess();
                            int ready = id == Cinema.Scene && admission?.Bring is { Collect: > 0 } ticket
                                ? blocks.AfterPickup(new(sceneOrigin, time, day, stock, funds, Partial: Partial, Access: access),
                                    Cinema.Entry(Cinema.Admit, ticket)) : 0;
                            route = route.RequiresPresence && special == null
                                ? EventEntry.Check(route, "Check who is present at the entrance.")
                                : blocks.Arrival(route, time, sceneOrigin, access, viaFarm, special, ready);
                        }
                    }
                    // Stepping out of a building may trigger a Farm visit
                    // before the estimated walk to a task on the Farm.
                    // Preserve that crossing in the queue before testing
                    // Lance's remaining window as a separate appointment.
                    if (followUp != null && route.ReserveSlot)
                        route = EventEntry.Window(route, sceneOrigin, time, ReadTravelAccess());
                    if (sve && MorrisProjects.Known(id))
                        route = MorrisProjects.Arrival(route, facts, id, key,
                            expandedVisits && (id != Townhouse.Start || ExpandedStoryInstalled()),
                            communityBranch, sceneOrigin, ReadTravelAccess());
                    else if (sve && Emporium.Known(id))
                        route = Emporium.Arrival(route, facts, id, key, ExpandedRoutesInstalled(),
                            communityBranch, sceneOrigin, ReadTravelAccess());
                    if (sve && Vineyard.Known(id))
                        route = Vineyard.Arrival(route, facts, id, key, ExpandedRoutesInstalled(),
                            communityBranch, sceneOrigin, ReadTravelAccess());
                    if (sve && StarfruitStory.Known(id))
                        route = StarfruitStory.Arrival(route, facts, id, key, ExpandedStoryInstalled(),
                            communityBranch, sceneOrigin, ReadTravelAccess());
                    if (sve && ApplesStory.Known(id))
                        route = ApplesStory.Arrival(route, facts, id, key, applesScan.HasValue,
                            communityBranch, applesScan.GetValueOrDefault(), sceneOrigin, ReadTravelAccess());
                    if (sve && VictorStory.Known(id))
                        route = VictorStory.Arrival(route, id, key, victorPoints.HasValue, facts, sceneOrigin, ReadTravelAccess());
                    if (rsv && (KiarraStory.Find(id) != null || KiwiStory.Find(id) != null || id == NinjaHouse.Reopen))
                        route = EventEntry.Window(route with { Safe = false }, sceneOrigin, time, ReadTravelAccess());
                    if (claire != null && ClaireStory.Title(id) != null)
                        route = EventEntry.Window(route, sceneOrigin, time, ReadTravelAccess());
                    if (FirstYear.Known(id))
                        route = FirstYear.Arrival(route, facts, id, key, expandedVisits, sceneOrigin, ReadTravelAccess());
                    if (sve && id == MorrisStory.Shop)
                    {
                        confirmedMorrisShop = expandedVisits && MorrisStory.Matches(map, key);
                        if (confirmedMorrisShop)
                            route = MorrisStory.Arrival(route, facts, sceneOrigin, ReadTravelAccess());
                    }
                    if (route.State is State.Now or State.Today)
                        triggers[route] = viaFarm || entry.HasRouteGate || route.RequiresPresence
                            ? entry.Conditions : Array.Empty<StoryCache.Clause>();
                }
                if (!full) return;
                if (!routes.TryGetValue(id, out var variants)) routes[id] = variants = new(1);
                variants.Add(route);
            }
            bool reliable = true;
            for (int n = 0; n < keys.Length; n++)
            {
                if (reliable && pending != null)
                    foreach (var match in pending)
                        if (match.Index == n && (match.Request.Scene != "112" || JournalEntry.WizardReady(facts, green,
                            Game1.eventsSeenSinceLastLocationChange.Contains("112"))) && (!match.Request.Ceremony ||
                            TownCeremony.Ready(keys[n], communityBranch, facts, rain, green,
                                Game1.eventsSeenSinceLastLocationChange.Contains(match.Request.Scene))))
                            match.Request.Capture(queue);
                // A compact scan needs only predecessors of the final requested key.
                if (n == last) break;
                try { ReadEntry(keys[n]); }
                catch (Exception ex) { SkipVariant(keys[n]); reliable = false; Error("event conditions", ex); }
                if ((n + 1) % 10 == 0) yield return 0;
            }
            yield return 0;
        }
        if (!full) yield break;
        if (claire != null) storyRisk |= claire.Risk;
        rewards?.RemoveAll(reward => unparsed?.Contains(reward.Id) == true ||
            !routes.TryGetValue(reward.Id, out var rows) || rows.Count != 1 && !(reward.Id == "75160446" && rows.Count == 2));
        void Publish(string id, List<Route> variants)
        {
            bool seen = p.eventsSeen.Contains(id);
            // Leave all candidates in the engine's entry queue, even when a
            // different layout, setting or changed key prevents a suggestion.
            if (sve && FarmOrder.Scene(id) && variants.Any(v => v.FarmVisit == null)) return;
            var farm = variants[0].FarmVisit;
            if (ScriptEvents.Reference(id, seen) is { } note)
            {
                Pages.Add(note);
                return;
            }
            bool safe = true;
            foreach (var route in variants)
                if (!route.Safe || !Visited(route.Map)) { safe = false; break; }
            StorySources.Events.TryGetValue(id, out var scene);
            var kiarra = rsv ? KiarraStory.Find(id) : null;
            var kiwi = rsv ? KiwiStory.Find(id) : null;
            bool? hostOnly = EventRules.HostOnlyForGuest(facts.Host, variants, Partial || unparsed?.Contains(id) == true);
            Func<string, bool> access = id == "0" ? map => map == TownVisit.Museum && MuseumEntrance() :
                kiwi != null ? map => map == kiwi.Map && (seen || (id == KiwiStory.Intro ? KiwiCliff() : Confirmed(map))) :
                kiarra != null ? map => map == kiarra.Map && (seen || KiarraDoor(map)) :
                !seen && firstYear.HasValue && id is FirstYear.Sam or FirstYear.Andy or FirstYear.Lewis
                    ? map => scene?.Map == map && FirstPublicVisit(map) :
                sve && VictorStory.Known(id) && scene?.Map is ExpandedFish.Bridge or CellarOrder.House
                    ? map => map == scene.Map && (seen || StoryEntranceOpen(map)) :
                farm != null ? map => UniqueLocation(map) && Confirmed(map) :
                StoryEntrance.Visits.ContainsKey(id) ? map=>seen || OpeningDoor(id,map) :
                sve && ExpandedFollowUp.Visits.ContainsKey(id) ? map => seen || UniqueLocation(map) && Confirmed(map) :
                rsv && RidgeLanding.For(id) is { } landing ? map=>map==landing.Map && (seen || LandingAccess(landing)) :
                rsv && scene is { Map: RidgeShrine.Falls, Script: false }
                    ? map => map == RidgeShrine.Falls && (seen || FallsEntry(sceneOrigin)) :
                rsv && RidgeCalendar.Visits.TryGetValue(id,out var calendar) && calendar.Map is RidgeVisits.Village or RidgeVisits.Hike
                    ? map=>map==calendar.Map && (seen || Visited(map) || CableVisit(map)) :
                sve && id==Volcano.Scene ? map=>map==Volcano.Map && (seen || summit!=null) :
                sve && id==Cinema.Scene ? map=>map==Cinema.Map && (seen || admission?.Stop!=null) :
                sve && Reef.Place(id)!=null ? map=>map==Reef.Place(id) && (seen || ReefAccess(map)) :
                sve && id == FirstYear.Sophia ? map => map == ExpandedFish.River && (seen || FirstVineyardOpen()) :
                sve && id is Townhouse.Start or Vineyard.Start or FirstYear.Claire or MorrisStory.Shop
                    ? map=>map=="JojaMart" && JojaClose() > 0 :
                sve && id == ExpandedFish.Store ? map => map == Emporium.Map &&
                    (seen || Visited("Town") && ReadTravelAccess().EmporiumDoor) :
                scene is { Script: false } && Interiors.Known(scene.Map) ? FirstVisit(scene.Map) : visited;
            var best = EventRules.Best(variants, access, (int)Game1.season);
            if (id == "112" || kiwi != null || rsv && id == NinjaHouse.Reopen)
            {
                bool verified = (id == "112" || kiwiScan.HasValue) && KiwiStory.Confirmed(id, best.Map, variants.Count,
                    unparsed?.Contains(id) == true, eventCache.GetValueOrDefault(best.Map));
                if (verified) confirmedKiwi.Add(id);
                if (!seen && kiwi != null) best = KiwiStory.Verify(best, verified, access(best.Map));
                if (!seen && id == NinjaHouse.Reopen && !verified)
                    best = EventEntry.Check(best with { Safe = false, HasProgressGate = false, RequiredScene = null },
                        "Confirm the current Ridge visit.");
            }
            if (sve && !seen && id == Cinema.Scene && !Cinema.SceneKey(eventCache.GetValueOrDefault(Cinema.Map),
                variants.Count, unparsed?.Contains(id) == true))
            {
                admission = new(null, null, "Confirm the changed theater scene.", true);
                best = EventEntry.Check(best, admission.Reason);
            }
            bool verifiedKiarra = kiarra != null && kiarraScan.HasValue && KiarraStory.Confirmed(kiarra, best.Map,
                variants.Count, unparsed?.Contains(id) == true, eventCache.GetValueOrDefault(best.Map));
            if (kiarra != null && !seen)
                best = KiarraStory.Verify(best, verifiedKiarra, access(best.Map));
            if (!seen && FirstYear.Known(id))
            {
                best = FirstYear.Verify(best, variants.Count, unparsed?.Contains(id) == true, access(best.Map));
                if (!best.YearOne) ChangedMorris(id);
            }
            if (!seen && sve && id == MorrisStory.Shop)
            {
                if (!confirmedMorrisShop || variants.Count != 1 || unparsed?.Contains(id) == true)
                {
                    ChangedMorris(id);
                    best = FirstYear.UnknownVisit(best);
                }
                else if (best.Locked != "" || best.Uncertain != "" || !access(best.Map))
                    best = best with { HasProgressGate = false };
            }
            if (!seen && sve && (Emporium.Known(id) || MorrisProjects.Known(id)))
            {
                bool skipped = unparsed?.Contains(id) == true;
                bool valid = id == Emporium.Meeting
                    ? Emporium.VerifiedPair(eventCache.GetValueOrDefault("Town"), variants.Count, skipped)
                    : !skipped && variants.Count == 1;
                if (!valid || variants.Any(Emporium.ChangedKey))
                {
                    ChangedMorris(id);
                    if (!Emporium.ChangedKey(best)) best = Emporium.Unverified(best);
                }
                else if (id == Emporium.Meeting && meetingToday) storyRisk |= StoryRisk.Emporium;
            }
            if (!seen && sve && Vineyard.Known(id))
                best = Vineyard.Verify(best, id, variants, unparsed?.Contains(id) == true);
            if (!seen && sve && StarfruitStory.Known(id))
                best = StarfruitStory.Verify(best, id, variants, unparsed?.Contains(id) == true);
            if (!seen && sve && ApplesStory.Known(id))
                best = ApplesStory.Verify(best, id, variants, unparsed?.Contains(id) == true, access(best.Map));
            if (!seen && sve && VictorStory.Known(id))
                best = VictorStory.Verify(best, variants, unparsed?.Contains(id) == true, access(best.Map));
            if (!seen && sve && ClaireStory.Title(id) != null)
                best = claire?.Verify(id, best, access(best.Map)) ?? ClaireStory.Hold(best);
            if (!seen && best.ReserveSlot && rewards is { Count: > 0 })
                best = SlotRewards.Protect(best, rewards, facts.FreeSlots.GetValueOrDefault(), sceneOrigin, time, ReadTravelAccess());
            if (sve && id == ExpandedFish.Beach)
                singleTroutVisit = variants.Count == 1 && best.Map == "Beach" && unparsed?.Contains(id) != true;
            // The pack's town token lives outside the key. Check the same
            // grants as the recipe guide after the real entry queue is built.
            bool recovery = age && GuildRecipes.Recovery(id);
            bool holdRecovery = recovery && !seen && (guildRecipes == null || variants.Count != 1 ||
                !eventCache.TryGetValue(best.Map, out var keys) || !keys.Any(key => guildRecipes.CanRecover(id, best.Map, key)));
            if (recovery) safe = false;
            if (holdRecovery && best.State is State.Now or State.Today)
                best = EventEntry.Check(best, "Confirm the Guild recipe reward and completed town route.");
            if (!seen && best.Uncertain == "" && best.Locked == "" && best.HasProgressGate &&
                best.State is State.Check or State.Now or State.Today)
            {
                if (!access(best.Map)) best = EventEntry.Check(best, "Area access unconfirmed.");
                else if (best.State == State.Check)
                    best = EventEntry.Check(best, "An event condition needs confirmation.");
            }
            // Hidden can review only otherwise actionable trips. A reveal must
            // not turn an unknown script, repeat or duplicate into a new task.
            bool review = best.Locked != "" || best.Uncertain != "";
            bool task = !seen && !holdRecovery && hostOnly != true && EventRules.Suggest(facts, id, review
                    ? best with { State = State.Now, Days = 0, Locked = "", Uncertain = "" } : best,
                review || access(best.Map), sve, rsv, age);
            if (task && JournalRoutes.Duplicates(id, activeQuest)) task = false;
            if (sve && id == Vineyard.Night)
                vineyardEvening = task && !review && best.State is State.Now or State.Today;
            var state = seen || hostOnly == true ? State.Reference : best.State;
            var (name, origin) = EventName(id, sve, rsv, age);
            if (farm != null)
            {
                name = farm.Title;
                origin = "SVE";
            }
            string pack = scene?.Pack ?? origin ?? StoryRules.EventPack(id);
            bool optional = hostOnly == true || scene?.Optional == true || farm != null;
            bool uncertainRoute = hostOnly == null || scene == null || optional || best.State == State.Check ||
                best.Uncertain != "" || !best.HasProgressGate && !task;
            History history = seen ? History.Complete : uncertainRoute ? History.Unknown : History.Incomplete;
            // Only show ordinary friendship windows in familiar places by default.
            // Even a simple key can sit behind a pack-specific story patch.
            if (name != null || best.Map == SpiritRoute.Map) safe = false;
            string destination = EventPlace(best.Map);
            string title = (name ?? best.Person ?? "Event " + id) + " • " + destination;
            if (body.Capacity > 8192) body = new(512);
            const string hostNote = "Only the farm host can trigger the listed visits. This scene is optional for farmhands.";
            body.Clear().Append(seen ? "Recorded as seen. The entry conditions below reflect your current farm." :
                hostOnly == true ? hostNote :
                "Unseen. Enter the location when the conditions match. Opening hours, festivals or another event can prevent entry.")
                .Append("\n\n");
            if (variants.Count == 1) DescribeRoute(variants[0], access);
            else
            {
                // Preserve original order within each group of matching and other routes.
                bool first = true;
                for (int pass = 0; pass < 2; pass++)
                    foreach (var route in variants)
                    {
                        if ((route.Map == best.Map && route.State == best.State) != (pass == 0)) continue;
                        if (!first) body.Append("\n\nOR\n\n");
                        DescribeRoute(route, access);
                        first = false;
                    }
            }
            if (Emporium.ChangedKey(best) && !variants.Any(Emporium.ChangedKey))
                body.Append("\n\n").Append(best.Uncertain);
            if (best.Uncertain == SlotRewards.Warning)
                body.Append("\n\n").Append(SlotRewards.Warning);
            if (!seen && hostOnly == true)
                body.Append("\n\nYour farmer has no record of this scene. The host's progress is separate.");
            else if (!seen && optional)
                body.Append("\n\nConditional route. Earlier choices, relationship paths or settings can exclude this scene. It is not required for the total.");
            else if (!seen && uncertainRoute)
                body.Append("\n\nThe entry route needs confirmation before this counts as missing.");
            string[] links = variants.Count == 1 ? variants[0].Links : variants.SelectMany(r => r.Links).Distinct().ToArray();
            var followUp = sve && ExpandedFollowUp.Visits.TryGetValue(id, out var expandedVisit) &&
                expandedVisit.Map == best.Map && (seen || best.HasProgressGate) && ExpandedRoutesInstalled()
                ? expandedVisit : null;
            if (followUp != null)
            {
                body.Append("\n\n").Append(followUp.Advice);
                links = links.Concat(followUp.Links).Distinct().ToArray();
            }
            if (sve && id==MarlonSupplies.Scene)
            {
                body.Append("\n\n").Append(MarlonSupplies.Unlock).Append("\n\n").Append(MarlonSupplies.Donate);
                links=links.Append("order-guide:"+MarlonSupplies.Order).Append("event:"+MarlonSupplies.End).ToArray();
            }
            if (age && id == "9280007" && !seen)
                body.Append(facts.Seen("9280008")
                    ? "\n\nThe decision is already recorded. A later request may remain in the journal. Check your current progress."
                    : "\n\nReturn to the farm before taking a Slime Soul into the research wing. This keeps the handoff available for the request.");
            if (recovery && !seen)
            {
                body.Append("\n\nComplete the Community Center or Joja projects and see both siblings' 2, 4, 6 and 8 heart scenes. Dating is optional.");
                if (holdRecovery) body.Append(" The recipe visit is unconfirmed.");
            }
            if (age && id == "9280008" && !seen)
            {
                links = links.Prepend("quest:9280006").ToArray();
                if (!facts.Seen("9280007"))
                {
                    links = links.Prepend("event:9280007").ToArray();
                    body.Append("\n\nVisit the farm for the request first. Carrying a Slime Soul into the research wing early can trigger this decision before the request arrives.");
                }
                else body.Append("\n\nTake a Slime Soul into the research wing inside the Adventurer's Guild. Check the crafting page for Life Essence and Slime Gems.");
            }
            if (sve && id == "6951319")
                body.Append("\n\nReach the caldera at the top of the Volcano Dungeon on Ginger Island.");
            if (sve && id == "908070") links = links.Prepend("sve:grove").ToArray();
            if (sve && id is ExpandedFish.Farm or ExpandedFish.Town && ExpandedRoutesInstalled())
                body.Append("\n\n").Append(id == ExpandedFish.Farm ? ExpandedFish.FarmHint :
                    ExpandedFish.TownHint(communityBranch, ExpandedFish.HasIntroduction(facts.Seen)));
            if (!safe) body.Append("\n\nEvent ID • ").Append(id);
            if (seen || hostOnly == true)
            {
                Add("event:" + id, Subject.Events, title, body.ToString(), state, history, hidden: !safe, links: links,
                    source: pack, guideOnly: true, relationships: best.Relationships,
                    pack: pack, catalogue: scene?.Script != true, optionalGoal: hostOnly == true,
                    locked: seen ? "" : hostNote);
                if (kiarra != null)
                    Pages[^1] = KiarraStory.Guide(Pages[^1], id, kiarraScan, verifiedKiarra, facts.Seen);
                return;
            }
            string action = best.Task != "" ? best.Task : best.Person != null ? $"Catch {best.Person}'s event" : $"Enter {destination}";
            var steps = new List<string>();
            if (sve && MorrisProjects.Known(id) && task && !review && name != null)
                action = name;
            if (farm != null)
            {
                action = farm.Step(id) + " • " + farm.Title;
                steps.Add(farm.Step(id) + ".");
                body.Append("\n\n").Append(farm.Guide);
                links = links.Append(journalOrders.GetValueOrDefault(farm.Key) ?? "order-guide:" + farm.Key).Distinct().ToArray();
            }
            if (followUp != null)
            {
                action = followUp.Title;
                steps.Add(followUp.Advice);
            }
            if (StoryEntrance.Visits.TryGetValue(id,out var opening) && opening.Map==best.Map)
            {
                string path=id!=StoryEntrance.Mines ? "" : ReadTravelAccess().OriginalMine ?
                    "Head for the main mine entrance by the mountain lake. " :
                    "Go north from the mountain lake to Adventurer Summit and use the main mine entrance. ";
                steps.Add(path+opening.Advice);
                body.Append("\n\n").Append(path).Append(opening.Advice);
                if (opening.Link!="") links=links.Append(opening.Link).Distinct().ToArray();
            }
            if (HomeVisit.Visits.TryGetValue(id,out var homeVisit) && homeVisit.Map==best.Map)
            {
                steps.Add(homeVisit.Advice);
                body.Append("\n\n").Append(homeVisit.Advice);
            }
            if (rsv && RidgeCalendar.Visits.ContainsKey(id))
            {
                if (id==RidgeCalendar.Irene) steps.Add(RidgeCalendar.Calendar);
                if (RidgeCalendar.Approach(best.Map) is { } approach && !Visited(best.Map) && CableVisit(best.Map))
                {
                    steps.Add(approach);
                    body.Append("\n\n").Append(approach);
                }
            }
            if (sve && id==MarlonSupplies.Scene && task && !review)
            {
                action="Unlock Marlon's board request";
                steps.Add("As host, enter Pelican Town. The visit can be silent. Check future board rotations for the request.");
            }
            if (sve && id==Volcano.Scene && best.Map==Volcano.Map && ExpandedRoutesInstalled())
            {
                bool gate=Game1.MasterPlayer.mailReceived.Contains(Volcano.Gate);
                if (!VolcanoFloor.OnIsland(Game1.currentLocation?.Name ?? ""))
                    body.Append("\n\nTravel to Ginger Island and follow the north path from the dock.");
                foreach (string line in climbing?.Directions() ?? Volcano.Steps(gate))
                {
                    steps.Add(line);
                    body.Append("\n\n").Append(line);
                }
                links=links.Append("unlock:boat").Distinct().ToArray();
                if (summit?.Choice==Volcano.Climb) action="Attempt the volcano climb";
            }
            if (sve && (Reef.Place(id)==best.Map || id is Reef.Reminder or Reef.Rune or Reef.Intro or Reef.Invite) && ExpandedRoutesInstalled())
            {
                string originMap=Game1.currentLocation?.Name ?? "";
                foreach (string line in Reef.Directions(id,originMap,ReadTravelAccess().ReefEntrance,facts.Seen))
                {
                    steps.Add(line);
                    body.Append("\n\n").Append(line);
                }
                string? prev=id switch
                {
                    Reef.Guest => facts.Seen(Reef.Rune) ? Reef.Rune : Reef.Invite,
                    Reef.Intro or Reef.Reminder => Highlands.Reward,
                    Reef.Rune or Reef.Invite => Reef.Intro,
                    Reef.Day or Reef.Late => Reef.Invite,
                    _=>null
                };
                if (prev!=null) links=links.Append("event:"+prev).Distinct().ToArray();
            }
            if (sve && id==Cinema.Scene && admission is { } movie)
            {
                foreach (string line in movie.Directions(HostProjectReady(Townhouse.Theater),facts.Seen("191393"),p.spouse=="Claire"))
                {
                    steps.Add(line);
                    body.Append("\n\n").Append(line);
                }
                links=links.Concat(ItemLinks(Cinema.Ticket)).Distinct().ToArray();
            }
            if (sve && Townhouse.Place(id)==best.Map && ExpandedRoutesInstalled() && !Emporium.ChangedKey(best))
            {
                string direction=Townhouse.Advice(id);
                if (id==Townhouse.Visit && Game1.currentLocation?.Name==Townhouse.Map)
                    direction="Return to Town at [13,28]. Walk east into the property again at [113,50].";
                steps.Add(direction);
                // On the Joja path MorrisProjects supplies the current order
                // or reward details in the guide, including on a guest.
                if (id == Townhouse.Visit || communityBranch != CommunityBranch.Joja)
                    body.Append("\n\n").Append(direction);
                string link=id switch
                {
                    Townhouse.Offer => "project:theater",
                    Townhouse.Visit => "event:"+Townhouse.Update,
                    _ => journalOrders.GetValueOrDefault(Townhouse.Order,"order-guide:"+Townhouse.Order)
                };
                links=links.Append(link).Distinct().ToArray();
            }
            if (sve && id is LegendaryTrio.Invite or LegendaryTrio.Meeting or LegendaryTrio.Return && ExpandedRoutesInstalled())
            {
                string step=id switch
                {
                    LegendaryTrio.Invite => "Enter the farm to receive Marlon's invitation. Plan a late Guild visit afterward.",
                    LegendaryTrio.Meeting => LegendaryTrio.Approach,
                    _ => "Return to the farm after the three deliveries to see the follow-up."
                };
                steps.Add(step);
                body.Append("\n\n").Append(step);
                if (id==LegendaryTrio.Invite)
                    links=links.Concat(new[]{"event:"+Badlands.Treasure,"event:"+Highlands.Return,"event:1337731",
                        "event:181091231","event:1004200"}).Distinct().ToArray();
            }
            if (sve && (Highlands.Place(id) == best.Map || id is Highlands.Intro or Highlands.Reward) && ExpandedRoutesInstalled())
            {
                foreach (var step in Highlands.Directions(id,Game1.currentLocation?.Name ?? "",stock.Bag(Highlands.Key)>0,
                    facts.Seen(Highlands.Marker),stock.Count(Highlands.Key)>0))
                {
                    steps.Add(step);
                    body.Append("\n\n").Append(step);
                }
                if (Highlands.Place(id) != null && !facts.Seen(Highlands.Boat))
                    links = links.Append("event:" + Highlands.Boat).ToArray();
                if (id == Highlands.Reward)
                    links = links.Append("event:" + ExpandedFollowUp.Wand).Distinct().ToArray();
                if (id is Highlands.Meet or Highlands.Free)
                    links = links.Append("stock:(O)" + Highlands.Key).Distinct().ToArray();
            }
            if (sve && id is Badlands.Unlock or Badlands.Arrival or Badlands.Treasure && ExpandedRoutesInstalled())
            {
                foreach (var step in Badlands.Directions(id, Game1.currentLocation?.Name ?? ""))
                {
                    steps.Add(step);
                    body.Append("\n\n").Append(step);
                }
                if (id == Badlands.Unlock)
                {
                    foreach (var prior in Badlands.Required(Has(CommunityProgress.Membership)))
                    {
                        body.Append(facts.Seen(prior) ? "\nMet   " : "\nNeeded   ").Append(facts.EventLabel?.Invoke(prior) ?? prior);
                        links = links.Append("event:" + prior).ToArray();
                    }
                }
                else links = links.Append("event:" + Badlands.Unlock).ToArray();
            }
            if (sve && (Pondwood.Place(id) == best.Map || id == Pondwood.Unlock) && ExpandedRoutesInstalled())
            {
                foreach (var direction in Pondwood.Directions(id,Game1.currentLocation?.Name ?? ""))
                {
                    steps.Add(direction);
                    body.Append("\n\n").Append(direction);
                }
                if (id is "3691375" or "3691376")
                    links = links.Append(id == "3691375" ? "event:3691374" : "event:3691375").ToArray();
                if (id != Pondwood.Unlock && !facts.Seen(Pondwood.Unlock))
                    links = links.Append("event:" + Pondwood.Unlock).ToArray();
            }
            if (sve && ForestVisits.Place(id) == best.Map && ExpandedRoutesInstalled())
            {
                var path = ForestVisits.Directions(id);
                steps.Add(path);
                body.Append("\n\n").Append(path);
            }
            if (rsv && RidgeVisits.Scene(best.Map) == id && RidgeVisits.Directions(id) is { } entrance)
            {
                body.Append("\n\n").Append(entrance);
                steps.Add(entrance);
            }
            if (best.Map == SpiritRoute.Map && SpiritRoute.Scene(id))
            {
                body.Append("\n\n").Append(SpiritRoute.Approach);
                steps.Add(SpiritRoute.Approach);
            }
            if (best.Task != "") steps.Add(best.Task);
            if (best.Days is > 0)
            {
                body.Append(best.Days == 1 ? "\n\nNext matching date tomorrow, assuming other conditions hold." :
                    $"\n\nNext matching date in {best.Days} days, assuming other conditions hold.");
                steps.Add(best.Days == 1 ? "Try tomorrow" : $"Try in {best.Days} days");
            }
            if (best.Window != "") steps.Add(best.Window);
            if (state is State.Check or State.Blocked && best.Days == null)
            {
                if (!access(best.Map)) steps.Add("Confirm access first");
                EventRules.AddMissingSteps(best.Description, steps);
            }
            if (sve && SwampRoute.Region(best.Map))
                steps.AddRange(SwampRoute.Directions(Game1.currentLocation?.Name, best.Map));
            if (id == TownVisit.Winter && best.Map == "BusStop" && triggers.TryGetValue(best, out var winterKey) &&
                winterKey.FirstOrDefault().Command == "a") steps.Add(TownVisit.Approach);
            if (id == "0" && best.Map == TownVisit.Museum)
                steps.Add("Go to the museum south of the blacksmith. Take a new artifact or mineral for your first donation.");
            if (id == "1000035" && best.Map == InkTrail.Basement && access(best.Map))
                steps.Add("Use the stairs in the southwest corner of the Wizard's Tower.");
            if (id == InkTrail.Return && best.Map == InkTrail.Tower && Has("hasPickedUpMagicInk"))
            {
                string path = HutExit() ? "Step on the portal at (11, 11) inside the hut. Take the stairs up from the basement." :
                    "Visit the Wizard's Tower in western Cindersap Forest before 11 pm to return the ink.";
                body.Append("\n\n").Append(path);
                steps.Add(path);
            }
            if (best.Landing is { } arrival) steps.Add(arrival.Directions);
            else steps.Add("Enter " + destination);
            Requirement[]? supplies = null;
            if (task && !review && best.Landing is { } through && triggers.ContainsKey(best))
                RouteHint("event:"+id,through.Visit);
            else if (task && !review && id==Volcano.Scene && summit!=null && triggers.ContainsKey(best))
                RouteHint(Volcano.Id,summit);
            else if (task && !review && id==Cinema.Scene && admission is { Stop:{ } visit } &&
                triggers.ContainsKey(best))
            {
                if (admission.Bring is { } ticket) supplies=new[]{ticket};
                RouteHint(Cinema.Id,visit);
            }
            else if (task && !review && id is not (Cinema.Scene or Volcano.Scene) && triggers.TryGetValue(best, out var conditions) &&
                GroupHints.Scene(best, conditions, SceneWindow, facts.Carried, out var bring) is { } trip)
            {
                if (bring.Length > 0) supplies = bring.Select(item => ForTask(item, 1)).ToArray();
                if (id == TownVisit.Winter && best.Map == "BusStop" && conditions.FirstOrDefault().Command == "a")
                    trip = trip with { Note = TownVisit.Approach };
                RouteHint("event:" + id, trip);
            }
            Add("event:" + id, Subject.Events, title, body.ToString(), state, history,
                EventRules.ActivePlaces(variants, access), !safe,
                links, source: pack, action: action,
                hint: best.Task != "" || best.Person != null ? destination : best.Window != "" ? best.Window : name ?? destination,
                days: best.Days, steps: steps.ToArray(), needs: supplies,
                seasonal: best.YearOne ? null : EventRules.Seasonal(variants, best, (int)Game1.season, day),
                guideOnly: !task, relationships: best.Relationships,
                uncertain: best.Uncertain, locked: best.Locked,
                pack: pack, catalogue: scene?.Script != true && farm == null, entryBlocks: best.EntryBlocks,
                requiresEvent: history == History.Incomplete && scene is { Script: false } && !optional
                    ? StoryImpact.Required(id, variants) : null);
            if (kiarra != null)
                Pages[^1] = KiarraStory.Guide(Pages[^1], id, kiarraScan, verifiedKiarra, facts.Seen);
            if (best.YearOne)
                Pages[^1] = FirstYear.Guide(Pages[^1], id, facts.Year, season, day, time, facts.JojaClose, facts.Seen,
                    facts.Points, morrisClosed: facts.MorrisSocialClosed);
        }
        int i = 0;
        var reported=new HashSet<string>(StringComparer.Ordinal);
        if ((sve || age) && (full || prefs.SecretsEnabled || StoryLetter.All.Any(l=>Tracked("event:"+l.Id))))
            Try("story letters",()=>StoryLetters(facts,letters,reported));
        if (full || prefs.SecretsEnabled) Try("day letters",()=>DayMail(facts,reported,routes.ContainsKey("528013")));
        foreach (var (id, variants) in routes)
        {
            try { Publish(id, variants); }
            catch (Exception ex) { Error("event page", ex); }
            if (++i % 25 == 0) yield return 0;
        }
        if (sve && !p.eventsSeen.Contains("908070"))
        {
            string[] ids = { "7502582", "8050109", "6951319" };
            string text = "Known prerequisites for the grove introduction.\n" +
                (Has("galaxySword") ? "Met" : "Needed") + " • Galaxy discovery\n" +
                string.Join("\n", ids.Select(id => (p.eventsSeen.Contains(id) ? "Met" : "Needed") + " • " + EventName(id, sve, rsv, age).Name)) +
                "\n\nAfter all four steps, enter the farm between 6 and 9 am on a regular morning. If married to the Wizard, use the farmhouse instead. Check for special days and other events.";
            Add("sve:grove", Subject.Unlocks, "Enchanted Grove", text,
                EventRules.Grove(p.eventsSeen.Contains, Has) ? State.Check : State.Blocked, History.Incomplete, hidden: true,
                links: ids.Append("908070").Select(x => "event:" + x).ToArray(), source: "SVE", guideOnly: true);
        }
        foreach (string id in p.eventsSeen.ToArray())
            if (StoryCache.ValidId(id) && id != "-1" && !routes.ContainsKey(id) && !reported.Contains(id))
            {
                if (ScriptEvents.Reference(id, true) is { } marker)
                {
                    Pages.Add(marker);
                    if (++i % 25 == 0) yield return 0;
                    continue;
                }
                var (label, source) = EventName(id, sve, rsv, age);
                StorySources.Events.TryGetValue(id, out var archived);
                string pack = archived?.Pack ?? source ?? StoryRules.EventPack(id);
                Add("event:" + id, Subject.Events, label ?? StorySceneTitle(id, archived),
                    $"The save marks event {id} as seen. No active entry route was found." +
                    (archived?.Script == false ? "\n\n" + StoryLocation(archived) :
                        "\n\nThis may be a script marker or a repeated transition. It is excluded from completion totals."),
                    history: History.Complete, hidden: true, source: pack, guideOnly: true,
                    pack: pack, catalogue: archived?.Script == false);
                if (++i % 25 == 0) yield return 0;
            }
    }

    private static string EventPlace(string map) => map switch
    {
        "Custom_GE_MonsterResearchWing" => "Monster Research Wing",
        "Custom_Ridgeside_RidgesideVillage" => "Ridgeside Village",
        KiarraDoors.Office => "Ridgeside Village Administration",
        KiarraDoors.Store => "Heaps Store",
        KiarraDoors.Upstairs => "Heaps Store upstairs",
        RidgeLanding.Station => "Cable car station",
        RidgeCalendar.Cliff => "Ridgeside cliff",
        "Custom_Ridgeside_RSVNinjaHouse" => "Ninja House",
        "Custom_Ridgeside_RidgeForest" => "Ridge Forest",
        RidgeVisits.House => "Cliff house",
        RidgeVisits.Greenhouse => "Community greenhouse",
        RidgeVisits.Hall => "Hotel event hall",
        ForestVisits.Spring => "Sprite Spring",
        ForestVisits.Woods => "Junimo Woods",
        Pondwood.Station => "Pondwood station",
        Pondwood.Village => "Pondwood",
        Pondwood.House => "Scarlett's house",
        Badlands.Post => "Castle Village Outpost",
        Badlands.Rail => "Desert Railway",
        Badlands.Cave => "Treasure Cave",
        Highlands.Field => "Highlands",
        Highlands.Cave => "Highlands Cavern",
        Highlands.Post => "Highlands Outpost",
        Highlands.Prison => "Highlands Prison",
        Townhouse.Map => "Morris's property",
        Emporium.Map => "Joja Emporium",
        Vineyard.Original => "Aurora Vineyard",
        Vineyard.Restored => "Restored Aurora Vineyard",
        Cinema.Map => "Movie Theater",
        Reef.Map => "Fable Reef",
        Reef.Room => "First Slash guest room",
        SpiritRoute.Map => "Spirit Realm",
        "Custom_AdventurerSummit" => "Adventurer Summit",
        "Custom_GrandpasShedRuins" => "Grandpa's Shed ruins",
        "Custom_GrandpasShed" => "Grandpa's Shed",
        "ScienceHouse" => "Robin's carpenter shop",
        "ManorHouse" => "Mayor Lewis' manor",
        "AnimalShop" => "Marnie's ranch",
        "SamHouse" => "Jodi's house",
        "BoatTunnel" => "Back room of Willy's shop",
        "Mine" => "Mountain mine",
        "ArchaeologyHouse" => "Museum",
        "AdventureGuild" => "Adventurer's Guild",
        "WizardHouse" => "Wizard's Tower",
        InkTrail.Basement => "Wizard's basement",
        "FarmHouse" => "Farmhouse",
        "SeedShop" => "Pierre's store",
        "BusStop" => "Bus Stop",
        "CommunityCenter" => "Community Center",
        "JojaMart" => "JojaMart",
        "Caldera" => "Volcano Caldera",
        _ => Place(map)
    };

    private static (string? Name, string? Pack) EventName(string id, bool sve, bool rsv, bool age)
    {
        if (id == TownCeremony.Center) return ("Community Center celebration", "Base");
        if (id == TownCeremony.Joja) return ("Joja ceremony", "Base");
        if (StoryEntrance.Visits.TryGetValue(id,out var opening)) return (opening.Title,"Base");
        if (HomeVisit.Visits.TryGetValue(id,out var home)) return (home.Title,"Base");
        if (age && (id.StartsWith("92800") || id.StartsWith("82800")))
            return (id switch
            {
                "9280001" => "Guild expansion",
                "9280002" => "Guild visit",
                "9280004" => "Guild introduction",
                "9280005" => "Research wing introduction",
                "9280006" => "Slime Gem research",
                "9280007" => "Research follow-up",
                "9280008" => "Slime Soul research",
                GuildRecipes.SoulsVisit => "Guild research recipes",
                GuildRecipes.SeedsVisit => "Slime Heart Seeds recipe",
                "9280011" or "9280012" => "The Wizard's help",
                "9280020" => "True Slime Energy",
                _ => null
            }, "AGE");
        if (rsv && KiwiStory.Find(id) is { } kiwi) return (kiwi.Title, "RSV");
        if (rsv && KiarraStory.Find(id) is { } kiarra) return (kiarra.Title, "RSV");
        if (rsv && (id.StartsWith("7516") || id.StartsWith("9462")))
            return (id switch
            {
                "75160186" => "Ridgeside introduction",
                "75160187" => "Ridge Forest introduction",
                _ when RidgeCalendar.Visits.TryGetValue(id,out var visit) => visit.Title,
                "75160190" => "Minecart repairs",
                "75160191" => "Minecart follow-up",
                "75160207" => "Village order board",
                "75160254" => "Daia's introduction",
                "75160255" => "Daia's request follow-up",
                "75160258" => "Seven crystals",
                "75160264" => "Ninja order board",
                _ => null
            }, "RSV");
        if (!sve) return (null, null);
        if (id == MorrisStory.Shop) return ("Morris at four hearts", "SVE");
        if (FirstYear.Title(id) is { } firstYear) return (firstYear, "SVE");
        if (Vineyard.Title(id) is { } vineyard) return (vineyard, "SVE");
        if (StarfruitStory.Title(id) is { } apples) return (apples, "SVE");
        if (ApplesStory.Title(id) is { } friendship) return (friendship, "SVE");
        if (VictorStory.Title(id) is { } victor) return (victor, "SVE");
        if (ClaireStory.Title(id) is { } claireTitle) return (claireTitle, "SVE");
        if (id == ExpandedFish.Farm) return ("Willy's fishing visit", "SVE");
        if (id == ExpandedFish.Town) return ("A fishing discovery", "SVE");
        if (ExpandedFollowUp.Visits.TryGetValue(id, out var visitData)) return (visitData.Title, "SVE");
        if (EventEntry.FollowUps.TryGetValue(id, out var follow)) return (follow.Title, "SVE");
        string? topic = id switch
        {
            "1000034" => "Meet Marlon at the guild",
            "7502582" => "Meet Alesia at the guild",
            "8050107" => "Railroad boulder",
            "8050108" => "Discuss the boulder with Clint",
            "8050109" => "Railroad repair follow-up at home",
            "6951319" => "Meet Lance at the volcano summit",
            MarlonSupplies.Scene => "Marlon's board request",
            "1724095" => "Visit the Wizard after his shrine letter",
            MorrisProjects.Desk => "Morris at eight hearts",
            MorrisProjects.News => "Optional theater announcement",
            MorrisProjects.Election => "Morris's election plans",
            Townhouse.Offer => "Morris's townhouse plans",
            Townhouse.Start => "Morris's Iron Bar request",
            Townhouse.Visit => "Visit the finished townhouse",
            Emporium.Meeting => "Town visit • friendship loss",
            ExpandedFish.Store => "First Emporium visit",
            Emporium.Connection => "Emporium connection",
            Emporium.Offer => "Vineyard offer",
            Cinema.Scene => "First theater visit",
            Reef.Intro => "Lance's island visit",
            Reef.Reminder => "Lance's optional reminder",
            Reef.Rune => "The Wizard's rune",
            Reef.Guest => "Meet Jolyne",
            Reef.Invite => "Lance's invitation",
            Reef.Day => "Lance's daytime visit",
            Reef.Late => "Lance's optional evening visit",
            "908070" => "Enchanted Grove introduction",
            "908071" => "Grove visit with the Wizard",
            "908072" => "Grove entrance",
            "908073" => "Guild connection",
            "908074" => "Farm connection",
            Badlands.Unlock => "Open the northeast portal",
            LegendaryTrio.Invite => "Marlon's invitation",
            LegendaryTrio.Meeting => "Late Guild meeting",
            LegendaryTrio.Return => "Legendary Trio follow-up",
            Badlands.Arrival => "Meet the guards",
            Badlands.Treasure => "Cross the Badlands",
            Badlands.WeaponMarker or Badlands.ScheduleMarker => "Chest spawn record",
            Highlands.Chest => "Highlands outpost record",
            Highlands.Intro => "Board Marlon's boat",
            Highlands.Crops => "Start Monster Crops",
            Highlands.Reward => "Advance the Monster Crops reward",
            Highlands.Study => "Monster studies with Lance",
            Highlands.Meet => "Meet the prisoner",
            Highlands.Free => "Bring the Golden Key",
            Highlands.Marker => "Golden Key record",
            ForestVisits.FirstWoods => "First visit",
            ForestVisits.FirstSpring => "Record a first visit",
            "908076" or "908077" => "Grove connection",
            "1000007" => "Abigail's visit",
            Pondwood.Unlock => "Open the Pondwood train",
            Pondwood.Arrival => "Record a train arrival",
            "3691374" or "3691375" or "3691376" or "SVE.Scarlett.10heart.p2" or "SVE.Scarlett.14heart.p2" => "Visit with Scarlett",
            "8402752" => "Winery",
            "2554901" => "Explore Grandpa's Shed",
            "2554902" => "Shed inspection",
            "2554903" => "Shed repairs",
            _ => null
        };
        return topic != null || id.StartsWith("653601") || id.StartsWith("818529") || id.StartsWith("90807")
            || id.StartsWith("321987") || id.StartsWith("777600") || id.StartsWith("369137") || id.StartsWith("59789")
            ? (topic, "SVE") : (null, null);
    }
}
