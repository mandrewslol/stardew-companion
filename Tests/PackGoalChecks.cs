namespace StardewCompanion;

internal static class PackGoalChecks
{
    public static void Run(Action<bool, string> check)
    {
        var flags = new HashSet<string>();
        var seen = new HashSet<string>();
        Page Shrine(bool opened, Func<PackGoals.Offering, bool?> matches) =>
            PackGoals.Shrine(opened, true, matches, flags.Contains,
                id => id.EndsWith("Halo") ? 1 : 0, id => id);
        check(PackGoals.Offerings.Length == 9 && PackGoals.Offerings.Select(x => (x.X, x.Y)).Distinct().Count() == 9,
            "RSV uses nine separate pedestal locations");
        check(Shrine(false, _ => null) is { History: History.Unknown, Current: null, Target: 9 },
            "an unloaded shrine is not an empty shrine");
        flags.Add("RSV.MooseStatue");
        var shrine = Shrine(false, o => o.X == 12);
        check(shrine is { Current: 2, Target: 9, History: History.Incomplete } &&
            shrine.Body.Contains("seasonal pickup") && shrine.Body.Contains("1 in known stock") &&
            shrine.Body.Contains("[145, 69]"), "RSV counts live matches separately from retrieval flags and stock");
        check(Shrine(false, _ => true) is { History: History.Complete, Current: 9 } &&
            Shrine(true, _ => throw new Exception("No map read needed")) is { History: History.Complete, Current: 9 },
            "the complete shrine can be established by full matches or host portal mail");
        var timers = new HashSet<string>();
        Page Upgrade(int n) => PackGoals.SummitUpgrade(PackGoals.Upgrades[n], flags.Contains, timers.Contains,
            (item, count) => item + " x" + count);
        check(Upgrade(1).Body.Contains("minecart repair") && Upgrade(1).Body.Contains("Upgrade the summit house") &&
            Upgrade(0).Body.Contains("709 x500"), "Summit renovation guide checks host prerequisites and quantities");
        var notice = PackGoals.SummitUpgrade(PackGoals.Upgrades[0], flags.Contains, timers.Contains,
            (item, count) => item + " x" + count, true);
        check(notice.History == History.Incomplete && notice.Body.Contains("host's mailbox"),
            "a pending summit notice leads to the mailbox without assuming the host read it");
        flags.UnionWith(new[] { "RSV.FixedMinecart", "OddJobsNotice", "RSV.SummitHouseRedone" });
        timers.Add("RSV.ClimateCT");
        check(Upgrade(0).History == History.Complete && Upgrade(1).History == History.Incomplete &&
            Upgrade(1).Body.Contains("under construction"), "construction timers do not grant completed renovations");
        flags.Add("RSV.ClimateControlled");
        check(Upgrade(1).History == History.Complete && Upgrade(2).History == History.Incomplete,
            "completion of one renovation does not complete its siblings");

        seen.UnionWith(new[] { "908072", "908073", "908074", "908076", "908078" });
        var grove = PackGoals.Nexus(false, seen.Contains);
        check(grove is { Current: 5, Target: 7, History: History.Incomplete } &&
            grove.Links!.Contains("event:908077"), "SVE late farm scene alone cannot imply all connections");
        seen.UnionWith(new[] { "908090", "908091" });
        check(PackGoals.Nexus(true, seen.Contains) is { History: History.Complete, Current: 7 } &&
            PackGoals.Nexus(false, seen.Contains).Current == 6, "SVE Joja vineyard light needs membership");
        seen.ExceptWith(new[] { "908090", "908091" });
        seen.UnionWith(new[] { "7776012", "908075", "908077" });
        check(PackGoals.Nexus(false, seen.Contains) is { History: History.Complete, Current: 7 },
            "alternative vineyard lights count exactly once");

        const string item = "supert_SlimeHeartSeeds";
        const string gate = "PLAYER_HAS_MAIL Any slimeSeeds";
        var seeds = PackGoals.GuildSeeds(item, gate, true, 500);
        check(seeds is { History: History.Complete, Pack: "AGE" } && seeds.Links!.Contains("event:9280017") &&
            PackGoals.GuildSeeds(item, gate, false, 500)?.History == History.Incomplete,
            "AGE seed availability uses the shared mail outcome");
        check(PackGoals.GuildSeeds(item, "PLAYER_HAS_MAIL Current slimeSeeds", true, 500) == null &&
            PackGoals.GuildSeeds("supert_ZinniaSeeds", gate, true, 80) == null &&
            PackGoals.GuildSeeds("supert_ZinniaSeeds", "PLAYER_HAS_MAIL Any zinniaSeeds", true, 80)?.Body.Contains("four growing days") == true,
            "AGE rejects incompatible conditions and separates the two seed unlocks");

        var pages = new[] { shrine, Upgrade(0), Upgrade(1), Upgrade(2), Upgrade(3), grove, seeds! };
        check(pages.All(p => p.Catalogue && p.GuideOnly && p.Hidden && p.Weight == null && p.Action.Length == 0) &&
            !new Index(pages, false).Pages.Any() && new Index(pages, true).Pages.Count == pages.Length,
            "all pack goals are distinct opt-in catalogue references and never official score rows");
    }
}
