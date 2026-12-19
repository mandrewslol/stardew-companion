namespace StardewCompanion;

// AGE 2.3.2. One scan of the existing recipe and event assets. A sale, a
// teammate's reward or an item in storage cannot establish recipe knowledge.
internal sealed class GuildRecipes
{
    internal const string Essence = "supert_LifeEssence", Soul = "supert_SlimeSoul",
        Frozen = "supert_FrozenSlimeSoul", Fire = "supert_FireSlimeSoul",
        Energy = "supert_TrueSlimeEnergy", Seeds = "supert_SlimeHeartSeeds";
    internal const string SoulsVisit = "9280027", SeedsVisit = "9280028";
    private const string Wing = "Custom_GE_MonsterResearchWing";
    private static readonly (string Id, string Name)[] Hearts =
    {
        ("8280006", "Zinnia 2, Town"), ("8280001", "Zinnia 4, Guild"),
        ("8280005", "Zinnia 6, museum"), ("8280004", "Zinnia 8, Mines"),
        ("8280015", "Gabriel 2, Town"), ("8280002", "Gabriel 4, Guild"),
        ("8280012", "Gabriel 6, Guild"), ("8280014", "Gabriel 8, research wing")
    };
    private static readonly string HeartConditions = "/y 2" + string.Concat(Hearts.Select(h => "/e " + h.Id));
    internal static readonly string SoulsKey = SoulsVisit + "/e 9280017" + HeartConditions;
    internal static readonly string SeedsKey = SeedsVisit + "/e 9280021" + HeartConditions;
    private readonly HashSet<(string Scene, string Recipe)> grants = new();
    private readonly PackGoals.Personal player;
    private readonly int year;
    private readonly bool town;

    private GuildRecipes(int year, bool town, PackGoals.Personal player) =>
        (this.year, this.town, this.player) = (year, town, player);

    internal static GuildRecipes? Start(string? version, int year, CommunityBranch branch,
        bool centerFinished, bool jojaFinished, PackGoals.Personal player) =>
        version == "2.3.2" ? new(year, branch == CommunityBranch.Open && centerFinished ||
            branch == CommunityBranch.Joja && jojaFinished, player) : null;

    internal static bool Known(string key) => key is Essence or Soul or Frozen or Fire or Energy or Seeds;
    internal static bool Recovery(string eventId) => eventId is SoulsVisit or SeedsVisit;

    // Validate the exact map, key and grant together. The Gabriel answer is
    // a dialogue branch, never a separate entrance or a required decision.
    internal void Observe(string map, string key, string recipe)
    {
        bool match = (map, key) switch
        {
            ("Farm", "9280007/e 9280006") => recipe is Essence or Soul,
            ("Farm", "8280007/e 8280004/e 8280005/f Zinnia 3500/O Zinnia/t 600 900") => recipe == Essence,
            (Wing, "9280008_gabe") => recipe is Frozen or Fire,
            (Wing, "9280019/e 9280018") => recipe == Energy,
            ("Town", "9280017/e 9280016/t 600 2000/f Silly 2000/w sunny") => recipe == Seeds,
            ("Farm", _) when key == SoulsKey => recipe is Frozen or Fire or Energy,
            ("Farm", _) when key == SeedsKey => recipe == Seeds,
            _ => false
        };
        if (match) grants.Add((key.Split('/')[0], recipe));
    }

    // Content Patcher checks town completion outside the keys. Require the
    // effective key and all expected grants even after the story gates pass.
    internal bool CanRecover(string id, string map, string key)
    {
        if (key != (id == SeedsVisit ? SeedsKey : SoulsKey) || !town || year < 2 || map != "Farm" ||
            player.Seen(id) || !Hearts.All(h => player.Seen(h.Id)))
            return false;
        return id switch
        {
            SoulsVisit => Zinnia && player.Seen("9280017") &&
                grants.Contains((id, Frozen)) && grants.Contains((id, Fire)) && grants.Contains((id, Energy)),
            SeedsVisit => Gabriel && player.Seen("9280021") && grants.Contains((id, Seeds)),
            _ => false
        };
    }

    // An ending can establish the corresponding route on an older farm.
    // Conflicting records cannot direct a player back to a one-time decision.
    private bool Gabriel => (player.Mail("choseGabriel") || player.Seen("9280021")) &&
        !player.Mail("choseZinnia") && !player.Seen("9280017");
    private bool Zinnia => (player.Mail("choseZinnia") || player.Seen("9280017")) &&
        !player.Mail("choseGabriel") && !player.Seen("9280021");
    private bool DecisionEvidence => player.Seen("9280008") || player.Mail("choseGabriel") ||
        player.Mail("choseZinnia") || player.Seen("9280017") || player.Seen("9280021");

