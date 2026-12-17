using Cell=StardewCompanion.FieldPath.Cell;

namespace StardewCompanion;

internal enum CavernSource { None, Root, Brute, Shaman, Sniper }

internal static class CavernCrop
{
    internal const string Id="secret:SVE:cavern-root",Peace="1090508",Betrayal="SVE_BetrayalShrineActivated";
    internal const string Pickup="Check the floor before leaving. Other players can take this root.";
    internal const int PickupMinutes=10;
    internal static readonly Cell Entrance=new(120,147);

    internal static bool Friendly(bool anySeen,bool worldFlag) => anySeen && !worldFlag;
    internal static bool InArea(Cell c) => c.X is >=37 and <=132 && c.Y is >=32 and <=124;
    internal static bool Matches(CavernSource expected,Cell target,CavernSource current,Cell tile) =>
        expected==current && (expected==CavernSource.Root ? target==tile && InArea(tile) :
            expected is CavernSource.Brute or CavernSource.Shaman or CavernSource.Sniper && tile.Distance(target)<=4);

    // A found crop can finish the request before a planted seed grows.
    // A second seed offers no benefit when the first is already accounted for.
    internal static (bool Root,bool Seed) Want(Page order,Stock stock,bool growing,bool ripe,bool verified)
    {
        var line=MonsterCrops.Lines[3];
        if (!stock.Complete || !MonsterCrops.Valid(order) || ripe || stock.Count(line.Product)>0 ||
            !order.Needs!.Any(r=>r.Id==line.Product && r.Missing==1)) return default;
        return (true,verified && !growing && stock.Count(line.Source)==0);
    }

    internal static bool Enemy(CavernSource type,string name,int max,int hp,int damage,bool anySeen,bool worldFlag)
    {
        if (hp<=0 || hp>max || Friendly(anySeen,worldFlag)) return false;
        // After the truce, the alternate spawn set has higher damage.
        // In co-op, another player's truce and the host's spawn set can differ.
        if (anySeen && worldFlag && damage>=65) damage-=20;
        return (type,name,max,damage) is (CavernSource.Brute,"Shadow Brute",400,60) or
            (CavernSource.Shaman,"Shadow Shaman",300,50) or (CavernSource.Sniper,"Shadow Sniper",300,45);
    }

    internal static bool Counter(Page task) => task.Id=="quest:72861007" &&
        task.Mine?.Combat is { Monster:"Shadow Brute" } && MineRun.Verified(task);
}
