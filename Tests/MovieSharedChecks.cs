using static StardewCompanion.Cinema;

namespace StardewCompanion;

internal static class MovieSharedChecks
{
    internal static void Run(Action<bool, string> check)
    {
        foreach (string source in new[] { "bag", "chest", "office" })
        {
            var stock = new Stock();
            if (source != "office")
                stock.Add(new(Ticket, 1, 0, 0, "Movie Ticket", "Farm", source, source == "bag"));
            var state = new TravelState("Farm", 900, 8, stock, source == "office" ? Price : 0) { FreeSlots = 1 };
            var stop = source == "office" ? Buy : Admit;
            Requirement? TicketNeeded() => stop == Buy ? null : Acquisition.FromStock(stock, Ticket, "Movie Ticket", 1);
            var scene = Entry(stop, TicketNeeded()) with { Title = "Private scene", Body = "Private details", Pack = "SVE" };
            var award = new Page(Award, Subject.Achievements, "Personal award", "Enter the theater", State.Today,
                History.Incomplete, Map, Hidden: true, Action: "Visit the theater", Trip: stop,
                Needs: TicketNeeded() is { } ticket ? [ticket] : null);
            var pair = new[] { award, scene };
            var sharing = SharedGoals.Find(pair, null);
            check(sharing?.For(award)?.Maximum.Steps == 1 && sharing.For(scene)?.Maximum.Steps == 1 &&
                RoutePlanner.Plan(state, pair) == null && RoutePlanner.Search(state, pair)?.Ids.Length == 1,
                "one feasible theater stop advances two records with one ticket from " + source);

            // Blocks on the scene use the planned start (already shifted
            // for a purchase). Only the actual clear crossing can be shared.
            var blocked = scene with { EntryBlocks = new EntryBlocks([(600, 630)]) };
            var bonus = SharedGoals.Find([award, blocked], null)?.For(award);
            var shared = new SharedActions();
            int last = stop == Buy ? 2050 : 2100;
            check(bonus?.Missed(600).Steps == 1 && bonus.Missed(630).Steps == 0 &&
                shared.Attach(award, 1000, [blocked], _ => true) == null &&
                shared.Attach(blocked, 1000, [award], _ => true) == null &&
                shared.Attach(award, 1030, [blocked], _ => true)?.Single() == blocked &&
                shared.Attach(award, 1030, [scene], _ => false) == null &&
                shared.Attach(award, last, [scene], _ => true)?.Single() == scene &&
                shared.Attach(award, stop == Buy ? 2100 : 2110, [scene], _ => true) == null,
                "theater sharing respects queue, filters and last entry from " + source);
            check(!SharedActions.Compatible(award, scene with { History = History.Complete }) &&
                !SharedActions.Compatible(award, scene with { Locked = "Wait" }) &&
                !SharedActions.Compatible(award, scene with { Hidden = false }) &&
                !SharedActions.Compatible(award, scene with { Id = "event:other" }) &&
                !SharedActions.Compatible(award, scene with { Trip = stop with { Cost = 1 } }) &&
                !SharedActions.Compatible(scene, award with { History = History.Unknown }) &&
                !SharedActions.Compatible(scene, award with { Excluded = true }) &&
                !SharedActions.Directions(award, [scene]).Any(line => line.Contains("Private")),
                "only verified independent records can share admission from " + source);
            if (stop == Admit)
            {
                var other = TicketNeeded()! with { Bag = source == "bag" ? 0 : 1, Stored = source == "bag" ? 1 : 0 };
                check(!SharedActions.Compatible(award, scene with { Trip = Buy, Needs = null }) &&
                    !SharedActions.Compatible(award, scene with { Needs = [other] }) &&
                    !SharedActions.Compatible(award, scene with { Needs = [other with { Id = "(O)388" }] }),
                    "inconsistent ticket supply cannot share admission from " + source);
            }

            var prefs = new Preferences { Walkthrough = true, CategoriesConfigured = true };
            var board = new TaskBoard(prefs);
            void Publish() => board.Publish(new Index(pair, dayOfMonth: state.Day), state);
            Publish();
            check(board.Rows is [{ Together: > 0 }] && board.Rows[0].Cue.Contains("2 goals") &&
                board.Rows[0].Directions().Any(line => line.Contains("One Movie Ticket")) &&
                board.CurrentTrip?.Path.Pickups.Length == (source == "chest" ? 1 : 0) &&
                board.CurrentTrip.Path.Order.Single().Trip!.Cost == state.Gold,
                "one reservation, pickup or charge on the panel " + source);
            board.ToggleSubject(Subject.Events);
            check(board.Rows is [{ Id: Award, Together: 0 }] &&
                !board.Rows[0].Directions().Any(line => line.Contains("Private")),
                "the personal visit excludes a disabled scene " + source);
            board.ToggleSubject(Subject.Events);
            check(board.Rows is [{ Together: > 0 }] && board.SkipStop(board.Rows[0].Id) && !board.HasTrip,
                "skipping one visit holds both names " + source);
            Publish();
            check(!board.HasTrip, "a rescan cannot reissue the skipped ticket " + source);
            state = state with { Day = 9 };
            Publish();
            check(board.Rows is [{ Together: > 0 }], "a skip does not earn either record " + source);
            board.Publish(new Index([award, scene with { History = History.Complete, Trip = null }]), state);
            check(board.Rows is [{ Id: Award, Together: 0 }], "the scene alone cannot earn the award " + source);
            board.SelectCategory(GuideCategory.Progress);
            check(board.Rows.Length == 0, "Progress excludes the remaining personal award " + source);
            board.SelectCategory(GuideCategory.Perfection);
            check(board.Rows is [{ Id: Award, Together: 0 }], "Perfection retains the personal award " + source);
        }
    }
}
