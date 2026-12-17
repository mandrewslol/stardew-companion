using Cell = StardewCompanion.FieldPath.Cell;
using System.Numerics;

namespace StardewCompanion;

// Search the three surface seed sources as one walk, including the way
// out. Encountering a monster leaves the choice to fight it open.
internal sealed class SeedPath
{
    internal readonly record struct Sighting(int Kind,Cell Tile);
    internal sealed record Loop(Cell[] Path,Sighting[] Stops)
    {
        internal int Minutes => Cost(Path.Length-1,Stops.Length);
    }
    internal const int Fight=30;
    internal static int Cost(int steps,int fights) => 10*((steps+14)/15)+Fight*fights;
    internal Loop? Best { get; private set; }

    // Revisiting the same cell with a subset of the earlier choices can
    // never shorten the return, even when the backpack has only one slot.
    private static readonly byte[] Supersets={255,170,204,136,240,160,192,128};
    private static int Count(int mask) => BitOperations.PopCount((uint)mask);

    internal IEnumerable<int> Find(int width,int height,Cell start,Cell dock,IReadOnlyList<Sighting> enemies,
        int slots,int minutes,Func<int,int,bool> clear)
    {
        Best=null;
        bool Inside(Cell c)=>c.X>=0 && c.X<width && c.Y>=0 && c.Y<height;
        if (width is <1 or >156 || height is <1 or >156 || !Inside(start) || !Inside(dock) ||
            slots<1 || minutes<Fight || enemies.Count is <1 or >64 || !clear(start.X,start.Y) ||
            !clear(dock.X,dock.Y)) yield break;
        int area=width*height;
        var at=new byte[area];
        int options=0;
        foreach (var monster in enemies)
        {
            var c=monster.Tile;
            if (monster.Kind is <0 or >2 || !Inside(c)) yield break;
            int pos=c.X+width*c.Y;
            byte mark=(byte)(1<<monster.Kind);
            options|=mark;
            at[pos]|=mark;
            if (c.X>0) at[pos-1]|=mark;
            if (c.X<width-1) at[pos+1]|=mark;
            if (c.Y>0) at[pos-width]|=mark;
            if (c.Y<height-1) at[pos+width]|=mark;
        }
        int max=Math.Min(slots,Count(options));
        int home=dock.X+dock.Y*width;
        var seen=new byte[area];
        var parent=new byte[8][];
        var queue=new Queue<int>();
        int first=start.X+start.Y*width;
        int initial=at[first];
        seen[first]=(byte)(1<<initial);
        queue.Enqueue(first+area*initial);
        int work=0;
        for (int steps=0;queue.Count>0;steps++)
        {
            int required=(Best?.Stops.Length??0)+1;
            if (required>max || Cost(steps,required)>minutes) break;
            int count=queue.Count;
            for (int j=0;j<count;j++)
            {
                if (++work%512==0) yield return 0;
                int key=queue.Dequeue(),mask=key/area,pos=key%area;
                if (pos==home && mask!=0)
                {
                    int take=Math.Min(max,Count(mask));
                    while (take>=required && Cost(steps,take)>minutes) take--;
                    if (take>=required)
                    {
                        Best=Build(pos,mask,steps,take);
                        if (take==max) yield break;
                        required=take+1;
                    }
                }
                int x=pos%width,y=pos/width;
                if (Cost(steps+Math.Abs(x-dock.X)+Math.Abs(y-dock.Y),required)>minutes) continue;
                if (x>0) Offer(pos-1,mask,0);
                if (x<width-1) Offer(pos+1,mask,1);
                if (y>0) Offer(pos-width,mask,2);
                if (y<height-1) Offer(pos+width,mask,3);
            }
        }
        void Offer(int pos,int previous,int direction)
        {
            int mask=previous|at[pos];
            if ((seen[pos]&Supersets[mask])!=0) return;
            if (seen[pos]==0 && !clear(pos%width,pos/width)) { seen[pos]=255; return; }
            seen[pos]|=(byte)(1<<mask);
            (parent[mask]??=new byte[area])[pos]=(byte)(previous*4+direction);
            queue.Enqueue(pos+area*mask);
        }
        Loop Build(int pos,int mask,int steps,int take)
        {
            var path=new Cell[steps+1];
            for (int k=steps;k>=0;k--)
            {
                path[k]=new(pos%width,pos/width);
                if (k==0) break;
                int back=parent[mask][pos];
                mask=back/4;
                pos+=(back%4) switch { 0=>1,1=>-1,2=>width,_=>-width };
            }
            return new(path,Along(path,enemies,take));
        }
    }

    internal static Sighting[] Along(IEnumerable<Cell> path,IReadOnlyList<Sighting> enemies,int capacity)
    {
        if (capacity<1 || enemies.Count==0) return Array.Empty<Sighting>();
        int mask=0;
        var chosen=new List<Sighting>(3);
        foreach (var c in path)
            foreach (var monster in enemies)
            {
                int bit=1<<monster.Kind;
                if ((mask&bit)!=0 || c.Distance(monster.Tile)>1) continue;
                mask|=bit;
                chosen.Add(monster);
                if (chosen.Count==capacity || mask==7) return chosen.ToArray();
            }
        return chosen.ToArray();
    }
}
