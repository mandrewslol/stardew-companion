namespace StardewCompanion;

internal static class MovieBudgetChecks
{
    private static TravelState Farm(int? slots, params Lot[] lots)
    {
        var stock = new Stock();
        foreach (var lot in lots) stock.Add(lot);
        return new("Farm", 900, 14, stock, 2000) { FreeSlots = slots };
    }

    internal static void Run(Action<bool, string> check)
    {
        var ticket = new Lot(Cinema.Ticket, 1, 0, 0, "Ticket", "Farm", "Chest", false);
        var held = ticket with { Carried = true, Container = "Bag" };
        var parcel = new Lot("(O)Example.Parcel", 1, 0, 0, "Parcel", "Farm", "Box", false);
        var other = parcel with { Id = "(O)Example.Other", Label = "Other" };
        var empty = Farm(0);
        var bag = Farm(0, held);
        var chest = Farm(0, ticket);
        var peer = new Page("quest:peer", Subject.Journal, "Visit", "", State.Today, History.Incomplete,
            "Town", Action: "Visit", Trip: new("Town"));
        var cast = peer with { Id = "fish:sample", Subject = Subject.Fishing, Trip = new("Town", Choice: "cast:sample") };
        var cart = peer with { Id = "cart:sample", CartFor = peer.Id, Trip = new("Forest", Cost: 100) };
        var craft = peer with { Id = "craft:sample", Subject = Subject.Crafting, Trip = new("Farm", Choice: "craft:sample") };
        var cook = peer with { Id = "cook:sample", Subject = Subject.Cooking, Trip = new("FarmHouse") };
        foreach (bool award in new[] { true, false })
        {
            string id = award ? Cinema.Award : Cinema.Id;
            Page Visit(TravelState state, bool buy = false) =>
                new(id, award ? Subject.Achievements : Subject.Events, "Movie", "", State.Today,
                    award ? History.Incomplete : History.Unknown, Cinema.Map, Hidden: true, Action: "Enter",
                    Needs: buy ? null : [Acquisition.FromStock(state.Items, Cinema.Ticket, "Ticket", 1)],
                    Trip: buy ? Cinema.Buy : Cinema.Admit);
            var bought = Visit(empty, true);
            var carried = Visit(bag);
            var stored = Visit(chest);
            check(RoutePlanner.Plan(bag, [carried]) is { Path.Pickups.Length: 0 } &&
                RoutePlanner.Plan(empty, [bought]) == null && RoutePlanner.Plan(chest, [stored]) == null &&
                RoutePlanner.Plan(empty with { FreeSlots = 1 }, [bought]) != null &&
                RoutePlanner.Plan(chest with { FreeSlots = 1 }, [stored])?.Path.Pickups is ["Farm"],
                id + " only a purchase or actual pickup needs a free slot");
            check(RoutePlanner.Plan(chest, [carried]) == null && RoutePlanner.Plan(bag, [stored]) != null &&
                RoutePlanner.Search(empty, [bought, peer])?.Ids is ["quest:peer"] &&
                RoutePlanner.Search(chest, [stored, peer])?.Ids is ["quest:peer"],
                id + " rechecks physical stock and drops an impossible visit without losing the Town errand");
            check(RoutePlanner.Plan(empty with { FreeSlots = null }, [bought]) != null &&
                RoutePlanner.Plan(chest with { FreeSlots = null }, [stored]) != null &&
                RoutePlanner.Plan(empty with { FreeSlots = 1, Gold = Cinema.Price - 1 }, [bought]) == null &&
                RoutePlanner.Plan(bag, [carried with { Trip = new("Town") }]) == null,
                id + " preserves prior admission checks when capacity was not supplied");

            foreach (var companion in new[] { cast, cart, craft, cook })
            {
                check(RoutePlanner.Plan(empty with { FreeSlots = 1 }, [bought, companion]) == null &&
                    RoutePlanner.Plan(empty with { FreeSlots = 2 }, [companion, bought])?.Ids.Last() == id &&
                    RoutePlanner.Plan(chest with { FreeSlots = 1 }, [companion, stored]) == null &&
                    RoutePlanner.Plan(chest with { FreeSlots = 2 }, [stored, companion])?.Ids.Last() == id &&
                    RoutePlanner.Plan(bag with { FreeSlots = 1 }, [carried, companion])?.Ids.Last() == id,
                    id + " leaves room for " + companion.Id + " even without a materials list");
            }
            var farm = Farm(1, ticket, parcel, other);
            var withoutTicket = Farm(1, parcel, other);
            var delivery = peer with { Needs = [Acquisition.FromStock(farm.Items, parcel.Id, parcel.Label, 1)] };
            check(RoutePlanner.Plan(farm, [delivery, stored]) == null && RoutePlanner.Plan(withoutTicket, [bought, delivery]) == null &&
                RoutePlanner.Plan(farm with { FreeSlots = 2 }, [delivery, stored]) != null &&
                RoutePlanner.Plan(withoutTicket with { FreeSlots = 2 }, [delivery, bought]) != null,
                id + " cannot promise that a delivery will free space for the ticket");
            check(RoutePlanner.Plan(farm, [bought]) == null && RoutePlanner.Plan(bag with { FreeSlots = 1 }, [bought]) == null,
                id + " never reserves a stale purchase after a ticket appears");
            var bundle = peer with { Id = "bundle:example", Subject = Subject.Bundles, Options = 2,
                Needs = [delivery.Needs![0], Acquisition.FromStock(farm.Items, other.Id, other.Label, 1)] };
            check(RoutePlanner.Plan(farm with { FreeSlots = 2 }, [bundle, stored])?.Packing.Length == 2 &&
                RoutePlanner.Plan(farm with { FreeSlots = 3 }, [bundle, stored])?.Packing.Length == 3,
                id + " optional donations respect the remaining pickup space");
            var pair = Farm(1, ticket with { Number = 2 });
            var second = peer with { Needs = Visit(pair).Needs };
            check(RoutePlanner.Plan(pair, [Visit(pair), second]) != null &&
                RoutePlanner.Plan(Farm(1, ticket, ticket with { }), [Visit(pair), second]) == null &&
                RoutePlanner.Plan(chest with { FreeSlots = 2 }, [stored, second]) == null,
                id + " a shared stack uses one slot, but each claim still requires a ticket");
        }
    }
}
