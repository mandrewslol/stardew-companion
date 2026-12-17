namespace StardewCompanion;

internal static partial class JournalRouteAudit
{
    // Installed targets and seed methods, with invented ready tiles. A visit
    // exercises the pickup only. The journal still owns all counter changes.
    private sealed class HarvestAudit
    {
        private sealed record Source(int Count, string Seed, HarvestSpot Spot);
        private readonly Dictionary<(string Page, string Item), List<Source>> targets = new();

        internal HarvestAudit(string file)
        {
            using var input = File.OpenText(file);
            if (input.ReadLine() != "Kind\tId\tCount\tTarget\tSeed\tMethod")
                throw new InvalidDataException("Harvest evidence header");
            while (input.ReadLine() is { } row)
            {
                var f = row.Split('\t');
                if (f.Length != 6 || f[0] is not ("Quest" or "Order") || !int.TryParse(f[2], out int count) ||
                    count <= 0 || f[3].Length == 0 || !f[3].All(char.IsAsciiDigit) || f[4].Length == 0 ||
                    (f[4] == "None") != (f[5] == "None") || f[5] is not ("Grab" or "Scythe" or "None"))
                    throw new InvalidDataException("Malformed harvest target");
                string id = f[0] == "Quest" ? "quest:" + f[1] : "order:" + f[1] + ".1";
                string item = Rules.ObjectId(f[3]);
                if (!targets.TryGetValue((id, item), out var sources)) targets.Add((id, item), sources = new());
                if (sources.Any(s => s.Count != count || s.Seed == f[4] || s.Seed == "None" || f[4] == "None"))
                    throw new InvalidDataException(id + " inconsistent harvest sources for " + item);
                string barn = item == "(O)289" ? "Barn" : "Coop";
                HarvestSpot spot = (id, item, f[5]) switch
                {
                    ("quest:132", _, "None") => new(item, barn, 4, 5, HarvestKind.Egg, -5, barn + " (1, 2)"),
                    ("order:Gus.1", _, "None") => new(item, barn, 4, 5, HarvestKind.Egg,
                        item == "(O)107" ? 0 : -5, barn + " (1, 2)", EggTag: true),
                    ("order:Evelyn.1", "(O)20", "None") => new(item, "Mountain", 2, 9, HarvestKind.Forage),
                    ("quest:12", "(O)334", "None") => new(item, "Farm", 8, 7, HarvestKind.Furnace),
                    ("order:Caroline.1", "(O)829", _) => new(item, "IslandWest", 5, 7, HarvestKind.Ginger),
                    (_, _, "Grab") => new(item, "Farm", 9, 7, HarvestKind.Grab),
                    (_, _, "Scythe") => new(item, "Farm", 9, 7, HarvestKind.Scythe),
                    _ => throw new InvalidDataException(id + " unknown harvest source for " + item)
                };
                sources.Add(new(count, f[4], spot));
            }
        }

        internal void VerifyInventory()
        {
            if (targets.Count != 0) throw new InvalidDataException("Unmatched harvest target " + targets.Keys.First());
        }

        internal string Quest(Page page)
        {
            var matches = targets.Keys.Where(k => k.Page == page.Id).ToArray();
            if (matches.Length == 0 || page.Id != "quest:132" && matches.Length != 1)
                throw new InvalidDataException(page.Id + " harvest target count");
            int count = targets[matches[0]][0].Count;
            foreach (var key in matches)
            {
                var need = Fresh(page.Id == "quest:132" ? "-5" : key.Item, count);
                Collect(page with { Needs = [need] }, need, key.Item);
            }
            return "FixtureHarvest";
        }

        internal string? Collection(Page page, Line[] lines)
        {
            if (page.Id != "order:RSV.UntimedSpecialOrder.HauntedGH.1") return null;
            const string berry = "(O)417";
            if (!targets.TryGetValue((page.Id, berry), out var sources) || lines.Length != 3 ||
                lines.Any(l => l.Kind != "Collect" || l.Form != "Exact" || l.Count <= 0) ||
                lines.Count(l => l.Count == sources[0].Count) != 1)
                throw new InvalidDataException(page.Id + " greenhouse collection shape");
            // Only this ingredient has an evidenced crop. The other two stay
            // outstanding with distinct placeholders and no invented sources.
            var needs = lines.Select(l => Fresh(l.Count == sources[0].Count ? berry : l.Item, l.Count)).ToArray();
            Collect(page with { Needs = needs, Current = 0, Target = lines.Length }, needs.Single(n => n.Id == berry));
            return "PartialHarvest";
        }

