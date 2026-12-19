namespace StardewCompanion;

internal static class LolaOrder
{
    internal const string Key = "RSV.SpecialOrder.LolaRings", Event = "75160093";
    internal const string Village = "Custom_Ridgeside_RidgesideVillage", Shed = "Custom_Ridgeside_LolaShed";
    internal const string Box = "RSVLolaShed", Hunt = "volcano:rings", Pair = "craft:lola";
    internal const string Door = "LockedDoorWarp 9 16 Custom_Ridgeside_LolaShed 800 2000 Lola 2000";
    internal const string Directions = "Use the box near [11,4] in Lola's shed. Donate only rings you are willing to give up.";
    private static readonly string[] Items = { "(O)839", "(O)527", "(O)861", "(O)862" };
    private static readonly string[] Names = { "Thorns Ring", "Iridium Band", "Protection Ring", "Soul Sapper Ring" };
    private static readonly string[] Tags =
        { "item_thorns_ring/item_ring_of_thorns", "item_iridium_band", "item_protection_ring", "item_soul_sapper_ring" };

    internal static string Item(int index) => Items[index];
    internal static string Name(int index) => Names[index];
    internal static bool Line(int index, string? tag, string? map, string? box, int maximum, int current) =>
        index is >= 0 and < 4 && Tags[index] == tag && map == Shed && box == Box &&
        maximum == 1 && current is 0 or 1;

    internal static bool Recipe(int i, string? recipe)
    {
        if (recipe == null || i is not (0 or 1)) return false;
        var parts = recipe.Split('/');
        return parts.Length >= 5 && parts[2] == Items[i][3..] && parts[0] == (i == 0 ? "881 50 390 50 336 1" : "337 5 768 50 769 50") &&
            parts[3] == (i == 0 ? "Ring" : "false") && parts[4] == (i == 0 ? "s Combat 7" : "s Combat 9");
    }

    internal static Requirement[] Materials(int i, Stock stock)
    {
        Requirement Need(string raw, string label, int n) => stock.SelectLots("(O)" + raw, label, n,
            l => l.PlainObject && !l.QuestItem && l.Number > 0);
        return i == 0
            ? new[] { Need("881", "Bone Fragment", 50), Need("390", "Stone", 50), Need("336", "Gold Bar", 1) }
            : new[] { Need("337", "Iridium Bar", 5), Need("768", "Solar Essence", 50), Need("769", "Void Essence", 50) };
    }

    internal static Requirement Loose(int i, Stock stock) =>
        stock.SelectLots(Items[i], Names[i], 1, l => l.PlainRing && l.Quality == 0 && l.Number == 1);

    internal static bool Overlap(string a, string b) =>
        a == Pair && b is "craft:(O)839" or "craft:(O)527" || b == Pair && a is "craft:(O)839" or "craft:(O)527";

    internal sealed record Access(bool BoxReady, int Space, bool Volcano, int Known, int Worn, bool InsideOnly = false);

