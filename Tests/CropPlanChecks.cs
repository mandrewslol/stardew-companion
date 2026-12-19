namespace StardewCompanion;

internal static class CropPlanChecks
{
    public static void Run(Action<bool, string> check)
    {
        var root = new Requirement("(O)Root", "Root", 5, 1, 1, "");
        var berry = new Requirement("(O)Berry", "Berry", 2, 0, 0, "");
        var wood = new Requirement("(O)Wood", "Wood", 1, 0, 0, "");
        var outside = PlantStart.Observe("Root seeds", 4, 1, 0, 24, null)!;
        var inside = PlantStart.Observe("Berry seeds", 6, 2, 0, 24, "the greenhouse")!;
        var request = new Page("quest:sample", Subject.Journal, "Mixed delivery", "Bring the produce.",
            State.Blocked, History.Incomplete, Action: "Collect produce", Needs: new[] { wood, berry, root })
            { DueIn = 8 };
        SupplyRoute Source(Requirement n) => n.Id == root.Id ? new(Duration: 4) { PlantingStart = outside } :
            n.Id == berry.Id ? new(Duration: 6) { PlantingStart = inside } : new();
        var gate = new MaterialGate([], Source);
        var plan = gate.Apply(request, false, null, out bool resolved);
        var starts = MaterialGate.Sowings(plan).ToArray();
        check(resolved && starts.Length == 2 && starts[0] == outside && starts[1] == (inside with { Latest = 2 }) &&
            plan.PlantingStart == outside && plan.GatherToday!.SequenceEqual(new[] { root, berry, wood }) &&
            plan.Needs == request.Needs && plan.Needs![0] == wood && plan.Trip == null && plan.History == History.Incomplete,
            "outdoor season and indoor request give independent last starts before flexible materials");
        check(plan.Steps![0].Contains("3 more Root") && plan.Steps[0].Contains("Root seeds outdoors today") &&
            plan.Steps[1].Contains("Berry seeds in the greenhouse within 2 days") &&
            plan.Steps.Last() == request.Body && plan.Body.Contains("yields may vary") &&
            !plan.Body.Contains("3 Root seeds") && plan.Body.Contains("seed quantities"),
            "guidance distinguishes missing produce from seed count and preserves handoff instructions");
        var prefs = new Preferences { Walkthrough = true, ForecastDays = 7 };
        var board = new TaskBoard(prefs);
        board.Publish(new Index([plan], dayOfMonth: 24),
            new("Farm", 900, 24, new Stock(), 0, Season: "spring"));
        string outlook = string.Join("\n", board.Rows.SelectMany(r => r.Directions()));
        check(outlook.Contains("Last start today") && outlook.Contains("Spring 26, Year 1 • Last start") &&
            outlook.Contains("Berry seeds in the greenhouse"),
            "both last-start reminders survive publication of one multi-crop request");
        var another = gate.Apply(request with { Id = "quest:wood", Needs = [wood], DueIn = 3 }, false, null, out _);
        var flexible = new Page("errand", Subject.Journal, "Visit town", "", State.Today, History.Incomplete,
            Action: "Visit town", Trip: new("Town"));
        TaskBoard WithWood(Page delivery, params Page[] extras)
        {
            var result = new TaskBoard(prefs);
            result.Publish(new Index(new[] { delivery, another }.Concat(extras), dayOfMonth: 24),
                new("Farm", 900, 24, new Stock(), 0, Season: "spring"));
            return result;
        }
        var priority = WithWood(gate.Apply(request with { DueIn = 7 }, false, null, out _), flexible);
        string details = string.Join("\n", priority.Rows.SelectMany(r => r.Directions()));
        check(priority.CurrentPrep?.Reason.StartsWith("Gather Root", StringComparison.Ordinal) == true &&
            priority.CurrentPrep.Order.Single().Id == request.Id &&
            details.Contains("Gather Wood together • 1 more by Spring 27, Year 1") && details.Contains("2 more in all"),
            "a last-day root outranks shared wood while both wood claims remain in the weekly forecast");
        var tomorrow = gate.Apply(request with { Needs = [wood, berry], DueIn = 7 }, false, null, out _);
        check(WithWood(tomorrow).CurrentPrep?.Reason.StartsWith("Gather Berry", StringComparison.Ordinal) == true &&
            WithWood(tomorrow, flexible).CurrentTrip?.Ids.Single() == flexible.Id,
            "a berry cutoff tomorrow applies only to the berry and cannot make wood preempt a flexible departure");
        var home = new TravelState("Farm", 900, 24, new Stock(), 0, Season: "spring");
        TaskBoard Refresh(string origin, Page stop, params Page[] additions)
        {
            var result = new TaskBoard(prefs);
            var location = home with { Origin = origin };
            result.Publish(new Index([stop], dayOfMonth: 24), location);
            check(result.CurrentTrip?.Ids.Single() == stop.Id, "the first scan establishes a trip before new preparation appears");
            result.Publish(new Index(additions.Prepend(stop), dayOfMonth: 24), location);
            return result;
        }
        var refreshed = Refresh("Farm", flexible, plan, another);
        check(refreshed.CurrentTrip == null && refreshed.CurrentPrep?.CropItem == root.Id &&
            Refresh("FarmHouse", flexible, plan).CurrentPrep?.CropItem == root.Id,
            "a later scan at home catches a newly available last planting day before leaving on an existing errand");
        bool skipped = refreshed.SkipStop(plan.Id);
        refreshed.Publish(new Index([flexible, plan, another], dayOfMonth: 24), home);
        check(skipped && refreshed.CurrentTrip?.Ids.Single() == flexible.Id && refreshed.CurrentPrep == null,
            "skipping the last-day crop keeps it out of the next refresh");
        var early = another with { Id = "quest:early", DueIn = 1 };
        check(Refresh("Farm", flexible, early, another).CurrentPrep?.Order.Length == 2 &&
            Refresh("Farm", flexible, early with { DueIn = 0 }).CurrentPrep?.Order.Single().Id == early.Id &&
            Refresh("Farm", flexible, early).CurrentTrip != null &&
            Refresh("Farm", flexible, tomorrow, another).CurrentTrip != null,
            "only a due request or compatible near-term batch interrupts a flexible departure on refresh");
        check(Refresh("Town", flexible, plan).CurrentPrep?.CropItem == root.Id &&
            Refresh("Farm", flexible with { Days = 0 }, plan).CurrentTrip != null &&
            Refresh("Farm", flexible with { Trip = new("Town", Close: 1400) }, plan).CurrentPrep?.CropItem == root.Id &&
            Refresh("Farm", flexible, plan with { Locked = "closed" }).CurrentTrip != null,
            "a first-year planting cutoff yields to real deadlines and requires access even away from home");
        var tight = gate.Apply(request, false, 7, out _);
        check(MaterialGate.Sowings(tight).Count(s => s.Latest == 0) == 2 &&
            gate.Apply(request, false, 6, out _) is { GatherToday: null, PlantingStarts: null, State: State.Check } &&
            gate.Apply(request with { DueIn = 5 }, false, 12, out _).GatherToday == null,
            "the earlier season and request deadlines both bind, including the harvest morning");
        var evergreen = gate.Apply(request with { DueIn = null }, false, null, out _);
        check(MaterialGate.Sowings(evergreen).Last() is { Latest: null, Shelter: "the greenhouse" } &&
            MaterialGate.Sowings(evergreen).First().Latest == 0,
            "protected soil removes only the seasonal cutoff for its own crop");
        var growing = new MaterialGate([], n => n.Id == berry.Id ? new(Wait: 2) : Source(n));
        var mixed = growing.Apply(request, false, null, out _);
        check(MaterialGate.Sowings(mixed).Single() == outside && mixed.Days == null &&
            mixed.GatherToday!.All(n => n.Id != berry.Id) && mixed.Body.Contains("other harvest") &&
            mixed.History == History.Incomplete && mixed.State == State.Blocked &&
            growing.Apply(request with { Needs = [berry, wood] }, false, null, out _).Days == 2,
            "a growing crop cannot delay a last-day sowing or be credited as harvested");
        var future = new MaterialGate([], n => n.Id == berry.Id ? new(Window: new(2, 8, "Summer", true)) : Source(n));
        check(future.Apply(request, false, null, out _) is { Seasonal.Wait: 2, GatherToday: null } &&
            !MaterialGate.Sowings(gate.Apply(request with { Seasonal = new(1, 1, "Summer", true) }, false, null, out _)).Any(),
            "future weather or seasonal access never becomes an immediate planting order");
        var choice = request with { Subject = Subject.Bundles, Options = 1, Needs = [berry, root] };
        var partial = new MaterialGate([], n => n.Id == berry.Id ? SupplyRoute.Unknown : Source(n))
            .Apply(choice, false, null, out _);
        check(partial.GatherToday!.Length == 1 && !MaterialGate.Sowings(partial).Any() &&
            !partial.Body.Contains("Root seeds") && !MaterialGate.Sowings(gate.Apply(choice, false, null, out _)).Any(),
            "narrowing a bundle to one currently obtainable option does not force that seed");
        var soup = root with { Id = "(O)Soup", Label = "Soup" };
        var recipe = new Page("cook:Soup", Subject.Cooking, "Soup", "", Item: soup.Id, Needs: [root]);
        var craft = new MaterialGate([recipe], n => n.Id == soup.Id ? SupplyRoute.Unknown :
            Source(n) with { Planting = "Plant Root seeds" }).Apply(request with { Needs = [soup] }, false, null, out _);
        check(craft.GatherToday!.Single().Id == soup.Id && !MaterialGate.Sowings(craft).Any() &&
            !craft.Body.Contains("Plant Root seeds"), "recipe products never inherit an ingredient's sowing order");
        foreach (var variant in new[] { root with { Quality = 2 }, root with { LotLabel = "Special" },
            root with { ShipmentLeft = 5 }, root with { Stored = 5 } })
            check(MaterialGate.Sowings(gate.Apply(request with { Needs = [variant, berry] }, false, null, out _))
                .Single().Seed == inside.Seed, "unsupported or covered input does not borrow a sibling's seed");
        check(gate.Apply(plan, true, null, out _) is { GatherToday: null, PlantingStart: null, PlantingStarts: null } &&
            !MaterialGate.Sowings(plan with { GatherToday = null }).Any() &&
            !MaterialGate.Sowings(plan with { Locked = "closed" }).Any() &&
            !MaterialGate.Sowings(plan with { History = History.Complete }).Any() &&
            !MaterialGate.Sowings(plan with { Days = 1 }).Any(),
            "a changed request or later gate invalidates old sowing reminders");
        var legacy = request with { GatherToday = [berry], PlantingStart = inside with { Latest = 2 } };
        check(MaterialGate.Sowings(legacy).Single().Latest == 2 &&
            !MaterialGate.Sowings(legacy with { DueIn = 7 }).Any() &&
            !MaterialGate.Sowings(legacy with { GatherToday = [berry, root] }).Any(),
            "single-input reminders remain valid only against a consistent request");
    }
}
