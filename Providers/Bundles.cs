using StardewValley;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private CommunityBranch communityBranch = CommunityBranch.Check;
    private MovieGoal movieGoal = new(CommunityBranch.Check, false, false, false, false, false, false);
    private readonly Dictionary<string, History> communityRepairs = new(StringComparer.Ordinal);
    internal (int Id, bool[] Slots)? StoreDonations { get; private set; }

    private void CommunityTask(CommunityStep step, bool festival)
    {
        if (step == CommunityStep.None) return;
        var state = CommunityProgress.Timing(step, Game1.IsMasterGame, p.stats.DaysPlayed, time, LocalWeather("Town").Rain, festival);
        var (action, place, hint, directions, link) = step switch
        {
            CommunityStep.Introduction => ("Meet Lewis in town", "Town", "Bus Stop • 8 am to 1 pm",
                "From day 5 onward, the host can start the introduction on a dry, nonfestival day.\nWalk east from the Bus Stop into town between 8 am and 1 pm.", "event:611439"),
            CommunityStep.Tablet => ("Inspect the golden tablet", "CommunityCenter", "Crafts Room",
                "Enter the Community Center north of town.\nGo to the lower-left room and inspect the glowing scroll on the floor.", "quest:26"),
            CommunityStep.Store => ("Inspect the store tablet", "AbandonedJojaMart", "Abandoned store",
                "Enter the abandoned store.\nInspect the glowing scroll to get a letter from the Wizard.", ""),
            CommunityStep.MailTomorrow => ("Check tomorrow's mail", "Farm", "Farm mailbox",
                "The Wizard's letter is queued for tomorrow.\nOpen your mailbox after sleeping.", "quest:1"),
            CommunityStep.Mailbox => ("Read the Wizard's letter", "Farm", "Farm mailbox",
                "Check your farm mailbox for the Wizard's letter.\nRead it to unlock the tower visit.", "quest:1"),
            CommunityStep.Wizard => ("Visit the Wizard", "WizardHouse", "Forest • before 11 pm",
                "Enter the tower in western Cindersap Forest between 6 am and 11 pm.\nMeet the Wizard to learn how to read the scrolls.", "quest:1"),
            CommunityStep.Celebration => ("Attend the town celebration", "Town", "Dry day",
                "The host should enter town on a dry, nonfestival day for the Community Center celebration.", "event:191393"),
            _ => ("Attend the Joja ceremony", "Town", "Dry day",
                "The host should enter town on a dry, nonfestival day for the Joja ceremony.", "event:502261")
        };
        bool waiting = step == CommunityStep.MailTomorrow;
        // The introductory sequence follows the player through the Wizard visit.
        // Later milestones must not resurrect an old, already fulfilled selection.
        string key = communityBranch != CommunityBranch.Open &&
            step is CommunityStep.Wizard or CommunityStep.MailTomorrow or CommunityStep.Mailbox
            ? CommunityProgress.PersonalWizard : step is CommunityStep.Celebration or CommunityStep.JojaCelebration or CommunityStep.Store
            ? "community:" + step : "community:next";
        bool available = state is State.Now or State.Today;
        if (available)
        {
            Trip visit = step switch
            {
                CommunityStep.Introduction => CommunityProgress.Introduction,
                CommunityStep.Celebration or CommunityStep.JojaCelebration =>
                    new("Town", Minutes: 20, Choice: "event:Town", Note: RouteFacts.Scene),
                CommunityStep.Wizard => CommunityProgress.Wizard,
                _ => new(place)
            };
            if (visit.Entry) JournalHint(key, step == CommunityStep.Wizard ? "112" : link[6..], visit);
            else RouteHint(key, visit);
        }
        Add(key, Subject.Bundles, action, directions, state, History.Incomplete, place,
            links: link == "" ? null : new[] { link }, action: action, hint: hint, days: waiting ? 1 : null,
            steps: directions.Split('\n'), guideOnly: state == State.Blocked, unlocks: available);
    }

    private IEnumerable<int> Bundles()
    {
        var world = Game1.netWorldState.Value;
        var host = Game1.MasterPlayer;
        bool Queued(Farmer farmer, string flag) => farmer.mailForTomorrow.Contains(flag) ||
            farmer.mailForTomorrow.Contains(flag + "%&NL&%");
        var farmers = Game1.getAllFarmers().ToArray();
        bool Member(Farmer farmer) => farmer.mailReceived.Contains(CommunityProgress.Membership);
        bool ceremony = Utility.HasAnyPlayerSeenEvent("191393");
        communityBranch = CommunityProgress.Branch(Member(host), farmers.Any(Member),
            farmers.Any(f => Queued(f, CommunityProgress.Membership)), ceremony, host.eventsSeen.Contains("502261"));
        bool member = communityBranch == CommunityBranch.Joja;
        bool joining = communityBranch is CommunityBranch.Joining or CommunityBranch.Check;
        var projects = new[]
        {
            ("ccVault", "Bus repair", 40000, "unlock:bus"), ("ccBoilerRoom", "Minecarts", 15000, "unlock:minecarts"),
            ("ccCraftsRoom", "Bridge repair", 25000, ""), ("ccPantry", "Greenhouse repairs", 35000, "unlock:greenhouse"),
            ("ccFishTank", "Panning", 20000, "")
        };
        bool movieOrder = member && farmers.Any(f => Queued(f, Townhouse.Theater) || Queued(f, Cinema.Built));
        bool busy = movieOrder;
        foreach (var (flag, _, _, _) in projects)
        {
            string purchase = "joja" + flag[2..];
            bool ordered = member && farmers.Any(f => Queued(f, purchase));
            busy |= ordered;
            // Joja can remember payment before (or without) a matching
            // repair. This blocks another purchase without granting access.
            communityRepairs[flag] = CommunityProgress.Repair(host.mailReceived.Contains(flag),
                ordered || farmers.Any(f => f.hasOrWillReceiveMail(flag) || Queued(f, flag) ||
                    member && f.mailReceived.Contains(purchase)));
        }
        bool roomsDone = host.hasCompletedCommunityCenter();
        bool restored = ceremony || roomsDone;
        bool funded = farmers.Any(f => ProjectRecord(f, Cinema.Built) || ProjectRecord(f, Townhouse.Theater));
        bool theater = CommunityProgress.TheaterClosesStore(ceremony, ProjectRecord(host, Cinema.Built), funded);
        bool storeOpen = ceremony && HostProjectReady("abandonedJojaMartAccessible");
        bool waitingForHost = ceremony && !storeOpen && !host.eventsSeen.Contains(TownCeremony.Center);
        bool festival = JournalFestival;
        bool readable = p.hasOrWillReceiveMail("canReadJunimoText");
        bool projectsDone = member && Utility.hasFinishedJojaRoute();
        movieGoal = new(communityBranch, ceremony, storeOpen, projectsDone, host.eventsSeen.Contains("502261"),
            p.eventsSeen.Contains("502261"), funded, waitingForHost);
        bool Quest(string id) => p.questLog.Any(q => q != null && q.id.Value == id && !q.destroy.Value && !q.completed.Value);
        var step = CommunityProgress.Next(member, joining, projectsDone, restored, ceremony, storeOpen, theater,
            host.mailReceived.Contains, host.eventsSeen.Contains, flag => flag == "canReadJunimoText" ? readable : Has(flag),
            flag => Queued(p, flag), flag => p.mailbox.Contains(flag), Quest);
        // Another farmer's broadcast history can change shared content.
        // The host's own entry still checks the six completed rooms.
        if (ceremony && roomsDone && communityBranch == CommunityBranch.Open &&
            Game1.IsMasterGame && !host.eventsSeen.Contains(TownCeremony.Center) && step != CommunityStep.Celebration)
            CommunityTask(CommunityStep.Celebration, festival);
        CommunityTask(step, festival);
        if (step != CommunityStep.None) yield return ScanScope.ReadyRows;
        if (joining || member)
        {
            const string letter = "wizardJunimoNote";
            var personal = CommunityProgress.Invitation(Has("seenJunimoNote"), readable, p.eventsSeen.Contains("112"),
                p.mailForTomorrow.Contains(letter), p.mailbox.Contains(letter), Has(letter),
                p.questLog.Any(q => q is StardewValley.Quests.GoSomewhereQuest visit && visit.id.Value == "1" &&
                    visit.whereToGo.Value == "WizardHouse" && !visit.destroy.Value && !visit.completed.Value),
                JournalVisited("WizardHouse"));
            if (personal != CommunityStep.None)
            {
                CommunityTask(personal, festival);
                yield return ScanScope.ReadyRows;
            }
        }
        if (joining) yield break;
        if (member)
        {
            // JojaMart refuses every project until the current order clears.
            int close = Mod("FlashShifter.StardewValleyExpandedCP") ? JojaClose() : 2200;
            int walk = RouteTravel.Approach(RouteFacts.Origin(Game1.currentLocation?.Name ?? ""),
                CommunityProgress.Order(0), ReadTravelAccess());
            foreach (var (flag, name, price, link) in projects)
            {
                var repair = communityRepairs[flag];
                var status = Conditions.Project(price, funds, repair == History.Complete, repair == History.Unknown);
                bool available = status.state == State.Today && !projectsDone && !host.eventsSeen.Contains("502261") &&
                    !p.eventsSeen.Contains("502261") && CommunityProgress.CanOrder(Member(p), busy, funds, price, time, festival, walk, close);
                if (available) RouteHint("project:" + flag, CommunityProgress.Order(price, close));
                string advice = repair == History.Unknown ? "A repair is pending or farm records differ. Check with the host." :
                    status.state != State.Today ? status.detail : available ?
                    "Speak to Morris at JojaMart and choose the project on the development form." :
                    busy ? "A project is already processing. Check again tomorrow." : "Confirm access to the development form.";
                Add("project:" + flag, Subject.Bundles, name, $"Joja development project • {price:N0}g base cost.\n" +
                    $"Balance • {Balance}.\n\n" + advice, !available && status.state == State.Today ? State.Blocked : status.state,
                    status.history, "JojaMart",
                    links: link == "" ? null : new[] { link },
                    action: name, hint: $"JojaMart / {price:N0}g", steps: new[] { advice, $"Base cost {price:N0}g." },
                    guideOnly: !available, unlocks: available);
                yield return 0;
            }
            // Expanded replaces the desk action until this farmer has seen
            // the Town scene. The following farm announcement isn't required.
            bool? deskOpen = !Mod("FlashShifter.StardewValleyExpandedCP") ? true :
                ExpandedRoutesInstalled() ? p.eventsSeen.Contains(CommunityProgress.DeskScene) : null;
            if (CommunityProgress.Theater(p.eventsSeen.Contains("502261"), HostProjectReady(Cinema.Built),
                funded, funds, deskOpen) is { } cinema)
            {
                bool available = cinema.state == State.Today &&
                    CommunityProgress.CanOrder(Member(p), busy, funds, 500000, time, festival, walk, close);
                if (available) RouteHint("project:theater", CommunityProgress.Order(500000, close));
                string detail = available ? $"Talk to Morris at JojaMart. Base price 500,000g. Balance • {Balance}." :
                    cinema.state == State.Today ? "Wait until the development counter is available." : cinema.detail;
                string[]? prerequisite = deskOpen == false && cinema.history == History.Incomplete
                    ? new[] { "event:" + CommunityProgress.DeskScene } : null;
                Add("project:theater", Subject.Bundles, "Movie theater", detail,
                    !available && cinema.state == State.Today ? State.Blocked : cinema.state, cinema.history,
                    available ? "JojaMart" : "", action: available ? "Fund the movie theater" : "",
                    hint: available ? "JojaMart / 500,000g" : "", guideOnly: !available, unlocks: available,
                    links: prerequisite, goalSteps: prerequisite,
                    locked: !available && prerequisite == null && cinema.history == History.Incomplete ? detail : "");
            }
            yield break;
        }
        // BundleData initializes empty game state. Only inspect an existing net dictionary.
        var existing = helper.Reflection.GetField<StardewValley.Network.NetStringDictionary<string, Netcode.NetString>>(
            world, "netBundleData").GetValue();
        if (existing == null || existing.Length == 0) { SkippedRecords = true; yield break; }
        // Match the community center's room check separately from the donation slot count.
        int finished = world.Bundles.Pairs.Count(pair => pair.Value.Length > 0 && pair.Value.All(v => v));
        foreach (var (key, value) in existing.Pairs.ToArray())
        {
            var parts = key.Split('/');
            if (parts.Length != 2 || !int.TryParse(parts[1], out int n)) continue;
            bool extra = parts[0] == "Abandoned Joja Mart";
            Try("bundles", () =>
            {
                var fields = value.Split('/');
                var tokens = fields[2].Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (tokens.Length % 3 != 0 || tokens.Length == 0) throw new FormatException();
                bool known = world.Bundles.TryGetValue(n, out var flags);
                flags ??= Array.Empty<bool>();
                known &= flags.Length >= tokens.Length / 3;
                var (need, done) = Conditions.BundleProgress(tokens.Length / 3, fields.ElementAtOrDefault(4), flags);
                known &= need <= tokens.Length / 3;
                bool complete = known && done >= need;
                if (known && extra && !complete) StoreDonations = (n, flags.ToArray());
                int? threshold = Conditions.BundleGate(parts[0]);
                bool door = extra || host.mailReceived.Contains("ccDoorUnlock") || Game1.currentLocation?.Name == "CommunityCenter";
                bool accessible = door && CommunityProgress.CanDonate(known, readable, extra, restored, storeOpen, theater, threshold, finished);
                // Room keys come from this farm's bundle data. Remixes can change
                // names and slot numbers. The threshold counts finished bundles,
                // so any open bundle can advance it until the room is available.
                string[]? goalSteps = null;
                if (known && !complete && !accessible && !theater)
                {
                    if (extra && waitingForHost && roomsDone && Game1.IsMasterGame)
                        goalSteps = new[] { "community:Celebration" };
                    else if (extra && step is CommunityStep.Celebration or CommunityStep.Store)
                        goalSteps = new[] { "community:" + step };
                    else if (!readable && (extra && storeOpen || !extra && !restored && threshold != null) &&
                        step is CommunityStep.Introduction or CommunityStep.Tablet or CommunityStep.MailTomorrow or
                            CommunityStep.Mailbox or CommunityStep.Wizard)
                        goalSteps = new[] { "community:next" };
                    else if (!extra && !restored && readable && door && threshold > finished)
                        goalSteps = new[] { "community:open" };
                }
                var links = new List<string>();
                var needs = new List<Requirement>();
                var steps = new List<string>();
                int ready = 0, payments = 0, price = 0;
                string body = parts[0] + (known ? $" • {Math.Min(done, need)}/{need} donated." : " • progress unknown.");
                if (!complete)
                {
                    if (!accessible)
                        body += extra && ceremony && !storeOpen && !theater ? "\n" + (waitingForHost ? MovieGoal.Ceremony : MovieGoal.Weather) :
                            !readable ? "\nLearn to read the scrolls before donating." :
                            threshold > finished ? $"\nFinish {threshold - finished} more bundles to open this room." :
                            "\nConfirm room access before gathering supplies.";
                    body += known ? $"\nChoose {Math.Max(0, need - done)} of the following." : "\nCheck remaining donations in the room.";
                    for (int i = 0; i < tokens.Length; i += 3)
                    {
                        if (flags.ElementAtOrDefault(i / 3)) continue;
                        string id = tokens[i];
                        int quantity = int.Parse(tokens[i + 1]), quality = int.Parse(tokens[i + 2]);
                        if (id == "-1")
                        {
                            int cost = Math.Max(quantity, quality);
                            payments++;
                            price = cost;
                            if (funds >= cost) ready++;
                            body += $"\n\nPay {cost:N0}g. Balance • {Balance}.";
                            steps.Add($"Pay {cost:N0}g. Balance • {Balance}.");
                        }
                        else
                        {
                            var option = ForTask(id, quantity, quality);
                            if (option.Missing == 0) ready++;
                            // Only exact objects have a comparable value. Never invoke a live selling method.
                            if (option.Id.StartsWith("(O)", StringComparison.Ordinal) &&
                                Game1.objectData.TryGetValue(option.Id[3..], out var data) && data != null)
                            {
                                int unit = FreshOrder.Value(data.Price, quality, 1f);
                                if (unit > 0) option = option with { UnitValue = unit };
                            }
                            needs.Add(option);
                            body += "\n\n" + Need(id, quantity, quality);
                            links.AddRange(ItemLinks(id));
                        }
                    }
                    body += $"\n\n{ready} options covered by observed stock or funds.";
                    steps.Insert(0, extra ? "Visit the abandoned store." : "Visit the " + parts[0] + " in the Community Center.");
                    if (needs.Count > 0) steps.Add($"Donate {Math.Max(0, need - done)} more options to the {fields[0]} bundle.");
                }
                else steps.Add("Donations complete. Check for any unclaimed reward.");
                if (accessible && !complete && ready > 0 &&
                    (payments == 0 && needs.Count > 0 || payments == 1 && price > 0 && needs.Count == 0))
                    RouteHint("bundle:" + n, new(extra ? "AbandonedJojaMart" : "CommunityCenter",
                        Minutes: 10, Cost: price, Note: payments == 0 ? "Donate the selected items." : "Pay at the bundle plaque."));
                Add("bundle:" + n, Subject.Bundles, fields[0] + " bundle", body,
                    !known ? State.Check : complete ? State.Reference : threshold > finished ? State.Blocked :
                        !accessible ? State.Check : ready > 0 ? State.Today : !stock.Complete || funds == null ? State.Check : State.Blocked,
                    !known ? History.Unknown : complete ? History.Complete : History.Incomplete,
                    extra ? "AbandonedJojaMart" : "CommunityCenter",
                    !accessible && !complete, links.ToArray(), source: "Saved bundles",
                    action: (complete ? "Completed " : ready > 0 ? "Donate to " : "Prepare ") + fields[0],
                    hint: $"{parts[0]} / {done} of {need}", steps: steps.ToArray(), needs: needs.ToArray(),
                    options: Math.Max(0, need - done), guideOnly: !accessible || complete || (needs.Count == 0 && ready == 0),
                    current: known ? Math.Min(done, need) : null, target: known ? need : null,
                    goalSteps: goalSteps, bundleRoom: known && (extra || threshold != null) ? parts[0].Replace(" ", "") : null);
            });
            yield return 0;
        }
    }
}
