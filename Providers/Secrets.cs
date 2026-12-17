using StardewValley;
using StardewValley.Quests;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private IEnumerable<int> Secrets()
    {
        Try("secret trail", QiTrail);
        yield return 0;
        Try("passage trail", ReadInkTrail);
        yield return 0;
        if (p.eventsSeen.Contains(TownVisit.Winter) && !Has("HasMagnifyingGlass") &&
            !p.questLog.Any(q => q != null && q.id.Value == "31" && !q.destroy.Value))
            Try("winter clue", () => ReadWinterMystery("Winter mystery", "Find the shadowy figure.",
                "The encounter is recorded. You can still check the hiding place.", recovery: true));
        Try("secret notes", NoteRewards);
        yield return 0;
        Try("note collections", NoteCollections);
        yield return 0;
        Try("lost item", LostSecrets);
        yield return 0;
        Try("hidden trades", HiddenTrades);
    }

    private bool HoeFound => toolLevels.Keys.Any(k => k.EndsWith("Hoe", StringComparison.Ordinal));
    private void NoteCollections()
    {
        foreach (bool island in new[] { false, true })
        {
            bool access = island ? JournalVisited("IslandSouth") : Has("HasMagnifyingGlass");
            if (SecretRules.NoteSearch(island, access, stock.Bag(island ? "842" : "79"), Pages) is { } page)
                Pages.Add(page);
        }
        foreach (var dig in SecretRules.Digs)
        {
            bool done = p.hasOrWillReceiveMail(dig.Flag);
            if (!done && !SecretRules.CanDig(dig, HoeFound, p.secretNotesSeen.Contains,
                JournalVisited, p.hasOrWillReceiveMail)) continue;
            string zone = dig.Map == "IslandWest" ? "western" : "northern";
            int number = dig.Note - 1000;
            SecretPage("secret:dig:" + number, $"Journal Scrap {number} • buried treasure",
                $"Dig at the Scrap {number} clue", dig.Map, new[] {
                    $"Bring a hoe to the {zone} part of Ginger Island.",
                    $"Use the hoe at tile [{dig.X}, {dig.Y}] and collect the treasure."
                }, done, new[] { "note:" + dig.Note }, hint: $"Ginger Island / {zone} area");
        }
    }

    private void SecretPage(string id, string title, string action, string place, string[] steps,
        bool done, string[] links, Requirement? need = null, int? days = null, string hint = "",
        bool ready = false, bool waiting = false, string extra = "", SeasonWindow? seasonal = null)
    {
        string body = (done ? "Completed.\n\n" : "") + string.Join("\n", steps);
        if (!done && need != null)
        {
            body += "\n\n" + Need(need.Id, need.Quantity);
            if (need.Bag < need.Quantity)
            {
                ready = false;
                action = need.Action;
            }
        }
        if (extra.Length > 0) body += "\n\n" + extra;
        State state = SecretRules.Availability(done, waiting, ready, days);
        Add(id, Subject.Secrets, title, body, state, done ? History.Complete : History.Incomplete,
            place, hidden: true, links: need == null ? links : links.Concat(ItemLinks(need.Id)).ToArray(),
            action: done ? "" : action, hint: hint.Length > 0 ? hint : EventPlace(place),
            steps: done ? null : steps, days: done ? null : days, seasonal: done ? null : seasonal,
            needs: done || need == null ? null : new[] { need },
            guideOnly: waiting || place == "Railroad" && p.stats.DaysPlayed < 31 && !p.locationsVisited.Contains(place) ||
                place == "Desert" && !Familiar(place) || id == "secret:necklace" && !hasRod ||
                id == "secret:pearl" && !days.HasValue);
    }

    private void QiTrail()
    {
        // This predicate only checks mailReceived, mailForTomorrow and mailbox.
        int position = SecretRules.QiPosition(p.hasOrWillReceiveMail);
        for (int i = 0; i < SecretRules.Qi.Length && i <= position; i++)
        {
            var step = SecretRules.Qi[i];
            var links = new List<string> { i == 0 ? "note:22" : SecretRules.Qi[i - 1].Id };
            string[] instructions = step.Steps;
            Requirement? need = SecretRules.Supply(step) is { } supply ? ForTask(supply.Id, supply.Quantity) : null;
            if (step.Id == "quest:3")
            {
                links.Add("item:(O)494");
                if (need?.Missing > 0 && position == i)
                {
                    string seed = stock.Count("494") > 0 ? "Beet Seeds • " + stock.Summary("494") :
                        "Check Sandy's Oasis for Beet Seeds.";
                    instructions = new[] { seed, "Grow in fall or use protected growing space." }.Concat(instructions).ToArray();
                }
            }
            if (step.Id == "quest:4") links.Add("unlock:bus");
            SecretPage(step.Id, $"The Mysterious Qi • {i + 1}/5 • {step.Action}", step.Action, step.Place,
                instructions, i < position, links.ToArray(), need);
        }
    }

    private void NoteRewards()
    {
        foreach (var hunt in SecretRules.Hunts)
        {
            bool done = SecretRules.Solved(hunt, Has);
            bool read = p.secretNotesSeen.Contains(hunt.Note);
            var links = new List<string> { "note:" + hunt.Note };
            if (hunt.Note == 18) links.Add("unlock:bus");
            int? days = hunt.Note == 21 && read ? SecretRules.BushWait(time) : null;
            SecretPage("secret:note:" + hunt.Note, $"Note {hunt.Note} • {hunt.Action}", read ? hunt.Action : "",
                hunt.Place, read || done ? hunt.Steps : hunt.Steps.Prepend($"Find and read Secret Note #{hunt.Note} first.").ToArray(),
                done, links.ToArray(), hunt.Note == 20 && read ? ForTask("446", 1) : null,
                days, hunt.Note == 21 ? "Town at 12:40 am" : "",
                waiting: !read || hunt.Note is 16 or 17 or 18 && !HoeFound,
                ready: read && hunt.Note == 21 && time == 2440 && Game1.currentLocation?.Name == "Town");
        }
        // Bush.shake checks day 28 and 1200. Its callback sets the marker
        // only when the player receives furniture 1733.
        SecretPage("secret:plush", "Junimo Plush • Playground", "Shake the playground bush", "Town",
            new[] { "On day 28 of any season, go above the playground.", "Shake the bush at (20, 8) at exactly noon." },
            Has("junimoPlush"), new[] { "note:13" }, days: SecretRules.PlushWait(day, time),
            hint: "Town at noon", ready: day == 28 && time == 1200 && Game1.currentLocation?.Name == "Town");

        // Beach-NightMarket map, LockedDoorWarp 1700 2430. MermaidHouse checks
        // a 68-second timer, tones 0,4,3,1,2 and gotPearl. Use the loaded dates.
        if (!DataLoader.PassiveFestivals(Game1.content).TryGetValue("NightMarket", out var festival)) return;
        bool standard = string.IsNullOrWhiteSpace(festival.Condition) && festival.StartDay is >= 1 and <= 28 &&
            festival.EndDay >= festival.StartDay && festival.EndDay <= 28 && festival.StartTime == 1700;
        int? wait = standard ? SecretRules.MarketWait(seasonNumber, day, time, (int)festival.Season,
            festival.StartDay, festival.EndDay) : null;
        string when = standard ? $"{festival.Season} {festival.StartDay}–{festival.EndDay}" : "Check the festival calendar";
        SecretPage("secret:pearl", "Mermaid show • Hidden pearl", "Play the mermaid's tune", "Beach",
            new[] { $"{when}. Visit the Night Market on the beach.",
                "Enter the mermaid boat from 5 pm, before 12:30 am.",
                "Wait for the show to finish.", "Count shells from the left. Play 1, 5, 4, 2, 3." },
            Has("gotPearl"), new[] { "note:15", "passive:NightMarket" }, days: wait, hint: "Night Market",
            ready: wait == 0 && time >= 1700 && Game1.currentLocation?.Name == "Beach");
    }

    private void LostSecrets()
    {
        // Railroad.getFish queues carolinesNecklace%&NL&% and adds quests
        // 128 and 129. That marker proves the catch only. Neither the recipient
        // nor a completed handoff can be reconstructed from its presence.
        var quests = p.questLog.OfType<SecretLostItemQuest>().Where(q => !q.destroy.Value && !q.completed.Value).ToArray();
        bool caught = p.hasOrWillReceiveMail("carolinesNecklace") ||
            quests.Any(q => q.id.Value is "128" or "129" && q.ItemId.Value == "(O)191");
        bool read = p.secretNotesSeen.Contains(25);
        string[] steps = { "Read Secret Note #25.", "Go to the railroad in spring, summer or fall.",
            "Fish in the water outside the spa." };
        SecretPage("secret:necklace", "Note 25 • Ornate Necklace", read ? "Fish up the lost necklace" : "",
            "Railroad", read ? steps.Skip(1).ToArray() : steps, caught, new[] { "note:25" }, waiting: !read,
            extra: caught ? "Catch recorded. Returning the necklace is a separate step." : "",
            seasonal: read && OrdinarySeasons("Railroad") ? SeasonWindow.FromMask(7, seasonNumber, day) : null);

        foreach (var q in quests)
        {
            string? who = q.npcName.Value, item = q.ItemId.Value, id = q.id.Value;
            if (string.IsNullOrEmpty(who) || string.IsNullOrEmpty(item) || string.IsNullOrEmpty(id)) continue;
            var peer = quests.FirstOrDefault(other => other.id.Value == q.exclusiveQuestId.Value);
            var links = new List<string> { "person:" + who };
            if (item == "(O)191") links.Add("secret:necklace");
            var directions = new List<string>();
            if (peer != null)
            {
                links.Add("quest:" + peer.id.Value);
                directions.Add($"Choose one recipient. Returning it to {who} closes the route to {peer.npcName.Value}.");
            }
            if (!q.itemFound.Value) directions.Add("The quest has not registered the pickup yet.");
            directions.Add($"Carry {Name(item)} and talk to {who}.");
            var need = ForTask(item, 1);
            SecretPage("quest:" + id, $"Return {need.Label} to {who}", $"Talk to {who}", "",
                directions.ToArray(), false, links.ToArray(), need, hint: $"{q.friendshipReward.Value} friendship points",
                waiting: !SecretRules.CanReturn(q.itemFound.Value, need.Bag),
                extra: $"Reward • {q.friendshipReward.Value} friendship points.");
        }
    }

    private void HiddenTrades()
    {
        // GameLocation.performAction (HMTGF) and doStarpoint (3/4) exchange
        // objects without a completion flag. Keep these repeatable references.
        foreach (var (item, prize, place, spot) in new[]
        {
            ("155", "(BC)155", "Town", "the box inside the fenced area north of the blacksmith"),
            ("307", "(BC)161", "Saloon", "the box in the back room of the Stardrop Saloon"),
            ("203", "(BC)162", "SamHouse", "the toy box in Vincent's room")
        })
        {
            var need = ForTask(item, 1);
            string[] steps = { "Leave a free slot in your bag.", $"Hold a {need.Label} and interact with {spot}." };
            bool review = need.Missing == 0 && stock.Count(prize) == 0 && !placedTrades.Contains(prize) &&
                (place == "Town" || JournalVisited(place)) && !JournalFestival;
            Add("secret:trade:" + prize, Subject.Secrets, "Secret statue • " + Name(prize),
                string.Join("\n", steps) + "\n\n" + Need(item, 1) + "\nRepeatable. No permanent completion record.",
                place: place, hidden: true, links: ItemLinks(item).Concat(ItemLinks(prize)).ToArray(),
                action: "Find " + Name(prize), hint: EventPlace(place), steps: steps, needs: new[] { need },
                guideOnly: !review, uncertain: review ? "Repeatable. Prior exchange and access unconfirmed." : "");
        }
    }
}
