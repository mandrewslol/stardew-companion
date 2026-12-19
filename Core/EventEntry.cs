namespace StardewCompanion;

// The game's entry check has conditions outside the text of an event key.
// Work on copies, preserving the original gate descriptions in the field guide.
internal static class EventEntry
{
    // SVE 1.15.11 dialogue scenes with a single positive prerequisite in
    // the enclosing patch. A script-only marker or a bare numeric key alone
    // is never evidence. The loaded asset still controls which rows exist.
    internal sealed record Milestone(string Title, string Gate, bool Mail = false, string? Person = null);
    internal static readonly Dictionary<string, Milestone> FollowUps = new()
    {
        ["1056732"] = new("Willy's town visit", "5553214"),
        ["1090506"] = new("Krobus follow-up", "1090505", Person: "Krobus"),
        ["1337730"] = new("Check for a repair request", "1105729"),
        ["SVE.Henchman.8heart.p2"] = new("Henchman follow-up", "SVE.Henchman.8heart.p1", Person: "SVE_Henchman"),
        ["SVE.Henchman.10heart"] = new("Henchman's swamp visit", "SVE.Henchman.8heart.p2", Person: "SVE_Henchman"),
        ["1337098"] = new("Marlon's guild visit", "galaxySword", true),
        ["2468004"] = new("Gunther follow-up", "2468003", Person: "GuntherSilvian"),
        ["2554906"] = new("Shed repair update", "ShedRepaired", true),
        ["2554907"] = new("Visit the repaired shed", "2554906"),
        ["3219876"] = new("Claire follow-up", "3219875", Person: "Claire"),
        ["3691372"] = new("Scarlett's visit", "3691371", Person: "Scarlett"),
        ["5407921"] = new("Camilla's request follow-up", "CompletedCamillaTask", true),
        ["55134263"] = new("Highlands Dwarf follow-up", "55134259"),
        ["65360184"] = new("Marlon's boat follow-up", "marlonsBoat", true),
        ["65360192"] = new("Lance story follow-up", "65360191", Person: "Lance"),
        [Townhouse.Update] = new("Morris's townhouse update", Townhouse.Built, true),
        ["6665293"] = new("Morris's town meeting", "6665292"),
        ["6665294"] = new("Morris's farm visit", "6665293"),
        ["6665295"] = new("Morris • Town visit 1 of 4", "6665294"),
        ["6665296"] = new("Morris • Town visit 2 of 4", "6665295"),
        ["6665297"] = new("Morris • Town visit 3 of 4", "6665296"),
        [ExpandedFish.Election] = new("Morris • Town visit 4 of 4", "6665297"),
        ["7776002"] = new("Apples follow-up", "7776001", Person: "Apples"),
        ["7776010"] = new("Apples story at home", "7776009", Person: "Apples"),
        [Vineyard.Restore] = new("Visit Forest West after the choice", Vineyard.RestoreFlag, true),
        ["8185298"] = new("Sophia follow-up", "8185297", Person: "Sophia")
    };

    public static Route Check(Route route, string reason) => route with
    {
        State = State.Check, Uncertain = reason, Days = null,
        Description = route.Description + "\nCheck   " + reason
    };

    // Compare departures before Best chooses the current event window over
    // an alternative later in the day. No future weather is assumed.
    internal static Route Window(Route route, string origin, int time, TravelAccess access)
    {
        if (route.State is not (State.Now or State.Today)) return route;
        var trip = route.Landing?.Visit ?? new Trip(route.Map,route.Opens,RouteFacts.SceneDeadline(route.Closes),
            RouteFacts.SceneMinutes,"event:" + route.Map);
        int walk = RouteTravel.Approach(origin,trip,access);
        if (walk >= RouteTravel.Unreachable) return Check(route,"Confirm the connection from here.");
        if (RouteFacts.Fits(trip,time,null,walk) && RouteFacts.StartMinute(trip,time,walk) + trip.Minutes < 26 * 60)
            return route;
        return Wait(route,"Allow enough travel time before the visit ends.");
    }

    private static Route Wait(Route route, string reason) => route with
    {
        State = State.Blocked, Locked = reason, Days = null, RequiredScene = null,
        Description = route.Description + "\nNeeded   " + reason
    };

