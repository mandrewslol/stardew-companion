using StardewValley;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private static string StorySceneTitle(string id, StorySource? source) => source == null ?
        "Seen event • " + id : (source.Person != "" ? Place(source.Person) : "Event " + id) +
        " • " + EventPlace(source.Map);
    private static string StoryLocation(StorySource scene) =>
        "Known location • " + EventPlace(scene.Map) + (scene.Person == "" ? "" : "\nRelationship • " + Place(scene.Person));

    private IEnumerable<int> StoryCatalogue()
    {
        bool sve = Mod("FlashShifter.StardewValleyExpandedCP"), rsv = Mod("Rafseazz.RSVCP"),
            age = Mod("supert.adventureguildexpanded");
        bool Installed(string pack) => pack switch { "SVE" => sve, "RSV" => rsv, "AGE" => age, _ => true };
        var present = new Dictionary<string, int>(1024, StringComparer.Ordinal);
        string? ceremonyTask = null;
        string? wizard = null;
        for (int n = 0; n < Pages.Count; n++)
        {
            var page = Pages[n];
            if (page.Subject is Subject.Journal or Subject.Secrets or Subject.Events)
                present[page.Id] = n;
            else if (page is { Id: TownCeremony.CenterTask or TownCeremony.JojaTask, Subject: Subject.Bundles,
                Active: true, GuideOnly: false, Place: "Town", History: History.Incomplete })
                ceremonyTask = page.Id;
            else if (page is { Subject: Subject.Bundles, History: History.Incomplete })
                wizard ??= KiwiStory.WizardStep(communityBranch, page.Id);
        }
        void Ceremony(int index)
        {
            var page = Pages[index];
            Pages[index] = TownCeremony.Guide(page, communityBranch, Game1.IsMasterGame,
                p.eventsSeen.Contains(TownCeremony.Center), p.eventsSeen.Contains(TownCeremony.Joja),
                ceremonyTask == (page.Id == "event:" + TownCeremony.Center ? TownCeremony.CenterTask : TownCeremony.JojaTask));
        }
        if (present.TryGetValue("event:" + TownCeremony.Center, out int center)) Ceremony(center);
        if (present.TryGetValue("event:" + TownCeremony.Joja, out int joja)) Ceremony(joja);

        bool missedScroll = confirmedKiwi.Contains("112") && CommunityProgress.MissedScroll(communityBranch,
            Has("seenJunimoNote") || Has("canReadJunimoText"),
            p.hasOrWillReceiveMail("wizardJunimoNote") || p.mailbox.Contains("wizardJunimoNote") ||
            p.mailForTomorrow.Contains("wizardJunimoNote%&NL&%"), present.ContainsKey("quest:1"),
            p.eventsSeen.Contains("112"));
        if (missedScroll && present.TryGetValue("event:112", out int scroll) &&
            Pages[scroll] is { History: not History.Complete, State: State.Blocked or State.Check or State.Reference } reading)
            Pages[scroll] = reading with { OptionalGoal = true, RequiresEvent = null, Body = KiwiStory.Scroll + "\n\n" + reading.Body };
        if (rsv)
        {
            // An accepted journal visit owns this entrance while active.
            string reopen = present.ContainsKey("quest:72860002") ? "quest:72860002" :
                present.ContainsKey("quest:72860005") ? "quest:72860005" : "event:" + NinjaHouse.Reopen;
            foreach (string id in KiwiStory.Personal)
                if (present.TryGetValue("event:" + id, out int index))
                {
                    Pages[index] = KiwiStory.Guide(Pages[index], id, kiwiScan, confirmedKiwi.Contains,
                        p.eventsSeen.Contains, missedScroll, wizard, reopen);
                    if (id == KiwiStory.Intro && confirmedKiwi.Contains(id)) kiwiIntroduction = Pages[index];
                }
        }

        // Patch conditions and unloaded locations can hide a valid route.
        // Never evaluate scripts, load maps or infer availability from this index.
        int count = 0;
        foreach (var (id, scene) in StorySources.Events)
        {
            if (!Installed(scene.Pack) || present.ContainsKey("event:" + id)) continue;
            // The SVE Gunther patch removes this exact base key. A live
            // replacement or an earlier seen marker above still wins.
            if (sve && id == "66") continue;
            // Some scripts never have an active entry key. Keep the same
            // concealed reference even when the patch isn't loaded today.
            if (scene.Script)
            {
                if (ScriptEvents.Reference(id, p.eventsSeen.Contains(id)) is { } reference)
                {
                    Pages.Add(reference);
                    if (++count % 20 == 0) yield return 0;
                }
                continue;
            }
            var links = new List<string>();
            var name = EventName(id, sve, rsv, age).Name;
            string detail = "No current entry route. This scene may require earlier progress, another choice, a location or a pack setting." +
                "\n\n" + StoryLocation(scene);
            if (StoryRules.StartHint(id) is { } hint) detail += "\n\n" + hint;
            if (sve && ExpandedFollowUp.Visits.TryGetValue(id, out var followUp) && ExpandedRoutesInstalled())
            {
                detail += "\n\n" + followUp.Guide;
                links.AddRange(followUp.Links);
            }
            string fishing = sve && id is ExpandedFish.Farm or ExpandedFish.Town && ExpandedRoutesInstalled()
                ? id == ExpandedFish.Farm ? ExpandedFish.FarmHint :
                    ExpandedFish.TownHint(communityBranch, ExpandedFish.HasIntroduction(p.eventsSeen.Contains)) : "";
            if (fishing.Length != 0) detail += "\n\n" + fishing;
            if (id == "908070") links.Add("sve:grove");
            if (scene.Person != "") links.Add("person:" + scene.Person);
            if (scene.After != "")
            {
                if (!links.Contains("event:" + scene.After)) links.Add("event:" + scene.After);
                detail += "\n" + StorySources.EarlierLabel(id) + " • " + SceneReference(scene.After);
            }
            if (scene.Optional) detail += "\nThis is a conditional path. Some alternatives exclude one another.";
            detail += "\n\nThe current map data does not confirm a visit. This entry is excluded from missing totals.\nEvent ID • " + id;
            Add("event:" + id, Subject.Events, name ?? StorySceneTitle(id, scene), detail,
                hidden: true, links: links.ToArray(), source: scene.Pack, guideOnly: true, pack: scene.Pack,
                catalogue: true, hint: fishing, goalSteps: fishing.Length > 0 &&
                    id == ExpandedFish.Town ? ExpandedFish.Earlier(p.eventsSeen.Contains) : null);
            if (id is TownCeremony.Center or TownCeremony.Joja) Ceremony(Pages.Count - 1);
            if (FirstYear.OffDay(id, day, unreadableClaire || Partial) && ExpandedRoutesInstalled())
                Pages[^1] = FirstYear.Guide(Pages[^1], id, Game1.year, season, day, time, JojaClose(),
                    p.eventsSeen.Contains, who => p.friendshipData.TryGetValue(who, out var friend) ? friend.Points : null, dormant: true);
            if (++count % 20 == 0) yield return 0;
        }
        yield return 0;

        // An unavailable optional asset must not abort unrelated history or
        // the special-order catalogue. Report partial data through Scanner.
        Dictionary<string, string> quests;
        try { quests = Strings("Quests") ?? throw new InvalidOperationException("Missing quest definitions."); }
        catch (Exception ex) { Error("quest definitions", ex); quests = new(StringComparer.Ordinal); }
        var previous = new Dictionary<string, List<(string Id, bool Host)>>(StringComparer.Ordinal);
        var mail = new Dictionary<string, string>(StringComparer.Ordinal);
        Try("quest mail", () =>
        {
            foreach (var (key, value) in DataLoader.Mail(Game1.content))
                if (StoryCache.ValidId(key) && StoryRules.QuestMail(value) is { } quest && quests.ContainsKey(quest))
                    mail.TryAdd(quest, key);
        });
        foreach (var (key, raw) in quests)
        {
            if (!StoryCache.ValidId(key)) continue;
            foreach (var (id, host) in StoryRules.Next(storyCache.Quest(raw).ElementAtOrDefault(5)))
            {
                if (!quests.ContainsKey(id) || id == key) continue;
                if (!previous.TryGetValue(id, out var list)) previous[id] = list = new();
                if (list.Count < 128 && !list.Contains((key, host))) list.Add((key, host));
            }
        }
        yield return 0;

        var completed = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (topic, _) in p.activeDialogueEvents.Pairs)
            if (StoryRules.CompletionId(topic) is { } id) completed.Add(id);
        foreach (var (topic, _) in p.previousActiveDialogueEvents.Pairs)
            if (StoryRules.CompletionId(topic) is { } id) completed.Add(id);
        foreach (var q in p.questLog.ToArray())
            if (q != null && q.completed.Value && q.id.Value is { Length: > 0 } id && id is not ("-1" or "0")) completed.Add(id);

        string NameOfQuest(string id) => Clean(storyCache.Quest(quests.GetValueOrDefault(id)).ElementAtOrDefault(1)) is
            { Length: > 0 } title and not "..." ? title : "Quest " + id;
        bool meadowlands = Game1.whichFarm == 7 && Game1.whichModFarm?.Id == "MeadowlandsFarm";
        bool stumpFixed = Game1.worldStateIDs.Contains("forestStumpFixed");
        bool ridge = rsv && ShrineInstalled();
        bool hostVillage = ridge && Game1.IsMasterGame;
        bool guild = age && helper.ModRegistry.Get("supert.adventureguildexpanded")?.Manifest.Version.ToString() == "2.3.2";
        bool expanded = sve && ExpandedStoryInstalled();

        // A live journal handoff owns its scene. The catalogue index alone
        // cannot confirm a map entry, so only follow pages from the live scan.
        string[]? SceneStep(string scene)
        {
            if (p.eventsSeen.Contains(scene)) return null;
            string? journal = null;
            bool Active(string id)
            {
                string key = "quest:" + id;
                if (!present.TryGetValue(key, out int n) || Pages[n].History != History.Incomplete) return false;
                journal = key;
                return true;
            }
            if (JournalRoutes.Duplicates(scene, Active) && journal != null) return new[] { journal };
            string key = "event:" + scene;
            return present.ContainsKey(key) ? new[] { key } : null;
        }

        string[]? QuestStep(string id, string pack)
        {
            // Mail and branching scenes can be alternate starts. They are
            // useful guide links, but don't commit a route to one of them.
            if (id is "1" or "26" or "92800071" or "92800072" or "92800082" or "8280020" ||
                mail.ContainsKey(id) || pack == "Other" || pack == "AGE" && !guild || pack == "RSV" && !hostVillage)
                return null;
            string? start = StoryRules.QuestStart(id);
            if (!previous.TryGetValue(id, out var parents)) return start == null ? null : SceneStep(start);
            if (start != null) return null;
            string? before = null;
            foreach (var prior in parents)
            {
                if (StoryRules.FarmRoute(prior.Id, meadowlands) != null || StoryRules.BranchQuest(prior.Id, Has) != null)
                    continue;
                if (before != null || prior.Host && !Game1.IsMasterGame || StoryRules.QuestPack(prior.Id) != pack ||
                    StoryRules.DailyQuest(prior.Id) || StoryRules.ChoiceQuest(prior.Id) || StoryRules.DormantQuest(prior.Id) ||
                    completed.Contains(prior.Id)) return null;
                before = "quest:" + prior.Id;
            }
            return before == null ? null : new[] { before };
        }

        // A bare completion topic cannot identify the species or the current
        // offer. Keep the generated fishing request separate from story IDs.
        if (ridge && !quests.ContainsKey(RidgeDaily.Carmen))
        {
            completed.Remove(RidgeDaily.Carmen);
            if (!p.questLog.Any(q => q != null && !q.destroy.Value && q.id.Value == RidgeDaily.Carmen))
                Add(RidgeDaily.FishingGuide, Subject.Journal, "Rotating request • Fishing for Carmen",
                    RidgeDaily.TownBoard + " Carmen can request a seasonal catch. Check the species and quantity on " +
                    "the board, then catch fresh fish and report to her within seven days. Today's offer is unconfirmed.",
                    hidden: true, links: new[] { "person:Carmen" }, source: "RSV", guideOnly: true, pack: "RSV");
        }
        foreach (string id in quests.Keys.Union(completed, StringComparer.Ordinal))
        {
            if (!StoryCache.ValidId(id)) continue;
            Try("quest catalogue", () =>
            {
                string pack = StoryRules.QuestPack(id);
                string key = "quest:" + id;
                bool daily = StoryRules.DailyQuest(id);
                bool choice = StoryRules.ChoiceQuest(id);
                var guildPath = guild && pack == "AGE" ? StoryRules.GuildGoal(id, Has) : default;
                string? milestone = StoryRules.Milestone(id, Has, p.eventsSeen.Contains, stumpFixed);
                bool done = completed.Contains(id) || milestone != null;
                if (id == "1" && !done && missedScroll)
                {
                    Add(key, Subject.Journal, NameOfQuest(id), KiwiStory.Scroll, hidden: true, source: pack, pack: pack,
                        guideOnly: true, catalogue: true, optionalGoal: true);
                    return;
                }
                if (id == "26" && !done && communityBranch == CommunityBranch.Joja)
                {
                    const string retired = "The farm joined Joja. The tablet investigation no longer applies.";
                    if (present.TryGetValue(key, out int current))
                    {
                        Page live = Pages[current];
                        if (live.History != History.Complete)
                            Pages[current] = new(key, Subject.Journal, live.Title, retired, Hidden: true,
                                Source: pack, Pack: pack, GuideOnly: true, Catalogue: true) { OptionalGoal = true };
                    }
                    else Add(key, Subject.Journal, NameOfQuest(id), retired, hidden: true, source: pack, pack: pack,
                        guideOnly: true, catalogue: true, optionalGoal: true);
                    return;
                }
                var links = new List<string>();
                if (StoryRules.QuestStart(id) is { } first) links.Add("event:" + first);
                if (StoryRules.QuestEnd(id) is { } last) links.Add("event:" + last);
                if (StoryRules.AlternateEnd(id) is { } alt) links.Add("event:" + alt);
                if (id == "92800082") links.Add("event:9280012");
                if (previous.TryGetValue(id, out var earlier)) links.AddRange(earlier.Select(x => "quest:" + x.Id));
                string[] parts = storyCache.Quest(quests.GetValueOrDefault(id));
                foreach (var (next, _) in StoryRules.Next(parts.ElementAtOrDefault(5)))
                    if (quests.ContainsKey(next)) links.Add("quest:" + next);
                if (id is "130" or "928000111" or "72860003" or "29" or "31" or "27")
                {
                    links.Add("story-help:" + id);
                    StorySolution(id, done);
                }
                if (present.TryGetValue(key, out int index))
                {
                    // JournalVisits and the secret trail own live actions. Preserve
                    // their access and timing gates, including true alternatives.
                    Page live = Pages[index];
                    Pages[index] = live with
                    {
                        OptionalGoal = live.OptionalGoal || guildPath.Optional,
                        Source = pack, Pack = pack, Catalogue = !daily && !choice &&
                            !(id == "72860005" && present.ContainsKey("quest:72860002")),
                        GoalSteps = live.History != History.Incomplete ? live.GoalSteps : id switch
                        {
                            "130" when live.Links?.Contains(IslandTrade.Key) == true => new[] { IslandTrade.Key },
                            "72860003" when live.Links?.Contains(RidgeShrine.Guide) == true => new[] { RidgeShrine.Guide },
                            _ => live.GoalSteps
                        },
                        Links = (live.Links ?? Array.Empty<string>()).Concat(links).Distinct().ToArray(),
                        Body = (live.History == History.Complete ? "Completed journal step." :
                            live.Subject == Subject.Secrets ? "Current clue." : "Active in your journal.") + "\n\n" + live.Body
                    };
                    return;
                }
                string? handoff = !done ? StoryRules.Handoff(id, p.eventsSeen.Contains) : null;
                bool passed = done || handoff != null;
                string title = NameOfQuest(id);
                if (choice) title = "Necklace handoff • " + (id == "128" ? "Route 1" : "Route 2");
                if (id is "2" or "3" or "4" or "5") title += " • Clue " + id;
                if (daily) title = "Rotating request • " + title;
                var text = new List<string>();
                if (milestone != null) text.Add("Completed milestone. " + milestone);
                else if (done) text.Add("Completed. The save retains a quest completion record.");
                else if (handoff != null)
                {
                    text.Add("Story handoff recorded. Both the introduction and the scene that closes this step are marked seen.");
                    links.Add("event:" + handoff);
                }
                else if (StoryRules.DormantQuest(id)) text.Add("Reference definition. No current independent quest start was verified.");
                else if (guildPath.ReferenceOnly) text.Add("Optional • " + guildPath.Note);
                else if ((StoryRules.BranchQuest(id, Has) ?? StoryRules.FarmRoute(id, meadowlands)) is { } branch)
                    text.Add("Alternate path • " + branch);
                else text.Add("Not in your journal. Earlier completion is unverified. Some quests leave no permanent record.");
                if (guildPath.Optional && !guildPath.ReferenceOnly) text.Add("Optional • " + guildPath.Note);
                if (parts.Length == 0) text.Add("The original quest definition is no longer loaded.");
                else if (Clean(parts.ElementAtOrDefault(3)) is { Length: > 0 } goal && goal is not ("-1" or "null" or "..."))
                    text.Add("Goal • " + goal);

                var steps = new List<string>();
                if (daily && ridge)
                {
                    steps.Add(RidgeDaily.Directions(id, p.eventsSeen.Contains(RidgeDaily.NinjaScene)));
                    if (RidgeDaily.Ninja(id)) links.Add("event:" + RidgeDaily.NinjaScene);
                }
                else if (id == "1" && communityBranch != CommunityBranch.Open)
                {
                    if (!passed) steps.Add("Check the status of your own Wizard invitation.");
                }
                else if (StoryRules.QuestHint(id) is { } hint) steps.Add(hint);
                if (id is "2" or "3" or "4" or "5")
                    links.Add(id == "2" ? "secret:tunnel" : "quest:" + (int.Parse(id) - 1));
                if (choice) links.Add("secret:necklace");
                if (id is "72860002" or "72860005")
                    links.Add(journalOrders.GetValueOrDefault("RSV.UntimedSpecialOrder.DaiaQuest", "order-guide:RSV.UntimedSpecialOrder.DaiaQuest"));
                if (previous.TryGetValue(id, out var parents))
                    foreach (var prior in parents)
                    {
                        steps.Add("Complete " + NameOfQuest(prior.Id) + (prior.Host ? " as the farm host." : "."));
                        links.Add("quest:" + prior.Id);
                    }
                if (mail.TryGetValue(id, out string? letter))
                    steps.Add("Mailbox • " + StoryRules.MailLabel(letter) + (Has(letter) ? " (received)." : "."));
                if (StoryRules.QuestStart(id) is { } start)
                {
                    steps.Add((pack == "RSV" ? "Host scene • " : "Starting scene • ") + SceneReference(start));
                    links.Add("event:" + start);
                    if (id == "92800082")
                    {
                        steps.Add("Alternate scene • " + SceneReference("9280012"));
                        links.Add("event:9280012");
                    }
                }
                if (steps.Count > 0 && !guildPath.ReferenceOnly) text.Add("How to start\n" + string.Join("\n", steps));
                else if (parts.Length > 0)
                    text.Add("The starting trigger is unconfirmed. " + Clean(parts.ElementAtOrDefault(2)));
                string? end = StoryRules.QuestEnd(id);
                if (end != null && end != handoff)
                {
                    text.Add("Related scene • " + SceneReference(end));
                    if (StoryRules.AlternateEnd(id) is { } other) text.Add("Alternative scene • " + SceneReference(other));
                }
                if (daily) text.Add(ridge ? RidgeDaily.HistoryNote(id) : "Rotating request. Excluded from story totals.");
                text.Add("Quest ID • " + id);
                bool catalogue = !daily && (passed || guildPath.Optional || !choice && !StoryRules.DormantQuest(id) &&
                    StoryRules.FarmRoute(id, meadowlands) == null && StoryRules.BranchQuest(id, Has) == null);
                Add(key, choice || id is "2" or "3" or "4" or "5" ? Subject.Secrets : Subject.Journal,
                    title, string.Join("\n\n", text), history: passed ? History.Complete : History.Unknown,
                    hidden: true, links: links.Distinct().ToArray(), source: pack, guideOnly: true, pack: pack,
                    catalogue: catalogue, goalSteps: catalogue && !guildPath.ReferenceOnly && !passed && parts.Length > 0
                        ? QuestStep(id, pack) : null, optionalGoal: guildPath.Optional);
            });
            if (++count % 12 == 0) yield return 0;
        }

        yield return 0;
        var hooks = new StoryOrders(expanded, ridge, communityBranch, scene => Utility.HasAnyPlayerSeenEvent(scene),
            Game1.MasterPlayer.eventsSeen.Contains, Game1.MasterPlayer.mailReceived.Contains);
        var team = p.team.specialOrders.ToArray().Where(CurrentTeamOrder).Select(order => order.questKey.Value)
            .ToHashSet(StringComparer.Ordinal);
        foreach (var (key, data) in DataLoader.SpecialOrders(Game1.content))
        {
            if (data == null || !StoryCache.ValidId(key) || data.RequiredTags?.Length > StoryCache.MaxKey ||
                data.OrderType?.Length > 512 || data.Requester?.Length > 512) continue;
            Try("special order catalogue", () =>
            {
                string type = data.OrderType ?? "";
                if (key == Townhouse.Order && expanded) townhouseTerms = TownhouseTerms(data);
                if (type == MonsterCrops.Type && FarmOrder.ByKey.TryGetValue(key, out var farm))
                {
                    if (!journalOrders.ContainsKey(key) && FarmDefinition(farm, data) &&
                        farm.Branch(Game1.MasterPlayer.eventsSeen.Contains))
                        FarmReference("order-guide:" + key, farm, true, team.Contains(key),
                            p.team.completedSpecialOrders.Contains(key));
                    return;
                }
                string pack = StoryRules.OrderPack(key, type);
                var links = new List<string>();
                bool optional = StoryRules.OptionalOrder(key, type, data.RequiredTags, data.Repeatable);
                // An unrecognized pack has uncertain rules. Only a known
                // branch or a repeatable definition proves an optional goal.
                bool extra = data.Repeatable || optional && pack != "Other";
                if (journalOrders.TryGetValue(key, out var current) && present.TryGetValue(current, out int index))
                {
                    StoryOrderStart(key, type, data.RequiredTags, data.Condition, links);
                    var live = Pages[index];
                    // Future route descriptions are hidden. A public active page
                    // only links to a scene if the filtered guide contains it.
                    Pages[index] = live with
                    {
                        OptionalGoal = live.OptionalGoal || extra,
                        Links = (live.Links ?? Array.Empty<string>()).Concat(links).Distinct().ToArray()
                    };
                    return;
                }
                bool active = team.Contains(key);
                bool recorded = active || journalOrders.ContainsKey(key) || p.team.completedSpecialOrders.Contains(key);
                string? title = OrderText(data.Name);
                if (string.IsNullOrWhiteSpace(title) || title.Contains('{') || title.Contains('['))
                    title = (string.IsNullOrWhiteSpace(data.Requester) ? "" : Place(data.Requester) + " • ") + Place(key);
                bool standard = string.IsNullOrWhiteSpace(data.Condition) && StoryRules.OrderTags(key) == (data.RequiredTags ?? "");
                string? closed = standard ? hooks.Closed(key, type, data.Repeatable, recorded) : null;
                // A posting can outlive the event that blocks future rolls,
                // even when this scanner couldn't verify the board visit.
                if (closed == null && hooks.BoardClosed(key, data.Requester, data.OrderType, data.RequiredTags,
                    data.Condition, data.SpecialRule, data.Repeatable, recorded) &&
                    !p.team.availableSpecialOrders.Any(o => o != null && o.questKey.Value == key && !o.readyForRemoval.Value))
                    closed = StoryOrders.Past;
                if (closed != null)
                {
                    Pages.Add(new Page("order-guide:" + key, Subject.Journal, "Order • " + Clean(title), closed,
                        State.Blocked, History.Unknown, Hidden: true, Source: pack, Pack: pack, Locked: closed,
                        GuideOnly: true, Catalogue: true) { Excluded = true, OptionalGoal = true });
                    return;
                }
                string info = StoryOrderStart(key, type, data.RequiredTags, data.Condition, links);
                string state = active ? "Active for the team. Your participation is not confirmed." :
                    "Not in your journal or on a verified board. No team completion record was found.";
                if (data.Repeatable) state += "\nRepeatable. No repeat is required.";
                if (optional && !data.Repeatable) state += "\nConditional path. This entry is excluded from missing totals.";
                string duration = !Orders.Timed(key, Mod("FlashShifter.SVECode"), Mod("Rafseazz.RidgesideVillage")) ?
                    "Untimed" : "Duration • " + data.Duration;
                string requester = "";
                if (!string.IsNullOrWhiteSpace(data.Requester))
                {
                    requester = "\nRequested by " + Place(data.Requester) + ".";
                    links.Add("person:" + data.Requester);
                }
                string goal = "";
                if (key == RidgePond.Order && LinkedDefinition(data))
                {
                    links.AddRange(LinkedPages());
                    goal = "\n\nDonate one of each fish at the Ninja House box. You can bring stored fish and make several trips." +
                        "\n\n" + string.Join("\n", Enumerable.Range(0, LinkedFish.Count).Select(i => "• " + Name(LinkedFish.Item(i))));
                }
                else if (!string.IsNullOrWhiteSpace(data.Text))
                {
                    string? description = OrderText(data.Text);
                    if (!string.IsNullOrWhiteSpace(description) && !description.Contains('{') && !description.Contains('['))
                        goal = "\n\n" + description;
                    else goal = "\n\nThe exact request depends on the posted version.";
                }
                bool catalogue = !StoryRules.DormantOrder(key, type, data.RequiredTags);
                Add("order-guide:" + key, Subject.Journal, "Order • " + title,
                    state + requester + goal + "\n\n" + info + "\n" + duration + "\n\nOrder ID • " + key,
                    history: optional || !string.IsNullOrWhiteSpace(data.Condition) ? History.Unknown : History.Incomplete,
                    hidden: true, links: links.Distinct().ToArray(), source: pack, guideOnly: true, pack: pack,
                    catalogue: catalogue, goalSteps: catalogue && standard && !recorded && !data.Repeatable &&
                        hooks.Start(key, type, Game1.IsMasterGame) is { } start
                        ? SceneStep(start) : null, optionalGoal: extra);
            });
            if (++count % 10 == 0) yield return 0;
        }
    }

    private string SceneReference(string id)
    {
        string place = StorySources.Events.TryGetValue(id, out var scene) && !scene.Script ? EventPlace(scene.Map) + " • " : "";
        return place + id + (p.eventsSeen.Contains(id) ? " (seen)" : " (unconfirmed)");
    }

    private string StoryOrderStart(string key, string type, string? tags, string? condition, List<string> links)
    {
        var steps = new List<string>();
        void Scene(string id, string label)
        {
            links.Add("event:" + id);
            steps.Add(label + " • " + SceneReference(id));
        }
        if (key==MarlonSupplies.Order && type=="")
        {
            steps.Add(MarlonSupplies.Unlock);
            Scene(MarlonSupplies.Scene,"Board prerequisite");
            steps.Add(MarlonSupplies.Donate);
            Scene(MarlonSupplies.End,"Follow-up after completion");
        }
        if (StoryRules.OrderStart(key) is { } start)
            Scene(start, key.StartsWith("RSV.", StringComparison.Ordinal) ? "Farm host's starting scene" : "Starting scene");
        else switch (type)
        {
            case "":
                steps.Add("Check the town special orders board outside the mayor's manor from Fall 2 of year 1. Offers rotate.");
                break;
            case "Qi":
                steps.Add("Check the board in Qi's Walnut Room on Ginger Island after finding enough golden walnuts.");
                break;
            case "RSVTownSO":
                steps.Add("Check the Ridgeside Village special orders board.");
                Scene("75160207", "Board introduction");
                break;
            case "RSVNinjaSO":
                steps.Add("Check the Ninja House special orders board.");
                Scene("75160264", "Board introduction");
                break;
            case "DesertFestivalMarlon":
                steps.Add("Check Marlon's requests at the Desert Festival.");
                break;
            default:
                steps.Add("No standard board assignment has been confirmed. Check your quest journal for this order.");
                break;
        }
        var conditions = (tags ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        string? finish = StoryRules.OrderEnd(key);
        if (key == Vineyard.Order && type == MonsterCrops.Type && ExpandedRoutesInstalled() &&
            tags == StoryRules.OrderTags(key) && string.IsNullOrWhiteSpace(condition))
        {
            steps.Add("The host decides whether to pursue this purchase. Agreeing to the offer enables a quiet Town visit before JojaMart. Check your quest journal for the order.");
            if (communityBranch == CommunityBranch.Joja && Game1.MasterPlayer.mailReceived.Contains(Vineyard.Consent))
            {
                Scene(Vineyard.Town, "Town visit after agreeing");
                steps.Add("Only pursue the deed once this request is in your journal. Check with the team for an existing copy first.");
            }
        }
        if (key == MonsterCrops.Key && type == MonsterCrops.Type && ExpandedRoutesInstalled())
        {
            links.Add("event:" + ExpandedFollowUp.Wand);
            steps.Add("After the deliveries, enter the farmhouse. Then step onto the farm with a free backpack slot for Lance's reward.");
        }
        if (finish != null) Scene(finish, conditions.Contains("!event_" + finish)
            ? "Follow-up scene (must be unseen for this offer)" : "Follow-up scene");
        foreach (string tag in conditions)
        {
            if (tag.StartsWith("event_", StringComparison.Ordinal)) Scene(tag[6..], "Earlier scene");
            else if (tag.StartsWith("!event_", StringComparison.Ordinal))
            {
                if (tag[7..] != finish) Scene(tag[7..], "Before scene");
            }
            else if (tag.StartsWith("season_", StringComparison.Ordinal)) steps.Add("Season • " + tag[7..] + ".");
            else if (tag.StartsWith("!season_", StringComparison.Ordinal)) steps.Add("Unavailable in " + tag[8..] + ".");
            else if (tag.StartsWith("knows_", StringComparison.Ordinal)) steps.Add("Meet " + tag[6..] + " first.");
            else if (tag.StartsWith("!dropbox_", StringComparison.Ordinal)) steps.Add("The collection box must be free.");
            else if (tag.StartsWith("mail_", StringComparison.Ordinal))
                steps.Add("Mail milestone • " + tag[5..] + (Has(tag[5..]) ? " (received)." : " (unconfirmed)."));
            else if (tag == "island") steps.Add("Reach Ginger Island first.");
            else if (tag == "NOT_IMPLEMENTED") return "The game marks this definition as unavailable.";
            else steps.Add("An additional board condition needs confirmation.");
        }
        if (!string.IsNullOrWhiteSpace(condition)) steps.Add("A custom condition needs confirmation.");
        return string.Join("\n", steps.Distinct());
    }
}
