namespace StardewCompanion;

// The same personal award is possible on either path. Build its next step
// from this scan's Community records, including the farm's actual bundle ID.
internal readonly record struct MovieGoal(CommunityBranch Branch, bool Center, bool StoreOpen,
    bool ProjectsDone, bool HostJojaScene, bool PersonalJojaScene, bool Funded, bool WaitingForHost = false)
{
    internal const string Ceremony = "The host needs to attend the Community Center celebration in Town.";
    internal const string Weather = "Watch for an overnight event before a rainy or stormy day. Check the store once the door opens.";
    internal Page Guide(Page page, IEnumerable<Page> pages, Cinema? visit, bool north)
    {
        if (!Cinema.Personal(page)) return page;
        Page Wait(string message, params string[] steps) => page with
        {
            GuideOnly = true, Action = "", Hint = message, Body = page.Body + "\n" + message,
            Links = steps.Length == 0 ? null : steps, GoalSteps = steps.Length == 0 ? null : steps
        };
        if (Branch is CommunityBranch.Joining or CommunityBranch.Check)
            return Wait("Wait for the farm's membership and town records to agree.");
        if (visit != null)
        {
            if (visit.Stop == null) return Wait(visit.Reason);
            string[] directions = visit.EntryDirections(north)
                .Append("Enter once with this farmer. Check your achievements after entering. No invitation is required.").ToArray();
            return page with
            {
                State = State.Today, Place = Cinema.Map, Action = "Enter the Movie Theater",
                Hint = visit.Stop == Cinema.Buy ? "Box office • 1,000g" : "Bring a Movie Ticket",
                Steps = directions, Body = page.Body + "\n" + string.Join("\n", directions),
                Needs = visit.Bring == null ? null : new[] { visit.Bring }, GuideOnly = false, Trip = visit.Stop
            };
        }
        if (Funded) return Wait("Construction is pending or the farm records differ. Check again after sleeping.");

        var records = pages.Where(p => p is { Subject: Subject.Bundles, Excluded: false, PriorCompletion: false }).ToArray();
        bool Available(string id) => records.Count(p => p.Id == id) == 1 &&
            records.Any(p => p.Id == id && !p.Hidden && p.History == History.Incomplete);
        if (Branch == CommunityBranch.Joja)
        {
            // JojaMart.checkAction checks the current shopper's 502261.
            // The host ceremony matters only on the way to that offer.
            if (PersonalJojaScene)
                return Available("project:theater")
                    ? Wait("Check the theater offer at JojaMart. The base price is 500,000g.", "project:theater")
                    : Wait("Check the theater offer with the host.");
            if (!ProjectsDone)
            {
                if (HostJojaScene) return Wait("Check the project records with the host.");
                var projects = records.Where(p => p.Id is "project:ccVault" or "project:ccPantry" or
                    "project:ccCraftsRoom" or "project:ccFishTank" or "project:ccBoilerRoom")
                    .Where(p => Available(p.Id)).Select(p => p.Id).ToArray();
                return projects.Length == 0 ? Wait("Check the pending repairs with the host.") :
                    Wait("Finish the remaining development projects. Previously restored rooms still count.", projects);
            }
            if (!HostJojaScene)
                return Available("community:JojaCelebration") ? Wait("The host needs to attend the Joja ceremony in Town.",
                    "community:JojaCelebration") : Wait("Check the town ceremony with the host.");
            return Wait("Ask a farmer with access to the theater offer to check the JojaMart counter.");
        }
        if (!Center || WaitingForHost)
            return Available("community:Celebration") ? Wait(Ceremony, "community:Celebration") :
                WaitingForHost ? Wait(Ceremony) : Wait("Either town path can open the theater. Finish the Community Center or the Joja development projects.");
        if (!StoreOpen) return Wait(Weather);
        if (Available("community:Store")) return Wait("Read the scroll in the abandoned store.", "community:Store");
        if (Available("community:next")) return Wait("Learn to read the scrolls through the Wizard's letter and visit.", "community:next");
        var stores = records.Where(p => p.BundleRoom == "AbandonedJojaMart" && p.Place == "AbandonedJojaMart" &&
            p.Id.StartsWith("bundle:", StringComparison.Ordinal)).Take(2).ToArray();
        if (stores.Length == 1 && stores[0].History == History.Complete)
            return Wait("Donations are complete. Check for construction after sleeping.");
        if (stores.Length == 1 && stores[0] is { Hidden: false, GuideOnly: false, Current: int count, Target: int need } bundle &&
            count >= 0 && count < need && Available(bundle.Id))
            return Wait("Check the remaining donations in the abandoned store.", bundle.Id);
        return Wait("Confirm the abandoned store's donation requirements before gathering supplies.");
    }
}