    // Loaded event keys reflect Content Patcher. These extra checks cover
    // prerequisites in the installed packs' When blocks and story follow-ups.
    private static Route Pack(EventFacts f, string id, Route r, bool sve, bool rsv, bool age)
    {
        Route Focus(params string[] names) => r with
        {
            Relationships = (r.Relationships ?? Array.Empty<string>()).Concat(names).Distinct().ToArray(),
            Safe = false
        };
        if (StoryEntrance.Visits.TryGetValue(id,out var opening))
        {
            if (opening.Map!=r.Map) return Check(r with {Safe=false,HasProgressGate=false},"Confirm this scene's entrance.");
            var visit=r with { Safe=false,HasProgressGate=true };
            return StoryEntrance.Gate(f,id) is { } reason ? Wait(visit,reason) : visit;
        }
        if (id == TownVisit.Winter && r.Map == "BusStop")
        {
            r = r with { Safe = false, HasProgressGate = true };
            return f.Mail("HasMagnifyingGlass") || f.ActiveQuest?.Invoke("31") == true
                ? Wait(r, "The winter encounter has already advanced.") : r;
        }
        // The friendship check is on the sunroom action, outside the event key.
        if (id == "719926" && r.Map == "Sunroom")
        {
            var visit = Focus("Caroline") with { Person = "Caroline", HasProgressGate = true };
            return f.Points("Caroline") >= 500 ? visit : Wait(visit, "Reach two hearts with Caroline.");
        }
        // These RSV 2.5.17 continuation keys require an earlier spouse/date
        // scene but don't name its participant again. Preserve the player's
        // focus choice without assuming the earlier relationship must persist.
        if (rsv)
        {
            if (id == RidgeVisits.Party && r.Map == RidgeVisits.Hall)
            {
                var visit = r with { Safe = false, HasProgressGate = true };
                if (!f.HostMail(RidgeVisits.Hotel)) return Wait(visit, "Unlock the hotel expansion first.");
                if (!f.Mail(RidgeVisits.Booked) || f.HotelGuest is not { Length: > 0 } guest)
                    return Wait(visit, "A birthday reservation for today is required.");
                return visit with { Person = guest, Relationships = new[] { guest },
                    Description = visit.Description + "\nBirthday booking today for " + guest + "." };
            }
            if (id == RidgeVisits.Date && r.Map == RidgeVisits.Greenhouse)
            {
                var visit = Focus("Zayne");
                return RidgeVisits.GreenOpen(f.HostMail) ? visit : Wait(visit, "Wait for the host to read the community greenhouse opening letter.");
            }
            if (id == RidgeVisits.Night && r.Map == RidgeVisits.House)
            {
                var visit = r with { Safe = false };
                if (!f.Host || !f.Seen("75160181") || f.Seen("75160182"))
                    return Wait(visit, "The host must read the cliff house window message before meeting the resident.");
                if (f.Time < 2300) return Wait(visit, "Check the temporary entrance after 11 pm.");
                return visit;
            }
            if (id=="75160405") return Focus("Anton","Paula");
            if (id=="75160431")
            {
                var visit=Focus("Irene");
                if (f.Answered==null) return Check(visit,"Check the earlier dialogue choices.");
                return f.Answered("7516324") && f.Answered("7516439")
                    ? Wait(visit,"The earlier conversation selected a different farewell.") : visit;
            }
            if (id=="75160449") return Focus("Faye");
            string? followUp = id switch
            {
                "75160222" => "Alissa", "75160224" => "Corine", "75160226" => "Flor",
                "75160228" => "Ian", "75160230" => "Jeric", "75160232" or "751601610" => "Kenneth",
                "75160234" => "Maddie", "75160236" => "Philip", "75160238" => "Shiro",
                "75160240" => "Ysabelle", "75160242" => "Jio", "75160244" => "Daia",
                "75160370" => "Sean", "75160367" => "Kiarra", "75160397" => "Blair",
                "75160399" or "75160400" => "Paula", "75160402" or "75160392" => "Anton",
                "75160435" => "Irene", _ => null
            };
            if (followUp != null) return Focus(followUp);
        }
        if (age)
        {
            string? quest = id switch
            {
                "9280002" => "9280002", "9280006" => "9280005", "9280018" => "92800091",
                "9280021" => "928000151", "8280021" => "8280021", _ => null
            };
            if (quest != null && f.ActiveQuest?.Invoke(quest) != true)
                return Wait(r with { Links = r.Links.Append("quest:" + quest).ToArray() },
                    "The required guild quest is not active.");
            if (id is "9280009" or "9280010" && !f.Seen("9280008"))
                return Wait(r, "Complete the earlier guild decision first.");
            if (id == "8280009") return Focus("Zinnia");
            if (id is "8280021" or "8280022") return Focus("Silly");
        }
        if (id == InkTrail.Return && r.Map == InkTrail.Tower)
            return f.Mail("hasPickedUpMagicInk") ? r with { Safe = false, HasProgressGate = true }
                : Wait(r with { Safe = false }, "Collect the ink first.");
        if (!sve) return r;
        if (id == ExpandedFish.Farm && r.Map == "Farm")
        {
            var visit = r with { Safe = false, HasProgressGate = true };
            return f.BaseFishing switch
            {
                null => Check(visit, "Confirm your Fishing level."),
                < 5 => Wait(visit, "Reach Fishing level 5."),
                _ => visit
            };
        }
        if (id == ExpandedFish.Town && r.Map == "Town")
        {
            var visit = r with { Safe = false, HasProgressGate = true };
            if (!ExpandedFish.HasIntroduction(f.Seen)) return Wait(visit, "Complete an earlier introduction first.");
            if (f.Seen(ExpandedFish.Farm)) return visit;
            bool only = r.State is State.Now or State.Today && r.Locked == "" && r.Uncertain == "";
            return Wait(visit, ExpandedFish.FarmHint) with { RequiredScene = only ? ExpandedFish.Farm : null };
        }
        if (ExpandedFollowUp.Visits.TryGetValue(id, out var visitData))
        {
            if (visitData.Map != r.Map)
                return Check(r with { Safe = false, HasProgressGate = false }, "Confirm the location of this Expanded visit.");
            // The introduction can precede the first friendship record.
            // Only the friendship branch of the boat visit needs Lance focus.
            if (id == ExpandedFollowUp.Boat && !ExpandedFollowUp.AlternateBoat(f)) r = Focus("Lance");
            if (id == ExpandedFollowUp.Evening) r = Focus("Krobus");
            var visit = r with { Safe = false, HasProgressGate = true };
            if (visitData.Gate(f) is { } reason)
            {
                var blocked = Wait(visit, reason);
                return id == ExpandedFollowUp.Wand && f.FreeSlots > 0 && r.Uncertain == "" &&
                    r.Locked == "" && r.State is State.Now or State.Today
                    ? blocked with { RequiredScene = Highlands.Reward } : blocked;
            }
            return id is ExpandedFollowUp.Schedule or ExpandedFollowUp.Wand
                ? visit with { ReserveSlot = true } : visit;
        }
        if (id==MarlonSupplies.Scene)
        {
            var visit=r with {Safe=false,HasProgressGate=true};
            if (r.Map!="Town" || f.MostKills==null) return Check(visit,"Confirm the town visit and individual monster totals.");
            if (!f.Host) return Wait(visit,"The farm host must enter town.");
            if (f.Seen(MarlonSupplies.End) || f.Mail(MarlonSupplies.Reward))
                return Wait(visit,"The order has already advanced.");
            return f.MostKills>=MarlonSupplies.Goal ? visit : Wait(visit,"Reach 1,000 monster defeats on one farmer.");
        }
        if (id=="1724095") return Focus("Wizard");
        if (id is Reef.Intro or Reef.Reminder or Reef.Invite)
        {
            var visit=Focus("Lance") with { HasProgressGate=true };
            if (id==Reef.Invite)
            {
                if (!f.Seen(Reef.Intro)) return Wait(visit,"Visit Lance on the island farm first.");
                return f.IslandSun switch
                {
                    true=>visit,
                    false=>Wait(visit,"Return when Ginger Island is sunny."),
                    _=>Check(visit,"Check the weather on Ginger Island.")
                };
            }
            if (id==Reef.Reminder && f.Seen(Reef.Intro)) return Wait(visit,"The island visit has already happened.");
            return f.Mail("lanceMonsterCrops") && f.Mail("Island_UpgradeHouse") ? visit :
                Wait(visit,"Complete Monster Crops and restore the island farmhouse.");
        }
        if (Reef.Place(id) is { } reef)
        {
            var visit=(id==Reef.Guest ? r : Focus("Lance")) with { Safe=false,HasProgressGate=true };
            if (r.Map!=reef) return Check(visit,"Confirm the story location.");
            if (id!=Reef.Guest && !f.Seen(Reef.Invite)) return Wait(visit,"Meet Lance on the farm first.");
            if (id==Reef.Late && f.Seen(Reef.Day)) return Wait(visit,"The daytime visit closes this scene.");
            if (id==Reef.Guest && !f.AtReef && !f.Seen(Reef.Rune) && !f.Seen(Reef.Invite))
                return Wait(visit,"Unlock the basement rune or the north path on the island farm.");
            int end=id==Reef.Guest ? 2140 : id==Reef.Day ? 1800 : 2220;
            if (f.Time>end) return Wait(visit,"Allow enough time for entry and the return home.");
            return visit with { Closes=Math.Min(visit.Closes,end) };
        }
        if (id==Cinema.Scene)
        {
            var visit=r with { Safe=false,HasProgressGate=true };
            if (r.Map!=Cinema.Map || f.Admission is not { } movie)
                return Check(visit,"Confirm the cinema and ticket.");
            if (movie.Stop==null) return movie.Check ? Check(visit,movie.Reason) : Wait(visit,movie.Reason);
            int last=movie.Stop==Cinema.Buy ? 2050 : 2100;
            if (f.Time>last) return Wait(visit,"Try the theater tomorrow.");
            return visit with { Opens=900,Closes=last,Window=$"9 am - {Rules.Time(last)}",
                State=f.Time<900?State.Today:State.Now,Days=0 };
        }
        if (id!=Townhouse.Update && Townhouse.Place(id) is { } location)
        {
            var visit=r with { Safe=false, HasProgressGate=true };
            if (r.Map!=location) return Check(visit,"Confirm this townhouse visit.");
            if (id==Townhouse.Offer && !f.Mail(Townhouse.Theater))
                return Wait(visit,"Wait for the Joja theater project to finish.");
            if (id==Townhouse.Start && !f.Seen(Townhouse.Offer))
                return Wait(visit,"Meet Morris on the farm first.");
            if (id==Townhouse.Visit)
            {
                if (f.Joja!=true) return f.Joja==false ? Wait(visit,"Finish the Joja projects.") :
                    Check(visit,"Confirm the Joja route.");
                if (!(f.AnySeen ?? f.Seen)(Townhouse.Update))
                    return Wait(visit,"A farmer must see the construction update before the path opens.");
            }
            return visit;
        }
        if (id is LegendaryTrio.Invite or LegendaryTrio.Meeting or LegendaryTrio.Return)
        {
            var visit=r with { Safe=false,HasProgressGate=true };
            if (r.Map!=(id==LegendaryTrio.Meeting ? LegendaryTrio.Guild : "Farm"))
                return Check(visit,"Confirm this Guild storyline entrance.");
            if (id==LegendaryTrio.Invite)
                return LegendaryTrio.Missing(f.AnySeen ?? f.Seen) is { } step ? Wait(visit,step) : visit;
            if (id==LegendaryTrio.Return)
                return (f.AnyMail ?? f.Mail)(LegendaryTrio.Reward) ? visit :
                    Wait(visit,"Finish the three deliveries and wait for the completion flag.");
            if (!f.Seen(LegendaryTrio.Invite)) return Wait(visit,"Receive Marlon's invitation on the farm first.");
            return f.Mail("guildMember") ? visit : Wait(visit,"Join the Adventurer's Guild first.");
        }
        if (id is Badlands.WeaponMarker or Badlands.ScheduleMarker or Highlands.Chest)
            return r with { Safe = false, HasProgressGate = false };
        if (id == Highlands.Reward)
        {
            var visit = r with { Safe = false, HasProgressGate = true };
            return f.Mail("lanceMonsterCrops") && f.Seen(Highlands.Crops) ? visit :
                Wait(visit, "Complete Lance's Monster Crops order and wait for the completion flag.");
        }
        if (Highlands.Place(id) is { } target)
        {
            r = r with { Safe = false, HasProgressGate = true };
            if (r.Map != target) return Check(r,"Confirm the entrance for this Highlands visit.");
            if (id == Highlands.Meet && f.Carried(Highlands.Key) > 0 && !f.Seen(Highlands.Marker))
                return Wait(r, "Register the key by entering the Highlands, cavern or farmhouse before the rescue.");
            bool prison = target == Highlands.Prison;
            int close = prison ? 1700 : 2240;
            if (f.Time > close) return Wait(r, "Leave time to return from the Highlands. Try tomorrow.");
            r = r with { Closes = Math.Min(r.Closes,close),
                Window = prison ? "Enter by 5 pm for the return crossing." : "Enter by 10:40 pm to return by boat." };
        }
        if (id == "908074" && r.Map == "FarmHouse")
        {
            var visit = r with { Safe = false, HasProgressGate = true };
            return (f.AnySeen ?? f.Seen)("908072") ? visit : Wait(visit, "Visit the Backwoods with the Wizard first.");
        }
        if (id == Badlands.Unlock && r.Map == "Farm")
        {
            var visit = r with { Safe = false, HasProgressGate = true };
            return Badlands.Ready(f) ? visit : Wait(visit, "Finish the personal grove visits or check day 28 in years 3 through 35 after the Backwoods scene.");
        }
        if (id is Badlands.Arrival or Badlands.Treasure)
        {
            var visit = r with { Safe = false, HasProgressGate = true };
            if (!(f.AnySeen ?? f.Seen)(Badlands.Unlock)) return Wait(visit, "Unlock the northeast portal first.");
            if (id == Badlands.Treasure)
            {
                if (f.Time > 1910) return Wait(visit, "Allow time for a return crossing. Try again tomorrow.");
                return visit with { Closes = Math.Min(1910,visit.Closes), Window = "Enter by 7:10 pm to allow time to return." };
            }
            return visit;
        }
        if (id is "908090" or "908091" && !f.Mail(CommunityProgress.Membership))
            return Wait(r with { Safe = false }, "This connection needs the Joja route.");
        if (id == Pondwood.Unlock && r.Map == "Town")
        {
            var unlock = r with { Safe = false, HasProgressGate = true };
            return f.Seen("8185295") && (f.Seen("191393") || f.Seen("502261"))
                ? unlock : Wait(unlock, "See Sophia's eight-heart event and the Community Center or Joja ceremony.");
        }
        if (Pondwood.Place(id) is { } pond)
        {
            var visit = (id == Pondwood.Arrival ? r : Focus("Scarlett")) with { Safe = false, HasProgressGate = true };
            if (pond != r.Map) return Check(visit, "Confirm the location of the train visit.");
            if (!(f.AnySeen ?? f.Seen)(Pondwood.Unlock))
                return Wait(visit, "Wait until the train opens after the Pelican Town visit.");
            if (id == "3691375" && !f.Seen("3691374") || id == "3691376" && !f.Seen("3691375"))
                return Wait(visit, "See Scarlett's previous heart event before visiting the house.");
            if (!f.AtPondwood && f.Money is not (>= Pondwood.Fare))
                return Wait(visit, "Bring 1,000g for one outbound train ticket.");
            return visit;
        }
        if (ForestVisits.Place(id) is { } forest)
        {
            var visit = r with { Safe = false, HasProgressGate = true };
            if (forest != r.Map) return Check(visit, "Confirm the location of this visit.");
            var any = f.AnySeen ?? f.Seen;
            if (forest == ForestVisits.Woods && !any("191393"))
                return Wait(visit, "Attend the Community Center reopening to unlock the forest warp.");
            if (forest == ForestVisits.Spring && !ForestVisits.SpringOpen(any))
                return Wait(visit, "Finish returning the magic ink to open the southeast path.");
            if (id == "908076" && !any(ForestVisits.FirstSpring))
                return Wait(visit, "Visit the spring first, then leave and return.");
            if (id == "908077" && (f.Mail(CommunityProgress.Membership) || !f.Seen(ForestVisits.FirstWoods)))
                return Wait(visit, "Requires the first woods visit on the Community Center path.");
            return visit;
        }
        if (id == "1000035" && r.Map == InkTrail.Basement)
        {
            r = r with { Safe = false, HasProgressGate = true };
            if (f.Year != 1 || f.Seen(InkTrail.Return))
                return Wait(r, "This visit is limited to year one before the ink handoff.");
            // Entering the tower can retire this scene before the stairs.
            return f.Mail("hasPickedUpMagicInk") ? Check(r, "The tower visit can close this opportunity.") : r;
        }
        if (id == "1337728" && r.Map == SwampRoute.Maze)
            return r with { Safe = false, HasProgressGate = true };
        if (id == "1337731" && r.Map == "Farm")
            return f.AnyMail?.Invoke("HenchmanHouseFixed") == true
                ? r with { Safe = false, HasProgressGate = true }
                : Wait(r, "Finish the repair and wait for confirmation.");
        if (FollowUps.TryGetValue(id, out var follow))
        {
            if (follow.Person != null) r = Focus(follow.Person);
            if (!follow.Mail) r = r with { Links = r.Links.Append("event:" + follow.Gate).ToArray() };
            if (!(follow.Mail ? f.Mail(follow.Gate) : f.Seen(follow.Gate)))
            {
                bool only = !follow.Mail && r.Uncertain == "" && r.Locked == "" &&
                    (r.State is State.Now or State.Today || r.RequiredScene == follow.Gate);
                return Wait(r, "Complete the previous story step first.") with
                {
                    RequiredScene = only ? follow.Gate : null,
                    HasProgressGate = r.HasProgressGate || only
                };
            }
            return r with { Safe = false, HasProgressGate = true };
        }
        // In these four named SVE scenes the entire unlock is outside the
        // key, or the host's first visit to a specific location is sufficient.
        // Retain it as positive evidence so a time-only key can become useful.
        if (id == "8050107" && r.Map == "Railroad")
            return f.Host && f.HostMail("HasSkullKey") ? r with { HasProgressGate = true }
                : Wait(r, "The host needs the Skull Key.");
        if (id == "8050109" && r.Map == "FarmHouse")
            return f.Mail("RailroadBoulderRemoved") ? r with { HasProgressGate = true }
                : Wait(r, "Wait for the railroad repair.");
        if (id == "2554901" && r.Map == "Custom_GrandpasShedRuins" && f.Host)
            return r with { HasProgressGate = true };
        if (id == "2554902" && r.Map == "Farm")
            return f.Host && f.Seen("2554901") ? r with { HasProgressGate = true }
                : Wait(r, "The host needs the earlier visit.");
        if (id == "1337310") return Focus("Claire");
        if (id == "1005015") return Focus("Emily");
        // SVE records the key on arrival at any of three maps. Preserve
        // its place in the entry queue without suggesting a separate visit.
        if (id == "55134261") return r with { Safe = false, HasProgressGate = false };
        if (id == "908070" && (!EventRules.Grove(f.Seen, f.Mail) ||
            r.Map != (f.Spouse == "Wizard" ? "FarmHouse" : "Farm")))
            return Wait(r, "Check the introduction requirements and the correct entrance.");
        if (id == "1000034" && !f.Mail("guildMember"))
            return Wait(r, "Join the Adventurer's Guild first.");
        if (id == "6469705")
        {
            r = Focus("Victor", "Olivia");
            if (f.Dating?.Invoke("Victor") != true || f.Dating?.Invoke("Olivia") != true)
                return Wait(r, "Both relationship requirements must be met.");
        }
        if (id is "5407918" or "5407919")
        {
            r = Focus("Sophia");
            bool married = f.Spouse == "Sophia";
            if (id == "5407918" && (married != (r.Map == "FarmHouse") || !f.Mail("SophiaFairyGarden")) ||
                id == "5407919" && (married == (r.Map == "Farm") || !f.Seen("5407918")))
                return Wait(r, "Check the prior visit and current relationship.");
        }
        if (id == "5978924") return Focus("Wizard");
        return r;
    }

