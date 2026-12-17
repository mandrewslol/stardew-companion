using static StardewCompanion.Highlands;

namespace StardewCompanion;

internal static class HighlandsChecks
{
    internal static void Run(Action<bool,string> check)
    {
        var seen = new HashSet<string> { Boat, Intro };
        var tiles = new Dictionary<(string,int,int),string>
        {
            [(Summit,53,30)] = "Warp 129 143 Custom_Highlands",
            [(Field,129,144)] = "Warp 52 30 Custom_AdventurerSummit",
            [(Field,129,112)] = "Warp 7 9 Custom_HighlandsOutpost"
        };
        var warps = new HashSet<(string,int,int,string,int,int)> {
            (Field,50,36,Cave,120,147),(Cave,120,149,Field,50,37),
            (Cave,135,0,Prison,19,24),(Prison,19,25,Cave,135,1),(Post,7,10,Field,129,113)
        };
        var path = new HashSet<(string,int,int)>();
        bool Enter(string m,bool gear=true,bool visit=true,(string,int,int)? block=null) =>
            Entrance(m,seen.Contains,p=>visit && p==Summit,(p,x,y,t)=>t?null:tiles.GetValueOrDefault((p,x,y)),
                (p,x,y,q,u,v)=>warps.Contains((p,x,y,q,u,v)),()=>gear,
                (p,x,y)=>{path.Add((p,x,y)); return block!=(p,x,y);});
        check(Enter(Field) && Enter(Cave) && Enter(Prison) && path.Count==456 &&
            path.Contains((Cave,120,147)) && path.Contains((Field,50,37)), "Highlands round trip " + path.Count);
        foreach (var blocked in path.ToArray())
        {
            check(!Enter(Prison,block:blocked),"blocked Highlands tile " + blocked);
            check(Enter(Cave,block:blocked)==(blocked.Item1==Prison || blocked.Item1==Cave &&
                blocked is not (Cave,120,147 or 148)),"independent cavern entrance "+blocked);
        }
        foreach (var edge in warps.ToArray())
        {
            warps.Remove(edge);
            check(Enter(Prison)==(edge.Item1==Post) && Enter(Field)==(edge.Item1!=Post) &&
                Enter(Cave)==(edge.Item1 is Post or Prison || edge.Item4==Prison),"changed warp " + edge);
            warps.Add(edge);
        }
        foreach (var (tile,value) in tiles.ToArray())
        {
            tiles[tile] = value + " extra";
            check(!Enter(Field) && Enter(Prison)==(tile.Item3==112),"changed boat or outpost " + tile);
            tiles[tile] = value;
        }
        foreach (var map in new[]{ Field,Cave,Prison })
        {
            check(!Enter(map,false) && !Enter(map,visit:false),"gear and summit " + map);
            seen.Remove(Boat);
            check(!Enter(map),"personal boat required " + map);
            seen.Add(Boat);
        }
        var facts = new EventFacts(2,"summer",14,800,156,30000,0,false,null,seen.Contains,_=>true,_=>1500,
            s=>s==Key || s=="(O)"+Key?1:0,s=>s,_=>0,_=>false,false) { Festival = false };
        var summit = new Page("quest:test",Subject.Journal,"Delivery","",State.Today,History.Incomplete,
            Place:Summit,Action:"Deliver",Trip:new(Summit));
        seen.UnionWith([Marker,Free]);
        foreach (var key in new[] { Crops+"/e "+Intro, Study+"/f Lance 1500", Return+"/n HasDwarvishTranslationGuide",
            Free+"/e "+Marker+"/k "+Meet+"/i "+Key+"/n HasDwarvishTranslationGuide",
            Free+"/e "+Marker+"/e "+Meet+"/i "+Key+"/n HasDwarvishTranslationGuide",
            Meet+"/k "+Free+"/n HasDwarvishTranslationGuide" })
        {
            var parts = key.Split('/');
            string id = parts[0], map = Place(id)!;
            seen.Remove(id);
            if (key.Contains("/e "+Meet)) seen.Add(Meet);
            if (id==Meet)
            {
                seen.Remove(Free);
                seen.Remove(Marker);
                facts = facts with { Carried = _=>0 };
            }
            check(Matches(map,key) && !Matches(map,key+" ") && !Matches(Summit,key),"exact key " + id);
            var clauses = StoryCache.Tokenize(parts[1..]);
            var route = EventEntry.Apply(facts,id,EventRules.ReadParsed(facts,map,clauses,false)!,false,true,false,false);
            check(!route.Safe && EventRules.Suggest(facts,id,route,true,true,false,false),"live gates " + id);
            var hint = GroupHints.Scene(route,clauses,(_,_,e)=>e,facts.Carried,out var items)!;
            check(hint!=null && (id==Free ? items.SequenceEqual(["(O)"+Key]) : items.Length==0),"carried rescue item " + id);
            Trip? Permit(string name,bool access) =>
                RouteFacts.Access(hint!,true,false,false,false,false,true,14,access,"event:"+name);
            check(Permit(id,true)==hint && Permit("test",true)==null && Permit(id,false)==null,"visit " + id);
            var page = new Page("event:"+id,Subject.Events,id,"",State.Now,History.Incomplete,Place:map,Action:"Visit",
                Hidden:true,Trip:Permit(id,true),Days:0);
            var start = new TravelState(Summit,600,14,new(),0,Summit:true);
            for (int min=360;min<1560;min+=10)
            {
                int time = min/60*100+min%60;
                bool ok = map==Prison ? min+340<=1020 : min+20<=1360;
                var window = EventEntry.Window(route,Summit,time,default);
                check((window.State==State.Now)==ok && (RoutePlanner.Plan(start with { Time=time },[page])!=null)==ok,
                    "Highlands time " + id + "/" + time);
            }
            var book = new Index([page,summit],false,dayOfMonth:14,here:Summit);
            var board = new TaskBoard(new Preferences { Walkthrough=true, CategoriesConfigured=true });
            board.Publish(book,start);
            check(board.Rows.Length==1 && board.Rows[0].Id==summit.Id,"concealed Highlands " + id);
            board.ToggleSubject(Subject.Secrets);
            board.Publish(book,start);
            check(board.Rows.Length==2 && board.Rows[1].Id==page.Id && board.Rows.All(r=>r.Together==(map==Field?1:0)),
                "Summit pairing " + id + " " + string.Join(",",board.Rows.Select(r=>r.Id+"/"+r.Together)) +
                " plan=" + (RoutePlanner.Plan(start,[summit,page],true)!=null) + " search=" +
                string.Join(",",RoutePlanner.Search(start,[summit,page])?.Ids ?? []));
            if (map==Prison) check(RoutePlanner.Plan(start,[page,summit],true)==null,"prison ends the trip");
            seen.Add(id);
            check(!EventRules.Suggest(facts,id,route,true,true,false,false),"retired " + id);
        }
        check(Directions(Free,"Farm",false,false,true).Any(s=>s.Contains("stored")) &&
            !Directions(Free,Cave,true,true,false).Any(s=>s==Sail || s.Contains("register")) &&
            Directions(Return,Field,false,true,false).Any(s=>s.Contains("outpost")), "directions follow current phase");
    }
}
