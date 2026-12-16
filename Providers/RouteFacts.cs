using StardewValley;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    // These hints are valid for one scan only. A later prerequisite or
    // seasonal check can still veto the trip before publication.
    private readonly Dictionary<string, Trip> routeHints = new(StringComparer.Ordinal);
    private void RouteHint(string id, Trip trip) => routeHints[id] = trip;

    private void BuilderTrip(string id, string map, int price)
    {
        if (map == "WizardHouse")
            RouteHint(id, new(map, Minutes: 20, Choice: "construction", Cost: price, Note: "Confirm the site at the construction book."));
        else if (map == "ScienceHouse" && day % 7 != 2 && RecipientMap("Robin") == map)
            RouteHint(id, new(map, 900, day % 7 == 5 ? 1600 : 1700, 20, "construction", price,
                "Confirm Robin is at the counter and the site is free."));
    }

    private IEnumerable<int> Routes()
    {
        bool expanded = Mod("FlashShifter.StardewValleyExpandedCP");
        bool festival = JournalFestival;
        bool earlyShop = Has("willyHours");
        bool wednesday = day % 7 != 3 || Utility.HasAnyPlayerSeenEvent("191393");
        string here = Game1.currentLocation?.Name ?? "";
        var maps = locations.Select(l => l.Name).ToHashSet(StringComparer.Ordinal);
        bool Friends(string name, int points = 500) => p.friendshipData.TryGetValue(name, out var f) && f.Points >= points;
        bool HasAccess(string map, string id) => map switch
        {
            "CommunityCenter" => Game1.MasterPlayer.mailReceived.Contains("ccDoorUnlock") &&
                !Game1.MasterPlayer.mailReceived.Contains("JojaMember"),
            "AbandonedJojaMart" => id.StartsWith("bundle:", StringComparison.Ordinal) || id == "community:Store",
            "BoatTunnel" => Has("willyBackRoomInvitation") || Game1.MasterPlayer.mailReceived.Contains("willyBoatFixed"),
            "WizardHouse" => Has("wizardJunimoNote") || Has("canReadJunimoText") || JournalVisited(map) || id == "community:next",
            "Sewer" => p.hasRustyKey,
            "AdventureGuild" => Has("guildMember") || id == "quest:16" && Has("guildQuest"),
            "Custom_GE_MonsterResearchWing" => Has("guildMember") && p.eventsSeen.Contains("9280002"),
            "ElliottHouse" => Friends("Elliott"),
            "LeahHouse" => Friends("Leah"),
            _ => false
        };
        bool RsvDoor(string map) => map switch
        {
            "Custom_Ridgeside_PikaHouse" => season == "winter" || Friends("Pika"),
            "Custom_Ridgeside_BlairHouse" => Friends("Carmen"),
            "Custom_Ridgeside_MaddieHouse" => Friends("Maddie"),
            "Custom_Ridgeside_EzekielHouse" => Friends("Ezekiel"),
            "Custom_Ridgeside_LolaShed" => Friends("Lola", 2000),
            _ => false
        };
        for (int i = 0; i < Pages.Count; i++)
        {
            if (i % 100 == 99) yield return 0;
            var page = Pages[i];
            if (page.Trip != null || page.GuideOnly || page.Action == "" || page.History == History.Complete) continue;
            if (!routeHints.TryGetValue(page.Id, out var hint))
                hint = page.Subject switch
                {
                    Subject.Museum when page.Place == "ArchaeologyHouse" && page.Needs is { Length: 1 } =>
                        new("ArchaeologyHouse", Minutes: 10, Note: "Use the donation counter."),
                    Subject.Shipping when page.Place == "Farm" && page.Needs is { Length: 1 } =>
                        new("Farm", Note: "Use the shipping bin. Credit arrives overnight."),
                    Subject.Skills when page.Id.StartsWith("mastery:", StringComparison.Ordinal) =>
                        new("MasteryCave", Choice: "mastery", Note: "Choose one plaque."),
                    Subject.Unlocks when page.Id == "unlock:boat" && page.Needs is { Length: 1 } =>
                        new("BoatTunnel", Note: "Enter the back room through Willy's shop."),
                    Subject.Unlocks when page.Id == "unlock:skull" && here == "SkullCave" => new("SkullCave"),
                    Subject.Unlocks when page.Id == "unlock:guild" && p.mailbox.Contains("guildQuest") =>
                        new("Farm", Note: "Read the guild invitation in the mailbox."),
                    Subject.Secrets or Subject.Journal when page.Id is "forest:stump" or "quest:134" &&
                        page.Place == "Forest" && page.Needs is { Length: 1 } => new("Forest", Minutes: 20),
                    Subject.Calendar when page.Id.StartsWith("books:", StringComparison.Ordinal) =>
                        new("Town", Minutes: 10, Note: "Visit the stall. Purchases are separate."),
                    Subject.Cooking when page.RecipeAccess && page.Needs is { Length: > 0 } &&
                        p.homeLocation.Value == "FarmHouse" && p.houseUpgradeLevel.Value > 0 =>
                        new("FarmHouse", Note: "Use your kitchen."),
                    _ => null
                };
            if (hint == null || !maps.Contains(hint.Map)) continue;
            bool atMap = here == hint.Map;
            bool visited = JournalVisited(hint.Map);
            if (hint.Map == "FarmHouse" && p.homeLocation.Value != "FarmHouse" && !atMap) continue;
            bool restricted = HasAccess(hint.Map, page.Id) || visited && RsvDoor(hint.Map);
            var trip = RouteFacts.Access(hint, expanded, earlyShop, visited, atMap, festival, wednesday, day, restricted);
            if (trip == null || !RouteFacts.Fits(trip, time, funds)) continue;
            var routed = page with { Trip = trip };
            if (RouteFacts.Candidate(routed)) Pages[i] = routed;
        }
    }
}
