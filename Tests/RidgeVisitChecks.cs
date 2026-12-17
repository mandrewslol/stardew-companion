using static StardewCompanion.RidgeVisits;

namespace StardewCompanion;

internal static class RidgeVisitChecks
{
    internal static void Run(Action<bool,string> check)
    {
        var actions = new Dictionary<(string,int,int),string>
        {
            [(Hike,60,42)] = "Warp 6 10 " + House,
            [(Village,96,73)] = "Warp 24 31 " + Greenhouse,
            [(Village,114,21)] = "Warp 7 16 " + Lobby,
            [(Lobby,31,5)] = "Message rsv.eventhallbdaytoday",
            [(Lobby,33,3)] = "Warp 14 30 " + Hall
        };
        var exits = new HashSet<(string,int,int,string,int,int)> {
            (House,6,12,Hike,60,43), (Greenhouse,24,33,Village,96,74),
            (Lobby,7,18,Village,114,22), (Hall,14,32,Lobby,33,4)
        };
        var flags = new HashSet<string> { Hotel, Green, Booked };
        var seen = new HashSet<string> { "75160181", "75160441" };
        bool Door(string map, int now = 2300, bool host = true, bool booked = true, string skip = "") =>
            Enter(map, now, host, place => place != skip, seen.Contains, flags.Contains, booked,
                (m,x,y,touch) => touch ? null : actions.GetValueOrDefault((m,x,y)),
                (m,x,y,to,u,v) => exits.Contains((m,x,y,to,u,v)));
        const string prefix = "RSV.BirthdayBooked.";
        foreach (string season in new[] { "Spring","Summer","Fall","Winter" })
            for (int day = 1; day <= 28; day++)
            {
                string name = season.ToLowerInvariant();
                string marker = prefix + $"Test.{day}-{season}-3";
                check(Guest([Booked,marker], 3, name, day) == "Test" &&
                    Guest([marker,marker.Replace("Test", "Other")], 3, name, day) == null &&
                    Guest([marker], 3, name, day%28+1) == null && Guest([marker], 4, name, day) == null &&
                    Guest([marker+"0"], 3, name, day) == null, "booking " + season + day);
            }
        check(Guest([prefix+"A.11-Summer-3"], 3, "summer", 1) == null &&
            Guest([prefix+"A.1-Summer-3", prefix+"B.11-Summer-3"], 3, "summer", 1) == null &&
            Guest([prefix+"A.Other.1-Summer-3"], 3, "summer", 1) == null, "ambiguous party markers");
        foreach (var (key, action) in actions.ToArray())
        {
            var map = key.Item1 == Hike ? House : key.Item2 == 96 ? Greenhouse : Hall;
            actions[key] = action + " edited";
            check(!Door(map), "changed door " + key);
            actions[key] = action;
        }
        foreach (var exit in exits.ToArray())
        {
            exits.Remove(exit);
            check(!Door(exit.Item1 == Lobby ? Hall : exit.Item1), "missing return " + exit.Item1);
            exits.Add(exit);
        }
        check(!Door(Hall, booked:false) && !Door(Hall, skip:Village) && !Door(House, host:false), "party and host gates");
        seen.Add("75160182");
        check(!Door(House), "prior meeting excludes cliff scene");
        seen.Remove("75160182");
        flags.Remove(Green);
        flags.Remove(Hotel);
        check(!Door(Greenhouse) && !Door(Hall), "host repairs required");
        flags.UnionWith([Green,Hotel]);
        foreach (var (map, key) in new[] { (Hall,Party), (House,Night+"/H/e 75160181/k 75160182"),
            (Greenhouse,Date+"/e 75160441/D Zayne/f Zayne 2500/t 600 1800") })
        {
            var id = Scene(map)!;
            var parent = Parent(map)!;
            check(Matches(map,id,key) && !Matches(map,id,key+"/extra") && Directions(id) != null && Door(map) &&
                !Door(map,skip:parent), "exact entrance " + id);
            var clauses = key.Split('/').Skip(1).ToArray();
            var facts = new EventFacts(3,"summer",1,1400,125,20000,5000,true,null,seen.Contains,
                flags.Contains, _=>2500,_=>0, s=>s,_=>0,flags.Contains,false)
                { HotelGuest = "Test", Dating = name => name == "Zayne", Festival = false };
            var entry = new Trip(map, Minutes:20, Choice:"event:" + map);
            Trip? Permit(Trip t, bool allowed, string scene) =>
                RouteFacts.Access(t,true,false,true,false,false,false,1,allowed,"event:" + scene);
            check(Permit(entry,false,id) == null && Permit(entry,true,"other") == null &&
                Permit(entry with { Choice = "" },true,id) == null, "deny generic visits to event interiors " + id);
            for (int min = 0; min < 1200; min += 10)
            {
                int time = 600 + min/60*100 + min%60;
                var now = facts with { Time = time };
                var route = EventEntry.Apply(now, id, EventRules.Read(now,map,clauses,false)!, false,false,true,false);
                bool allowed = Door(map,time);
                bool eligible = EventRules.Suggest(now,id,route,allowed,false,true,false);
                bool window = map == House ? time >= 2300 : map == Hall ? time < 2400 : time <= 1800;
                check(eligible == window, "scene window " + id + "/" + time);
                if (!eligible) continue;
                var hint = GroupHints.Scene(route, StoryCache.Tokenize(clauses), (_,_,n) => n, _=>0, out _);
                var trip = Permit(hint!, allowed,id);
                var task = new Page("event:"+id, Subject.Events, "Visit", "", route.State, History.Unknown,
                    Place:map, Action:"Visit", Hidden:true, Relationships:route.Relationships, Trip:trip, Days:route.Days);
                var state = new TravelState(parent,time,1,new(),0);
                int last = map == House ? 2510 : map == Hall ? 2330 : 1740;
                check(trip != null && !route.Safe && (RoutePlanner.Plan(state,[task]) != null) == (time <= last),
                    "last departure " + id + "/" + time);
                if (time != (map == House ? 2300 : 1400)) continue;
                string? name = map == Hall ? "Test" : map == Greenhouse ? "Zayne" : null;
                var person = new Page("person:"+name, Subject.People, "Test", "");
                var before = new Page("quest:near",Subject.Journal,"Outside","",State.Today,History.Incomplete,
                    Place:parent,Action:"Walk",Trip:new(parent));
                var book = new Index([task,person,before],false,dayOfMonth:1,here:parent);
                var prefs = new Preferences { Walkthrough = true, CategoriesConfigured = true };
                var board = new TaskBoard(prefs);
                board.Publish(book,state);
                check(board.Rows.All(r => r.Id != task.Id), "private event " + id);
                board.ToggleSubject(Subject.Secrets);
                if (name != null)
                {
                    check(board.Rows.All(r => r.Id != task.Id), "focus required " + id);
                    board.TogglePerson(name);
                }
                board.Publish(book,state);
                check(board.Rows.Length == 2 && board.Rows.All(r => r.Together == 1) &&
                    board.Rows[1].Id == task.Id, "approach and actual entry " + id + " rows " +
                        string.Join(",", board.Rows.Select(r => r.Id)) + " upcoming " + string.Join(",",board.Upcoming.Select(r => r.Id)));
            }
        }
    }
}
