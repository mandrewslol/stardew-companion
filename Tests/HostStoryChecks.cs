namespace StardewCompanion;

internal static class HostStoryChecks
{
    public static void Run(Action<bool, string> check)
    {
        var guest = new EventFacts(2, "spring", 4, 900, 120, 0, 0, false, null,
            id => id == "intro", _ => false, _ => 500, _ => 0, id => id, _ => 0, _ => true, false)
            { Festival = false, AnySeen = _ => true };
        Route Read(string key) => EventRules.Read(guest, "Town", key.Split('/'), false)!;
        bool? Only(params Route[] variants) => EventRules.HostOnlyForGuest(false, variants, false);
        var host = Read("H/e intro");
        var later = Read("w sunny/IsHost/t 1400 1800");
        check(host.State == State.Blocked && Only(host, later) == true && Only(later, host) == true &&
            !guest.Seen("visit"), "all positive host variants exclude a guest even if another farmer saw the scene");
        check(!EventRules.Suggest(guest, "visit", host with { State = State.Now }, true, false, false, false),
            "review cannot remove a host gate");
        var main = guest with { Host = true };
        var visit = EventRules.Read(main, "Town", ["H", "e intro"], false)!;
        check(EventRules.HostOnlyForGuest(true, [visit], false) == false &&
            EventRules.Suggest(main, "visit", visit, true, false, false, false), "host retains the visit");

        foreach (string key in new[] { "!H/e intro", "!IsHost/e intro", "Hn shared", "HostMail shared", "e intro" })
        {
            var local = Read(key);
            check(Only(host, local) == false && Only(local, host) == false &&
                EventRules.Best([host, local], _ => true) == local && local.State == State.Now,
                "a personal alternative remains available " + key);
        }
        check(Only(host, Read("!H/e later")) == false, "a locked guest path is still an alternative");
        foreach (string key in new[] { "H later", "IsHost false", "!!H", "Host", "H/!H", "!H/H" })
            check(Only(host, Read(key)) == null, "unresolved host condition stays under review " + key);
        var tooMany = Enumerable.Repeat("e intro", StoryCache.MaxClauses + 1).ToArray();
        check(EventRules.Read(guest, "Town", tooMany, false) == null && Only() == null &&
            EventRules.HostOnlyForGuest(false, [host], true) == null,
            "a discarded alternative or partial scan cannot establish host exclusivity");

        var page = new Page("event:visit", Subject.Events, "Meeting", "", GuideOnly: true,
            Locked: "The host starts this scene.", Catalogue: true) { OptionalGoal = true };
        var board = new TaskBoard(new Preferences { CategoriesConfigured = true, Walkthrough = true });
        board.Publish(new Index([page]), new TravelState("Town", 900, 4, new Stock(), 0));
        check(board.Rows.Length == 0 &&
            !board.NextStep(page.Id).CanFollow && board.NextStep(page.Id).Explanation.Contains(page.Locked),
            "an unrecorded host visit explains the blocker without creating a guest route");
        var seen = new Index([page with { History = History.Complete, Locked = "" }]);
        check(seen.Pages[page.Id] is { History: History.Complete, OptionalGoal: true, Active: false },
            "a personal viewing remains recorded without a second visit");
    }
}
