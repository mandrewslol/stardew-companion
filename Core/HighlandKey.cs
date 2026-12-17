namespace StardewCompanion;

// The boss after the rescue has the same name, sprite and health but
// a different loot table. A sighting can justify a search, never a drop.
internal static class HighlandKey
{
    internal const string Id = "secret:SVE:golden-key", Choice = "hunt:highlands", Register = "secret:SVE:register-key";
    internal const string Warning = "Bring strong equipment, healing food, free space and a way home. The enemy can move.";
    internal const int Minutes = 410, FinishBy = 1700;
    internal static readonly Trip Search = new(Highlands.Field,Close:FinishBy,Minutes:Minutes,Choice:Choice,Note:Warning);
    internal static readonly Trip Home = new("FarmHouse",Minutes:20,Choice:"event:FarmHouse",Note:RouteFacts.Scene);

    internal static bool Possible(bool complete, bool visited, bool translation, bool rescued,
        int owned, int slots, bool armed) =>
        complete && visited && translation && !rescued && owned==0 && slots>0 && armed;

    internal static bool Boss(string name, int maximum, int health, float x, float y) =>
        name=="Pepper Rex" && maximum==13000 && health is >0 and <=13000 &&
        x is >= 43 and < 53 && y is >= 8 and < 16;

    // Test the entire dry route. The northern cliffs require a detour
    // around the ruins even though the cavern appears much closer.
    private static readonly (int,int)[] Path = {
        (129,121),(122,121),(122,118),(120,118),(120,116),(118,116),(118,115),(116,115),(116,103),
        (101,103),(101,102),(99,102),(99,101),(96,101),(96,100),(94,100),(94,99),(90,99),(90,97),
        (87,97),(87,94),(86,94),(86,92),(85,92),(85,88),(83,88),(83,86),(81,86),(81,67),(34,67),
        (34,66),(28,66),(28,65),(26,65),(26,64),(22,64),(22,57),(25,57),(25,53),(27,53),(27,52),
        (32,52),(32,48),(33,48),(33,47),(35,47),(35,40),(37,40),(37,39),(39,39),(39,35),(41,35),
        (41,34),(44,34),(44,33),(46,33),(46,32),(51,32),(51,31),(56,31),(56,28),(59,28),(59,22),
        (64,22),(64,17),(56,17),(56,18),(55,18),(55,24),(54,24),(54,26),(50,26),(50,27),(45,27),
        (45,28),(43,28),(43,29),(40,29),(40,30),(36,30),(36,31),(35,31),(35,35),(34,35),(34,36),
        (33,36),(33,42),(32,42),(32,43),(30,43),(30,44),(29,44),(29,46),(26,46),(26,47),(25,47),
        (25,48),(23,48),(23,51),(17,51),(17,49),(16,49),(16,45),(15,45),(15,38),(18,38),(18,33),
        (20,33),(20,32),(24,32),(24,31),(25,31),(25,25),(24,25),(24,24),(22,24),(22,23),(20,23),
        (20,22),(18,22),(18,21),(16,21),(16,13),(20,13),(20,14),(43,14),(43,13),(49,13)
    };

    internal static bool Walk(Func<int,int,bool> clear) => Progress(clear,-1,-1)>=0;

    internal static int Progress(Func<int,int,bool> clear, int px, int py)
    {
        int x=129,y=143, distance=-1, best=0;
        bool Step()
        {
            distance++;
            if (!clear(x,y)) return false;
            if (px<0 || py<0) return true;
            int gap=Math.Abs(px-x)+Math.Abs(py-y);
            if (gap>5 || distance-gap<=best) return true;
            // Only count a nearby bend when connected by checked floor.
            // Do not jump across a narrow wall in the switchbacks.
            int a=px,b=py;
            if (!clear(a,b)) return true;
            while (a!=x) { a+=Math.Sign(x-a); if (!clear(a,b)) return true; }
            while (b!=y) { b+=Math.Sign(y-b); if (!clear(a,b)) return true; }
            best=distance-gap;
            return true;
        }
        if (!Step()) return -1;
        foreach (var (u,v) in Path)
        {
            while (x!=u) { x+=Math.Sign(u-x); if (!Step()) return -1; }
            while (y!=v) { y+=Math.Sign(v-y); if (!Step()) return -1; }
        }
        return best;
    }

