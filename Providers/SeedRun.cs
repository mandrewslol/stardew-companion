using StardewValley;
using StardewValley.Monsters;
using Sighting=StardewCompanion.SeedPath.Sighting;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private int seedMask;
    private SeedRun? chosenRun;

    private List<Sighting> SeedMonsters(GameLocation field)
    {
        var sources=new List<Sighting>();
        foreach (var npc in field.characters)
        {
            if (npc is not Monster mob || mob.IsInvisible || mob is not (DustSpirit or GreenSlime or RockGolem)) continue;
            var pos=mob.position.Field.Value/Game1.tileSize;
            if (pos.X is not (>=0 and <156) || pos.Y is not (>=0 and <156)) continue;
            var tile=new FieldPath.Cell((int)pos.X,(int)pos.Y);
            int kind=SeedRun.Kind(mob.Name,mob.maxHealth.Value,mob.Health,mob.damageToFarmer.Value,
                mob is DustSpirit,mob is GreenSlime,mob is RockGolem,tile);
            if (kind>=0 && (seedMask&(1<<kind))!=0) sources.Add(new(kind,tile));
        }
        return sources;
    }

    private bool SeedTargets(SeedRun run)
    {
        if (run.Source!=CavernSource.None) return CavernTarget(run);
        if (!prefs.SecretsEnabled || !HuntingAccess(1)) return false;
        var current=SeedMonsters(firstLocation[Highlands.Field]);
        return run.Loop.Stops.All(t=>current.Any(m=>m.Kind==t.Kind && m.Tile.Distance(t.Tile)<=4));
    }

    private IEnumerable<int> SeedVisits()
    {
        if (seedMask==0 || !prefs.SecretsEnabled || Partial || !stock.Complete || JournalFestival ||
            !FieldSpawns() || !HuntingAccess(1)) yield break;
        int slots=p.MaxItems-p.Items.Count(item=>item!=null);
        string here=RouteFacts.Origin(Game1.currentLocation?.Name ?? "");
        if (slots<1 || !FieldHunt.From(here,Highlands.Field)) yield break;
        var access=ReadTravelAccess();
        int deadline=FieldHunt.Deadline(Highlands.Field,access);
        int minutes=RouteFacts.Minutes(deadline)-RouteFacts.Minutes(time)-
            RouteTravel.TravelMinutes(here,Highlands.Field,access);
        if (minutes<SeedPath.Fight) yield break;
        var field=firstLocation[Highlands.Field];
        var enemies=SeedMonsters(field);
        if (enemies.Count==0 || DryFloor(field,SeedRun.Dock,156,156) is not { } clear) yield break;
        bool local=here==Highlands.Field;
        if (local && !ReferenceEquals(field,Game1.currentLocation)) yield break;
        var search=new SeedPath();
        if ((local?Standing():SeedRun.Dock) is not { } start) yield break;
        foreach (int step in search.Find(156,156,start,SeedRun.Dock,enemies,slots,minutes,clear)) yield return step;
        if (search.Best is not { } loop || !loop.Path.All(c=>clear(c.X,c.Y))) yield break;
        var seedRun=new SeedRun(loop,local,slots,seedMask,deadline);
        var permit=AccessChecks(here,false);
        if (!SeedTargets(seedRun) || seedRun.Plan(new(here,time,day,stock,funds,Access:access),
            t=>permit(t,SeedRun.Id)) is not { } page) yield break;
        chosenRun=seedRun;
        Pages.Add(page);
    }
}