    private static AcquisitionHint Review(string scene) =>
        new("The teaching scene is recorded, but the recipe is missing. Check your Crafting menu and installed content.",
            new[] { "event:" + scene });

    private AcquisitionHint Recover(string id)
    {
        if (player.Seen(id)) return Review(id);
        string ending = id == SeedsVisit ? "9280021" : "9280017";
        var missing = Hearts.Where(h => !player.Seen(h.Id)).ToArray();
        string text = "This path teaches the recipe on the farm after year one, town restoration and both siblings' " +
            "2, 4, 6 and 8 heart scenes. Neither dating nor marriage is required.";
        if (!player.Seen(ending)) text += id == SeedsVisit
            ? " Finish Gabriel's sewer story first. The sword and container are separate."
            : " Finish Silly's story in Town first.";
        if (!town) text += " Complete the Community Center or all Joja development projects.";
        if (missing.Length > 0) text += "\nMissing personal scenes • " + string.Join(", ", missing.Select(h => h.Name)) + ".";
        bool ready = CanRecover(id, "Farm", id == SeedsVisit ? SeedsKey : SoulsKey);
        if (ready) text += " Enter the farm for the recipe visit.";
        else if (year >= 2 && town && player.Seen(ending) && missing.Length == 0)
            text += " Check the current farm event. The grant is unconfirmed.";
        return new(text, missing.Select(h => "event:" + h.Id).Append("event:" + ending).Append("event:" + id).ToArray(),
            GoalStep: ready ? "event:" + id : null);
    }

    internal AcquisitionHint? Source(string recipe, string output, string[] fields)
    {
        // Keep the live recipe's actual ingredient quantities, batch size and
        // stock reservations in Recipes. Never match a same-name big craftable.
        if (!Known(recipe) || output != "(O)" + recipe || fields.Length < 5 || fields[1] != "Field" || fields[3] != "false" ||
            fields[4] != "none" || CatalogInput.Output(fields, false) != output) return null;
        if (recipe is Essence or Soul)
        {
            bool marriage = recipe == Essence && player.MarriedToZinnia && !player.Seen("8280007") &&
                grants.Contains(("8280007", recipe));
            if (player.Seen("9280007") && !marriage) return Review("9280007");
            var links = new List<string>();
            string advice = "";
            if (!player.Seen("9280007") && grants.Contains(("9280007", recipe)))
            {
                links.Add("event:9280007");
                advice = DecisionEvidence
                    ? "The research decision happened before the farm follow-up. Check the journal before continuing."
                    : "After handing in the Slime Gem, return to the farm before taking a Slime Soul into the wing.";
            }
            if (marriage)
            {
                links.Add("event:8280007");
                advice += " Zinnia's 14-heart farm visit can teach Life Essence from 6 to 9 am after her 6 and 8 heart scenes.";
            }
            return links.Count == 0 ? null : new(advice.Trim(), links.ToArray(),
                GoalStep: links.Count == 1 && links[0] == "event:9280007" && player.Seen("9280006") &&
                    !DecisionEvidence ? links[0] : null);
        }
        string alternate = recipe == Seeds ? SeedsVisit : SoulsVisit;
        if (player.Seen(alternate)) return Review(alternate);
        if (!Gabriel && !Zinnia)
        {
            if (DecisionEvidence)
                return new("Check your own Guild decision and journal. The available path is unclear.", Array.Empty<string>());
            return new("Either research path can teach this recipe. " + (recipe == Seeds
                ? "Silly's Town finale teaches it directly. Gabriel's path has a later farm visit."
                : "Gabriel's research teaches it directly. Silly's path has a later farm visit."),
                new[] { "event:9280007", "event:9280008" });
        }
        if (recipe == Seeds && Gabriel) return Recover(SeedsVisit);
        if (recipe != Seeds && Zinnia) return Recover(SoulsVisit);
        if (recipe is Frozen or Fire)
            return grants.Contains(("9280008_gabe", recipe)) && player.Seen("9280008") ? Review("9280008") :
                new("Check your research decision and Crafting menu. Buying a Soul cannot teach the recipe.",
                    Array.Empty<string>());
        bool seeds = recipe == Seeds;
        string grant = seeds ? "9280017" : "9280019";
        if (player.Seen(grant)) return Review(grant);
        if (!grants.Contains((grant, recipe))) return null;
        string quest = seeds ? "928000112" : "928000101";
        bool active = player.Seen(seeds ? "9280016" : "9280018") && player.ActiveQuest(quest);
        return new(seeds
            ? "After Silly's farm visit, enter Town from 6 am to 8 pm on a dry day with eight hearts. Buying seeds cannot teach this recipe."
            : "After Gabriel's farm visit, return to the research wing for the Energy recipe. Craft another pair of upgraded Souls if you delivered yours.",
            new[] { "event:" + grant, "quest:" + quest }, GoalStep: active ? "quest:" + quest : null);
    }
}
