namespace StardewCompanion;

internal enum WizardStep { Check, Descend, Search, Deliver, Await }

// Only the slime order records a kill. Neither order records possession
// through its journal counter. The team can have the kill without the drop.
internal sealed record WizardOrder
{
    internal const string Ghost = "Wizard", Slime = "Wizard2", Rainbow = "Prismatic Slime";
    internal bool Jelly { get; }
    internal bool Slain { get; }
    internal bool Delivered { get; }
    internal int Days { get; }
    internal string Id { get; }
    internal int Total => Jelly ? 2 : 1;
    internal int Current => (Slain ? 1 : 0) + (Delivered ? 1 : 0);
    internal string Item => Jelly ? "(O)876" : "(O)875";
    internal string Name => Jelly ? "Prismatic Jelly" : "Ectoplasm";
    internal string Hint => Jelly
        ? "Look for a slime that cycles through colors on newly populated mine floors. Defeat it and pick up the jelly."
        : "Look for ghosts on floors 51–79 in the Mines. A ghost can drop Ectoplasm while this request is active.";
    internal string Counter => Delivered ? "Delivery recorded. The kill is still missing." :
        Slain ? "Kill recorded. Check with the team for the jelly, or find another prismatic slime." :
        $"Find {Name} and take it to the Wizard.";

    private WizardOrder(string key, int seed, int days, int slay, int delivery) =>
        (Jelly, Id, Days, Slain, Delivered) = (key == Slime, "order:" + key + "." + seed, days, slay == 1, delivery == 1);

    internal static WizardOrder? Match(string key, int seed, int days, string? target, int slay,
        string? recipient, string? tag, int delivery)
    {
        if (days is < 1 or > 7 || delivery is < 0 or > 1 || recipient != "Wizard") return null;
        return (key, target, slay, tag) switch
        {
            (Ghost, null, 0, "item_ectoplasm") or (Slime, Rainbow, 0 or 1, "item_prismatic_jelly") =>
                new(key, seed, days, slay, delivery),
            _ => null
        };
    }

    internal Requirement? Supply(Stock stock)
    {
        if (Delivered || stock.Count(Item) == 0) return null;
        var need = stock.SelectLots(Item, Name, 1, l =>
            l is { PlainObject: true, QuestItem: true, Quality: 0, Number: > 0 and <= 999 });
        return need.Missing == 0 ? need : null;
    }

    internal WizardStep Next(Stock stock, bool dropTaken, bool room, int depth)
    {
        if (Current == Total) return WizardStep.Await;
        if (depth < 0) return WizardStep.Check;
        if (!Delivered && stock.Count(Item) != 0)
        {
            if (Supply(stock) == null) return WizardStep.Check;
            if (!Jelly || Slain) return WizardStep.Deliver;
        }
        // The ghost's drop routine checks the host's received and pending
        // mail. The slime's drop routine checks only for the team order.
        else if (!Delivered && (!room || !Jelly && dropTaken || Jelly && Slain && !stock.Complete)) return WizardStep.Check;
        return !Jelly && depth < 50 ? WizardStep.Descend : WizardStep.Search;
    }

    // On the final day reserve the return walk plus a handoff. A new scan
    // will choose the actual handoff only after the item is observed.
    internal int LatestFinish(Trip? recipient, TravelAccess access)
    {
        if (Days > 1 || Delivered) return 2600;
        if (recipient == null || !RouteFacts.ValidClock(recipient.Close)) return 0;
        int end = RouteFacts.Minutes(recipient.Close) - RouteTravel.TravelMinutes("Mine", recipient.Map, access) - 20;
        return end < 480 ? 0 : end / 60 * 100 + end % 60;
    }

    internal Page Search(Page page, MineRun run) => page with
    {
        Place = run.Visit.Map, Current = Current, Target = Total, State = State.Today, GuideOnly = false,
        Body = page.Body + "\n" + run.Combat!.Counter + "\n" + Hint,
        Remaining = run.Goal, Days = Days == 1 ? 0 : null, Steps = run.Steps(),
        Action = run.Combat.Preparing ? "Reach mine floor 50" : Jelly ? "Hunt a prismatic slime" : "Hunt ghosts for Ectoplasm",
        Hint = run.Combat.Counter
    };
}
