using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Monsters;
using Cell=StardewCompanion.FieldPath.Cell;
using Sighting=StardewCompanion.SeedPath.Sighting;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private (bool Root,bool Seed) cavernNeeds;
    private SeedRun? cavernRun;

    // SVE's peace check covers all farmers. The shrine override is a
    // world ID, independent of the mail flags used by the spawn pack.
    private static bool TruceSeen() => Game1.getAllFarmers().Any(f=>f.eventsSeen.Contains(CavernCrop.Peace));
    private static bool ShrineActive() => Game1.netWorldState.Value.hasWorldStateID(CavernCrop.Betrayal);
    private bool FriendlyShadows() => Mod("FlashShifter.SVECode") && CavernCrop.Friendly(TruceSeen(),ShrineActive());

    private bool CavernAccess() => cavernNeeds.Root && prefs.SecretsEnabled && !JournalFestival &&
        FieldSpawns() && helper.ModRegistry.Get("FlashShifter.SVECode")?.Manifest.Version.ToString()=="1.15.11" &&
        JournalVisited(Highlands.Cave) && InteriorAccess(Highlands.Cave) && Armed();

    private static bool Root(StardewValley.Object obj) => IsPlainObject(obj) && !obj.bigCraftable.Value &&
        obj.isSpawnedObject.Value && obj.canBeGrabbed.Value && !obj.hasbeenInInventory.Value &&
        obj.Stack>0 && ExistingId(obj)==MonsterCrops.Lines[3].Product;

    private static IEnumerable<(Cell Tile,CavernSource Source)> CavernMonsters(GameLocation cave,bool truce,bool shrine)
    {
        if (CavernCrop.Friendly(truce,shrine)) yield break;
        foreach (var npc in cave.characters)
        {
            if (npc is not Monster mob || mob.IsInvisible) continue;
            var type=mob switch { ShadowBrute=>CavernSource.Brute, ShadowShaman=>CavernSource.Shaman,
                Shooter=>CavernSource.Sniper, _=>CavernSource.None };
            if (type==CavernSource.None ||
                !CavernCrop.Enemy(type,mob.Name,mob.maxHealth.Value,mob.Health,mob.damageToFarmer.Value,truce,shrine)) continue;
            var pos=mob.position.Field.Value/Game1.tileSize;
            if (pos.X is >=0 and <156 && pos.Y is >=0 and <156) yield return (new((int)pos.X,(int)pos.Y),type);
        }
    }

    private bool CavernTarget(SeedRun run)
    {
        if (!CavernAccess() || p.Items.Count(item=>item!=null)>=p.MaxItems || run.Loop.Stops.Length!=1) return false;
        var cave=firstLocation[Highlands.Cave];
        var target=run.Loop.Stops[0].Tile;
        if (run.Source==CavernSource.Root)
            return TruceSeen() && cave.objects.TryGetValue(new Vector2(target.X,target.Y),out var obj) && Root(obj);
        return cavernNeeds.Seed && CavernMonsters(cave,TruceSeen(),ShrineActive())
            .Any(m=>CavernCrop.Matches(run.Source,target,m.Source,m.Tile));
    }

    private IEnumerable<int> CavernVisits()
    {
        if (Partial || !stock.Complete || !CavernAccess()) yield break;
        int slots=p.MaxItems-p.Items.Count(item=>item!=null);
        string here=RouteFacts.Origin(Game1.currentLocation?.Name ?? "");
        if (slots<1 || !FieldHunt.From(here,Highlands.Cave)) yield break;
        var cave=firstLocation[Highlands.Cave];
        bool local=here==Highlands.Cave;
        if (local && !ReferenceEquals(cave,Game1.currentLocation)) yield break;
        var access=ReadTravelAccess();
        int deadline=FieldHunt.Deadline(Highlands.Cave,access);
        int minutes=RouteFacts.Minutes(deadline)-RouteFacts.Minutes(time)-RouteTravel.TravelMinutes(here,Highlands.Cave,access);
        var gate=CavernCrop.Entrance;
        if (minutes<CavernCrop.PickupMinutes || DryFloor(cave,gate,156,156) is not { } clear || !clear(120,148)) yield break;
        bool truce=TruceSeen();
        if ((local ? Standing() : gate) is not { } start) yield break;
        var sources=new Dictionary<Cell,CavernSource>();
        // Prefer the delivery item even if a seed is already growing. A
        // blocked pickup needn't prevent a separate, verified seed attempt.
        for (int pass=0;pass<2;pass++)
        {
            bool pickup=pass==0;
            sources.Clear();
            if (pickup)
            {
                if (!truce) continue;
                foreach (var (tile,obj) in cave.objects.Pairs)
                {
                    var cell=new Cell((int)tile.X,(int)tile.Y);
                    if (CavernCrop.InArea(cell) && Root(obj)) sources.TryAdd(cell,CavernSource.Root);
                }
            }
            else
            {
                if (!cavernNeeds.Seed || minutes<SeedPath.Fight) break;
                foreach (var (tile,type) in CavernMonsters(cave,truce,ShrineActive()))
                    if (type==CavernSource.Brute || !sources.ContainsKey(tile)) sources[tile]=type;
            }
            if (sources.Count==0) continue;
            var path=new SeedPath();
            var targets=sources.Keys.Select(c=>new Sighting(0,c)).ToArray();
            int budget=minutes+(pickup ? SeedPath.Fight-CavernCrop.PickupMinutes : 0);
            foreach (int step in path.Find(156,156,start,gate,targets,1,budget,clear)) yield return step;
            if (path.Best is not { } loop || !loop.Path.All(c=>clear(c.X,c.Y))) continue;
            var run=new SeedRun(loop,local,slots,1,deadline,sources[loop.Stops[0].Tile]);
            var permit=AccessChecks(here,false);
            if (!CavernTarget(run) || run.Plan(new(here,time,day,stock,funds,Access:access),
                t=>permit(t,CavernCrop.Id)) is not { } page) continue;
            cavernRun=run;
            Pages.Add(page);
            yield break;
        }
    }
}