    internal static Page Plan(Page order, TravelState state, int done, Access access, Func<Trip, Trip?> permit)
    {
        if (done is < 0 or > 15 || order.PriorCompletion || order.History != History.Incomplete ||
            order.Locked != "" || order.Uncertain != "" || !order.Id.StartsWith("order:" + Key + ".", StringComparison.Ordinal))
            return order;
        var report = new List<string> { order.Body };
        var supplied = new List<Requirement>();
        var craft = new List<(int Index, Requirement[] Inputs)>();
        var search = new List<string>();
        var links = new List<string>();
        int finished = 0;
        for (int i = 0; i < 4; i++)
        {
            int bit = 1 << i;
            if ((done & bit) != 0)
            {
                finished++;
                report.Add(Names[i] + " • recorded");
                continue;
            }
            links.Add("item:" + Items[i]);
            links.Add("stock:" + Items[i]);
            var need = Loose(i, state.Items);
            if (need.Missing == 0)
            {
                supplied.Add(need);
                report.Add(Names[i] + (need.Bag > 0 ? " • in backpack" : " • in storage"));
                continue;
            }
            if ((access.Worn & bit) != 0)
            {
                report.Add(Names[i] + " • equipped. Move it into your backpack only if you want to donate it.");
                continue;
            }
            if (i >= 2)
            {
                search.Add(Names[i]);
                report.Add(Names[i] + " • possible chest reward in the Volcano Dungeon.");
                continue;
            }
            if ((access.Known & bit) == 0)
            {
                report.Add(Names[i] + " • check your recipe after Combat " + (i == 0 ? 7 : 9) + ".");
                continue;
            }
            var inputs = Materials(i, state.Items);
            links.Add("craft:" + Names[i]);
            report.Add(Names[i] + " • craft with " + string.Join(", ", inputs.Select(n =>
                $"{n.Quantity} {n.Label}" + (n.Missing > 0 ? $" (short {n.Missing})" : ""))) + ".");
            if (inputs.All(n => n.Missing == 0)) craft.Add((i, inputs));
        }
        if (finished == 4) report.Add("All four counters are filled. Check the box and journal for confirmation.");
        else
        {
            report.Add(Directions);
            report.Add("Enter from the village at [7,47] between 8 am and 8 pm. You need eight hearts with Lola outside winter.");
            if (!access.BoxReady) report.Add("Check access to the shed and the active donation box.");
            if (access.Space < 1) report.Add("Make room in your backpack before collecting more rings.");
        }
        var record = order with { Body = string.Join("\n", report), Links = links.ToArray(), Current = finished, Target = 4,
            State = State.Check, GuideOnly = true, Action = "", Trip = null };
        if (finished == 4 || state.Partial) return record;
        var work = record with { State = State.Today, GuideOnly = false, Action = "Bring rings to Lola's shed" };
        static string CraftStep((int Index, Requirement[] Inputs) c) =>
            "Craft one " + Names[c.Index] + " from " + string.Join(", ", c.Inputs.Select(n => $"{n.Quantity} {n.Label}")) + ".";
        // On the last day, take the ingredients to the box first. This
        // prices the whole journey even when other stops precede the shed.
        // Only the ingredients and already observed rings reserve stock.
        if (order.Days == 0 && craft.Count > 0)
        {
            var inputs = craft.SelectMany(c => c.Inputs).Concat(supplied).ToArray();
            var hint = new Trip(Shed, 800, 2000, 10 * (craft.Count + 4 - finished),
                craft.Count == 2 ? Pair : "craft:" + Items[craft[0].Index]);
            if (access.BoxReady && !access.InsideOnly && state.Items.Complete && craft.Count + supplied.Count == 4 - finished &&
                access.Space >= craft.Count + inputs.Count(n => n.Collect > 0) && permit(hint) == hint)
            {
                var steps = craft.Select(CraftStep)
                    .Prepend("Confirm the active box in Lola's shed before spending ingredients.")
                    .Append("Check your backpack. " + Directions);
                var plan = work with { Place = Shed, Trip = hint, Needs = inputs, Steps = steps.ToArray(),
                    Action = "Craft and donate at Lola's shed", Hint = "Finish before 8 pm" };
                if (RoutePlanner.Plan(state, new[] { plan }) != null) return plan;
            }
            const string warning = "The order ends today. Confirm all rings, space and time at the box before crafting.";
            return record with { Body = record.Body + "\n" + warning, Hint = warning };
        }
        // Prepare both recipes in the same session when the real stock can
        // supply them. Never include the resulting rings in this trip.
        Page? make = null;
        for (int mask = (1 << craft.Count) - 1; mask > 0; mask--)
        {
            var set = craft.Where((_, i) => (mask & (1 << i)) != 0).ToArray();
            if (set.Length > access.Space) continue;
            var inputs = set.SelectMany(c => c.Inputs).ToArray();
            if (inputs.Count(n => n.Collect > 0) > access.Space) continue;
            var hint = GroupStops.Craft(state.Origin, Items[set[0].Index], inputs);
            if (set.Length > 1) hint = hint with { Minutes = 20, Choice = Pair, Note = "Craft both rings in the same session." };
            if (permit(hint) is not { } visit) continue;
            var steps = set.Select(CraftStep).Append("Check your backpack before visiting the shed.");
            var plan = work with { Place = visit.Map, Trip = visit, Needs = inputs, Steps = steps.ToArray(),
                Action = set.Length == 2 ? "Craft two rings for Lola" : "Craft " + Names[set[0].Index] + " for Lola", Hint = "Crafting menu" };
            if (RoutePlanner.Plan(state, new[] { plan }) == null) continue;
            make = plan;
            break;
        }
        if (access.BoxReady && supplied.Count > 0 && (make == null || state.Origin is Village or Shed))
        {
            var parts = supplied.Select(n => new OrderHandIn(Shed, "", Box, 2600, Directions, new[] { n })).ToArray();
            var load = work with { Needs = supplied.ToArray() };
            int slots = access.InsideOnly ? 0 : Math.Max(0, access.Space);
            if (OrderVisits.Choose(load, parts, state, permit, slots) is { } delivery)
                return HandoffSet.Describe(delivery, visit => visit with
                {
                    Action = $"Donate {visit.Needs!.Length} of {4 - finished} rings for Lola", Hint = "Lola's shed",
                    Trip = access.InsideOnly ? visit.Trip! with { BeforeLeaving = true } : visit.Trip
                });
        }
        if (make != null) return make;
        if (!access.Volcano || access.Space < 1 || search.Count == 0 || order.Days == 0 ||
            !VolcanoFloor.OnIsland(state.Origin) || permit(Volcano.Start(Volcano.Search,state.Origin)) is not { } hunt) return record;
        var attempt = work with { Place = hunt.Map, Trip = hunt, Action = "Search volcano chests for Lola", Hint = "Possible drops",
            Steps = new[] { "Make a lava path with your watering can. Search chests as you climb.",
                "Look for " + string.Join(" and ", search) + ". Rewards vary. Leave time to return safely." } };
        return RoutePlanner.Plan(state, new[] { attempt }) != null ? attempt : record;
    }
}
