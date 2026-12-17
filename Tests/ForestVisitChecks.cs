using static StardewCompanion.ForestVisits;

namespace StardewCompanion;

internal static class ForestVisitChecks
{
    internal static void Run(Action<bool,string> check)
    {
        var team = new HashSet<string> { "418172", "191393" };
        var seen = new HashSet<string> { "77760017","908072","1000037","1111200" };
        var paths = new HashSet<(int x,int y)>();
        string? Warp(string name,int x,int y,bool touch) => (name,x,y,touch) switch
        {
            ("Forest",19,110,true) => "MagicWarp Custom_JunimoWoods 37 2",
            (Woods,37,2,true) => "MagicWarp Forest 19 110", _ => null
        };
        bool Door(string map, string skip = "", (int,int)? block = null) =>
            Enter(map, m => m != skip, team.Contains, (m,x,y,t) => skip == m + ":tile" ? null : Warp(m,x,y,t),
                (m,x,y,n,u,v) => m + ":edge" != skip && (m,x,y,n,u,v) is (West,156,141,Spring,1,23) or (Spring,-1,23,West,154,141),
                (x,y) => { paths.Add((x,y)); return (x,y) != block; });
        check(Door(Spring) && paths.Count == 65 && paths.Contains((115,117)) && paths.Contains((155,141)), "southeast path");
        foreach (var cell in paths.ToArray()) check(!Door(Spring,block:cell), "missing path tile " + cell);
        check(!Door(Spring, West) && !Door(Spring, West + ":edge") && !Door(Spring, Spring + ":edge"), "both spring crossings");
        check(Door(Woods) && !Door(Woods, "Forest") && !Door(Woods, "Forest:tile") && !Door(Woods, Woods + ":tile"), "both warp tiles");
        team.Clear();
        check(!Door(Woods) && !Door(Spring), "geometry cannot replace unlocks");
        foreach (string marker in new[] { "418172","3073012","3073013","Parrot.RomRas_MagicInkStandardPart2","Parrot.RomRas_MagicInkMarriedPart2" })
        {
            team.Add(marker);
            check(!Door(Woods) && Door(Spring), "separate story paths " + marker);
            team.Remove(marker);
        }
        team.UnionWith(["418172","191393"]);

        foreach (var key in new[] { "1000037/", "1111200/", "1000007/t 600 1150/w sunny/y 2/z winter/f Abigail 2000/e 1000037",
            "7776008/f Apples 2500/e 77760017", "908076/e 908072","908077/e 908072" })
        {
            var id = key.Split('/')[0];
            var map = Place(id)!;
            string parent = Parent(map)!;
            int minutes = map == Woods ? 40 : 80;
            seen.Remove(id);
            var clauses = key.Split('/').Skip(1).ToArray();
            var facts = new EventFacts(2,"summer",14,800,154,20000,0,true,null,seen.Contains,
                _=>false,_=>2500,_=>0,s=>s,_=>0,_=>false,true)
                { AnySeen = key => team.Contains(key) || seen.Contains(key), Festival = false };
            Route Read(EventFacts f) => EventEntry.Apply(f,id,EventRules.Read(f,map,clauses,false)!,false,true,false,false);
            check(Matches(map,id,key) && !Matches(map,id,key+"/") && !Matches(parent,id,key) &&
                Directions(id) != "" && Door(map), "exact forest visit " + id);
            var route = Read(facts);
            bool Eligible(EventFacts f, Route r) => EventRules.Suggest(f,id,r,true,true,false,false);
            check(!route.Safe && Eligible(facts,route) && !Eligible(facts,Read(facts with { AnySeen = _ => false })),
                "private visit with team access " + id);
            var entry = GroupHints.Scene(route,StoryCache.Tokenize(clauses),(_,_,n)=>n,_=>0,out _)!;
            Trip? Permit(Trip trip, string tag, bool allowed = true, bool sve = true) =>
                RouteFacts.Access(trip,sve,false,false,false,false,false,14,allowed,"event:"+tag);
            var trip = Permit(entry,id);
            check(trip != null && Permit(entry,id,false) == null && Permit(entry,id,true,false) == null &&
                Permit(entry,"other") == null && Permit(entry with { Choice = "" },id) == null, "restricted forest arrival " + id);
            var visit = new Page("event:"+id,Subject.Events,"Visit","",State.Now,History.Incomplete,
                Place:map, Action:"Visit", Trip:trip, Hidden:true, Relationships:route.Relationships, Days:route.Days);
            var nearby = new Page("quest:delivery",Subject.Journal,"Delivery","",State.Today,History.Incomplete,
                Place:parent,Action:"Deliver",Trip:new(parent));
            var state = new TravelState(parent,800,14,new(),0);
            for (int t=360;t<1560;t+=10)
            {
                int time = t/60*100+t%60;
                bool fit = t + minutes <= (id == "1000007" ? 710 : 1530);
                check((RoutePlanner.Plan(state with { Time = time },[visit]) != null) == fit, "departure " + id + "/" + time);
            }
            var book = new Index([visit,nearby,new("person:Apples",Subject.People,"Apples",""),
                new("person:Abigail",Subject.People,"Abigail","")],false,dayOfMonth:14,here:parent);
            var board = new TaskBoard(new Preferences { Walkthrough = true, CategoriesConfigured = true });
            board.Publish(book,state);
            check(board.Rows.All(r=>r.Id != visit.Id), "forest visit concealed " + id);
            board.ToggleSubject(Subject.Secrets);
            if (id is "7776008" or "1000007")
            {
                check(board.Rows.All(r=>r.Id != visit.Id), "focus required " + id);
                board.TogglePerson(id == "7776008" ? "Apples" : "Abigail");
            }
            board.Publish(book,state);
            check(board.Rows.Length == 2 && board.Rows.All(r=>r.Together == 1) && board.Rows[1].Id == visit.Id,
                "one outing from approach " + id);
            seen.Add(id);
            check(!Eligible(facts,route), "seen visit retired " + id);
        }
    }
}
