namespace StardewCompanion;

internal static partial class JournalRouteAudit
{
    // Each row is one possible selection from an installed order, including repeated
    // targets in distinct seasonal pools. None identifies a player's actual roll.
    private sealed class RandomAudit
    {
        private sealed record Choice(string Variable, int Pool, int Option, string Gate, string Form, string Target, int Count);
        private sealed record Shape(string Variable, string Kinds, string Form, int[] Sizes, bool Seasonal = false);
        private readonly Dictionary<(string Id, int Variant), List<Choice>> options = new();
        private readonly Dictionary<string, string[]> habitats = new(StringComparer.Ordinal);
        private readonly HarvestAudit harvest;
        private int exercised;
        private bool village;

        internal RandomAudit(string file, string tags, HarvestAudit harvest)
        {
            this.harvest = harvest;
            using var input = File.OpenText(file);
            if (input.ReadLine() != "Id\tVariant\tVariable\tPool\tOption\tGate\tForm\tTarget\tCount")
                throw new InvalidDataException("Order selection header");
            while (input.ReadLine() is { } row)
            {
                var f = row.Split('\t');
                if (f.Length != 9 || !int.TryParse(f[1], out int variant) || !int.TryParse(f[3], out int pool) ||
                    !int.TryParse(f[4], out int slot) || !int.TryParse(f[8], out int units) || units <= 0 ||
                    f[7].Length == 0 || f[7].Any(c => !char.IsAsciiLetterOrDigit(c) && c is not ('_' or '.' or '-')))
                    throw new InvalidDataException("Invalid order selection");
                if (!options.TryGetValue((f[0], variant), out var choices)) options.Add((f[0], variant), choices = new());
                choices.Add(new(f[2], pool, slot, f[5], f[6], f[7], units));
            }
            foreach (string row in File.ReadLines(tags))
            {
                var f = row.Split('\t');
                if (f[0] != "O" || f[2] != "Fish") continue;
                var facts = f[4].Split(',');
                if (!facts.Contains("fish_crab_pot")) habitats.Add("(O)" + f[1], facts);
            }
        }

        internal void VerifyInventory()
        {
            if (options.Count > 0 || exercised != (village ? 76 : 45))
                throw new InvalidDataException($"Unmatched order choices or incomplete selection coverage ({exercised})");
        }

        internal string? Exercise(string id, int variant, Page page, Line[] lines)
        {
            village |= page.Pack == "RSV";
            Shape? expected = id switch
            {
                "Demetrius" => new("FishType", "Fish", "Item", [5, 5, 4, 3], true),
                "Demetrius2" => new("FishType", "Fish", "Tag", [1, 1, 1]),
                "Caroline" => new("Crop", "Collect,Ship", "Item", [3]),
                "Lewis" => new("Crop", "Collect,Ship", "Item", [4, 6, 8], true),
                "Robin2" => new("Resource", "Collect", "Item", [2]),
                "DesertFestivalMarlon3" => new("Treasure", "Collect", "Exact", [1, 1]),
                "RSV.SpecialOrder.TownFish" => new("FishType", "Fish,Donate", "Item", [5, 5, 5, 5], true),
                "RSV.SpecialOrder.AguarGeodes" => new("GeodeType", "Collect,Donate", "Item", [4]),
                "RSV.SpecialOrder.EzekielArtifact" => new("Artifact", "Deliver", "Item", [7]),
                _ => null
            };
            if (expected == null) return null;
            if (!options.Remove((id, variant), out var choices) || choices.Count != expected.Sizes.Sum() ||
                !expected.Kinds.Split(',').SequenceEqual(lines.Select(l => l.Kind)) ||
                lines.Any(l => l.Form != "Variable" || l.Item != lines[0].Item ||
                    l.Count == 0 && expected.Form != "Exact" || l.Count > 0 && choices.Any(c => c.Count != l.Count)))
                throw new InvalidDataException(id + " counter shape or number of choices changed");
            string[] gates = ["season_spring", "season_summer", "season_fall", "season_winter"];
            var slots = new HashSet<(int, int)>();
            var seen = new HashSet<(string, string)>();
            foreach (var c in choices)
            {
                if (c.Variable != expected.Variable || c.Form != expected.Form || (uint)c.Pool >= expected.Sizes.Length ||
                    (uint)c.Option >= expected.Sizes[c.Pool] || c.Gate != (expected.Seasonal ? gates[c.Pool] : "Any") ||
                    !slots.Add((c.Pool, c.Option)) || !seen.Add((c.Gate, c.Target)))
                    throw new InvalidDataException(id + " ambiguous or missing selection");
                if (c.Form == "Item")
                {
                    // Use the verified identifiers in place of the original item names.
                    string pool = "PICK_ITEM " + string.Join(", ", choices.Where(o => o.Pool == c.Pool).Select(o => o.Target));
                    string resolved = Rules.ObjectId(c.Target);
                    if (!Orders.MatchesChoice(pool, c.Target, "Sample", resolved) ||
                        Orders.MatchesChoice(pool, null, "Sample", resolved) ||
                        Orders.MatchesChoice(pool, c.Target, "Sample", "(O)wrong"))
                        throw new InvalidOperationException(id + " mismatched preselected item");
                }
            }
            // Run every choice, even if a previous one couldn't be paired.
            var results = choices.Select(c => Attempt(page, lines, c)).ToArray();
            exercised += results.Length;
            return results.All(r => r == results[0]) ? results[0] : "OpenVariable";
        }

