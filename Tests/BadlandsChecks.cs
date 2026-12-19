using static StardewCompanion.Badlands;
using static StardewCompanion.ExpansionSecretRules;

namespace StardewCompanion;

internal static class BadlandsChecks
{
    internal static void Run(Action<bool,string> check)
    {
        var seen = new HashSet<string>();
        string[] needs = ["908072","1337098","908073","908074","908076","908075","908077"];
        var facts = new EventFacts(2,"summer",14,800,156,30000,0,false,null,seen.Contains,_=>false,_=>0,
            _=>0,s=>s,_=>0,_=>false,false) { Festival = false };
        for (int mask=0; mask<128; mask++)
        {
            seen.Clear();
            for (int i=0;i<needs.Length;i++) if ((mask & (1<<i)) != 0) seen.Add(needs[i]);
            foreach (bool joja in new[] { false,true })
            {
                var day = facts with { Mail = id=>joja && id=="JojaMember" };
                bool regular = joja ? (mask&31)==31 : mask==127;
                check(Ready(day)==regular && Ready(day with { Day=28, Year=2 })==regular &&
                    Ready(day with { Day=27, Year=3 })==regular && Ready(day with { Day=28, Year=36 })==regular,
                    "personal connection gate " + mask + "/" + joja);
                check(Ready(day with { Day=28,Year=3 })==((mask&1)!=0) &&
                    Ready(day with { Day=28,Year=35 })==((mask&1)!=0), "alternate day " + mask);
            }
        }
        seen.Clear();
        var team = new HashSet<string> { "908071", Unlock };
        var tiles = new Dictionary<(string,int,int,bool),string>
        {
            [("Backwoods",21,0,true)] = "LoadMap Custom_EnchantedGrove 30 32 0",
            [(Grove,30,35,true)] = "LoadMap Backwoods 21 1",
            [(Grove,40,10,true)] = "MagicWarp Custom_CastleVillageOutpost 39 36",
            [(Post,39,36,true)] = "MagicWarp Custom_EnchantedGrove 40 10",
            [(Post,24,36,false)] = "Warp 20 14 Custom_DesertRailway",
            [(Rail,20,15,false)] = "Warp 24 37 Custom_CastleVillageOutpost"
        };
        var edges = new HashSet<(string,int,int,string,int,int)> {
            (Rail,9,16,Field,228,83),(Field,228,82,Rail,9,15),(Field,7,134,Cave,10,15),(Cave,10,17,Field,7,136)
        };
        var path = new HashSet<(int,int)>();
        bool Enter(string map, bool armed=true, (int,int)? block=null) =>
            Entrance(map,team.Contains,m=>m=="Backwoods",(m,x,y,t)=>tiles.GetValueOrDefault((m,x,y,t)),
                (m,x,y,n,u,v)=>edges.Contains((m,x,y,n,u,v)),()=>armed,(x,y)=>{ path.Add((x,y)); return block!=(x,y); });
        check(Enter(Cave) && path.Count==296 && path.Contains((7,135)) && path.Contains((228,83)), "crossing path");
        foreach (var tile in path.ToArray()) check(!Enter(Cave,block:tile),"blocked crossing " + tile);
        foreach (var edge in edges.ToArray())
        {
            edges.Remove(edge);
            check(!Enter(Cave) && Enter(Rail),"missing return " + edge);
            edges.Add(edge);
        }
        foreach (var (key,val) in tiles.ToArray())
        {
            tiles[key]=val+" new";
            check(!Enter(Cave) && !Enter(Rail),"changed side " + key);
            tiles[key]=val;
        }
        check(!Enter(Cave,false) && Enter(Rail,false) && Enter(Post,false),"weapon needed only to cross");
        team.Remove(Unlock);
        check(!Enter(Cave) && !Enter(Rail) && !Enter(Post),"unlit portal");
        team.Add(Unlock);
        facts = facts with { AnySeen = team.Contains };
        check(!Ready(facts),"team access does not complete personal story");
        Page Visit(string id,string map)
        {
            string key=id==Treasure ? id+"/" : id;
            check(Matches(map,key) && !Matches(map,key+"x"),"exact entrance " + id);
            var route = EventEntry.Apply(facts,id,EventRules.Read(facts,map,[],false)!,false,true,false,false);
            check(!route.Safe && EventRules.Suggest(facts,id,route,true,true,false,false),"entry " + id);
            var hint=GroupHints.Scene(route,[],(_,_,end)=>end,_=>0,out _)!;
            Trip? Permit(string name,bool access) =>
                RouteFacts.Access(hint,true,false,false,false,false,true,14,access,"event:"+name);
            check(Permit(id,true)!=null && Permit(id,false)==null && Permit("other",true)==null,"door " + id);
            var page = new Page("event:"+id,Subject.Events,id,"",State.Now,History.Incomplete,Place:map,Action:"Visit",
                Hidden:true,Trip:Permit(id,true),Days:0);
            for(int min=360;min<1560;min+=10)
            {
                int time = min/60*100+min%60;
                var state = new TravelState("Farm",time,14,new(),0);
                var expected = id==Treasure ? min+330+20<=1170 : min+110+20<1560;
                var window = EventEntry.Window(route,"Farm",time,default);
                check((window.State==State.Now)==expected && (RoutePlanner.Plan(state,[page])!=null)==expected,"return " + id + "/" + time);
            }
            seen.Add(id);
            check(!EventRules.Suggest(facts,id,route,true,true,false,false),"retire " + id);
            return page;
        }
        var railway=Visit(Arrival,Rail);
        var cave=Visit(Treasure,Cave);
        var start=new TravelState("Farm",600,14,new(),0);
        check(RoutePlanner.Plan(start,[cave,railway],true)==null && RoutePlanner.Plan(start,[cave,railway])?.Ids[0]==railway.Id,
            "no appointment after the crossing");
        const string splitter = "FlashShifter.StardewValleyExpandedCP_Monster_Splitter";
        const string shield = "FlashShifter.StardewValleyExpandedCP_Heavy_Shield";
        check(OutpostChest(27,37,false,splitter)==null && OutpostChest(29,37,false,shield)==null &&
            OutpostChest(29,37,true,splitter)==null && OutpostChest(27,37,false,null)==null,"physical reward identity");
        Page[] all = [OutpostChest(27,37,false,shield)!, OutpostChest(29,37,false,splitter)!, OutpostChest(35,25,false,Schedule)!];
        for(int mask=0;mask<8;mask++) for(int slots=0;slots<=3;slots++)
        {
            var drops = all.Where((_,i)=>(mask&(1<<i))!=0).ToList();
            var stops = OutpostWalk(drops,slots).Select(p=>p.GuideOnly?p:
                p with { Trip=GroupStops.Secret(p,false,false,false,false) }).ToArray();
            int count = Math.Min(drops.Count,slots);
            check(stops.Length==drops.Count && stops.Count(p=>p.Trip!=null)==count,"backpack space " + mask + "/" + slots);
            var board = new TaskBoard(new Preferences { Walkthrough=true, CategoriesConfigured=true });
            var book = new Index([..stops,railway,cave],dayOfMonth:14,here:"Farm");
            board.Publish(book,start);
            int displayed = Math.Min(3, count + 2);
            check(board.Rows.Length == displayed && board.Rows.Take(count).All(row => stops.Any(s => s.Id == row.Id)) &&
                (count >= 2 || board.Rows[^1].Id == cave.Id && board.Rows[^1].Together == 0) &&
                (count >= 3 || board.Rows[count].Id == railway.Id) &&
                (count == 0 || board.Rows.Take(count+1).All(r=>r.Together==1)),
                "pickups before railway and combat leg " + mask + "/" + slots + " " + string.Join(",",board.Rows.Select(r=>r.Id)));
            if (count >= 2)
            {
                var rest = new Index([railway, cave], dayOfMonth: 14, here: "Farm");
                board.Publish(rest, start);
                check(board.Rows.Select(row => row.Id).SequenceEqual(count == 2 ? [railway.Id] : new[] { railway.Id, cave.Id }),
                    "keep the railway if already displayed or show both legs after a full group of pickups");
                board.Publish(new Index([cave], dayOfMonth: 14, here: "Farm"), start);
                check(board.Rows.Single().Id == cave.Id, "the combat leg is still eligible after the railway");
            }
        }
    }
}
