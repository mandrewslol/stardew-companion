namespace StardewCompanion;

internal static class Highlands
{
    internal const string Summit = "Custom_AdventurerSummit", Field = "Custom_Highlands",
        Cave = "Custom_HighlandsCavern", Prison = "Custom_HighlandsCavernPrison", Post = "Custom_HighlandsOutpost";
    internal const string Boat = "65360184", Intro = "65360185", Crops = "65360186", Reward = "65360187",
        Study = "65360190", Marker = "55134261", Meet = "55134260", Free = "55134259", Return = "55134263",
        Chest = "67363138", Key = "FlashShifter.StardewValleyExpandedCP_Golden_Key";
    internal const int BoatMinutes = 20, FieldMinutes = 130, CaveMinutes = 190, ReturnBy = 1720;
    internal const string Gear = "Pack a melee weapon, healing food and a way home before boarding.";
    internal const string Sail = "Use Marlon's boat on the east side of Adventurer Summit at [53,30].";
    internal const string ToCave = "Go west from [129,123] to [55,118], then north past [53,72] to the cavern at [50,36].";

    internal static string? Place(string id) => id switch
    {
        Meet or Free => Prison,
        Crops or Study or Return => Field,
        _ => null
    };

    internal static bool Matches(string map, string key) => (map,key) is
        (Summit, Intro + "/e " + Boat) or (Field, Crops + "/e " + Intro) or (Field, Study + "/f Lance 1500") or
        ("FarmHouse", Reward + "/e " + Crops) or (Field, Return + "/n HasDwarvishTranslationGuide") or
        (Prison, Meet + "/k " + Free + "/n HasDwarvishTranslationGuide") or
        (Prison, Free + "/e " + Marker + "/k " + Meet + "/i " + Key + "/n HasDwarvishTranslationGuide") or
        (Prison, Free + "/e " + Marker + "/e " + Meet + "/i " + Key + "/n HasDwarvishTranslationGuide");

    internal static bool Entrance(string map, Func<string,bool> seen, Func<string,bool> visited,
        Func<string,int,int,bool,string?> tile, Func<string,int,int,string,int,int,bool> warp,
        Func<bool> armed, Func<string,int,int,bool> clear)
    {
        if (map is not (Field or Cave or Prison) || !seen(Boat) || !visited(Summit) || !armed() ||
            tile(Summit,53,30,false) != "Warp 129 143 Custom_Highlands" ||
            tile(Field,129,144,false) != "Warp 52 30 Custom_AdventurerSummit" ||
            !clear(Field,129,143)) return false;
        if (map == Field) return tile(Field,129,112,false) == "Warp 7 9 Custom_HighlandsOutpost" &&
            warp(Post,7,10,Field,129,113);
        if (!warp(Field,50,36,Cave,120,147) || !warp(Cave,120,149,Field,50,37) ||
            !Walk(Field,50,37,Outside)) return false;
        if (map==Cave) return clear(Cave,120,147) && clear(Cave,120,148);
        if (!warp(Cave,135,0,Prison,19,24) || !warp(Prison,19,25,Cave,135,1) ||
            !clear(Prison,19,24)) return false;
        // Check the exact dry paths in reverse from both return landings.
        // A different layout gets a manual check, never a guessed shortcut.
        return Walk(Cave,135,1,Inside);

        bool Walk(string area, int x, int y, (int,int)[] turns)
        {
            if (!clear(area,x,y)) return false;
            foreach (var (u,v) in turns)
            {
                while (x != u) { x += Math.Sign(u-x); if (!clear(area,x,y)) return false; }
                while (y != v) { y += Math.Sign(v-y); if (!clear(area,x,y)) return false; }
            }
            return true;
        }
    }

    private static readonly (int,int)[] Outside = { (49,37),(49,47),(51,47),(51,50),(52,50),(52,53),
        (53,53),(53,72),(55,72),(55,118),(64,118),(64,119),(66,119),(66,120),(67,120),(67,121),
        (68,121),(68,122),(80,122),(80,123),(129,123),(129,143) };
    private static readonly (int,int)[] Inside = { (135,9),(133,9),(133,10),(131,10),(131,14),(129,14),
        (129,15),(127,15),(127,16),(120,16),(120,15),(114,15),(114,14),(105,14),(105,13),(86,13),
        (86,29),(87,29),(87,30),(91,30),(91,31),(93,31),(93,35),(94,35),(94,36),(96,36),(96,40),
        (101,40),(101,41),(105,41),(105,42),(107,42),(107,43),(119,43),(119,60),(115,60),(115,85),
        (116,85),(116,90),(131,90),(131,112),(129,112),(129,113),(127,113),(127,123),(126,123),
        (126,124),(120,124),(120,148) };

    internal static IEnumerable<string> Directions(string id, string here, bool key, bool recorded, bool stored)
    {
        if (id == Reward)
        {
            yield return "Enter the farmhouse after completing Monster Crops. This advances the reward silently.";
            yield return "Leave one backpack slot free for Lance's visit on the farm. If the scene hasn't loaded yet, check again tomorrow.";
            yield break;
        }
        if (id == Intro)
        {
            yield return "Enter Adventurer Summit after the boat follow-up. Check the next visit after the scene.";
            yield break;
        }
        if (Place(id) is not { } place) yield break;
        if (place == Prison)
        {
            yield return "Donate all four Dwarf Scrolls at the museum and collect the Dwarvish Translation Guide.";
            if (!key) yield return stored ? "Pick up the stored Golden Key before leaving to combine the introduction and rescue." :
                "A first meeting without the Golden Key is optional. Bring the key on the first visit to skip the extra crossing.";
            if (!recorded) yield return "With the key in your backpack, enter the farmhouse, Highlands or cavern to register it. Keep it with you.";
        }
        if (here is not (Field or Post or Cave or Prison))
        {
            yield return Gear;
            yield return Sail;
        }
        if (place == Field)
        {
            if (here == Field) yield return "Step into the outpost at [129,112] and come back out to check the next scene.";
            else if (here is Prison or Cave) yield return "Return south through the cavern exit at [120,149] to enter the Highlands.";
            if (id == Crops) yield return "Check the journal for Monster Crops after Lance's scene.";
            yield return "Use the boat at [129,144] to return to Adventurer Summit.";
            yield break;
        }
        if (here == Prison) yield return "Leave at [19,25] and step north again to reenter.";
        else
        {
            if (here != Cave) yield return ToCave;
            yield return "In the cavern go north via [131,90] and [119,43], northwest to [86,13], then east to [135,16]. Enter the prison at [135,0].";
        }
        yield return "Leave by 5:20 pm. Retrace the cavern to [120,149], then head southeast to the return boat at [129,144].";
    }
}