    public static Route Apply(EventFacts facts, string id, Route route, bool? greenRain, bool sve, bool rsv, bool age)
    {
        if (facts.Seen(id)) return route;
        route = Pack(facts, id, route, sve, rsv, age);
        if (route.Days == null) return route;
        bool today = route.Days == 0;
        if (today && greenRain == true)
            return Wait(route, "Location events pause during green rain.");
        int target = facts.Day + route.Days.Value;
        if (RouteFacts.DoorFriendship(route.Map) is { } door)
        {
            // Forecast dates span at most a week, so only one season can roll over.
            string season = target <= 28 ? facts.Season : facts.Season == "fall" ? "winter" : "";
            int? points = facts.Points(door.Person);
            if (!RouteFacts.FriendlyDoor(season, points ?? 0, door.Required))
                return Wait(route with { Safe = false }, points == null
                    ? "The entrance requires friendship outside winter."
                    : $"The entrance requires {door.Required / 250} hearts with {door.Person} outside winter.");
        }
        if (!facts.Mail("HasTownKey") || RidgeVisits.Scene(route.Map) != null || id==StoryEntrance.Boat ||
            rsv && (KiarraStory.Find(id) != null || KiwiStory.Find(id) != null) ||
            route.Map == Emporium.Map || sve && route.Map == "JojaMart")
        {
            if (route.Map is "SeedShop" or "Sunroom" && target % 7 == 3 && facts.WednesdayShopping != true)
                return facts.WednesdayShopping == false
                    ? Wait(route, "Pierre's front door is closed on Wednesday.")
                    : Check(route, "Confirm whether Pierre's opens on Wednesdays.");
            // Use the same installed doors as grouped trips, including the
            // guild entrance to the research wing. Unlisted maps keep their
            // own event conditions and the existing visit/access checks.
            var (open, close) = RouteFacts.Hours(route.Map, sve, facts.Mail("willyHours"), atMap: true);
            if (today && sve && route.Map == "JojaMart")
            {
                if (facts.JojaClose is not (2000 or 2200))
                    return Check(route with { Safe = false }, "Confirm the current JojaMart doors.");
                close = facts.JojaClose;
            }
            if (open == 0) (open, close) = (600, 2600);
            if (sve && route.Map == "Blacksmith") close = 1800;
            int first = Math.Max(open, route.Opens);
            // Stardew's clock ticks in ten-minute steps and rolls over at :60.
            int last = Math.Min(route.Closes, close % 100 == 0 ? close - 50 : close - 10);
            if (first > last || today && facts.Time > last)
                return Wait(route, "The regular front door is closed during the remaining event window.");
            if (first != route.Opens || last != route.Closes && close != 2600)
            {
                string window = $"{Rules.Time(first)} - {Rules.Time(last)}";
                route = route with
                {
                    Opens = first, Closes = last, Window = window,
                    State = today && facts.Time < first ? State.Today : route.State,
                    Description = route.Description + "\nRegular entrance • " + window
                };
            }
        }
        if (today && greenRain == null) return Check(route, "Local weather is unconfirmed.");
        if (route.State == State.Today && route.RequiresPresence)
            return Check(route, "Check who is present when the window opens.");
        return route;
    }
}

