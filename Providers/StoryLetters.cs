using StardewValley;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private List<(StoryLetter Letter,bool Inbox)>? activeLetters;
    private void StoryLetters(EventFacts facts,Dictionary<string,bool> keys,HashSet<string> reported)
    {
        bool sve=ExpandedRoutesInstalled();
        bool age=helper.ModRegistry.Get("supert.adventureguildexpanded")?.Manifest.Version.ToString()=="2.3.2";
        if (!sve && !age) return;
        bool home=p.homeLocation.Value=="FarmHouse" && UniqueLocation("FarmHouse");
        bool farm=UniqueLocation("Farm") && JournalVisited("Farm");
        bool overhaul=Mod("Aimon111.WitchSwampOverhaulCP");
        bool olivia=p.friendshipData.TryGetValue("Olivia",out var f) && f.Status==FriendshipStatus.Dating;
        bool conflict=new[]{"blueChoice","redChoice","purpleChoice"}.Count(Has)>1;
        var mail=DataLoader.Mail(Game1.content);
        foreach (var l in StoryLetter.All)
        {
            if (!keys.ContainsKey(l.Id) && !facts.Seen(l.Id)) continue;
            var status=new StoryLetter.Status(l.Pack=="SVE"?sve:age,
                mail.TryGetValue(l.Mail,out string? text) && !string.IsNullOrWhiteSpace(text),
                farm && (l.Place=="Farm" || home) && keys.GetValueOrDefault(l.Id) && !JournalFestival,
                p.mailbox.Contains(l.Mail),p.mailForTomorrow.Contains(l.Mail),overhaul,olivia,conflict,
                facts.FreeSlots>0 || text!=null && !text.Contains("%item",StringComparison.OrdinalIgnoreCase));
            if (l.Observe(facts,status) is not { } page) continue;
            if (page.Trip is { } trip)
            {
                if (!farm || !RouteFacts.Fits(trip,time,funds,
                    RouteTravel.Approach(RouteFacts.Origin(Game1.currentLocation?.Name ?? ""),trip,ReadTravelAccess())))
                    page=page with {Trip=null,GuideOnly=true,Action="",State=State.Check};
                else (activeLetters??=new()).Add((l,status.InMailbox));
            }
            reported.Add(l.Id);
            Pages.Add(page);
        }
    }
    private bool LetterChanged() => activeLetters!=null && activeLetters.Any(a=>
        p.eventsSeen.Contains(a.Letter.Id)!=a.Inbox || p.mailbox.Contains(a.Letter.Mail)!=a.Inbox ||
        !a.Inbox && Has(a.Letter.Mail) || p.mailForTomorrow.Contains(a.Letter.Mail));
}
