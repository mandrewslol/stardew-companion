namespace StardewCompanion;

internal static class EligibilityChecks
{
    public static void Run(Action<bool, string> check)
    {
        var local = new HashSet<string>();
        var host = new HashSet<string>();
        bool? Social(string condition) => TaskAccess.Social(condition, local.Contains, host.Contains,
            id => local.Contains(id) || host.Contains(id));
        const string sve = "!PLAYER_HAS_SEEN_EVENT Any 191393";
        const string rsvHost = "PLAYER_HAS_SEEN_EVENT Host 75160338";
        const string rsvLocal = "PLAYER_HAS_SEEN_EVENT Current 75160188";
        check(Social(sve) == true && Social(rsvHost) == false && Social(rsvLocal) == false,
            "SVE and RSV social gates respect the initial story state");
        local.Add("75160338");
        host.UnionWith(new[] { "191393", "75160188" });
        check(Social(sve) == false && Social(rsvHost) == false && Social(rsvLocal) == false,
            "SVE checks any farmer while RSV distinguishes current and host");
        host.Add("75160338");
        local.Add("75160188");
        check(Social(rsvHost) == true && Social(rsvLocal) == true &&
            TaskAccess.SocialAccess(Social(rsvHost), true, true) == ("", ""),
            "RSV relationships reopen with the correct farmer's event");
        check(TaskAccess.SocialAccess(Social(sve), true, true).Locked.Length > 0 &&
            TaskAccess.SocialAccess(Social("FALSE"), false, false).Locked.Length > 0 &&
            TaskAccess.SocialAccess(Social("MOD_QUERY Current 1"), true, true).Uncertain.Length > 0,
            "a stale friendship cannot bypass disabled or unknown social rules");
        check(TaskAccess.SocialAccess(Social("true"), false, false).Uncertain.Length > 0 &&
            TaskAccess.SocialAccess(Social("true"), true, false).Uncertain.Length > 0 &&
            TaskAccess.SocialAccess(Social("true"), true, true) == ("", ""),
            "AGE visible return on a known map is eligible after the temporary mailbox trigger expires");

        var fish = "Test/50/mixed/5/15/600 1900/spring/both/683 .2/1/.45/.1/0".Split('/');
        var spring = FishSeasons.Route(null, "LOCATION_Season Here Spring", true, true, false, fish, false, 0, 0);
        bool? Preview(bool standard, bool? allowed) =>
            FishSeasons.Forecast(new[] { spring.WithRod(TaskAccess.TrainingRod(standard, allowed, fish)) }, 3, 28).Window?.Preview;
        check(Preview(false, null) == false && Preview(false, true) == true && Preview(true, false) == true,
            "SVE seasonal forecast allows an explicit training override or a better rod");
        fish[1] = "49";
        check(Preview(false, null) == true && Preview(false, false) == false,
            "training rod accepts difficulty below 50 unless the spawn forbids it");
        var tackle = new Stock();
        var trainee = new Lot("(T)TrainingRod", 1, 0, 0, "Training Rod", "", "Backpack", true);
        var pole = new Lot("(T)Example", 1, 0, 0, "Example Pole", "Farm", "Blue chest", false);
        var examples = new List<Lot> { trainee, pole };
        var poleObject = new object();
        tackle.Add(trainee);
        var trainingOnly = RodKit.Read(tackle, examples);
        fish[1] = "null";
        check(trainingOnly.Found && trainingOnly.Choose(false, fish, true) == (false, null) &&
            trainingOnly.Choose(false, fish, false).Allowed == null &&
            trainingOnly.Choose(null, fish, true).Allowed == null &&
            trainingOnly.Choose(true, fish, true).Rod == trainee,
            "a null difficulty respects explicit training gates and unavailable storage");
        tackle.Observe(poleObject, pole);
        var storage = RodKit.Read(tackle, examples);
        check(storage.Choose(false, fish, true).Rod == pole &&
            storage.Choose(false, fish, true).Rod?.Carried == false &&
            RodKit.Bring(pole).Contains("Blue chest") && RodKit.Bring(pole).Contains("Example Pole"),
            "required rod in storage gets pickup directions and no immediate cast");
        fish[1] = "40";
        check(storage.Choose(null, fish, true).Rod == trainee &&
            storage.Choose(false, fish, true).Rod == pole, "prefer an eligible carried training rod");
        fish[1] = "50";
        check(storage.Choose(null, fish, true).Rod == pole, "difficulty 50 needs the standard rod");
        tackle.Observe(poleObject, pole);
        check(!tackle.Complete && RodKit.Read(tackle, examples).Choose(null, fish, tackle.Complete).Rod == null,
            "a withdrawn chest alias cannot supply the rod");
        var carried = pole with { Carried = true, Container = "Backpack", Location = "" };
        tackle.Add(carried);
        examples.Add(carried);
        check(RodKit.Read(tackle, examples).Choose(false, fish, tackle.Complete).Rod == carried &&
            !RodKit.Bring(carried).Contains("chest"), "an observed compatible backpack rod supports the cast");
        check(TaskAccess.FishingEquipment(false, false, true, true, true, true).Locked.Length > 0 &&
            TaskAccess.FishingEquipment(false, true, false, false, false, true) == ("", ""),
            "a pot cannot substitute for a rod and acquiring a rod unlocks ordinary routes");
        check(TaskAccess.FishingEquipment(true, true, true, false, false, true).Locked.Length > 0 &&
            TaskAccess.FishingEquipment(true, false, true, true, false, true) == ("", "") &&
            TaskAccess.FishingEquipment(true, false, true, false, true, true) == ("", "") &&
            TaskAccess.FishingEquipment(true, false, false, false, true, false).Uncertain.Length > 0,
            "pot routes need bait or Luremaster and distinguish missing from unobserved gear");

        check(TaskAccess.RecipeGate(false, false, true, true).Locked.Length > 0 &&
            TaskAccess.RecipeGate(false, false, true, false).Uncertain.Length > 0 &&
            TaskAccess.RecipeGate(true, true, false, true).Uncertain.Length > 0 &&
            TaskAccess.RecipeGate(true, true, true, true) == ("", "") &&
            TaskAccess.RecipeGate(true, false, true, false) == ("", ""),
            "a placed cookout kit can be used today but cannot guarantee a future meal");
        const string winery = "FlashShifter.StardewValleyExpandedCP_Winery";
        const string rule = "!BUILDINGS_CONSTRUCTED All " + winery + " 1 10 true, PLAYER_HAS_SEEN_EVENT Any 8402752";
        var empty = new HashSet<string>();
        bool? Build(string condition) => WorldCompletion.BuildCondition(winery, condition, empty, empty,
            id => host.Contains(id) || local.Contains(id));
        check(Build(rule) == false && Build(rule + ", MOD_QUERY") == null,
            "an unmet SVE building gate differs from an unverified patched condition");
        host.Add("8402752");
        check(Build(rule) == true && WorldRules.Construction(false, false, false, false, true, true) == State.Today,
            "SVE building can open for another farmer once the host completes the event");
    }
}
