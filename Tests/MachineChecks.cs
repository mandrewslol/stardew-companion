namespace StardewCompanion;

internal static class MachineChecks
{
    internal static void Run(Action<bool, string> check)
    {
        var here = new TravelState("Farm", 800, 8, new(), 0);
        var keg = new HarvestSpot("(O)350", "Farm", 5, 6, HarvestKind.Machine, -26, Machine: "(BC)12", Parent: "192");
        var juice = MachinePickup.Request("Pam", "juice_item, preserve_sheet_index_192", 12, 10)!;
        var later = new Requirement("(Donation)1", "Donation", 12, 0, 0, "");
        var pam = new Page("order:Pam.8", Subject.Journal, "Pam", "", State.Today, History.Incomplete,
            Action: "Collect", Needs: [juice, later], Current: 0, Target: 2);
        Page? Pick(Page p, HarvestSpot spot) =>
            HarvestRoute.Choose(p, p.Needs!, [spot], here, false, false, t => t);
        check(juice is { Quantity: 2, Fresh: true, Stored: 0, Bag: 0 } &&
            MachinePickup.Request("Pam", MachinePickup.Juice, 12, 12) == null &&
            MachinePickup.Request("Pam", "juice_item", 12, 0) == null &&
            MachinePickup.Request("Pam", MachinePickup.Juice, 13, 0) == null &&
            MachinePickup.Request("Gunther", MachinePickup.Bones, 100, -1) == null &&
            MachinePickup.Request("Gunther", "bone_item/other", 100, 0) == null &&
            MachinePickup.Request("Other", MachinePickup.Bones, 100, 1) == null,
            "require stable tag sets, order key, totals and remaining quantity");
        var visit = Pick(pam, keg)!;
        check(RouteFacts.Candidate(visit) && visit.Needs!.Single() == juice && visit.Current == 0 &&
            visit.Steps![0].Contains("keg") && JournalRouteAudit.Pair(visit, here),
            "one potato juice pickup cannot settle the later donation");
        foreach (var bad in new[] { keg with { Parent = "" }, keg with { Parent = "24" },
            keg with { Category = -16 }, keg with { Machine = "(BC)20" }, keg with { Machine = "" },
            keg with { Kind = HarvestKind.Forage }, keg with { Units = 0 }, keg with { Units = 1000 },
            keg with { X = -1 }, keg with { EggTag = true }, keg with { Map = "" }, keg with { Map = "Shed" } })
            check(Pick(pam, bad) == null && !RouteFacts.Candidate(visit with { Harvest = bad }),
                "revalidate output, flavor, stack and location " + bad);
        foreach (var bad in new[] { pam with { Id = "order:Gunther.8" }, pam with { Id = "order:Pam.invalid" },
            pam with { Current = -1 }, pam with { Current = 2 }, pam with { Target = 1 },
            pam with { PriorCompletion = true }, pam with { Title = "Board • Pam" },
            pam with { Needs = [juice with { Quantity = 13 }] }, pam with { Needs = [juice with { Bag = 2 }] },
            pam with { Needs = [juice with { Fresh = false }] }, pam with { Needs = [juice with { Id = keg.Item }] } })
            check(Pick(bad, keg) == null, "reject inconsistent, already collected or stale machine counter " + bad.Id);

        var blocked = pam with { State = State.Check, Uncertain = "Box access" };
        check(Pick(blocked, keg) == null && HarvestRoute.PickupPage(blocked, "Box access") is { } allowed &&
            Pick(allowed, keg)?.Harvest == keg && HarvestRoute.PickupPage(blocked, "Other") == null &&
            HarvestRoute.PickupPage(blocked with { Locked = "Expired" }, "Box access") == null &&
            HarvestRoute.PickupPage(blocked with { Needs = [later] }, "Box access") == null,
            "a later box check permits only an isolated fresh pickup");

        var stone = new Requirement("(O)390", "Stone", 4, 0, 0, "", Fresh: true);
        var job = pam with { Id = "order:Robin2.7", Target = 1, Needs = [stone] };
        var machine = new HarvestSpot(stone.Id, "Farm", 5, 6, HarvestKind.Machine, -16, Machine: "(BC)20", Units: 2);
        var first = Pick(job, machine)!;
        check(RoutePlanner.Plan(here, [visit, first]) == null &&
            RoutePlanner.Plan(here, [visit, Pick(job, machine with { X = 7 })!]) != null,
            "different machines require distinct tiles");
        var progress = new GuideProgress();
        progress.Follow(here, RoutePlanner.Plan(here, [first]), null);
        var moved = Pick(job, machine with { Units = 1, X = 10 })!;
        progress.Check(new Index([moved]), here with { Time = 1100 });
        check(progress.Deferred(first.Id), "a different machine alone cannot reset a stalled route");
        var advanced = Pick(job with { Needs = [stone with { Quantity = 3 }] }, machine)!;
        progress.Check(new Index([advanced]), here with { Time = 1110 });
        check(!progress.Deferred(first.Id), "journal progress reopens the collection task");
        var festival = job with { Id = "order:DesertFestivalMarlon3.1", Needs = [stone with { Id = "(O)749" }] };
        var statue = machine with { Machine = "(BC)127", Item = "(O)749", Category = 0, Units = 1 };
        check(Pick(festival, statue) == null && Pick(festival with { Days = 0 }, statue) != null &&
            Pick(festival with { Days = 0, Needs = [stone with { Id = "(O)749", Quantity = 13 }] }, statue) == null,
            "festival order requires same-day counter limits");
        check(RouteFacts.FishingSubstituted(visit.Trip! with { Map = "Beach" }, false, true, false) &&
            RouteFacts.FishingSubstituted(first.Trip! with { Map = "Desert" }, false, false, true) &&
            !RouteFacts.FishingSubstituted(first.Trip!, false, true, true), "exclude pickups on replaced maps only");

        var flower = new HarvestSpot(MachinePickup.Flower, "Custom_Ridgeside_RidgeForest", 2, 3, HarvestKind.Forage, -80);
        var need = new Requirement(flower.Item, "Flower", 23, 0, 0, "", Fresh: true);
        var forest = here with { Origin = flower.Map };
        Page Flower(string key, int total, int left) => HarvestRoute.Choose(job with
            { Id = "order:RSV.UntimedSpecialOrder." + key + ".1", Title = key, Target = total, Needs = [need with { Quantity = left }] },
            [need with { Quantity = left }], [flower], forest, false, false, t => t)!;
        var greenhouse = Flower("HauntedGH", 3, 17);
        var book = Flower("DaiaQuest", 10, 23);
        var prefs = new Preferences { Walkthrough = true, CategoriesConfigured = true };
        var board = new TaskBoard(prefs);
        void Show(Page second) => board.Publish(new Index([greenhouse, second], here: flower.Map, dayOfMonth: 8), forest);
        Show(book);
        string notes = string.Join(" ", board.Rows.Single().Directions());
        check(notes.Contains("17 Flower") && notes.Contains("23 Flower") && board.Rows.Single().Together == 1,
            "share one flower location while retaining separate counters");
        Show(book with { Hidden = true });
        check(board.Rows.Single().Together == 1 && board.Rows.Single().Directions().Any(s => s.Contains("23 Flower")),
            "the accepted forest order shares a confirmed pickup with the greenhouse order");
        Show(book with { Hidden = true, Locked = "Forest closed" });
        check(board.Rows.Single().Id == greenhouse.Id && board.Rows.Single().Together == 0,
            "an inaccessible forest order cannot borrow the greenhouse pickup");
        Show(book with { History = History.Complete, Trip = null });
        check(board.Rows.Single().Id == greenhouse.Id && !board.Rows.Single().Directions().Any(s => s.Contains("DaiaQuest")),
            "a completed flower order leaves the greenhouse counter available");
        Trip? Door(string map, bool hereNow) => RouteFacts.Access(new(map, Choice: flower.Choice),
            true, false, false, hereNow, false, false, 8, false);
        check(Door(flower.Map, false) == null && Door("Custom_Ridgeside_AguarCave", false) == null &&
            Door("Custom_Ridgeside_AguarCave", true) != null, "no implied forest access or unproven cave entrance");
    }
}
