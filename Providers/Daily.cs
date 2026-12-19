using StardewValley;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private readonly Dictionary<string, List<string>> lovedBy = new();
    private static readonly HashSet<string> TownMaps = new(StringComparer.Ordinal)
    {
        "Town","Forest","Beach","Mountain","Farm","FarmHouse","SeedShop","Saloon","Mine","BusStop","Railroad",
        "AnimalShop","ScienceHouse","ManorHouse","FishShop","Blacksmith","ArchaeologyHouse","Backwoods",
        "Hospital","JojaMart","JoshHouse","Trailer","ElliottHouse","HaleyHouse","SamHouse","LeahHouse","Tent","BathHouse_Entry"
    };
    private bool Familiar(string loc) => Conditions.Familiar(loc, TownMaps.Contains(loc), Game1.currentLocation?.Name,
        p.locationsVisited.Contains, Has);
    private readonly Dictionary<string, (bool? Rain, bool? Green, string? Name)> localWeather = new(StringComparer.Ordinal);

    // Game weather helpers can load maps or create network state. Read only
    // existing fields and share one observation between all providers.
    private (string? Context, string? Parent, bool UseDefault) WeatherSource(string name)
    {
        if (!firstLocation.TryGetValue(name, out var map)) return default;
        string? context = map.locationContextId;
        if (context == null && map.map?.Properties.TryGetValue("LocationContext", out var value) == true)
            context = value?.ToString();
        return (context, map.parentLocationName.Value, map.map != null || TownMaps.Contains(name));
    }

    private (bool? Rain, bool? Green, string? Name) LocalWeather(string map)
    {
        if (localWeather.TryGetValue(map, out var result)) return result;
        string? context = RouteFacts.WeatherContext(map, WeatherSource);
        if (context != null && Game1.netWorldState.Value.LocationWeather.TryGetValue(context, out var weather))
            result = (weather.IsRaining, weather.IsGreenRain, weather.Weather);
        return localWeather[map] = result;
    }
    private IEnumerable<int> Calendar()
    {
        string weather = Game1.netWorldState.Value.LocationWeather.TryGetValue("Default", out var w) ? w.Weather : "Unknown";
        Add("calendar:today", Subject.Calendar, "Today on the farm",
            $"{Game1.season} {day}, Year {Game1.year}. {Rules.Time(time)}.\nValley weather • {weather}\nDaily luck • {p.DailyLuck:+0.000;-0.000;0}. Funds • {Balance}.\n" +
            $"{28 - day} more nights before the last day of the season.\n\nUse Today for available tasks, or Here to look up your current location.",
            State.Today, place: "Farm");
        foreach (var (date, title) in Strings("Festivals/FestivalDates").ToArray())
        {
            int split = 0;
            while (split < date.Length && char.IsLetter(date[split])) split++;
            if (!Enum.TryParse<Season>(date[..split], true, out var festivalSeason) ||
                !int.TryParse(date[split..], out int when) || when is < 1 or > 28) continue;
            int? until = EventRules.DaysUntil((int)Game1.season, day, (int)festivalSeason, when);
            if (festivalSeason != Game1.season && until == null && !Tracked("festival:" + date)) continue;
            Try("festivals", () =>
            {
                var fields = Strings("Festivals/" + date).GetValueOrDefault("conditions", "").Split('/');
                var hours = fields.ElementAtOrDefault(1)?.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                State state = State.Reference;
                string where = EventPlace(fields[0]);
                string body = $"{festivalSeason} {when}. Enter {where}.";
                string window = "";
                if (hours?.Length >= 2 && int.TryParse(hours[0], out var open) && int.TryParse(hours[1], out var close))
                {
                    body += $"\nEntry window • {Rules.Time(open)} to {Rules.Time(close)}.";
                    window = $"{Rules.Time(open)} - {Rules.Time(close)}";
                    if (until == 0) state = Rules.Window(time, open, close);
                }
                Add("festival:" + date, Subject.Calendar, title, body, state, place: fields[0], hidden: !Familiar(fields[0]),
                    action: "Attend " + title, hint: where, days: state == State.Blocked ? null : until,
                    steps: new[] { $"{festivalSeason} {when}", window, "Enter " + where }.Where(s => s != "").ToArray(),
                    seasonal: EventRules.CalendarWindow((int)Game1.season, day, (int)festivalSeason, when, state == State.Blocked),
                    guideOnly: !Familiar(fields[0]) || window.Length == 0);
            });
            yield return 0;
        }
        foreach (var (key, f) in DataLoader.PassiveFestivals(Game1.content))
        {
            // The two fishing derbies are playable visits despite the base
            // data hiding them on the wall calendar. Keep other hidden entries out.
            if (!f.ShowOnCalendar && key is not ("TroutDerby" or "SquidFest")) continue;
            int? until = EventRules.DaysUntil((int)Game1.season, day, (int)f.Season, f.StartDay);
            if (f.Season != Game1.season && until == null && !Tracked("passive:" + key)) continue;
            bool active = f.Season == Game1.season && day >= f.StartDay && day <= f.EndDay;
            // Game1.isLocationAccessible("Desert") tests the host's received
            // mail. Do not execute a patched condition to infer availability.
            bool conditional = key == "DesertFestival" && f.Condition == "LOCATION_ACCESSIBLE Desert"
                ? !Game1.MasterPlayer.mailReceived.Contains("ccVault")
                : !Conditions.FestivalKnown(key, f.Condition,
                    id => Game1.getAllFarmers().Any(farmer => farmer.eventsSeen.Contains(id)));
            var visit = GroupHints.Festival(key, f.StartTime);
            if (active && !conditional && visit?.Map == "JojaMart")
            {
                int close = JojaClose();
                if (close == 0) conditional = true;
                else
                {
                    visit = visit with { Close = close };
                    int walk = RouteTravel.Approach(RouteFacts.Origin(Game1.currentLocation?.Name ?? ""), visit, ReadTravelAccess());
                    if (!RouteFacts.Fits(visit, time, funds, walk)) conditional = true;
                }
            }
            string place = visit?.Map ?? "";
            string name = f.DisplayName?.StartsWith('[') == false ? f.DisplayName : key switch
            {
                "NightMarket" => "Night Market",
                "DesertFestival" => "Desert Festival",
                "TroutDerby" => "Trout Derby",
                "SquidFest" => "SquidFest",
                _ => Place(key)
            };
            string start = "Starts at " + Rules.Time(f.StartTime);
            // These SVE entries use the current season token and recur once each season.
            int nextSeason = (int)f.Season;
            if (!conditional && f.Season == Game1.season && day > f.EndDay &&
                key is "FlashShifter.StardewValleyExpandedCP_CommunityDay" or "FlashShifter.StardewValleyExpandedCP_JojaDay")
                nextSeason = (nextSeason + 1) % 4;
            string date = f.StartDay == f.EndDay ? $"{(Season)nextSeason} {f.StartDay}" :
                $"{(Season)nextSeason} {f.StartDay} to {f.EndDay}";
            if (active && !conditional && visit != null) RouteHint("passive:" + key, visit);
            Add("passive:" + key, Subject.Calendar, name, $"{date}. {start}." +
                (conditional ? " Confirm availability on the calendar." : ""),
                active ? conditional ? State.Check : State.Today : State.Reference, hidden: conditional,
                place: place, action: "Visit " + name, hint: start, days: conditional ? null : active ? 0 : until,
                steps: new[] { date, start, place == "" ? "Check the calendar" : "Go to " + EventPlace(place) },
                seasonal: active ? null : EventRules.CalendarWindow((int)Game1.season, day, nextSeason, f.StartDay, preview: !conditional),
                guideOnly: conditional || place == "Desert" && !Familiar(place));
        }
        Bookseller();
    }

    private void Bookseller()
    {
        int current = (int)Game1.season;
        var dates = Utility.getDaysOfBooksellerThisSeason().OrderBy(d => d).ToArray();
        var emitted = new HashSet<string>();
        int[] Forecast(int target, int year)
        {
            var calendar = Utility.CreateRandom(year * 11, Game1.uniqueIDForThisGame, target);
            return EventRules.BookDays(target, calendar.Next);
        }
        // A mod can replace the bookseller schedule. Check this year's live
        // result against the installed rules before projecting other seasons.
        bool predictable = dates.SequenceEqual(Forecast(current, Game1.year));
        void Visit(string id, int target, int when, bool reminder = false, bool nextYear = false)
        {
            if (!emitted.Add(id)) return;
            string label = $"{(Season)target} {when}";
            bool today = !nextYear && target == current && day == when;
            int? until = EventRules.DaysUntil(current, day, target, when);
            string note = reminder ? "The tracked date has passed or changed. Check the next visit on the calendar. " :
                target != current ? "Projected visit. Confirm on the new season's calendar. " : "";
            var schedule = nextYear
                ? new SeasonWindow(112 + when - day, 112 + when - day, label, false)
                : EventRules.CalendarWindow(current, day, target, when, preview: !reminder);
            Add(id, Subject.Calendar, $"Bookseller • {label}",
                note + "Visit the clearing above the store on the east side of town.",
                today && !reminder ? State.Today : State.Reference, place: "Town",
                action: "Visit the bookseller", hint: "East side of town", days: reminder ? null : until,
                steps: new[] { label, "Go east across town", "Climb to the clearing" },
                seasonal: target == current && when < day && !reminder ? null : schedule);
        }
        foreach (int d in dates)
            if (d >= day || !Tracked($"books:{season}:{d}")) Visit($"books:{season}:{d}", current, d);

        if (predictable && day >= 22)
        {
            int next = (current + 1) % 4;
            foreach (int d in Forecast(next, Game1.year + (next == 0 ? 1 : 0)))
                if (28 - day + d <= 7) Visit($"books:{((Season)next).ToString().ToLowerInvariant()}:{d}", next, d);
        }
        // Bookseller dates can move each year. Retain the old task ID, pointing to
        // the next real visit in its season rather than promising the old date.
        foreach (string id in tracked)
        {
            if (string.IsNullOrEmpty(id) || emitted.Contains(id) || !id.StartsWith("books:", StringComparison.Ordinal)) continue;
            string[] parts = id.Split(':');
            if (parts.Length != 3 || !Enum.TryParse<Season>(parts[1], true, out var value) ||
                (int)value is < 0 or > 3 || !int.TryParse(parts[2], out int original) || original is < 1 or > 28) continue;
            int target = (int)value;
            bool nextYear = target == current && !dates.Any(d => d >= day);
            if (!predictable && (nextYear || target != current))
            {
                Add(id, Subject.Calendar, $"Bookseller • {value}",
                    "The visit schedule has changed. Check the calendar when the season begins.",
                    State.Check, place: "Town", action: "Check the bookseller dates",
                    seasonal: SeasonWindow.FromMask(1 << target, current, day, preview: false));
                continue;
            }
            int[] visits = target == current && !nextYear ? dates.Where(d => d >= day).ToArray() :
                Forecast(target, Game1.year + (target <= current ? 1 : 0));
            Visit(id, target, visits.Contains(original) ? original : visits[0], true, nextYear);
        }
    }

    private IEnumerable<int> People()
    {
        if (full && ShrineInstalled())
        {
            kiarraScan = ReadKiarra();
            kiwiScan = ReadKiwi();
        }
        bool mapMarkers = Mod("Bouhm.NPCMapLocations");
        var farmers = Game1.getAllFarmers().ToArray();
        bool AnySeen(string id) => farmers.Any(farmer => farmer.eventsSeen.Contains(id));
        foreach (var (key, data) in Game1.characterData.ToArray())
        {
            bool met = p.friendshipData.TryGetValue(key, out var f);
            if (!met && !data.CanReceiveGifts) continue;
            Try("people", () =>
            {
                npcs.TryGetValue(key, out var npc);
                string loc = npc is { IsInvisible: false } ? npcMaps.GetValueOrDefault(key, "") : "";
                // A previous friendship can survive a route change. Check live social
                // conditions, not spawn triggers which may have expired after arrival.
                bool? social = TaskAccess.Social(data.CanSocialize, p.eventsSeen.Contains,
                    Game1.MasterPlayer.eventsSeen.Contains, AnySeen);
                bool located = loc.Length > 0 && Familiar(loc);
                var gate = TaskAccess.SocialAccess(social, loc.Length > 0, located);
                bool insideOnly = false;
                if (located && loc == DaiaOrder.Map)
                {
                    if (!NinjaDoor())
                    {
                        if (gate.Locked == "") gate = (NinjaHouse.Unavailable, "");
                    }
                    else if (Game1.currentLocation?.Name == loc)
                        insideOnly = NinjaHouse.InsideOnly(NinjaEntry(), time);
                }
                bool hasTastes = Game1.NPCGiftTastes.TryGetValue(key, out var tastes);
                bool acceptsGifts = social != false && data.CanReceiveGifts && hasTastes;
                string title = Label(data.DisplayName, Place(key));
                bool birthday = data.BirthSeason == Game1.season && data.BirthDay == day;
                int points = f?.Points ?? 0;
                var meter = FriendshipMeter.Read(points, data.CanBeRomanced, npc?.datable.Value,
                    f?.IsDating() == true, f?.IsMarried() == true);
                bool capped = meter.Complete || meter.Recheck;
                bool talk = f?.TalkedToToday == true;
                bool canGive = met && acceptsGifts && !f!.IsDivorced() && Conditions.CanGive(f.GiftsToday, f.GiftsThisWeek,
                    birthday && npc?.Birthday_Day == day && npc.Birthday_Season == season, p.spouse == key);
                string info = met ? $"{Math.Min(points / 250, meter.Hearts)}/{meter.Hearts} hearts  -  {points} points\n{f!.Status}. " +
                    (meter.Recheck ? FriendshipMeter.Refresh : talk ? "Already spoke today." : capped ? "At the current heart limit." :
                        gate == ("", "") ? "Talk today." : "") : "No friendship record yet.";
                if (!capped) info += $"\n{250 - points % 250} points to the next heart.";
                if (data.BirthSeason != null && data.BirthDay > 0)
                    info += $"\nBirthday • {data.BirthSeason} {data.BirthDay}" + (birthday ? " (today)" : "");
                if (met && acceptsGifts)
                    info += $"\nGifts • {f!.GiftsToday} today, {f.GiftsThisWeek} this week. " +
                        (canGive ? "Regular gift slot open." : f.IsDivorced() ? "Check whether gifts are accepted." : "Regular gift limit reached.");
                if (met && gate.Locked != "") info += "\n" + gate.Locked;
                else if (met && gate.Uncertain != "") info += "\n" + gate.Uncertain;
                if (located) info += $"\n\nLast observed at {Place(loc)}.";
                else { info += "\n\nCurrent location unconfirmed."; loc = ""; }
                var links = new List<string>();
                string? gift = null;
                // Only the second field lists personal loves. Avoid allocating
                // every other taste, response and translated dialogue field.
                int start = hasTastes ? tastes!.IndexOf('/') : -1;
                if (start >= 0)
                {
                    start++;
                    int end = tastes!.IndexOf('/', start);
                    string loves = end < 0 ? tastes[start..] : tastes[start..end];
                    var favorites = loves.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Rules.ObjectId).Distinct().ToArray();
                    if (met)
                        foreach (var id in favorites)
                        {
                            if (!lovedBy.TryGetValue(id, out var list)) lovedBy[id] = list = new();
                            list.Add(key);
                            links.Add("item:" + id);
                        }
                    var personal = favorites
                        .Where(id => id.StartsWith("(O)") && stock.Count(id) > 0 &&
                            Game1.objectData.TryGetValue(id[3..], out var obj) && obj.CanBeGivenAsGift)
                        .OrderByDescending(id => stock.Bag(id) > 0).Take(6).ToArray();
                    gift = insideOnly ? personal.FirstOrDefault(id => stock.Bag(id) > 0) : personal.FirstOrDefault();
                    foreach (string loved in personal)
                    {
                        info += "\n\nLoved gift • " + Name(loved) + "\n" + stock.Summary(loved);
                        links.AddRange(ItemLinks(loved));
                    }
                    if (personal.Length == 0 && met) info += "\n\nNo exact personal favorite matched in observed stock.";
                }
                var state = met && (!talk || canGive) ? gate.Locked != "" ? State.Blocked :
                    gate.Uncertain != "" ? State.Check : State.Today : State.Reference;
                string location = loc == "" ? "Check their location" : EventPlace(loc);
                string? favorite = gift == null ? null : Name(gift);
                string giftStep = gift == null ? "Choose a gift" : stock.Bag(gift) > 0
                    ? $"Bring {favorite}" : $"Get {favorite} from storage";
                var steps = new List<string>();
                if (canGive && (gift != null || talk)) steps.Add(giftStep);
                steps.Add(loc == "" ? location : "Last seen at " + location);
                if (mapMarkers && met) steps.Add("Check the map for their marker in NPC Map Locations.");
                if (!talk) steps.Add("Talk to " + title);
                if (canGive && (gift != null || talk)) steps.Add("Give a gift to " + title);
                bool offerGift = canGive && gift != null;
                string action = offerGift ? $"Bring {title} a loved gift" :
                    !talk ? $"Talk to {title}" : canGive ? $"Bring {title} a gift" : "";
                string hint = canGive && favorite != null ? "Loves " + favorite : location;
                // A birthday is a separate calendar opportunity even at maximum hearts.
                int endVisit = met && located ? PersonWindow(key, loc) : 0;
                if (endVisit > 0 && canGive && social == true && tastes != null &&
                    npc?.GetType() == typeof(NPC))
                    Try("gift availability", () => ObserveGifts(key, title, npc!, loc, endVisit, birthday, tastes));
                if (endVisit > 0 && !capped && (offerGift || !talk))
                    RouteHint("person:" + key, MeetingTrip(key, new(loc, Close: endVisit, Choice: "social:" + key, Note: RouteFacts.Moving)));
                Add("person:" + key, Subject.People, title, info, meter.Recheck ? State.Check : capped ? State.Reference : state,
                    meter.History, loc, !met, links.ToArray(),
                    action: capped ? "" : action, hint: capped ? "" : hint,
                    days: !capped && state == State.Today ? 0 : null, steps: capped ? null : steps.ToArray(),
                    distance: DistanceTo(key, loc), needs: offerGift && !capped ? new[] { ForTask(gift!, 1) } : null,
                    guideOnly: !TaskAccess.FriendshipGoal(met, capped, talk, canGive, gift != null),
                    locked: gate.Locked, uncertain: meter.Recheck ? FriendshipMeter.Refresh : gate.Uncertain,
                    current: met ? points : null, target: meter.Recheck ? null : meter.Target);
                if (data.BirthSeason is not { } born || data.BirthDay is < 1 or > 28) return;
                int? until = EventRules.DaysUntil((int)Game1.season, day, (int)born, data.BirthDay);
                if (born != Game1.season && until == null && !Tracked("birthday:" + key)) return;
                bool giftable = birthday ? canGive : acceptsGifts && f?.IsDivorced() != true;
                bool done = birthday && (f?.GiftsToday > 0 || !giftable && talk);
                string birthdayAction = giftable ? $"Give {title} a birthday gift" : $"Visit {title} on their birthday";
                string birthdayDate = $"{born} {data.BirthDay}";
                var plan = new List<string> { birthdayDate };
                if (giftable) plan.Add(giftStep);
                if (birthday && loc != "") plan.Add("Last seen at " + location);
                plan.Add(giftable ? "Give the gift to " + title : "Talk to " + title);
                if (endVisit > 0 && birthday && !done && (!giftable || offerGift))
                    RouteHint("birthday:" + key, MeetingTrip(key, new(loc, Close: endVisit, Choice: "social:" + key, Note: RouteFacts.Moving)));
                Add("birthday:" + key, Subject.Calendar, $"{title} • {birthdayDate}", info,
                    birthday && !done ? state : State.Reference, done ? History.Complete : History.Unknown,
                    place: birthday ? loc : "", hidden: !met, links: new[] { "person:" + key },
                    action: done ? "" : birthdayAction, hint: giftable && favorite != null ? "Loves " + favorite : birthdayDate,
                    days: done ? null : until, steps: done ? null : plan.ToArray(),
                    seasonal: EventRules.CalendarWindow((int)Game1.season, day, (int)born, data.BirthDay),
                    needs: birthday && !done && offerGift ? new[] { ForTask(gift!, 1) } : null,
                    guideOnly: !met, locked: gate.Locked, uncertain: gate.Uncertain);
            });
            yield return 0;
        }
        if (giftRecipients != null) Try("gift visits", PublishGifts);
    }
}
