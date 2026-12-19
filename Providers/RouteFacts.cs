using StardewValley;
using StardewValley.Buildings;
using StardewValley.Tools;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    // These hints are valid for one scan only. A later prerequisite or
    // seasonal check can still veto the trip before publication.
    private readonly Dictionary<string, Trip> routeHints = new(StringComparer.Ordinal);
    private void RouteHint(string id, Trip trip) => routeHints[id] = trip;

    // The compact scan skips Calendar. Read the same replacement dates for
    // fishing, gathering and routing without evaluating mod conditions.
    private (bool Market, bool Desert)? replacements;
    private (bool Market, bool Desert) Replacements()
    {
        if (replacements is { } known) return known;
        string? location = Game1.currentLocation?.Name;
        var festivals = DataLoader.PassiveFestivals(Game1.content);
        bool Scheduled(string key) => festivals.TryGetValue(key, out var f) &&
            (f == null || RouteFacts.FestivalDay(f.Season == Game1.season, day, f.StartDay, f.EndDay));
        replacements = (location == "BeachNightMarket" || Scheduled("NightMarket"),
            location == "DesertFestival" || Scheduled("DesertFestival"));
        return replacements.Value;
    }

    // AGE patches the Mine entrance after the introduction and the Bus Stop
    // trapdoor when the room quest starts. A first visit can be its objective.
    private bool GuildEntrance(string map) => map switch
    {
        "Custom_GE_FlowerParadise" => JournalVisited("Mine") && Utility.HasAnyPlayerSeenEvent("8280004"),
        "Custom_GE_MonsterHouse" => Utility.HasAnyPlayerSeenEvent("8280021") || Utility.HasAnyPlayerSeenEvent("8280022") ||
            p.questLog.Any(q => q != null && !q.destroy.Value && !q.completed.Value && q.id.Value == "8280021"),
        _ => false
    };

    private void BuilderTrip(string id, string map, int price)
    {
        if (map == "WizardHouse")
            RouteHint(id, new(map, Minutes: 20, Choice: "construction", Cost: price, Note: "Confirm the site at the construction book."));
        else if (map == "ScienceHouse" && day % 7 != 2 && RecipientMap("Robin") == map)
        {
            int close = PersonWindow("Robin", map, day % 7 == 5 ? 1600 : 1700);
            if (close > 900)
                RouteHint(id, new(map, 900, close, 20, "construction", price,
                    "Confirm Robin is at the counter and the site is free."));
        }
    }

    private bool Carried<T>() where T : Tool => p.Items.OfType<T>().Any(t => ExistingId(t) is { } id && stock.Bag(id) > 0);
    private bool WoodsAxe() => p.Items.OfType<Axe>().Any(a =>
        a.UpgradeLevel >= 2 && ExistingId(a) is { } item && stock.Bag(item) > 0);

    private Func<Trip, string, Trip?> AccessChecks(string here, bool axe)
    {
        bool expanded = Mod("FlashShifter.StardewValleyExpandedCP");
        bool festival = JournalFestival;
        bool earlyShop = Has("willyHours");
        bool wednesday = day % 7 != 3 || Utility.HasAnyPlayerSeenEvent("191393");
        var (nightMarket, desertFestival) = casts.Count != 0 || potMaterials.Count != 0 || observations.Count != 0
            ? Replacements() : default;
        var host = Game1.MasterPlayer;
        bool HasAccess(string map, string id, bool visited) => map switch
        {
            _ when id == "event:" + KiwiStory.Intro => map == RidgeCalendar.Cliff && KiwiCliff(),
            DaiaOrder.Map => NinjaEntry(),
            _ when id.StartsWith("event:", StringComparison.Ordinal) && KiarraStory.Find(id[6..]) is { } visit =>
                map == visit.Map && KiarraDoor(map),
            _ when StoryEntrance.First(id) => OpeningDoor(id[6..],map),
            RidgeVisits.Village or RidgeVisits.Hike when id.StartsWith("event:",StringComparison.Ordinal) &&
                RidgeCalendar.Visits.TryGetValue(id[6..],out var calendar) && calendar.Map==map => visited || CableVisit(map),
            Cinema.Map => (id==Cinema.Id && admission?.Stop!=null && !p.eventsSeen.Contains(Cinema.Scene) ||
                id==Cinema.Award && ticketVisit?.Stop!=null && !p.achievements.Contains(36)) && !TheaterChanged(),
            Reef.Map or Reef.Room => Reef.Task(id) && ReefAccess(map),
            "JojaMart" when id is "event:"+Townhouse.Start or "event:"+Vineyard.Start or "event:"+FirstYear.Claire or MorrisStory.ShopPage => JojaClose() > 0,
            ExpandedFish.River when id == "event:" + FirstYear.Sophia => FirstVineyardOpen(),
            Townhouse.Map => Utility.hasFinishedJojaRoute() && InteriorAccess(map),
            Emporium.Map => ReadTravelAccess().EmporiumDoor &&
                (visited || id == "event:" + ExpandedFish.Store && JournalVisited("Town")),
            SpiritRoute.Map => id == SpiritRoute.Guide && here == SpiritRoute.Map || SpiritEntrance(),
            // The catalogue only registers an unfamiliar water on hidden pages.
            RidgePond.Map => RidgeWater(map, true),
            RidgeShrine.Falls when id.StartsWith("event:", StringComparison.Ordinal) => FallsEntry(here),
            RidgeShrine.Falls when id == SpiritRoute.Guide => ShrineApproach(),
            RidgeShrine.Falls when id != RidgeShrine.Guide => RidgeWater(map, true),
            _ when Interiors.Known(map) => InteriorAccess(map),
            _ when GroupStops.RemoteAccess(here, map, visited) => true,
            "Woods" when id == "quest:29" => WoodsEntrance(),
            "Woods" => here == "Woods" || axe && WoodsAxe(),
            "Custom_Ridgeside_SummitFarm" => host.mailReceived.Contains("RSV.FixedMinecart"),
            RidgeShrine.Falls when id == RidgeShrine.Guide => ShrineBridge(),
            "CommunityCenter" => Game1.MasterPlayer.mailReceived.Contains("ccDoorUnlock") &&
                !Game1.MasterPlayer.mailReceived.Contains(CommunityProgress.Membership),
            "AbandonedJojaMart" => id.StartsWith("bundle:", StringComparison.Ordinal) || id == "community:Store",
            "BoatTunnel" => Has("willyBackRoomInvitation") || Game1.MasterPlayer.mailReceived.Contains("willyBoatFixed"),
            "WizardHouse" => Has("wizardJunimoNote") || Has("canReadJunimoText") || visited || id == "community:next",
            "Sewer" when id is "quest:28" or "quest:928000111" or "quest:928000151" => SewerEntrance(),
            "Sewer" => p.hasRustyKey,
            "AdventureGuild" => Has("guildMember") || id == "quest:16" && Has("guildQuest"),
            "Custom_GE_MonsterResearchWing" or "Custom_GE_ZinniaRoom" =>
                Has("guildMember") && p.eventsSeen.Contains("9280002"),
            "Custom_GE_FlowerParadise" or "Custom_GE_MonsterHouse" => GuildEntrance(map),
            _ => false
        };
        bool FriendshipAccess(string map, bool visited)
        {
            if (RouteFacts.DoorFriendship(map) is not { } rule ||
                !visited && map.StartsWith("Custom_", StringComparison.Ordinal)) return false;
            int points = p.friendshipData.TryGetValue(rule.Person, out var f) ? f.Points : 0;
            return RouteFacts.FriendlyDoor(season, points, rule.Required);
        }
        Trip? AccessibleTrip(Trip hint, string id)
        {
            if (hint.Choice == FestivalBoard.Choice)
                return MarlonPresent() && !p.team.acceptedSpecialOrderTypes.Contains(FestivalBoard.Type) &&
                    MarlonVisit() == hint ? hint : null;
            bool harvestInterior = HarvestRoute.Interior(hint.Map) && hint.Choice.StartsWith("harvest:", StringComparison.Ordinal);
            if (here != hint.Map && !firstLocation.ContainsKey(SwampRoute.Location(hint.Map)) && !harvestInterior) return null;
            // The two passive festivals substitute their own maps. Keep the
            // observed market visits, but exclude pickups on the replaced map.
            if (RouteFacts.FishingSubstituted(hint, potMaterials.ContainsKey(id), nightMarket, desertFestival)) return null;
            bool atMap = here == hint.Map;
            if (expanded && hint.Map is ExpandedFish.Bridge or CellarOrder.House && (!atMap || hint.Entry) &&
                !StoryEntranceOpen(hint.Map)) return null;
            if (Pondwood.Local(hint.Map) && !Pondwood.Local(here))
            {
                if (!hint.Entry || hint.Cost != 0) return null;
                hint = hint with { Cost = Pondwood.Fare };
            }
            bool visited = JournalVisited(SwampRoute.Location(hint.Map));
            if (hint.Map == "FarmHouse" && p.homeLocation.Value != "FarmHouse" && !atMap) return null;
            bool restricted = expanded && hint.Entry && hint.Map is ExpandedFish.Bridge or CellarOrder.House &&
                id.StartsWith("event:", StringComparison.Ordinal) && VictorStory.Known(id[6..])
                ? StoryEntranceOpen(hint.Map)
                : hint.Landing is { } landing ? LandingAccess(landing)
                : hint.Choice==LolaOrder.Hunt && id!=Volcano.Flames
                ? VolcanoDoor(here) && VolcanoGear() && hint==Volcano.Start(Volcano.Search,here)
                : id is Volcano.Id or Volcano.Flames ? VolcanoReady(here,id,hint)
                : hint.Choice==SeedRun.Choice ? SeedRun.Visit(hint,id) &&
                (id==CavernCrop.Id ? CavernAccess() : seedMask!=0 && HuntingAccess(1))
                : hint.Choice==FieldHunt.Choice
                ? id==trioOrder && FieldHunt.Visit(hint,id) && HuntingAccess(Array.FindIndex(FieldHunt.Regions,r=>r.Map==hint.Map))
                : hint.Choice==MonsterPlanting.Choice ? PlantVisit(hint,id)
                : hint.Choice.StartsWith("errand:", StringComparison.Ordinal)
                ? RidgeErrand.At(hint.Map) is { } path && ErrandAccess(path)
                : harvestInterior
                ? observations.Keys.Any(s => s.Map == hint.Map && s.Choice == hint.Choice &&
                    (HarvestRoute.ExpansionGreenhouse(s.Map) ? StillPresent(s) : HarvestAccess(s, observations[s])))
                : hint.Map == "Custom_Ridgeside_RSVGreenhouse2"
                ? (visited || JournalVisited("Custom_Ridgeside_RSVTheHike")) &&
                    RouteFacts.GreenhouseEntrance(id, hint, host.mailReceived.Contains("RSV.HauntedGHFix"),
                        host.eventsSeen.Contains("75160266"))
                : HasAccess(hint.Map, id, visited) || FriendshipAccess(hint.Map, visited);
            if (id == "event:" + KiwiStory.Intro &&
                (!restricted || hint.Map != RidgeCalendar.Cliff || !hint.Entry)) return null;
            if (hint.Map == DaiaOrder.Map)
            {
                if (atMap && !NinjaDoor() ||
                    NinjaHouse.Visit(hint, atMap, visited, NinjaEntry(), time) is not { } visit) return null;
                hint = visit;
            }
            bool nightVisit = festival && firstYear?.Jellies == true && hint.Entry &&
                id.StartsWith("event:", StringComparison.Ordinal) && FirstYear.Jellies(id[6..], here);
            var trip = RouteFacts.Access(hint, expanded, earlyShop, visited, atMap, festival && !nightVisit, wednesday, day, restricted, id,
                expanded && hint.Map == "JojaMart" ? JojaClose() : 2200);
            return trip != null && RouteFacts.Fits(trip, time, funds) ? trip : null;
        }
        return AccessibleTrip;
    }

    private IEnumerable<int> Routes()
    {
        string here = RouteFacts.Origin(Game1.currentLocation?.Name ?? "");
        bool hoe = Carried<Hoe>(), axe = Carried<Axe>(), pick = Carried<Pickaxe>();
        var host = Game1.MasterPlayer;
        bool bridge = host.mailReceived.Contains("Island_UpgradeBridge");
        bool onIsland = GroupStops.Island(here);
        var AccessibleTrip = AccessChecks(here, axe);
        int? space = null;
        bool? armed = null;
        int FreeSlots() => space ??= Math.Max(0, p.MaxItems - p.Items.Count(item => item != null));
        // Removing a fish suspends a request without clearing its item.
        var ponds = new Dictionary<string, (string Item, int Count)>(StringComparer.Ordinal);
        foreach (var site in sites)
            if (site.Building is FishPond pond && PondRequest(pond) is { } request)
                ponds[$"site:{site.Map}:{pond.tileX.Value},{pond.tileY.Value}"] = request;
        Trip? SecretStop(Page page)
        {
            if (page.Id == "secret:necklace" && (seasonNumber == 3 || !OrdinarySeasons("Railroad"))) return null;
            if (page.Id == "drop:CF_Fish" && !p.mailbox.Contains("CF_Fish")) return null;
            string? who = page.Id switch
            {
                "quest:128" or "quest:129" when page.Links?.FirstOrDefault() is { } key &&
                    key.StartsWith("person:", StringComparison.Ordinal) && page.Needs is { Length: 1 } => key[7..],
                "drop:CF_Spouse" => p.spouse,
                _ => null
            };
            if (!string.IsNullOrEmpty(who))
            {
                string loc = RecipientMap(who);
                int end = loc == "" ? 0 : PersonWindow(who, loc);
                return end == 0 ? null : MeetingTrip(who, new(loc, Close: end,
                    Choice: page.Id == "drop:CF_Spouse" ? "social:" + who : "necklace", Note: RouteFacts.Moving));
            }
            return GroupStops.Secret(page, hoe, StandardRodCarried, axe, bridge);
        }
        for (int i = 0; i < Pages.Count; i++)
        {
            if (i % 100 == 99) yield return 0;
            var page = Pages[i];
            if (mineRuns.TryGetValue(page.Id, out var run))
            {
                // Keep the counter if the trip fails its final timing or access check.
                // A Guild tally alone is never advice to go hunting today.
                Pages[i] = run.Route(page, pick, JournalVisited(run.Visit.Map), t => AccessibleTrip(t, page.Id))
                    ?? (run.Combat?.IsGuild == true ? page with { GuideOnly = true, Remaining = 0 } : page);
                continue;
            }
            // Recheck every prebuilt catch while the original trip is attached.
            var hint = page.Trip;
            // Keep the original load attached for the final door and NPC
            // review at publication.
            if (page.Handoffs != null || hint is { DonationStop: true } or { Deliveries: not null }) continue;
            if (hint?.Choice.StartsWith("cast:", StringComparison.Ordinal) == true && page.Subject == Subject.Journal)
            {
                Pages[i] = CastSet.Recheck(page, trip => AccessibleTrip(trip, page.Id));
                continue;
            }
            if (hint != null) page = Pages[i] = page with { Trip = null };
            if (page.Seeds is { } seedRun)
            {
                if (hint!=null && SeedRun.Valid(page with { Trip=hint }) && SeedTargets(seedRun) &&
                    AccessibleTrip(hint,page.Id)==hint) Pages[i]=page with { Trip=hint };
                else
                {
                    if (page.Id==CavernCrop.Id) cavernRun=null;
                    else chosenRun=null;
                    Pages[i]=page with { Seeds=null,State=State.Check,GuideOnly=true,Steps=null,Action="",
                        Body="Recheck the Highlands for seed sources." };
                }
                continue;
            }
            if (page.Hunt is { } hunt)
            {
                if (hint!=null && FieldHunt.Valid(page with { Trip=hint }) && StillHunting(hunt) &&
                    AccessibleTrip(hint,page.Id)==hint) Pages[i]=page with { Trip=hint };
                else
                {
                    selectedHunt=null;
                    Pages[i]=page with { Hunt=null,State=State.Check,GuideOnly=true,Steps=null,Action="",
                        Uncertain="Confirm the sighting and the return path." };
                }
                continue;
            }
            if (hint?.Choice == KartOrder.Choice &&
                (chosenKart is not { } cabinet || hint.Map != cabinet.Map || !Cabinet(cabinet)))
            {
                Pages[i] = page with { GuideOnly = true, State = State.Check, Steps = null, Action = "",
                    Uncertain = "Recheck the cabinet before starting." };
                continue;
            }
            if (page.Harvest is { } spot)
            {
                if (hint != null && StillPresent(spot) && AccessibleTrip(hint, page.Id) is { } permitted &&
                    HarvestRoute.Attempt(page with { Trip = permitted }))
                    Pages[i] = page with { Trip = permitted };
                else
                    Pages[i] = page with { Harvest = null, State = State.Check, GatherToday = null, Steps = null,
                        Action = page.Title, Uncertain = "Check whether the pickup is still available." };
                continue;
            }
            if (page.GuideOnly || page.Action == "" && page.Subject != Subject.Museum || page.History == History.Complete ||
                page.Uncertain != "" || page.Locked != "" || page.PriorCompletion) continue;
            if (page.Subject == Subject.Journal && page.Remaining > 0 &&
                IntroductionPage(page, here, trip => AccessibleTrip(trip, page.Id)) is { } introductions)
            {
                Pages[i] = introductions;
                continue;
            }
            bool pondVisit = page.Subject == Subject.Farm && page.Id.StartsWith("site:", StringComparison.Ordinal);
            if (pondVisit && (!ponds.TryGetValue(page.Id, out var current) ||
                !RouteFacts.SamePondRequest(page.Needs, current)))
            {
                Pages[i] = page with { GatherToday = null, Uncertain = "The fish pond request changed. Check the pond again." };
                continue;
            }
            if (hint == null && MineSupply(page) is { } source)
            {
                Page? search = null;
                if (!Partial && stock.Complete && pick && duplicateLocations?.Contains("Mine") != true &&
                    Game1.objectData.TryGetValue(source.Need.Id[3..], out var item) && item?.Category == source.Category &&
                    !string.IsNullOrWhiteSpace(item.Name) &&
                    (page.Subject != Subject.Museum || stock.Count(page.Item) == 0 && MuseumCounter() != null))
                    search = MineSources.Route(page, source.Need, ReadMines(), p.deepestMineLevel, pick,
                        armed ??= Armed(), JournalVisited("Mine"), FreeSlots(), t => AccessibleTrip(t, page.Id));
                if (search != null) Pages[i] = search;
                else if (page.Subject != Subject.Museum)
                    Pages[i] = page with { State = State.Check, GatherToday = null,
                        Uncertain = "Confirm mine access, equipment, backpack space and time before gathering." };
                continue;
            }
            if (page.Action == "") continue;
            if (page.Id == "walnut:BananaShrine") page = page with { Needs = new[] { ForTask("91", 1) } };
            if (page.Id == "drop:CF_Statue") page = page with { Needs = new[] { ForTask("417", 1) } };
            if (potMaterials.TryGetValue(page.Id, out var pot)) page = page with { Needs = pot };
            if (fishAttempts.TryGetValue(page.Id, out var fish))
            {
                var windows = RequestedCasts(page, fish);
                Pages[i] = windows.Count == 0 ? GroupStops.CastPage(page, null) :
                    GroupStops.CastChoices(page, windows, trip => AccessibleTrip(trip, page.Id), here, time, ReadTravelAccess());
                continue;
            }
            if (hint == null && SearchAttempt.SingleSite(page))
            {
                var forage = Partial || !stock.Complete ? null :
                    SearchAttempt.Forage(page, here, time, ReadTravelAccess(), FreeSlots(), t => AccessibleTrip(t, page.Id));
                int next = 1 << ((seasonNumber + 1) % 4);
                Pages[i] = forage == null ? page with { GatherToday = null } :
                    forage with { SeasonalPriority = forageSeasons.TryGetValue(forage.Item, out int mask) &&
                        (mask & (1 << seasonNumber)) != 0 && (mask & next) == 0 };
                continue;
            }
            if (hint == null && !routeHints.TryGetValue(page.Id, out hint))
                hint = page.Subject switch
                {
                    Subject.Museum when page.Place == TownVisit.Museum && page.Needs is { Length: 1 } &&
                        MuseumCounter() != null => TownVisit.Donate(page.Item),
                    Subject.Shipping when page.Place == "Farm" && page.Needs is { Length: 1 } =>
                        OrderVisits.Bin(page.Needs[0].Id),
                    Subject.Farm when pondVisit && page.Place is "Farm" or "IslandWest" or "Custom_Ridgeside_SummitFarm" =>
                        new(page.Place, Minutes: 20, Note: "Take the requested items to the indicated fish pond."),
                    Subject.Skills when page.Id.StartsWith("mastery:", StringComparison.Ordinal) =>
                        new("MasteryCave", Choice: "mastery", Note: "Choose one plaque."),
                    Subject.Unlocks when page.Id == "unlock:boat" && page.Needs is { Length: 1 } =>
                        new("BoatTunnel", Note: "Enter the back room through Willy's shop."),
                    Subject.Unlocks when page.Id == "unlock:skull" && here == "SkullCave" => new("SkullCave"),
                    Subject.Unlocks when page.Id == "unlock:guild" && p.mailbox.Contains("guildQuest") =>
                        new("Farm", Note: "Read the guild invitation in the mailbox."),
                    Subject.Unlocks when page.Id == "unlock:mines" =>
                        GroupStops.Descent(120, p.deepestMineLevel, pick, JournalVisited("Mine"), ReadMines().OrderElevator),
                    Subject.Journal when page.Place == "Mine" && page.Id.StartsWith("quest:", StringComparison.Ordinal) =>
                        GroupStops.Descent(Orders.MineTarget(page.Id[6..]), p.deepestMineLevel, pick, JournalVisited("Mine"), ReadMines().OrderElevator),
                    Subject.Secrets or Subject.Journal when page.Id is "forest:stump" or "quest:134" &&
                        page.Place == "Forest" && page.Needs is { Length: 1 } => new("Forest", Minutes: 20),
                    Subject.Secrets => SecretStop(page),
                    Subject.Calendar when page.Id.StartsWith("books:", StringComparison.Ordinal) =>
                        new("Town", Minutes: 10, Note: "Visit the stall. Purchases are separate."),
                    Subject.Crafting when page.RecipeAccess && page.Needs is { Length: > 0 } &&
                        page.Id.StartsWith("craft:", StringComparison.Ordinal) && page.Item != "" =>
                        GroupStops.Craft(here, page.Item, page.Needs),
                    Subject.Cooking when page.Id == sharedRecipe && page.RecipeAccess && page.Needs is { Length: > 0 } &&
                        kitchenOrder is int order && FreshOrder.Cooking(Pages[order]) => Pages[order].Trip,
                    Subject.Cooking when page.RecipeAccess && page.Needs is { Length: > 0 } &&
                        onIsland && JournalVisited("IslandFarmHouse") && host.mailReceived.Contains("Island_UpgradeHouse") =>
                        new("IslandFarmHouse", Note: "Use the island kitchen."),
                    Subject.Cooking when page.RecipeAccess && page.Needs is { Length: > 0 } &&
                        p.homeLocation.Value == "FarmHouse" && p.houseUpgradeLevel.Value > 0 =>
                        new("FarmHouse", Note: "Use your kitchen."),
                    _ => null
                };
            if (hint == null) continue;
            if (page.Id is "forest:stump" or "quest:134") hint = hint with { Choice = "forest:stump" };
            if (page.Id == "community:next" && hint.Map == "WizardHouse") hint = hint with { Choice = "event:WizardHouse" };
            var trip = AccessibleTrip(hint, page.Id);
            if (hint.Choice==MonsterPlanting.Choice && trip==null)
                Pages[i] = page with { State=State.Check, GuideOnly=true, Action="", Steps=null,
                    Uncertain="Check whether the planting space is still free." };
            if (trip == null && hint.Choice == FestivalBoard.Choice)
                Pages[i] = page with { State = State.Check, GuideOnly = true, Action = "", Steps = null };
            if (trip == null) continue;
            var routed = page with { Trip = trip };
            if (RouteFacts.Candidate(routed)) Pages[i] = climbing?.Guide(routed) ?? routed;
        }
        if (Partial || !singleTroutVisit || communityBranch != CommunityBranch.Joja ||
            !p.eventsSeen.Contains(ExpandedFish.Request) || p.eventsSeen.Contains(ExpandedFish.Beach) ||
            !eventCache.TryGetValue("Beach", out var keys) || !ExpandedRoutesInstalled()) yield break;
        int beach = Pages.FindIndex(page => page.Id == "event:" + ExpandedFish.Beach);
        if (beach < 0) yield break;
        if (ExpandedFish.Retrieve(Pages[beach], communityBranch, p.eventsSeen.Contains, stock, keys) is { } pickup)
            Pages[beach] = Pages[beach] with { Locked = pickup };
        else if (troutAvailable &&
            ExpandedFish.Prepare(Pages[beach], communityBranch, p.eventsSeen.Contains, stock, keys, !Partial) is { } attempt)
        {
            var visit = GroupStops.CastChoices(attempt, ExpandedFish.Waters(RequestedCasts(attempt, attempt.Item)),
                trip => AccessibleTrip(trip, attempt.Id), here, time, ReadTravelAccess());
            if (visit.Trip != null)
            {
                Pages[beach] = Pages[beach] with { GoalSteps = new[] { visit.Id } };
                Pages.Add(visit with { Place = visit.Trip.Map, Hint = Place(visit.Trip.Map) });
            }
        }
    }
}