        private string Attempt(Page page, Line[] lines, Choice choice)
        {
            string item = choice.Form == "Tag" ? choice.Target : Rules.ObjectId(choice.Target);
            var fresh = new Requirement(item, "Sample", choice.Count, 0, 0, "", Fresh: true);
            page = page with { Current = 0, Target = lines.Length, Needs = new[] { fresh } };
            bool fish = lines[0].Kind == "Fish";
            bool caught = fish && Cast(page, fresh, choice.Form == "Tag");
            if (lines[^1].Kind == "Fish") return caught ? "RandomFish" : "OpenVariable";
            if (lines[^1].Kind == "Collect")
            {
                // Possession cannot satisfy a fresh counter.
                var manual = new TaskBoard(new Preferences());
                manual.Sync(new Index([page]));
                if (manual.Upcoming.Single().Id != page.Id ||
                    RouteFacts.Candidate(page with { Trip = new("Farm"), Needs = [fresh with { Bag = choice.Count }] }))
                    throw new InvalidOperationException(page.Id + " collection credited from old stock");
                HarvestAudit.CollectionOnly(page, fresh);
                return "RandomMachine";
            }
            bool ship = lines[^1].Kind == "Ship";
            bool deliver = lines[^1].Kind == "Deliver";
            string map = ship ? "Farm" : deliver ? "Town" : lines[^1].Map;
            if (deliver && lines[^1].Map != "Person" || map == "None") return "OpenVariable";
            var state = StateFor(map);
            Trip? PermitVisit(Trip trip) => Permit(trip, state, page.Id);
            state.Items.Add(new(item, choice.Count, 0, 0, "Sample", "", "Bag", true));
            var need = Acquisition.FromStock(state.Items, item, "Sample", choice.Count) with
                { OneStack = deliver && choice.Count > 1 };
            var stop = new OrderHandIn(map, deliver ? "Person" : "", deliver ? "" : "Box", 2100, "Destination", [need]);
            Page? Route(Page job, TravelState snapshot, Func<Trip, Trip?> permit) => ship
                ? OrderVisits.Ship(job, need, snapshot, permit)
                : OrderVisits.Choose(job, [stop], snapshot, permit);
            var ready = page with { Current = lines.Length - 1, Needs = [need] };
            var pending = page with { Needs = [fresh, need] };
            if (page.Id == "order:RSV.SpecialOrder.AguarGeodes.1" && fresh.Id == "(O)749")
                HarvestAudit.CollectionOnly(pending, fresh);
            if (lines.Length > 1 && (Route(pending, state, PermitVisit) != null ||
                    Orders.CollectFirst(pending).Needs?.Single() != fresh) ||
                Route(ready, state with { Items = new() }, PermitVisit) != null || Route(ready, state, _ => null) != null ||
                Route(ready with { History = History.Complete }, state, PermitVisit) != null)
                throw new InvalidOperationException(page.Id + " premature or blocked handoff");
            bool paired = Route(ready, state, PermitVisit) is { } visit && visit.Needs?.Single().Quantity == choice.Count &&
                Pair(visit, state);
            if (ship)
            {
                // A ready pickup and a later shipment are separate observations.
                // The collection fixture starts without any of the handoff stock.
                harvest.Collect(Orders.CollectFirst(pending), fresh);
                var less = state with { Items = new() };
                less.Items.Add(new(item, 1, 0, 0, "Sample", "", "Bag", true));
                var single = Acquisition.FromStock(less.Items, item, "Sample", choice.Count);
                var partial = OrderVisits.Ship(ready with { Needs = [single] }, single, less, PermitVisit);
                paired &= partial != null && partial.Needs?.Single().Quantity == 1 && Pair(partial, less);
                var inBin = new Stock();
                inBin.Shipping(new object(), item, choice.Count);
                if (Orders.InBin(need, inBin, true, true) != choice.Count || Orders.InBin(fresh, inBin, true, true) != 0 ||
                    inBin.Count(item) != 0 || Route(ready, state with { Items = inBin }, PermitVisit) != null)
                    throw new InvalidOperationException(page.Id + " overnight shipment offered twice");
            }
            if (!paired || fish && !caught) return "OpenVariable";
            if (page.Id == "order:RSV.SpecialOrder.AguarGeodes.1")
            {
                if (map != MineralOrder.Lab || choice.Count != 30) throw new InvalidDataException("Aguar lab terms");
                MineralChecks.Audit(item);
                return "RandomGeodes";
            }
            return fish ? "RandomFishDonate" : deliver ? "RandomDeliver" : ship ? "RandomHarvestShip" : "RandomPartialDonate";
        }

        private bool Cast(Page page, Requirement need, bool habitat)
        {
            // The species and habitat match are real. This window and public
            // destination simulate the scanner finding a usable rod spawn.
            string map = need.Id switch { "fish_river" => "Town", "fish_lake" => "Mountain", _ => "Beach" };
            var state = StateFor(map);
            var choices = habitat ? habitats.Where(k => k.Value.Contains(need.Id))
                .Select(k => need with { Id = k.Key }).ToArray() : new[] { need };
            Page? Try(Func<Requirement, Trip?> find) => habitat
                ? OrderVisits.Habitat(page, need.Id, choices, find, state)
                : OrderVisits.Fishing(page, choices, find, state);
            if (Try(_ => null) != null || Try(n => new(map, 600, 700, Choice: "cast:" + n.Id)) != null ||
                Try(_ => new(map, 800, 1500, Choice: "cast:(O)wrong")) != null)
                throw new InvalidOperationException(page.Id + " invalid fishing window or target");
            var cast = Try(n => Permit(new(map, 800, 1500, Choice: "cast:" + n.Id), state, page.Id));
            return cast?.Needs is { Length: 1 } selected && choices.Contains(selected[0] with { Habitat = null }) &&
                selected[0].Habitat == (habitat ? need.Label : null) && Pair(cast, state);
        }
    }
}
