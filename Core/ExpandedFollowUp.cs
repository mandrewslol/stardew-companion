namespace StardewCompanion;

// SVE 1.15.11 installs these entries conditionally. A clock or weather
// clause alone doesn't establish that the surrounding patch still applies.
internal sealed record ExpandedFollowUp(string Id, string Map, string Title, string Advice, params string[] Links)
{
    internal const string Schedule = "6951321", Boat = "65360182", Reception = "5407916",
        Fertilizer = "5407917", Evening = "1090507", Deed = "746153084", Wand = "65360188";

    internal static readonly IReadOnlyDictionary<string, ExpandedFollowUp> Visits =
        new Dictionary<string, ExpandedFollowUp>(StringComparer.Ordinal)
        {
            [Schedule] = new(Schedule, "Farm", "Collect Lance's schedule",
                "After meeting Lance at the volcano summit, leave one backpack slot free. Enter the farm on a dry morning by 10 am.",
                Volcano.Id, "event:" + Boat),
            [Boat] = new(Boat, "Farm", "Meet Marlon on the farm",
                "After receiving Lance's schedule, enter the farm by 11 am. Then go to the Adventurer's Guild.",
                "event:" + Schedule, "event:65360183", "order-guide:MarlonFay2"),
            [Wand] = new(Wand, "Farm", "Collect Lance's reward",
                "After the Monster Crops farmhouse visit, leave one backpack slot free and step onto the farm. Lance gives you the Diamond Wand directly.",
                "event:" + Highlands.Reward, "order-guide:Lance"),
            [Reception] = new(Reception, "Town", "Attend Olivia's reception",
                "After finishing Olivia's order, enter Pelican Town on a dry day between 10 am and 5 pm in years 1–20.",
                "order-guide:Olivia"),
            [Fertilizer] = new(Fertilizer, "Railroad", "Visit Susan at the Railroad",
                "After finishing Susan's order, go north from the Mountain to the Railroad on a dry day by 5 pm, outside winter.",
                "order-guide:Susan"),
            [Evening] = new(Evening, "Farm", "Meet Krobus on the farm",
                "After finishing Krobus's order, enter the farm from 8 pm on any evening except Friday. Check the Mines for the next visit.",
                "order-guide:Krobus", "event:1090508"),
            [Deed] = new(Deed, "Farm", "Check the vineyard deed",
                "Once the deed is recorded, have the host enter the farm by 10 am. Check the farmhouse from 10 pm that evening.",
                "order-guide:MorrisTod3", "event:746153085")
        };

    // Only the verified entry map may use the reserved slot. Apples needs
    // space to trigger the meeting even though the scene awards no item.
    internal static string? SlotMap(string pageId) => pageId switch
    {
        "event:" + Schedule or "event:" + Wand => "Farm",
        "event:" + ApplesStory.Meeting => ForestVisits.West,
        "event:" + FirstYear.Sophia => ExpandedFish.River,
        _ => null
    };

    internal static bool ReservesSlot(string pageId) => SlotMap(pageId) != null;

    // A missing patch can leave only the catalogue visible. Explain both
    // unlock paths there without lengthening the steps of an eligible trip.
    internal string Guide => Id == Boat ? BoatUnlock + "\n" + Advice : Advice;
    private const string BoatUnlock = "Reach 2–14 hearts with Lance, or obtain the Galaxy Sword, a completed movie theater and the Skull Key.";

    // Several patches replace the same key. The year and spouse variants
    // alter dialogue, while Susan's three seasons have different actual keys.
    public bool Matches(string map, string key, string season) => Map == map && Id switch
    {
        Schedule => key == Schedule + "/w sunny/c 1/t 600 1000",
        Wand => key == Wand + "/c 1",
        Boat => key == Boat + "/t 600 1100",
        Reception => key == Reception + "/w sunny/t 1000 1700",
        Fertilizer => season switch
        {
            "spring" => key == Fertilizer + "/w sunny/z winter/z fall/z summer/t 600 1700",
            "summer" => key == Fertilizer + "/w sunny/z winter/z spring/z fall/t 600 1700",
            "fall" => key == Fertilizer + "/w sunny/z winter/z spring/z summer/t 600 1700",
            _ => false
        },
        Evening => key == Evening + "/t 2000 2600/d Fri",
        Deed => key == Deed + "/t 600 1000/H",
        _ => false
    };

    // The game's Skull Key getter checks the host. The sword and theater
    // conditions use the current farmer's flags, just like the pack.
    internal static bool AlternateBoat(EventFacts f) => f.Mail("galaxySword") &&
        (f.Mail("ccMovieTheater") || f.Mail("ccMovieTheaterJoja")) && f.HostMail("HasSkullKey");

    internal string? Gate(EventFacts f) => Id switch
    {
        Schedule when !f.Seen(Volcano.Scene) => "Meet Lance at the volcano summit first.",
        Schedule when f.FreeSlots is not > 0 => "Leave one free backpack slot for Lance's schedule.",
        Wand when !f.Seen(Highlands.Reward) => "Enter the farmhouse after finishing Monster Crops first.",
        Wand when f.FreeSlots is not > 0 => "Leave one free backpack slot for the reward.",
        Boat when !f.Seen(Schedule) => "Receive Lance's schedule on the farm first.",
        Boat when f.Points("Lance") is not (>= 500 and < 3750) && !AlternateBoat(f) => BoatUnlock,
        Reception when !f.Mail("OliviaReception") => "Complete Olivia's order and wait for the reception notice.",
        Reception when f.Year is < 1 or > 20 => "The installed reception is available in years 1 through 20.",
        Fertilizer when !f.Mail("SusanQualityFertilizer") => "Finish Susan's fertilizer order first.",
        Fertilizer when f.Season is not ("spring" or "summer" or "fall") => "Visit between spring and fall.",
        // The spouse patch replaces the base dialogue for this same entry.
        // Both require the reward, and neither closes the ordinary visit.
        Evening when !f.Mail("GaveVoidSouls") => "Complete Krobus's order first.",
        Deed when !f.Host => "The host must make this visit.",
        Deed when !f.Mail("AuroraVineyardDeedOfLand") => "Finish the vineyard purchase and wait for the deed.",
        _ => null
    };
}
