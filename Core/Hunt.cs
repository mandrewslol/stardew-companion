namespace StardewCompanion;

// One opportunity to advance a counter. The game rolls each encounter.
// No monster count, drop, or NPC handoff is inferred from a visit.
internal sealed record Hunt
{
    internal const string Quarry = "hunt:quarry";
    internal const string Ninja = "RSV.SpecialOrder.SlayViperial";
    internal const string Festival = "DesertFestivalMarlon1";
    internal string Id { get; }
    internal string Monster { get; }
    internal int Total { get; }
    internal int Killed { get; }
    internal string Report { get; }
    internal bool IsOrder => Id.StartsWith("order:", StringComparison.Ordinal);
    internal bool IsGuild => Id.StartsWith("slay:", StringComparison.Ordinal);
    internal bool NeedsBomb => Monster == "Mummy";
    internal WizardOrder? Wizard { get; private init; }
    internal MineDrops? Drops { get; private init; }
    internal bool Preparing { get; private init; }
    private int Until { get; init; } = 2600;

    private Hunt(string id, string monster, int total, int killed, string report) =>
        (Id, Monster, Total, Killed, Report) = (id, monster, total, killed, report);

    // A Guild group can include monsters from other areas. Use its full
    // personal counter, but require each species used by the suggested
    // ordinary Mines bands to occur verbatim in the loaded target list.
    internal static string? GuildTarget(string key) => key switch
    {
        "Slimes" => "Green Slime",
        "Bats" => "Bat",
        "Insects" => "Grub",
        "DustSpirits" => "Dust Spirit",
        "Skeletons" => "Skeleton",
        "Shadows" => "Shadow Brute",
        _ => null
    };

    internal static Hunt? Guild(string key, IReadOnlyCollection<string> targets, int total, int killed,
        bool board, bool reveal)
    {
        if (!board || killed < 0 || killed >= total || killed == 0 && !reveal ||
            GuildTarget(key) is not { } monster || targets.Any(string.IsNullOrWhiteSpace) ||
            targets.Distinct(StringComparer.Ordinal).Count() != targets.Count) return null;
        bool Has(string name) => targets.Contains(name, StringComparer.Ordinal);
        if (!Has(monster) || key == "Slimes" && (!Has("Frost Jelly") || !Has("Sludge")) ||
            key == "Bats" && (!Has("Frost Bat") || !Has("Lava Bat"))) return null;
        return new("slay:" + key, monster, total, killed, "");
    }

    internal static Hunt? Quest(string id, string? raw, string? monster, int total, int killed, string? report,
        string? definition = null)
    {
        if (string.IsNullOrWhiteSpace(monster) || killed < 0 || killed >= total) return null;
        string recipient = report is null or "null" ? "" : report;
        bool daily = id.StartsWith("board:", StringComparison.Ordinal) && int.TryParse(id.AsSpan(6), out int day) && day >= 0;
        if (daily &&
            string.IsNullOrEmpty(raw) && total <= 100 && recipient.Length != 0 &&
            monster is "Green Slime" or "Frost Jelly" or "Sludge" or "Bat" or "Dust Spirit" or "Skeleton" or "Grub")
            return new(id, monster, total, killed, recipient);
        var expected = (daily && definition != null ? "quest:" + definition : id) switch
        {
            "quest:15" => "Green_Slime 10 null false",
            "quest:72861006" => "Pepper_Rex 1 Freddie",
            "quest:72861007" => "Shadow_Brute 10 Freddie",
            "quest:72861014" => "Haunted_Skull 20 Lola",
            "quest:72861015" => "Green_Slime 10 Lola",
            "quest:72861021" => "Bat 20 Richard",
            "quest:9280004" => "Green_Slime 20",
            "quest:928000121" => "Green_Slime 30",
            "quest:928000131" => "Frost_Jelly 30",
            "quest:928000141" => "Sludge 30",
            _ => null
        };
        if (expected == null || raw?.Trim() != expected) return null;
        var parts = expected.Split(' ');
        if (parts[0].Replace('_', ' ') != monster || !int.TryParse(parts[1], out int count) || count != total ||
            (parts.Length == 3 ? parts[2] : "") != recipient) return null;
        return new(id, monster, total, killed, recipient);
    }

    internal static Hunt? Order(string key, int seed, string type, string duration, int days, string? target,
        string? resolved, int total, int killed, bool ignoreFarm, bool festival)
    {
        if (killed < 0 || killed >= total || days <= 0 || !ignoreFarm || target == null || target != resolved) return null;
        bool known = (key, type, duration, total, target) switch
        {
            ("Clint", "", "Week", 50, "Grub" or "Bat" or "Skeleton" or "Dust Spirit") => days <= 7,
            (Festival, "DesertFestivalMarlon", "OneDay", 10, "Mummy" or "Sludge" or "Serpent") => festival && days == 1,
            (Ninja, "RSVNinjaSO", "Month", 50, "Pepper Rex") => days <= 28,
            _ => false
        };
        return known ? new("order:" + key + "." + seed, target, total, killed, "") : null;
    }

    internal static Hunt? ForWizard(WizardOrder job, int depth, int until)
    {
        if (job.Current >= job.Total || depth < 0 || !RouteFacts.ValidClock(until)) return null;
        bool prep = !job.Jelly && depth < 50;
        return new(job.Id, job.Jelly ? WizardOrder.Rainbow : "Ghost", prep ? 50 - depth : 1, 0, "")
            { Wizard = job, Preparing = prep, Until = until };
    }

