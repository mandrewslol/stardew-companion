namespace StardewCompanion;

// Four-way A* over the already loaded map. No collision helpers, path
// controllers or virtual callbacks on game actors. Yield between slices.
internal sealed class FieldPath
{
    internal readonly record struct Cell(int X,int Y)
    {
        internal int Distance(Cell b) => Math.Abs(X-b.X)+Math.Abs(Y-b.Y);
        public override string ToString() => $"[{X}, {Y}]";
    }
    internal Cell[]? Path { get; private set; }
    internal const int Slice=256, Limit=24000;
    internal IEnumerable<int> Find(int width,int height,Cell start,Cell target,bool adjacent,
        Func<int,int,bool> clear)
    {
        Path=null;
        bool Inside(Cell c) => c.X>=0 && c.X<width && c.Y>=0 && c.Y<height;
        if (width is <1 or >320 || height is <1 or >320 || !Inside(start) || !Inside(target) ||
            !clear(start.X,start.Y)) yield break;
        int Range(Cell c) => Math.Max(0,c.Distance(target)-(adjacent?1:0));
        var nodes=new PriorityQueue<int,int>();
        // Store cost plus one, with zero for unseen and -1 for a closed cell.
        var cost=new short[width*height];
        var parent=new byte[width*height];
        int source=start.Y*width+start.X;
        cost[source]=1;
        nodes.Enqueue(source,0);
        int inspected=0,work=0;
        while (nodes.TryDequeue(out int pos,out _))
        {
            if (++work%Slice==0) yield return 0;
            int steps=cost[pos];
            if (steps<1) continue;
            if (++inspected>Limit) yield break;
            var tile=new Cell(pos%width,pos/width);
            if (Range(tile)==0)
            {
                var path=new Cell[steps];
                for (int i=steps-1;i>=0;i--)
                {
                    path[i]=new(pos%width,pos/width);
                    pos+=parent[pos] switch { 1=>1,2=>-1,3=>width,4=>-width,_=>0 };
                }
                Path=path;
                yield break;
            }
            cost[pos]=-1;
            if (steps>=1100) continue;
            if (tile.X>0) Offer(pos-1,1,steps);
            if (tile.X+1<width) Offer(pos+1,2,steps);
            if (tile.Y>0) Offer(pos-width,3,steps);
            if (tile.Y+1<height) Offer(pos+width,4,steps);
        }
        void Offer(int index,byte back,int steps)
        {
            if (cost[index]!=0 && cost[index]<=steps+1) return;
            int x=index%width,y=index/width;
            if (cost[index]==0 && !clear(x,y)) { cost[index]=-1; return; }
            cost[index]=(short)(steps+1);
            parent[index]=back;
            int h=Range(new(x,y));
            // Among equal estimates expand the shorter prefix first.
            // This avoids repeatedly queueing a longer way into a detour.
            nodes.Enqueue(index,(steps+h)*2048+steps);
        }
    }

    // Keep successive instructions short enough for the checklist. Use
    // landmarks along the path, without implying straight-line movement.
    internal static IEnumerable<string> Waypoints(Cell[] path)
    {
        if (path.Length<2) yield break;
        var marks=new List<string>(4);
        for (int i=1;i<path.Length;i++)
        {
            if (i%36!=0 && i!=path.Length-1) continue;
            marks.Add(path[i].ToString());
            if (marks.Count<4 && i!=path.Length-1) continue;
            yield return "Follow the paths via "+string.Join(" → ",marks)+".";
            marks.Clear();
        }
    }
}
