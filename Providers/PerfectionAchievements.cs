using StardewValley;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    // Run after Perfection. An unavailable count must not erase a personal award.
    private IEnumerable<int> AchievementPages()
    {
        foreach (var (n, record) in Game1.achievements.ToArray())
        {
            if (string.IsNullOrEmpty(record)) { SkippedRecords = true; continue; }
            string[] f = record.Split('^');
            if (f.Length < 2) continue;
            bool done = p.achievements.Contains(n);
            bool hidden = !done && !TaskAccess.Achievement(f, p.achievements.Contains);
            if (n == 36 && !done)
            {
                // Only the ordinary concealed entry has verified prerequisites.
                var award = new Page(Cinema.Award, Subject.Achievements, Clean(f[0]), Clean(f[1]),
                    History: History.Incomplete, Hidden: hidden, GuideOnly: true);
                if (f.Length >= 4 && f[2] == "false" && f[3] == "-1")
                {
                    var visit = HostProjectReady(Cinema.Built) ? TheaterVisit() : null;
                    award = movieGoal.Guide(award, Pages, visit, HostProjectReady(Townhouse.Theater));
                }
                Pages.Add(award);
                continue;
            }
            AchievementDetails(n, f[0], f[1], done, hidden);
        }
        yield return 0;
    }

    private void AchievementDetails(int n, string title, string description, bool done, bool hidden)
    {
        // The achievement flag alone decides completion. Counts describe what could earn
        // it now and can regress later, e.g. after friendship loss or adding a pack.
        string pageId = "achievement:" + n;
        string text = description;
        int? current = null, target = null;
        bool pending = false;
        var links = new List<string>();
        void Tip(string details, params string[] related)
        {
            string id = "achievement-guide:" + n;
            links.Add(id);
            Add(id, Subject.Achievements, title + " • directions", details,
                hidden: true, links: related, guideOnly: true);
        }
        void Collection(string category, int number, string instructions, string recheck)
        {
            links.Add("perfection:" + category);
            if (personalCollections.TryGetValue(category, out var count) && count.Known)
            {
                current = count.Current;
                target = number == 0 ? count.Target : number;
                text += $"\nYour record • {current}/{target}.";
                pending = !done && PerfectionRules.AwardPending(pageId, current, target);
            }
            else text += "\nYour collection count is unconfirmed.";
            if (pending)
                text += "\nYou meet the target, but the award is still unconfirmed. Check Achievements in the game's Collections menu " + recheck;
            else if (!done)
                text += "\n" + instructions;
        }
        switch (n)
        {
            case >= 0 and <= 4:
                int goal = new[] { 15000, 50000, 250000, 1000000, 10000000 }[n];
                text += $"\nFarm earnings • {p.totalMoneyEarned:N0}g. {Math.Max(0L, goal - (long)p.totalMoneyEarned):N0}g remaining." +
                    "\nSell produce or ship goods. Spending money does not lower this record.";
                break;
            case 5 or 28:
                text += $"\nMuseum pieces • {Game1.netWorldState.Value.MuseumPieces.Length}. Bring Gunther artifacts and minerals that aren't already on display.";
                links.Add("drop:museumComplete");
                break;
            case 6 or 7 or 9 or 11 or 12 or 13:
                int hearts = n is 7 or 9 ? 10 : 5;
                int need = n switch { 9 => 8, 11 => 4, 12 => 10, 13 => 20, _ => 1 };
                int friends = p.friendshipData.Values.Count(f => f != null && f.Points >= hearts * 250);
                text += $"\nFriends at {hearts} hearts or more • {friends}/{need}. Check the calendar for birthdays and bring loved gifts.";
                links.Add("perfection:friendship");
                break;
            case 15 or 16 or 17:
                Collection("cooking", n == 15 ? 10 : n == 16 ? 25 : 0,
                    "Learn new recipes and cook one batch of each. Repeating the same dish cannot raise the variety count.",
                    "after you next cook a dish.");
                break;
            case 18 or 19:
                text += $"\nHome upgrade level • {p.HouseUpgradeLevel}/{(n == 18 ? 1 : 2)}. Ask Robin for the next upgrade." +
                    (n == 19 ? " The second upgrade is enough for this achievement." : "");
                links.Add("home");
                break;
            case 20 or 21 or 22:
                Collection("crafting", n == 20 ? 15 : n == 21 ? 30 : 0,
                    "Craft at least one batch of each new recipe. Check the crafting menu with advanced crafting information enabled.",
                    "after you next craft an item.");
                break;
            case 24 or 25 or 26:
                Collection("fishing", n == 24 ? 10 : n == 25 ? 24 : 0,
                    "Catch a species missing from your fishing collection. Use a rod or a crab pot, depending on the species.",
                    "after your next catch with a rod.");
                break;
            case 27:
                long? catches = 0;
                foreach (var (key, data) in Game1.objectData)
                    if (data?.Type == "Fish" && !data.ExcludeFromFishingCollection)
                        catches += PerfectionRules.CatchCount(p.fishCaught.TryGetValue(Rules.ObjectId(key), out var record), record);
                target = 100;
                current = catches is >= 0 and <= int.MaxValue ? (int)catches.Value : null;
                pending = !done && PerfectionRules.AwardPending(pageId, current, target);
                text += current == null ? "\nYour catch total is unconfirmed." :
                    $"\nCollection catches • {current}/100. Repeat catches of eligible species count.";
                if (pending) text += "\nYou meet the target. Check Achievements in the game's Collections menu after your next catch.";
                links.Add("perfection:fishing");
                break;
            case 29 or 30:
                text += $"\nRecorded quests • {p.stats.QuestsCompleted}/{(n == 29 ? 10 : 40)}. Check the board outside Pierre's and finish requests before the deadline.";
                links.AddRange(Pages.Where(x => x.Id.StartsWith("board:", StringComparison.Ordinal)).Select(x => x.Id));
                break;
            case 31 or 32:
                var crops = Game1.cropData.Values.Where(c => c != null && (n == 31 ? c.CountForPolyculture : c.CountForMonoculture))
                    .Select(c => c.HarvestItemId).Where(id => !string.IsNullOrWhiteSpace(id)).Distinct()
                    .Select(id => (id, count: p.basicShipped.TryGetValue(id, out int sent) ? sent : 0))
                    .OrderByDescending(x => x.count).ToArray();
                if (crops.Length == 0) { text += "\nEligible crops could not be confirmed."; break; }
                text += n == 31 ? $"\nEligible crops shipped at least 15 times • {crops.Count(x => x.count >= 15)}/{crops.Length}."
                    : $"\nHighest qualifying shipment count • {crops[0].count}/300.";
                text += " Use a shipping bin. Check your crop totals in the game's Collections menu after sleeping.";
                var todo = n == 31 ? crops.Where(x => x.count < 15) : crops.Take(5);
                links.AddRange(todo.Select(x => "ship:" + x.id));
                if (todo.Any()) Tip(string.Join("\n", todo.Select(x => $"{Name(x.id)} • {Math.Max(0, (n == 31 ? 15 : 300) - x.count)} more")));
                break;
            case 34:
                Collection("shipping", 0, "Ship one of each eligible item through a shipping bin.",
                    "the morning after your next shipment.");
                break;
            case 35:
                var unread = PerfectionDetails.BookKeys.Where(id => p.stats.Get(id) == 0)
                    .OrderByDescending(id => stock.Count(id) > 0).ToArray();
                text += $"\nBook powers • {PerfectionDetails.BookKeys.Length - unread.Length}/{PerfectionDetails.BookKeys.Length}. Read each required book from your backpack. Skill books and the cookbook are excluded.";
                if (unread.Length > 0)
                    Tip("Unread books and usual sources. Stock and random finds vary.\n\n" + string.Join("\n\n", unread.Select(id =>
                        Name(id) + " • " + (stock.Count(id) > 0 ? stock.Summary(id) : PerfectionDetails.BookSource(id)))),
                        unread.Select(id => "item:" + Rules.ObjectId(id)).ToArray());
                break;
            case 37:
                text += "\nBring nine high-value, high-quality entries to the fair on Fall 16. Use several categories such as crops, animal products and fish. Submit a display worth at least 90 points for judging.";
                break;
            case 38:
                text += "\nAt the Summer 11 Luau, add an accepted gold or iridium ingredient with a base price of at least 160g. In multiplayer, coordinate everyone's contributions for the best response.";
                break;
            case 39:
                var world = Game1.netWorldState.Value;
                int days = WorldDate.GetDaysPlayed(Game1.year, Game1.season, day) - world.DaysPlayedWhenLastRaccoonBundleWasFinished;
                int young = PerfectionDetails.Young(world.TimesFedRaccoons, days);
                text += "\nKeep helping the forest family. Return after a week to see new arrivals.";
                Tip("Repair the giant stump in Cindersap Forest with 100 Hardwood when it becomes available. Fulfill the raccoon requests, then revisit the forest with eight young present." +
                    $"\nRequests finished • {world.TimesFedRaccoons}. Expected young • {young}/8." +
                    (world.TimesFedRaccoons > 0 && days is >= 0 and < 7 ? $" Check again in {7 - days} days." : ""),
                    "quest:134", "item:(O)709");
                break;
            case 40:
                Tip("After Willy invites you into the back room, repair the boat. Return after the repairs and buy a ticket to Ginger Island.", "unlock:boat");
                break;
            case 41:
                Tip("Take the Danger in the Deep special order in the Walnut Room or enable the dangerous version at the shrine if unlocked. Reach floor 120 while the extra difficulty is active.", "unlock:mines", "unlock:boat");
                break;
            case 42:
                Tip("Obtain an Infinity item at the forge. The game also checks for one in your backpack. An item stored in a chest will not pass that check.", "unlock:boat");
                break;
            case 44:
                Tip("Reach farm Perfection and sleep. Once the route opens, head north from the railroad to the summit. This achievement checks your visit separately from the farm score.", "perfection", "waivers");
                break;
        }
        Add(pageId, Subject.Achievements, title, text, history: done ? History.Complete : History.Incomplete,
            hidden: hidden, links: links.ToArray(), action: pending || done ? "" : "Earn " + title, hint: "Achievement",
            guideOnly: hidden || pending, current: current, target: target);
    }
}
