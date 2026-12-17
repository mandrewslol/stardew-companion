using static StardewCompanion.Pondwood;

namespace StardewCompanion;

internal static class PondwoodChecks
{
    internal static void Run(Action<bool,string> check)
    {
        var actions = new Dictionary<(string,int,int,bool),string>
        {
            [("Railroad",38,40,false)] = "MinecartTransport GrampletonSuburbs",
            [(Station,35,14,false)] = "MinecartTransport Railroad",
            [(Station,28,0,true)] = "Warp Custom_GrampletonSuburbs 37 36",
            [(Village,37,37,true)] = "Warp Custom_GrampletonSuburbsTrainStation 28 1",
            [(Village,36,16,false)] = "Warp 20 28 Custom_ScarlettHouse"
        };
        string? Tile(string m,int x,int y,bool t) => actions.GetValueOrDefault((m,x,y,t));
        bool Warp(string m,int x,int y,string n,int u,int v) => (m,x,y,n,u,v) == (House,20,29,Village,36,17);
        check(Tickets(Out,Back,Tile) && Entrance(House,Tile,Warp), "ticket signs and doors");
        foreach (var (key,val) in actions.ToArray())
        {
            actions[key] = val + " changed";
            check(!(Tickets(Out,Back,Tile) && Entrance(House,Tile,Warp)), "changed sign or entrance " + key);
            actions[key] = val;
        }
        check(!Tickets(Out with { Price = 0 },Back,Tile) && !Tickets(Out,Back with { Price = 1 },Tile) &&
            !Tickets(Out with { Condition = "new" },Back,Tile) && !Tickets(Out,Back with { X = 38 },Tile) &&
            !Tickets(null,Back,Tile) && !Entrance(House,Tile,(_,_,_,_,_,_)=>false), "changed ticket or return");
        var train = new TravelAccess(PondwoodTrain:true);
        var state = new TravelState("Railroad",800,14,new(),1000,Access:train);
        var seen = new HashSet<string> { Unlock, "3691374", "3691375", "SVE.Scarlett.10heart.p1", "SVE.Scarlett.14heart.p1" };
        string[] keys = ["3691373/t 600 2200", "3691374/f Scarlett 500/t 600 1900/w sunny",
            "3691375/f Scarlett 1000/t 600 2100","3691376/f Scarlett 1500/t 600 1800/w sunny",
            "3691376/f Scarlett 1500/t 1810 2300/w sunny","3691376/f Scarlett 1500/t 600 1800/w rainy",
            "SVE.Scarlett.10heart.p2/e SVE.Scarlett.10heart.p1/w sunny/t 600 1700",
            "SVE.Scarlett.14heart.p2/O Scarlett/e SVE.Scarlett.14heart.p1/t 600 1800/w sunny"];
        var pages = new List<Page>();
        foreach (var key in keys)
        {
            var clauses = key.Split('/');
            string id = clauses[0], map = Place(id)!;
            seen.Remove(id);
            var facts = new EventFacts(2,"summer",14,800,154,20000,Fare,true,"Scarlett",seen.Contains,_=>false,
                _=>2500,_=>0,s=>s,_=>0,_=>false,true) { Festival = false };
            Route Read(EventFacts f) => EventEntry.Apply(f,id,EventRules.Read(f,map,clauses[1..],
                key.EndsWith("rainy",StringComparison.Ordinal))!,false,true,false,false);
            var route = Read(facts);
            check(Matches(map,id,key) && !Matches(map,id,key+"/new") && !route.Safe &&
                EventRules.Suggest(facts,id,route,true,true,false,false) && Directions(id,"Railroad").First().Contains("1,000g") &&
                (id == Arrival || route.Relationships!.Contains("Scarlett")), "effective visit " + key);
            check(Read(facts with { Money = null }).State == State.Blocked &&
                Read(facts with { Money = 0, AtPondwood = true }).State == route.State, "free local visit " + id);
            var trip = GroupHints.Scene(route,StoryCache.Tokenize(clauses,1),(_,_,n)=>n,_=>0,out _)! with { Cost = Fare };
            Trip? Permit(bool unlock, string requested) =>
                RouteFacts.Access(trip,true,false,false,false,false,true,14,unlock,"event:"+requested);
            check(Permit(true,id) != null && Permit(false,id) == null && Permit(true,"other") == null, "first visit access " + id);
            var page = new Page("event:"+id,Subject.Events,id,"",route.State,History.Incomplete,Place:map,
                Action:"Visit",Trip:Permit(true,id),Hidden:true,Relationships:route.Relationships,Days:route.Days,
                Steps:Directions(id,state.Origin).Append("Enter "+map).ToArray());
            pages.Add(page);
            int distance = map == Station ? 40 : map == Village ? 60 : 80;
            int close = RouteFacts.Minutes(route.Closes);
            for (int min = 360; min < 1560; min += 10)
            {
                int now = min/60*100+min%60;
                var entry = EventEntry.Window(route,"Railroad",now,train);
                bool fits = min + distance <= close;
                check((entry.State is State.Now or State.Today) == fits &&
                    (RoutePlanner.Plan(state with { Time = now },[page]) != null) == fits, "departure " + id + "/" + now);
            }
            seen.Add(id);
            check(!EventRules.Suggest(facts,id,route,true,true,false,false), "seen train visit retired " + id);
        }
        var arrival = pages[0];
        var meeting = pages[1];
        var walk = new Page("quest:walk",Subject.Journal,"Walk","",State.Now,History.Incomplete,
            Place:"Railroad",Action:"Deliver",Trip:new("Railroad"));
        var pair = RoutePlanner.Plan(state,[meeting,arrival]);
        check(pair is { Ids.Length: 2 } && pair.Ids[0] == arrival.Id && pair.Packing.Single() == $"Budget {Fare:N0}g" &&
            pair.Walk(0).Contains("1,000g") && !pair.Walk(1).Contains("1,000g"), "one ticket for two arrivals");
        check(RoutePlanner.Plan(state with { Access = default },[arrival]) == null &&
            RoutePlanner.Plan(state,[arrival with { Trip = arrival.Trip! with { Cost = 0 } }]) == null &&
            RoutePlanner.Plan(state,[arrival,walk,meeting],true) == null &&
            RoutePlanner.Plan(state,[meeting,arrival],true) == null, "no unverified or repeated trip");
        var local = state with { Origin = Station, Gold = 0 };
        var village = meeting with { Trip = meeting.Trip! with { Cost = 0 } };
        check(RoutePlanner.Plan(local,[village,walk]) is { Packing.Length: 0 } free && free.Walk(1).Contains("free train") &&
            RoutePlanner.Plan(local,[walk,village],true) == null, "return is free without another boarding");
        var stock = new Stock();
        stock.Add(new("(O)24",1,0,-75,"Parsnip","Farm","Chest",false));
        var supply = walk with { Needs = [Acquisition.FromStock(stock,"24","Parsnip",1,0)], Trip = new("Railroad",Cost:100) };
        for (int g=975;g<=1125;g++)
        {
            var start = state with { Origin = "Farm",Gold = g,Items = stock };
            var run = RoutePlanner.Search(start,[meeting,arrival]);
            check((run?.Ids.Length == 2) == (g>=1000), "combined wallet " + g);
            var pickup = RoutePlanner.Plan(start,[arrival,supply,meeting]);
            check((pickup != null) == (g>=1100) && (pickup == null || pickup.Packing[0] == $"Budget {1100:N0}g"),
                "pickup and fare " + g);
        }
        var board = new TaskBoard(new Preferences { Walkthrough = true, CategoriesConfigured = true });
        var book = new Index([arrival,meeting,new("person:Scarlett",Subject.People,"Scarlett","")],false,dayOfMonth:14,here:"Railroad");
        board.Publish(book,state);
        check(board.Rows.Length == 0,"train privacy");
        board.ToggleSubject(Subject.Secrets);
        check(board.Rows.Length == 1 && board.Rows[0].Id == arrival.Id, "private character needs focus");
        board.TogglePerson("Scarlett");
        board.Publish(book,state);
        check(board.Rows.Length == 2 && board.Rows.All(r=>r.Together==1) && board.Rows[0].Id == arrival.Id,
            "train and meeting share outing");
        check(board.Rows.SelectMany(r=>r.Directions()).Count(s=>s.Contains("[38,40]"))==1 &&
            board.Rows[1].Directions().All(s=>!s.Contains("Railroad") && !s.Contains("1,000g")) &&
            board.Rows[1].Directions().Count(s=>s.Contains("[28,0]"))==1 &&
            board.Rows[1].Directions().Contains("Enter "+Village) &&
            Suggestion.From(meeting).Directions().Any(s=>s.Contains("[38,40]")),
            "expanded rows show only one boarding and retain manual, local and event instructions");
        board.Publish(new Index([village,new("person:Scarlett",Subject.People,"Scarlett","")],false,dayOfMonth:14,here:Station),local);
        check(board.Rows.Length == 1 && board.Rows[0].Id == village.Id && board.CurrentTrip?.Packing.Length == 0 &&
            !board.Rows[0].Directions().Any(s=>s.Contains("[38,40]")),
            "arrival drops ticket after boarding");
    }
}
