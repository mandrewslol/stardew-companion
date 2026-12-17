using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Monsters;
using Cell = StardewCompanion.FieldPath.Cell;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private FieldHunt? selectedHunt;
    private bool FieldSpawns() =>
        helper.ModRegistry.Get("FlashShifter.SVE-FTM")?.Manifest.Version.ToString()=="1.15.11" &&
        helper.ModRegistry.Get("Esca.FarmTypeManager")?.Manifest.Version.ToString()=="1.26.1";

    private Cell? Standing()
    {
        var player=p.position.Field.Value;
        return p.sprite.Value is FarmerSprite sprite
            ? FieldHunt.Standing(player.X,player.Y,sprite.SpriteHeight,p.netMount.Value!=null || p.isAnimatingMount)
            : null;
    }

    private static Func<int,int,bool>? DryFloor(GameLocation location,Cell gate,int width,int height)
    {
        if (location.map?.GetLayer("Back") is not { } floor || location.map.GetLayer("Buildings") is not { } walls ||
            floor.LayerWidth!=width || floor.LayerHeight!=height || walls.LayerWidth!=width || walls.LayerHeight!=height)
            return null;
        var water=location.waterTiles;
        if (water!=null && (water.waterTiles==null || water.waterTiles.GetLength(0)!=width ||
            water.waterTiles.GetLength(1)!=height)) return null;
        var exits=new HashSet<Cell>();
        foreach (var door in location.warps)
            if (door!=null && !door.npcOnly.Value) exits.Add(new(door.X,door.Y));
        return (x,y)=>
        {
            if (walls.Tiles[x,y]!=null || floor.Tiles[x,y] is not { } tile ||
                water!=null && water[x,y] || exits.Contains(new(x,y)) ||
                (x!=gate.X || y!=gate.Y) && tile.Properties.ContainsKey("TouchAction")) return false;
            var cell=new Vector2(x,y);
            return !location.objects.ContainsKey(cell) && !location.terrainFeatures.ContainsKey(cell);
        };
    }

    private bool HuntingAccess(int index)
    {
        if (index is <0 or >2 || !Armed() || !JournalVisited(FieldHunt.Regions[index].Map) ||
            !UniqueLocation(FieldHunt.Regions[index].Map)) return false;
        return index switch
        {
            0 => InteriorAccess(SwampRoute.Maze),
            1 => InteriorAccess(Highlands.Field),
            _ => InteriorAccess(Badlands.Rail) && ExactPlayerWarp(Badlands.Rail,9,16,Badlands.Field,228,83) &&
                ExactPlayerWarp(Badlands.Field,228,82,Badlands.Rail,9,15)
        };
    }

    private static Cell? Sighting(GameLocation area,int index)
    {
        Cell? target=null;
        foreach (var npc in area.characters)
        {
            if (npc is not Monster monster || monster.IsInvisible ||
                !FieldHunt.Match(index,monster.Name,monster.maxHealth.Value,monster.Health,monster.damageToFarmer.Value,
                    monster is RockCrab, monster is RockGolem)) continue;
            var tile=monster.position.Field.Value/Game1.tileSize;
            if (target!=null || tile.X is not (>=0 and <320) || tile.Y is not (>=0 and <320)) return null;
            target=new((int)tile.X,(int)tile.Y);
        }
        return target;
    }

    private bool StillHunting(FieldHunt hunt) => HuntingAccess(hunt.Index) &&
        Sighting(firstLocation[FieldHunt.Regions[hunt.Index].Map],hunt.Index) is { } current &&
        current.Distance(hunt.Target)<=4;

    private IEnumerable<int> FieldVisits()
    {
        if (trioOrder==null || Partial || !stock.Complete || JournalFestival || !ExpandedRoutesInstalled() ||
            p.Items.Count(i=>i!=null)>=p.MaxItems || !Armed() ||
            !FieldSpawns() ||
            !Utility.HasAnyPlayerSeenEvent(LegendaryTrio.Meeting)) yield break;
        int row=Pages.FindIndex(p=>p.Id==trioOrder);
        if (row<0 || !Pages[row].GuideOnly) yield break;
        var order=Pages[row];
        string here=RouteFacts.Origin(Game1.currentLocation?.Name ?? "");
        var access=ReadTravelAccess();
        var state=new TravelState(here,time,day,stock,funds,Access:access);
        var permit=AccessChecks(here,false);
        var options=new List<(Page Page,int Finish,int Walk)>(3);
        for (int i=0;i<3;i++)
        {
            var region=FieldHunt.Regions[i];
            string map=region.Map;
            if (!FieldHunt.Needed(order,i,stock) || !FieldHunt.From(here,map) || !HuntingAccess(i)) continue;
            int travel=RouteTravel.TravelMinutes(here,map,access);
            if (travel>=RouteTravel.Unreachable || RouteFacts.Minutes(time)+travel+region.Fight>
                RouteFacts.Minutes(FieldHunt.Deadline(map,access))) continue;
            var location=firstLocation[map];
            if (Sighting(location,i) is not { } target || location.map?.GetLayer("Back") is not { } floor ||
                DryFloor(location,region.Gate,floor.LayerWidth,floor.LayerHeight) is not { } Clear) continue;
            bool local=here==map;
            if (local && !ReferenceEquals(location,Game1.currentLocation)) continue;
            if ((local?Standing():region.Gate) is not { } start) continue;
            var outward=new FieldPath();
            foreach (int step in outward.Find(floor.LayerWidth,floor.LayerHeight,start,target,true,Clear)) yield return step;
            if (outward.Path is not { } walk) continue;
            Cell[] retreat;
            if (local && start!=region.Gate)
            {
                var back=new FieldPath();
                foreach (int step in back.Find(floor.LayerWidth,floor.LayerHeight,walk[^1],region.Gate,false,Clear))
                    yield return step;
                if (back.Path==null) continue;
                retreat=back.Path;
            }
            else retreat=walk.Reverse().ToArray();
            var hunt=new FieldHunt(i,target,walk,retreat,local);
            if (!StillHunting(hunt) || !walk.All(c=>Clear(c.X,c.Y)) || !retreat.All(c=>Clear(c.X,c.Y))) continue;
            if (hunt.Plan(order,state,t=>permit(t,order.Id)) is { } page)
                options.Add((page,travel+page.Trip!.Minutes,travel));
            yield return 0;
        }
        foreach (var option in options.OrderBy(o=>o.Finish).ThenBy(o=>o.Walk))
        {
            if (!StillHunting(option.Page.Hunt!)) continue;
            selectedHunt=option.Page.Hunt;
            Pages[row]=option.Page;
            break;
        }
    }
}