    internal static Hunt ForDrops(MineDrops drops, bool preparing, int until) =>
        new(drops.Id, drops.Bones ? "Skeleton" : "Grub", 100, 0, "")
            { Drops = drops, Preparing = preparing, Until = until };

    internal bool Matches(Page p) => IsGuild ?
        p.Id == Id && p.Subject == Subject.Achievements && p.Days == null && p.Current == Killed &&
        p.Target == Total && p.Remaining == Total - Killed && (Killed > 0 || p.Hidden) :
        p.Id == Id && p.Subject == Subject.Journal && p.Remaining == (Drops?.Extra ?? Total - Killed) &&
        (Drops != null ? p.Current == Drops.Collected + Drops.Donated && p.Target == 200 &&
            p.Days == (Drops.Days == 1 ? 0 : (int?)null) && p.Trip?.Close == Until :
            Wizard != null ? p.Current == Wizard.Current && p.Target == Wizard.Total &&
            p.Days == (Wizard.Days == 1 ? 0 : (int?)null) && p.Trip?.Close == Until :
            IsOrder ? p.Current == 0 && p.Target == 1 : p.Current == null && p.Target == null) &&
        (!Id.StartsWith("order:" + Festival + ".", StringComparison.Ordinal) || p.Days == 0);

    internal string Counter => IsGuild ? $"Your Guild total • {Killed}/{Total}. {Total - Killed} left." :
        Drops != null ? (Preparing ? $"Reach floor {Drops.First} first. " : "") + Drops.Counter :
        Preparing ? "Reach floor 50 to open the ghost search." : Wizard?.Counter ?? $"{Total - Killed} left • {Monster}" +
        (Report == "" ? "." : $". Report to {Report} once the journal confirms the count.");

    internal string Advice => Id == "slay:Slimes" ? "Look for slimes on the indicated floors." :
        Preparing ? "Follow ladders down. Save your next elevator checkpoint every five floors." :
        Drops?.Advice ?? Wizard?.Hint ?? Monster switch
    {
        "Haunted Skull" => "Cross the repaired bridge east of the lake and enter the Quarry Mine. Watch for flying skulls.",
        "Pepper Rex" => "Look for prehistoric floors in Skull Cavern. Move to the side when a Pepper Rex breathes fire.",
        "Serpent" => "Watch for flying serpents as you descend Skull Cavern. Strike as they approach.",
        "Mummy" => "Knock a mummy down, place a bomb beside it and retreat before it rises. Leave room to escape.",
        "Sludge" when IsOrder => "Look for purple slimes as you descend Skull Cavern.",
        "Sludge" => "Look for red slimes on the lava floors.",
        "Frost Jelly" => "Look for blue slimes on the frozen floors.",
        "Green Slime" => "Look for green slimes on the early floors.",
        "Grub" => "Look for white grubs. Defeat them before they transform.",
        "Shadow Brute" => "Look for Shadow Brutes on the lava floors.",
        "Skeleton" => "Look for skeletons on floors 71–79.",
        "Dust Spirit" => "Look for groups of Dust Sprites on the frozen floors.",
        _ => "Watch for bats flying in from the edge of the floor."
    };

    private (int First, int Last) Floors => Preparing && Drops != null ? (0, Drops.First - 5) : Monster switch
    {
        "Green Slime" when Id == "slay:Slimes" => (0, 115),
        "Green Slime" => (0, 25),
        "Grub" => (15, 25),
        "Bat" => (30, 115),
        "Dust Spirit" or "Frost Jelly" => (40, 65),
        "Skeleton" => (70, 75),
        "Shadow Brute" or "Sludge" => (80, 115),
        "Ghost" => Preparing ? (0, 45) : (50, 75),
        WizardOrder.Rainbow => (0, 115),
        _ => (-1, -1)
    };

    internal int Checkpoint(int deepest)
    {
        var (first, last) = Floors;
        if (first < 0 || deepest < first) return -1;
        int lift = deepest / 5 * 5;
        if (SlimeBands && !Overlaps(lift, deepest)) return deepest >= 5 ? 5 : 0;
        return lift > last ? first : lift;
    }

    private bool SlimeBands => Wizard?.Jelly == true || Id == "slay:Slimes";

    internal bool Overlaps(int checkpoint, int deepest) =>
        checkpoint >= 0 && checkpoint <= deepest && checkpoint >= Floors.First && checkpoint <= Floors.Last &&
        (!Preparing || checkpoint == deepest / 5 * 5) &&
        (!SlimeBands || checkpoint is < 30 or >= 40 and < 70 or >= 80);

    // Keep the active elevator segment if it offers this target. Otherwise
    // use a known unlocked checkpoint in its habitat for a dedicated hunt.
    internal Trip? Visit(MineAccess access, int deepest, bool quarry)
    {
        if (deepest < 0) return null;
        if (Monster == "Haunted Skull")
            return quarry ? new("Mountain", Minutes: 120, Choice: Quarry, Note: "Take the bridge to the Quarry Mine.") : null;
        if (Monster is "Pepper Rex" or "Serpent" or "Mummy" || Monster == "Sludge" && IsOrder)
            return access.CavernOpen && access.CavernDifficulty == 0 ? MineRun.CavernVisit(access, 240) : null;
        if (access.OrderElevator >= 0 || access.MineDifficulty != 0) return null;
        var trip = GroupStops.Descent(120, Checkpoint(deepest), true, true);
        return trip != null && Until < 2600 ? trip with { Close = Until } : trip;
    }
}