// GameLocation.checkForEvents stops at the first eligible key in asset order.
// Re-entering may allow another scene. Never promise both on the same visit.
internal sealed class EventQueue
{
    private readonly List<(string Id, Route Route)> prior = new();

    // Snapshot the rows before this key only. The queue is built anew for
    // each location, in asset order, before user filters or route selection.
    internal EntryBlocks? Blocks(string id, Route? route = null, int lead = 0)
    {
        List<(int Start, int Until)>? intervals = null;
        foreach (var (key, earlier) in prior)
        {
            if (key == id || route != null && (earlier.Map != route.Map ||
                RouteFacts.Minutes(earlier.Opens) > RouteFacts.Minutes(route.Closes) + lead ||
                earlier.Landing != null && route.Landing != null && earlier.Landing != route.Landing)) continue;
            int start = RouteFacts.Minutes(earlier.Opens);
            int until = Math.Min(26 * 60, (RouteFacts.Minutes(earlier.Closes) / 10 + 1) * 10);
            if (start < until) (intervals ??= new()).Add((start - lead, until - lead));
        }
        return intervals == null ? null : new EntryBlocks(intervals);
    }

    // The compact journal scan needs the queue but no per-scene forecasts.
    internal void Observe(string id, Route route)
    {
        if (route.State is State.Now or State.Today) prior.Add((id, route));
    }

    public Route Consider(string id, Route route, int time, bool buyingTicket = false)
    {
        if (route.State is not (State.Now or State.Today)) return route;
        // A box-office stop starts one tick before entering the lobby.
        // Only the purchasing player's appointment uses that earlier clock.
        int lead = buyingTicket ? Cinema.Buy.Minutes - Cinema.Admit.Minutes : 0;
        var blocks = Blocks(id, route, lead);
        // Even when this row loses to an earlier one it can still take
        // priority over later entries. Always retain its full original span.
        Observe(id, buyingTicket ? route with { Closes = 2100 } : route);
        if (blocks == null) return route;
        int earliest = RouteFacts.Minutes(Math.Max(time, route.Opens));
        int next = blocks.Next(earliest);
        if (next > RouteFacts.Minutes(route.Closes) || next + RouteFacts.SceneMinutes + lead >= 26 * 60 ||
            next > earliest && route.RequiresPresence)
            return EventEntry.Check(route, EntryBlocks.Conflict);
        return route with { EntryBlocks = blocks, State = next > earliest ? State.Today : route.State };
    }
}
