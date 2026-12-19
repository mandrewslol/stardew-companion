using StardewValley;
using StardewValley.Locations;
using Goals = StardewCompanion.WorldGoals;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private IEnumerable<int> WorldGoals()
    {
        Try("community upgrades", CommunityWork);
        Try("challenge shrines", ChallengeShrines);
        yield return 0;
        Try("forest requests", ForestRequests);
        yield return 0;
        Try("island projects", IslandProjects);
        yield return 0;
        Try("field office", FieldOffice);
    }

    private void CommunityWork()
    {
        var host = Game1.MasterPlayer;
        bool house = host.mailReceived.Contains("pamHouseUpgrade");
        bool routes = host.mailReceived.Contains("communityUpgradeShortcuts");
        bool eligible = host.mailReceived.Contains("ccIsComplete") || host.mailReceived.Contains(CommunityProgress.Membership)
            || host.hasCompletedCommunityCenter();
        int? timer = locations.OfType<Town>().FirstOrDefault(l => l.Name == "Town")?.daysUntilCommunityUpgrade.Value;
        bool busy = p.daysUntilHouseUpgrade.Value >= 0 || Game1.IsThereABuildingUnderConstruction("Robin");
        void Project(bool second, bool done)
        {
            int cost = second ? 300000 : 500000, amount = second ? 0 : 950;
            var wood = second ? null : ForTask("388", amount);
            string gate = done ? "" : Goals.RobinGate(Game1.IsMasterGame, host.HouseUpgradeLevel, eligible, busy,
                timer, !second || house, funds, cost, stock.Count("388"), amount);
            string check = done || gate != "" ? "" : JournalFestival || time >= 1700 || RecipientMap("Robin") != "ScienceHouse"
                ? "Robin is not confirmed at the shop." : "Check that Robin is serving the counter.";
            string[] steps = { $"Bring {cost:N0}g" + (second ? "." : " and 950 Wood."),
                "Visit Robin at the mountain shop.", "Choose Community Upgrade.", "Allow three work days." };
            Add(second ? "town:paths" : "town:house", Subject.Secrets, second ? "Town shortcuts" : "Build Pam a house",
                (done ? "Completed." : gate != "" ? gate : "Requirements met. Check Robin's counter.") +
                "\n\nThe host must fully upgrade the farmhouse and restore the Community Center or join Joja." +
                (second ? " Build Pam's house first." : "") + "\n\n" + string.Join("\n", steps) +
                (done ? "" : $"\nAvailable • {Balance}." + (second ? "" : "\n" + Need("388", amount))),
                done ? State.Reference : gate != "" ? State.Blocked : State.Check, done ? History.Complete : History.Incomplete,
                "ScienceHouse", true, second ? new[] { "town:house", "person:Robin" } : new[] { "home", "person:Robin", "item:(O)388" },
                action: done ? "" : second ? "Commission town shortcuts" : "Commission Pam's house",
                hint: "Robin • Community Upgrade", steps: steps, needs: done || wood == null ? null : new[] { wood },
                locked: gate, uncertain: check, pack: "Base", catalogue: true);
        }
        Project(false, house);
        Project(true, routes);
    }

    private void ChallengeShrines()
    {
        // The toggles are repeatable choices. Never turn reversing a preference into a goal.
        void Shrine(bool cavern, bool unlocked, bool enabled, bool changing)
        {
            string where = cavern ? "Skull Cavern entrance" : "floor 120 of the Mines";
            string path = cavern ? "Finish Skull Cavern Invasion." : "Reach floor 120 while the dangerous Mines are active.";
            string status = unlocked ? "Access recorded." : path;
            string setting = enabled ? "on" : "off";
            Add(cavern ? "shrine:skull" : "shrine:mine", Subject.Unlocks, cavern ? "Skull Cavern shrine" : "Shrine of Challenge",
                $"{status}\nShrine setting • {setting}." + (changing ? " A change is queued overnight." : "") +
                $"\n\nUse the shrine at the {where} to change difficulty overnight. A special order can override the setting or block changes.",
                hidden: true, history: unlocked ? History.Complete : History.Incomplete, guideOnly: true,
                links: new[] { cavern ? "unlock:skull" : "unlock:mines", "unlock:boat" }, pack: "Base", catalogue: true);
        }
        Shrine(false, p.hasOrWillReceiveMail("reachedBottomOfHardMines"), p.team.mineShrineActivated.Value, p.team.toggleMineShrineOvernight.Value);
        Shrine(true, p.team.completedSpecialOrders.Contains("QiChallenge10"), p.team.skullShrineActivated.Value, p.team.toggleSkullShrineOvernight.Value);
    }

    private void FieldOffice()
    {
        var office = locations.OfType<IslandFieldOffice>().FirstOrDefault();
        var north = locations.OfType<IslandNorth>().FirstOrDefault();
        if (office == null || office.piecesDonated.Count < Goals.Fossils.Length) return;
        bool rescued = north?.caveOpened.Value == true;
        bool visited = JournalVisited("IslandFieldOffice");
        bool accessible = rescued && visited;
        bool here = Game1.currentLocation is IslandFieldOffice;
        bool canVisit = GroupStops.FieldOfficeVisit(Game1.currentLocation?.Name ?? "", visited, JournalVisited("IslandNorth"),
            Game1.MasterPlayer.mailReceived.Contains("Island_UpgradeBridge"), rescued);
        State visit = here ? State.Now : canVisit ? State.Today : State.Check;
        bool flowers = office.plantsRestoredLeft.Value, stars = office.plantsRestoredRight.Value;
        int count = office.piecesDonated.Count(x => x);
        var links = new List<string> { "island:Bridge" };
        void Update(string id, string details, bool satisfied, string action, string block, Requirement[]? needs = null)
        {
            string key = "walnut:" + id;
            links.Add(key);
            int i = Pages.FindIndex(page => page.Id == key);
            if (i < 0) return;
            var old = Pages[i];
            bool offer = !satisfied && old.History == History.Incomplete;
            if (!accessible) block = "Free the professor at the dig site and visit his tent.";
            var related = (old.Links ?? Array.Empty<string>()).Append("office:finale")
                .Concat(needs?.SelectMany(n => ItemLinks(n.Id)) ?? Enumerable.Empty<string>());
            Pages[i] = old with
            {
                Body = details + "\n\n" + old.Body, Links = related.ToArray(),
                Action = offer ? action : "", Needs = offer ? needs : null,
                Steps = new[] { details, old.Steps?.FirstOrDefault() ?? "Visit the Field Office." },
                GuideOnly = !offer, Locked = offer ? block : "",
                Uncertain = offer && block == "" && !canVisit ? "Confirm access to the Field Office today." : "",
                State = !offer ? State.Reference : block != "" ? State.Blocked : visit
            };
        }
        string survey = office.hasFailedSurveyToday.Value ? "Survey closed until tomorrow." : "";
        Update("IslandLeftPlantRestored", flowers ? "Survey complete." : "Answer 22 at the survey desk.", flowers,
            "Answer the flower survey", survey);
        Update("IslandRightPlantRestored", stars ? "Survey complete." : "Answer 18 at the survey desk.", stars,
            "Answer the starfish survey", flowers ? survey : "Finish the flower survey first.");
        foreach (var (key, first, size) in Goals.Exhibits)
        {
            var missing = Goals.Missing(first, size, i => office.piecesDonated[i]);
            var needs = missing.GroupBy(x => x).Select(group => ForTask(group.Key, group.Count())).ToArray();
            var ready = needs.OrderByDescending(n => n.Bag > 0).FirstOrDefault(n => n.Bag + n.Stored > 0);
            bool done = missing.Length == 0;
            string details = done ? "All pieces donated." : "Still needed\n" +
                string.Join("\n", needs.Select(n => Need(n.Id, n.Quantity)));
            Update(key, details, done, ready == null ? "Find a missing fossil" : "Donate " + ready.Label,
                ready == null && !done ? "No missing fossil found in observed stock." : "",
                ready == null ? needs : new[] { ForTask(ready.Id, 1) });
        }
        bool complete = p.hasOrWillReceiveMail("fieldOfficeFinale");
        bool readyForVisit = accessible && count == 11 && flowers && stars && !complete;
        Add("office:finale", Subject.Secrets, "Field Office research",
            $"Donations • {count}/11. Surveys • {(flowers ? 1 : 0) + (stars ? 1 : 0)}/2. Rewards waiting • {office.uncollectedRewards.Count}.\n" +
            "Repair the dig site bridge. Free the professor from the blocked cave, then visit his tent. Complete both surveys and all four exhibits. Speak to him again for the finale.",
            readyForVisit ? visit : State.Reference, complete ? History.Complete : History.Incomplete,
            "IslandFieldOffice", true, links.ToArray(), action: readyForVisit ? "Visit the professor" : "",
            hint: "Island Field Office", guideOnly: !readyForVisit,
            uncertain: readyForVisit && !canVisit ? "Confirm a return trip to the island." : "",
            pack: "Base", catalogue: true);
    }

    private void IslandProjects()
    {
        var host = Game1.MasterPlayer;
        int balance = Game1.netWorldState.Value.GoldenWalnuts;
        foreach (var project in Goals.Projects)
        {
            var map = locations.OfType<IslandLocation>().FirstOrDefault(l => l.Name == project.Map);
            var perch = map?.parrotUpgradePerches.FirstOrDefault(x => x.upgradeName.Value == project.Key);
            int cost = perch?.requiredNuts.Value ?? project.Cost;
            string at = perch == null ? "" : $" [{perch.tilePosition.Value.X}, {perch.tilePosition.Value.Y}]";
            int state = perch == null ? -1 : (int)perch.currentState.Value;
            bool done = state == 3 || host.hasOrWillReceiveMail(project.Mail);
            var links = new List<string> { "perfection:walnuts", "unlock:boat" };
            var prerequisites = (perch?.requiredMail.Value ?? project.Prerequisite).Split(',',
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet();
            if (project.Map == "IslandWest") prerequisites.Add("Island_Turtle");
            var missing = new List<string>();
            foreach (string flag in prerequisites)
            {
                var prior = Goals.Projects.FirstOrDefault(x => x.Mail == flag);
                if (prior != null) links.Add("island:" + prior.Key);
                if (!host.hasOrWillReceiveMail(flag))
                    missing.Add(prior?.Name ?? (flag == "reachedCaldera" ? "Reach the volcano summit" : "Unconfirmed story condition"));
            }
            string block = done ? "" : state is 1 or 2 ? "Work already underway." :
                missing.Count > 0 ? "First • " + string.Join(", ", missing) + "." :
                balance < cost ? $"Find {cost - balance} more golden walnut(s)." :
                !JournalVisited(project.Map) ? "No visit to this area recorded." : "";
            string check = done || block != "" ? "" : perch == null ? "Perch not currently observed." :
                Game1.currentLocation is not IslandLocation ? "Confirm a return trip to the island." : "";
            string[] steps = { project.Directions, $"Visit the perch{at}.", $"Pay {cost} golden walnut(s)." };
            Add("island:" + project.Key, Subject.Secrets, project.Name,
                (done ? "Upgrade recorded." : $"Cost • {cost} walnuts. Available • {balance}.\n" + block) +
                "\n\n" + string.Join("\n", steps), done ? State.Reference : block != "" ? State.Blocked : check != "" ? State.Check : State.Today,
                done ? History.Complete : History.Incomplete, project.Map, true, links.ToArray(), action: done ? "" : project.Name,
                hint: $"{cost} walnuts • {EventPlace(project.Map)}", steps: steps, uncertain: check, locked: block,
                pack: "Base", catalogue: true);
        }
    }
}