        private static Requirement Fresh(string id, int count) => new(id, "Sample", count, 0, 0, "", Fresh: true);

        internal string Donation(Page page, Line[] lines, string handoff)
        {
            if (page.Id is not ("order:Gus.1" or "order:Evelyn.1")) return handoff;
            bool eggs = page.Id == "order:Gus.1";
            var matches = targets.Keys.Where(k => k.Page == page.Id).ToArray();
            if (handoff != "PartialDonate" || matches.Length == 0 || lines.Length != 2 ||
                lines[0].Kind != "Collect" || lines[1].Kind != "Donate" || lines[0].Item != lines[1].Item ||
                lines[0].Count != lines[1].Count || lines[1].Form != (eggs ? "Group.egg_item" : "Exact"))
                throw new InvalidDataException(page.Id + " collection and donation terms");
            var need = Fresh(eggs ? "egg_item" : "(O)20", lines[0].Count);
            var later = new Requirement(eggs ? "(Donation)1" : need.Id, "Donation", need.Quantity, 0, 0, "");
            foreach (var match in matches)
                Collect(page with { Needs = [need, later], Current = 0, Target = 2 }, need, match.Item);
            // A handoff example isn't proof that every collected variant is
            // available to the narrower donation matcher.
            return "PartialHarvestDonate";
        }

        internal void Collect(Page page, Requirement need, string? target = null)
        {
            string item = target ?? need.Id;
            if (!targets.Remove((page.Id, item), out var sources) || sources.Any(s => s.Count != need.Quantity))
                throw new InvalidDataException(page.Id + " missing or mismatched harvest quantity for " + item);
            foreach (var source in sources) Visit(page, need, source.Spot);
        }

        private static void Visit(Page page, Requirement need, HarvestSpot spot)
        {
            var state = StateFor(spot.Map);
            bool scythe = spot.Kind == HarvestKind.Scythe, hoe = spot.Kind == HarvestKind.Ginger;
            Trip? Allow(Trip t) => Permit(t, state, page.Id);
            Page? Try(Page job, HarvestSpot[] found) =>
                HarvestRoute.Choose(job, page.Needs!, found, state, scythe, hoe, Allow);
            var wrong = spot.Kind == HarvestKind.Egg ? spot with { Category = 0, EggTag = false } : spot with { Item = "(O)wrong" };
            if (RouteFacts.Candidate(page) || Try(page, []) != null || Try(page, [wrong]) != null ||
                Try(page with { History = History.Complete }, [spot]) != null ||
                HarvestRoute.Choose(page, page.Needs!, [spot], state, scythe, hoe, _ => null) != null ||
                (scythe || hoe) && HarvestRoute.Choose(page, page.Needs!, [spot], state, false, false, Allow) != null)
                throw new InvalidOperationException(page.Id + " premature harvest for " + spot.Item);
            var visit = Try(page, [spot]);
            if (visit == null || visit.Harvest != spot || visit.Trip?.Choice != "harvest:" + spot.Item || visit.Place != spot.Map ||
                visit.Needs?.Single() != need || visit.Current != page.Current || !RouteFacts.Candidate(visit))
                throw new InvalidOperationException(page.Id + " incorrect harvest for " + spot.Item);

            // Ordinary peers can't assume unrestricted access to animal buildings.
            // Give an invented order its own observed egg in the same building.
            Page? peer = null;
            if (spot.Kind == HarvestKind.Egg)
            {
                var other = spot with { Item = "(O)sampleEgg", Category = -5, X = spot.X + 1 };
                var second = Fresh(other.Item, 1);
                var order = new Page("order:neighbor.1", Subject.Journal, "Nearby", "", State.Today,
                    History.Incomplete, Action: "Collect", Needs: [second]);
                peer = HarvestRoute.Choose(order, [second], [other], state, false, false, t => Permit(t, state, order.Id))
                    ?? throw new InvalidOperationException("Missing egg harvest peer in " + spot.Map);
            }
            if (!Pair(visit, state, peer)) throw new InvalidOperationException(page.Id + " unpaired harvest for " + spot.Item);
        }
    }
}
