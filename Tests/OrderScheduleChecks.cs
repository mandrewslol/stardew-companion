namespace StardewCompanion;

internal static class OrderScheduleChecks
{
    // Each time below is in minutes after 8:00. All jobs use the same
    // room. The optional chest holds every copy of the first product.
    private readonly record struct Job(int Open, int Close, int Minutes, bool NeedsChest);
    private static int Clock(int minute) => 800 + minute / 60 * 100 + minute % 60;

    private static int Earliest(List<Job> jobs)
    {
        int finish = int.MaxValue;
        void Visit(int remaining, int now, bool hasStock)
        {
            if (remaining == 0) { finish = Math.Min(finish, now); return; }
            if (!hasStock) Visit(remaining, now + 10, true);
            for (int i = 0; i < jobs.Count; i++)
            {
                if ((remaining & (1 << i)) == 0) continue;
                var job = jobs[i];
                if (job.NeedsChest && !hasStock) continue;
                int end = Math.Max(now, job.Open) + job.Minutes;
                if (end <= job.Close) Visit(remaining ^ (1 << i), end, hasStock);
            }
        }
        Visit((1 << jobs.Count) - 1, 0, !jobs.Any(j => j.NeedsChest));
        return finish;
    }

    public static void Run(Action<bool, string> check)
    {
        for (int lines = 2; lines <= 4; lines++)
        for (int errands = 1; errands <= 2; errands++)
        for (int spare = 0; spare < 4; spare++)
        foreach (bool due in new[] { false, true })
        foreach (bool chest in new[] { false, true })
        foreach (bool box in new[] { false, true })
        for (int hours = 0; hours < 3; hours++)
        {
            string sample = $"{lines} lines, {errands} deliveries, spare {spare}, due {due}, chest {chest}, box {box}, hours {hours}";
            var stock = new Stock();
            Requirement Product(int i)
            {
                string id = "(O)Example.Supply" + i, name = "Supply " + i;
                bool stored = chest && i == 0;
                stock.Add(new(id, 1 + ((spare >> i) & 1), 0, -4, name,
                    stored ? "Town" : "", stored ? "Crate" : "Bag", !stored));
                return Acquisition.FromStock(stock, id, name, 1);
            }
            var goods = Enumerable.Range(0, lines).Select(Product).ToArray();
            var state = new TravelState("Town", 800, 7, stock, 0);
            // In the box, the first counter requires two different products.
            // A partial counter cannot earn progress or get a separate slot.
            int Deadline(bool early) => hours == 2 && early ? 120 : 600;
            var parts = goods.Select((g, i) => new OrderHandIn("Town", box ? "" : "Pip",
                box ? "South" : "", Clock(Deadline(i < 2)), box ? "Use South" : "",
                box && i == 0 ? [g, Product(lines)] : [g])).ToArray();
            var order = new Page("order:Example.31", Subject.Journal, "Restock", "All counters", State.Today,
                History.Incomplete, Action: "Restock", Days: due ? 0 : null, Current: 0, Target: lines,
                Needs: parts.SelectMany(p => p.Needs).ToArray());
            var solo = OrderVisits.Choose(order, parts, state, t => t);
            check(solo?.Trip?.Minutes == lines * 10 && solo.Needs!.Length == order.Needs!.Length,
                $"all counters fit the standalone visit for {sample}");

            Job Delivery(int i) => new(hours == 1 ? 70 - 20 * i : 0, hours == 2 ? 120 : 600,
                hours == 2 ? 40 : 10, chest && i == 0);
            Job HandIn(int mask, int count) => new(0, Deadline((mask & 3) != 0),
                count * 10, chest && (mask & 1) != 0);
            var deliveries = Enumerable.Range(0, errands).Select(i =>
            {
                var job = Delivery(i);
                return new Page("quest:Delivery" + i, Subject.Journal, "Deliver", "", State.Today,
                    History.Incomplete, Action: "Deliver", Days: 0, Needs: [goods[i]],
                    Trip: new("Town", Clock(job.Open), Clock(job.Close), job.Minutes));
            }).ToArray();

            // Enumerate every subset of whole counters and outside errands.
            // A multi-line order contributes only one task and one deadline.
            var best = (Due: 0, Counters: 0, Tasks: 0, NegativeFinish: int.MinValue);
            var jobs = new List<Job>(3);
            for (int mask = 0; mask < 1 << lines; mask++)
            for (int saved = 0; saved < 1 << errands; saved++)
            {
                if ((mask & saved & ~spare) != 0) continue;
                jobs.Clear();
                for (int i = 0; i < errands; i++)
                    if ((saved & (1 << i)) != 0) jobs.Add(Delivery(i));
                int count = System.Numerics.BitOperations.PopCount((uint)mask);
                int actions = jobs.Count + count, deadlines = jobs.Count + (due && count > 0 ? 1 : 0);
                if (count > 0) jobs.Add(HandIn(mask, count));
                int finish = Earliest(jobs);
                if (finish == int.MaxValue) continue;
                var score = (deadlines, actions, jobs.Count, -Clock(finish));
                if (score.CompareTo(best) > 0) best = score;
            }

            var path = RoutePlanner.Search(state, [solo!, .. deliveries])?.Path;
            check(path != null, $"at least one possible delivery for {sample}");
            if (path == null) continue;
            check(path.Order.Select(p => p.Id).Distinct().Count() == path.Order.Length &&
                path.Order.All(p => p.Id == order.Id || deliveries.Contains(p)), $"one row per task for {sample}");
            var visit = path.Order.SingleOrDefault(p => p.Id == order.Id);
            int taken = 0, delivered = 0;
            for (int i = 0; i < lines; i++)
                if (visit?.Needs?.Contains(goods[i]) == true) taken |= 1 << i;
            for (int i = 0; i < errands; i++)
                if (path.Order.Contains(deliveries[i])) delivered |= 1 << i;
            int counters = System.Numerics.BitOperations.PopCount((uint)taken);
            if (visit != null)
            {
                var requested = parts.Where((_, i) => (taken & (1 << i)) != 0).SelectMany(p => p.Needs);
                check(counters > 0 && visit.Needs!.OrderBy(n => n.Id).SequenceEqual(requested.OrderBy(n => n.Id)) &&
                    visit.Trip?.Minutes == counters * 10 && visit.Trip.Close == Clock(HandIn(taken, counters).Close),
                    $"reserve indivisible counters with the right duration and deadline for {sample}");
            }
            int drops = path.Order.Length - (visit == null ? 0 : 1);
            var actual = (drops + (visit != null && due ? 1 : 0), drops + counters, path.Order.Length, -path.Finish);
            check((taken & delivered & ~spare) == 0 && actual == best,
                $"no double spend and exhaustive optimum for {sample}, got {actual}, expected {best}");
            bool collect = chest && ((taken | delivered) & 1) != 0;
            check(collect ? path.Pickups is ["Town"] && path.PickupBefore is [>= 0] :
                path.Pickups.Length == 0, $"only required pickups for {sample}");
            int elapsed = 0;
            for (int i = 0; i < path.Order.Length; i++)
            {
                var row = path.Order[i];
                var job = row.Id == order.Id ? HandIn(taken, counters) : Delivery(Array.IndexOf(deliveries, row));
                if (collect && path.PickupBefore[0] == i) elapsed += 10;
                int start = Math.Max(elapsed, job.Open);
                elapsed = start + job.Minutes;
                check((!job.NeedsChest || collect && path.PickupBefore[0] <= i) &&
                    path.Arrival[i] == Clock(start) && elapsed <= job.Close,
                    $"items collected and appointment on time at stop {i} for {sample}");
            }
            check(Clock(elapsed) == path.Finish, $"independent finish for the actual itinerary for {sample}");
        }
    }
}