    internal static Trip Visit(int steps) => steps==0 ? Search :
        Search with { Minutes=90+((450-steps)*32+449)/450*10 };

    internal static Page? Find(TravelState state, int x, int y, int progress, Func<Trip,Trip?> permit)
    {
        if (state.Partial || !state.Items.Complete || progress is <0 or >450 ||
            x is <43 or >52 || y is <8 or >15) return null;
        if (state.Origin!=Highlands.Field) progress=0;
        var trip = Visit(progress);
        int travel = RouteTravel.Approach(state.Origin,trip,state.Access);
        if (permit(trip)!=trip || !RouteFacts.Fits(trip,state.Time,state.Gold,travel)) return null;
        var steps = new List<string>();
        if (state.Origin!=Highlands.Field) steps.Add(Highlands.Sail);
        if (progress<186)
            steps.Add("From the dock head northwest via [116,103] and [81,86]. Turn west at [81,67] to reach [22,64].");
        if (progress<275)
            steps.Add("Follow the winding trail northeast through [32,52], [46,33] and [59,28] to [64,17].");
        if (progress<356)
            steps.Add("Double back southwest via [55,18], [35,31] and [25,48]. Turn west at [23,51] to reach [17,51].");
        if (progress<450)
            steps.Add("Head north via [15,38] and [25,31] to [16,13], then follow the top path east to [49,13].");
        steps.Add($"A large Pepper Rex was near [{x},{y}]. Sidestep its fire and strike from the side. Check for a Golden Key on the ground.");
        steps.Add("Stop by 5 pm and retrace the trail to the dock at [129,144]. Keep the key in your backpack when entering the farmhouse or cavern.");
        return new(Id,Subject.Secrets,"Search for the Golden Key",string.Join("\n",steps),State.Today,History.Incomplete,
            Highlands.Field,"SVE",Hidden:true,Links:new[]{"event:"+Highlands.Free},Action:"Search for the Golden Key",
            Hint:"Highlands • northern ruins",Steps:steps.ToArray(),Distance:450-progress,Pack:"SVE",Trip:trip);
    }

    internal static Page? RegisterKey(bool seen, bool entry, bool spare, Requirement need)
    {
        if (seen || !entry || need.Id!="(O)"+Highlands.Key || need.Quantity!=1 || need.Missing!=0 ||
            need.Collect>0 && !spare) return null;
        string[] steps = { "Carry the Golden Key through the front door of the farmhouse. This step is silent.",
            "Keep the key for the prison. Entering the Highlands or cavern with the key can also register it." };
        return new(Register,Subject.Secrets,"Register the Golden Key",string.Join("\n",steps),State.Today,History.Incomplete,
            Home.Map,"SVE",Hidden:true,Links:new[]{"event:"+Highlands.Free},Action:"Bring the Golden Key home",
            Hint:"Farmhouse",Steps:steps,Needs:new[]{need},Pack:"SVE",Trip:Home);
    }

    internal static bool Valid(Page page) =>
        page.Id==Id && page.Hidden && page.Subject==Subject.Secrets && page.Place==Highlands.Field &&
        page.History==History.Incomplete && page.Active && page.Action.Length>0 && page.Steps is { Length:>=2 } &&
        !page.GuideOnly && !page.PriorCompletion && page.Remaining==0 && page.Needs==null && page.Mine==null &&
        page.Distance is >=0 and <=450 && page.Trip==Visit(450-page.Distance.Value);

    internal static bool Counter(Page task) =>
        task.Mine?.Combat is { Monster:"Pepper Rex" } && MineRun.Verified(task) &&
        (task.Id=="quest:72861006" || task.Id.StartsWith("order:"+Hunt.Ninja+".",StringComparison.Ordinal));

    // One encounter can finish a one-kill counter. Never award a second
    // planning benefit for those same kills on a different outing.
    internal static bool Competes(Page a, Page b) =>
        a.Id==Id && b.Mine?.Forest!=null || b.Id==Id && a.Mine?.Forest!=null;
}
