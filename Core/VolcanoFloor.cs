using Cell=StardewCompanion.FieldPath.Cell;

namespace StardewCompanion;

// A generated floor never supplies a connection to a different region.
// Only the exact current map can host a continuation of this attempt.
internal sealed record VolcanoFloor(int Level,Cell Door,int Pressed,Cell[] Buttons)
{
    private const string Prefix="VolcanoDungeon";
    internal static int Number(string name) => name.Length==Prefix.Length+1 &&
        name[^1] is >= '1' and <= '9' && name.StartsWith(Prefix,StringComparison.Ordinal) ? name[^1]-'0' : 0;
    internal static string Name(int level)=>Prefix+level;
    internal static bool OnIsland(string here)=>GroupStops.Island(here) || Number(here)>0;
    private static readonly int[] Budget={0,330,300,260,230,190,160,120,90,50};
    private static Trip[] Make(bool climbing) => Enumerable.Range(1,9).Select(level=>
        new Trip(Name(level),600,climbing?2130:2200,climbing?Budget[level]:Math.Min(Budget[level],120),
            climbing?Volcano.Climb:LolaOrder.Hunt,Note:$"Continue from volcano floor {level}. Allow time to get home.")).ToArray();
    private static readonly Trip[] Climbs=Make(true), Searches=Make(false);
    internal static Trip TripAt(int level,bool climbing)=>(climbing?Climbs:Searches)[level-1];
    internal static bool Matches(Trip trip,bool climbing)=>Number(trip.Map) is >0 and var level && trip==TripAt(level,climbing);

    internal static bool Exit(int level,Cell end,Func<string,int,int,string,int,int,bool> warp) =>
        level is >=1 and <=9 && end.X is >=0 and <64 && end.Y is >=2 and <64 &&
        (level==9 ? warp(Name(level),end.X,end.Y-2,Volcano.Map,21,39) :
            warp(Name(level),end.X,end.Y-2,Name(level+1),0,1));
    private static bool Inside(Cell tile)=>tile.X is >=0 and <64 && tile.Y is >=0 and <64;
    internal static VolcanoFloor? Read(int level,Cell end,Cell start,bool? opened,int pressed,
        IReadOnlyList<(Cell Tile,bool Down)> switches)
    {
        if (level is <1 or >9 || !Inside(end) || end.Y<2 || !Inside(start) ||
            switches.Count>3 || pressed<0 || pressed!=switches.Count(s=>s.Down) ||
            switches.Any(s=>!Inside(s.Tile)) || switches.Select(s=>s.Tile).Distinct().Count()!=switches.Count ||
            opened==null && switches.Count!=0 || opened==false && switches.Count==pressed ||
            opened==true && switches.Count!=pressed) return null;
        var exit=new Cell(end.X,end.Y-2);
        var pending=switches.Where(s=>!s.Down).Select(s=>s.Tile).OrderBy(c=>c.Y).ThenBy(c=>c.X).ToArray();
        // At most three switches on the exit gate. Try all six orders,
        // minimizing tile distance including the last leg back to the exit.
        var order=new Cell[pending.Length];
        var best=new Cell[pending.Length];
        int score=int.MaxValue;
        void Walk(Cell from,int depth,int mask,int distance)
        {
            if (depth==pending.Length)
            {
                distance+=from.Distance(exit);
                if (distance<score) { score=distance; order.CopyTo(best,0); }
                return;
            }
            for (int i=0;i<pending.Length;i++)
                if ((mask&(1<<i))==0)
                {
                    order[depth]=pending[i];
                    Walk(pending[i],depth+1,mask|(1<<i),distance+from.Distance(pending[i]));
                }
        }
        Walk(start,0,0,0);
        return new(level,exit,pressed,best);
    }
    internal bool Same(VolcanoFloor? other)=>other!=null && Level==other.Level && Door==other.Door &&
        Pressed==other.Pressed && Buttons.Length==other.Buttons.Length && Buttons.All(other.Buttons.Contains);
    internal Page Guide(Page page)
    {
        if (page.Trip is not { } trip || Number(trip.Map)!=Level || !Volcano.Run(page)) return page;
        var directions=Directions().ToArray();
        string[] steps=page.Id switch
        {
            Volcano.Id=>directions.Append("Leave the caldera via [11,37] after the visit.").ToArray(),
            Volcano.Flames=>directions.Append("Fight Magma Sprites and Magma Sparkers along the way.").ToArray(),
            _=>new[]{string.Join(" ",directions)+" Search chests on this floor.",page.Steps![1]}
        };
        return page with { Steps=steps,VolcanoSteps=Level*4+Pressed };
    }
    internal IEnumerable<string> Directions()
    {
        yield return $"Volcano floor {Level} of 9 before the summit. Stay on this floor for the next step.";
        if (Buttons.Length!=0)
            yield return "Step on the remaining exit switches. Suggested order by tile distance • "+
                string.Join(" then ",Buttons.Select(c=>c.ToString()))+". Detour around lava and rocks.";
        if (Level==5) yield return "The fifth-floor shortcut leaves the volcano. Use it only to finish the outing.";
        yield return $"Use the passage near {Door} for "+(Level==9?"the caldera.":$"floor {Level+1}.");
    }
}
