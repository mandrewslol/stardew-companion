namespace StardewCompanion;

// Only active journal entries are resolved. The corresponding event key must
// still be present in the patched asset. No dialogue or script is evaluated.
internal sealed record QuestScene(string Map, string Key, params string[] Items)
{
    public string Event => Key.Split('/')[0];
    public bool Village => Event.StartsWith("7516", StringComparison.Ordinal);
    public bool Base => Event is "2120303" or "6184644";
    public bool Puzzle => Event is "2120303" or "9280020";
}

internal static class JournalRoutes
{
    private const string Wing = "Custom_GE_MonsterResearchWing";
    private const string Ridge = "Custom_Ridgeside_Ridge";
    private const string House = "Custom_Ridgeside_RSVGreenhouse2";

    // The guild expansion starts some quests one scene before the requested
    // location becomes available. RSV's QuestController completes these on host.
    public static QuestScene? Next(string quest, Func<string, bool> seen, Func<string, bool> mail) => quest switch
    {
        "29" => new("Woods", "2120303/S 23/i 724/t 600 1900", "724"),
        "127" => new("Town", "6184644/e 8675611/O Haley/A haleyCakewalk2/t 600 1500/w sunny/i 220", "220"),
        "9280002" => !seen("9280002") ? new("Farm", "9280002") : new("AdventureGuild", "9280004/e 9280002"),
        "9280003" => new(Wing, "9280005/e 9280004"),
        "9280005" => new(Wing, "9280006/i supert_SlimeGem", "supert_SlimeGem"),
        "9280006" => new(Wing, "9280008/e 9280006/i supert_SlimeSoul", "supert_SlimeSoul"),
        "92800091" => new("Farm", "9280018"),
        "928000101" => new(Wing, "9280019/e 9280018"),
        "928000111" => new("Sewer", "9280020/e 9280019/i supert_TrueSlimeEnergy/i 421/i 269/i 557",
            "supert_TrueSlimeEnergy", "421", "269", "557"),
        "928000151" => new("Sewer", "9280021/e 9280020"),
        "92800072" => mail("sillyHere") ? new("WizardHouse", "9280012/n sillyExists/n sillyHere/l understandSilly")
            : new("WizardHouse", "9280011/n sillyExists/l sillyHere/l understandSilly"),
        "92800082" => new(Wing, "9280013/n understandSilly/p Silly"),
        "92800092" => new(Wing, "9280015/e 9280014"),
        "928000102" => new("Farm", "9280016/n choseZinnia/e 9280015/f Silly 2000/t 600 1200/w sunny"),
        "928000112" => new("Town", "9280017/e 9280016/t 600 2000/f Silly 2000/w sunny"),
        "8280007" => new("Custom_GE_FlowerParadise", "8280008/e 8280007/f Zinnia 3500/O Zinnia/i supert_LifeEssence", "supert_LifeEssence"),
        "8280018" => new("Mine", "8280019/e 8280018/f Gabriel 3500/O Gabriel/i 458", "458"),
        "8280021" => !seen("8280021") ? new("Farm", "8280021") : new("Custom_GE_MonsterHouse", "8280022/e 8280021"),
        "72860001" => new(House, "75160267/H/e 75160266"),
        "72860004" => new(House, "75160269/H/e 75160268"),
        "72860002" or "72860005" => new(Ridge, "75160255/H/t 2000 2600/w sunny/n RSV.CompleteDaiaQuest"),
        "72860006" => new("Custom_Ridgeside_RidgeForest", "75160257/H/t 600 1900/e 75160255"),
        "72860007" => new(Ridge, "75160259/H/e 75160258/t 2000 2600"),
        _ => null
    };

    public static bool Duplicates(string id, Func<string, bool> active) => id switch
    {
        "2120303" => active("29"), "6184644" => active("127"), "9280020" => active("928000111"),
        "9280002" or "9280004" => active("9280002"),
        "9280005" => active("9280003"), "9280006" => active("9280005"), "9280008" => active("9280006"),
        "9280018" => active("92800091"), "9280019" => active("928000101"), "9280021" => active("928000151"),
        "9280011" or "9280012" => active("92800072"), "9280013" => active("92800082"),
        "9280015" => active("92800092"), "9280016" => active("928000102"), "9280017" => active("928000112"),
        "8280008" => active("8280007"), "8280019" => active("8280018"), "8280021" or "8280022" => active("8280021"),
        "75160267" => active("72860001"), "75160269" => active("72860004"),
        "75160255" => active("72860002") || active("72860005"),
        "75160257" => active("72860006"), "75160259" => active("72860007"),
        _ => false
    };

    public static Route? Evaluate(QuestScene scene, EventFacts facts, bool loaded, bool access,
        bool? rain, bool? green, bool expanded)
    {
        if (!loaded || facts.Seen(scene.Event)) return null;
        // Inventory requirements are handled by the same stock and acquisition
        // checks as other tasks. A missing ingredient can itself be the next step.
        var terms = scene.Key.Split('/').Skip(1).ToList();
        foreach (string item in scene.Items)
            if (!terms.Remove("i " + item)) return null;
        if (terms.Any(t => t.StartsWith("i ", StringComparison.Ordinal))) return null;
        if (scene.Map == House && !facts.HostMail("RSV.HauntedGHFix"))
        {
            if (!facts.Seen("75160266")) return null;
            terms.Add("t 2400 2600"); // installed map patch opens the entrance at midnight
        }
        var route = EventRules.Read(facts, scene.Map, terms.ToArray(), rain);
        if (route == null) return null;
        route = EventEntry.Apply(facts, scene.Event, route, green, expanded, scene.Village, !scene.Village && !scene.Base);
        if (route.Locked != "") return route;
        if (scene.Village && !facts.Host) return route with { Locked = "The host must complete this visit." };
        if (route.State == State.Blocked)
        {
            string? unmet = route.Description.Split('\n').FirstOrDefault(x => x.StartsWith("Needed   ", StringComparison.Ordinal));
            return route with { Locked = unmet?[9..] ?? "Story or time requirements not met." };
        }
        if (!access) return EventEntry.Check(route, "Destination access unconfirmed.");
        if (route.State == State.Check && route.Uncertain == "")
            return EventEntry.Check(route, "Check the story, weather and entry conditions.");
        return route;
    }
}
