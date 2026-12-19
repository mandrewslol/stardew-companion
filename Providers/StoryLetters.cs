using StardewValley;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private List<(string Mail,bool Inbox,string? Marker)>? activeLetters;
    private bool SilentMail(string key) => p.mailForTomorrow.Contains(key+"%&NL&%");

    private void DayMail(EventFacts facts,HashSet<string> reported,bool townBalloon)
    {
        if (!full && !p.mailbox.Any(key=>key!=null && DayLetter.ByMail.ContainsKey(key))) return;
        bool expanded=ExpandedRoutesInstalled(),ridge=ShrineInstalled();
        var definitions=DataLoader.Mail(Game1.content);
        bool reachable=UniqueLocation("Farm") && JournalVisited("Farm") && !JournalFestival &&
            RouteFacts.Fits(StoryLetter.Box,time,funds,RouteTravel.Approach(
                RouteFacts.Origin(Game1.currentLocation?.Name ?? ""),StoryLetter.Box,ReadTravelAccess()));
        foreach (var item in DayLetter.All)
        {
            if (item.Pack=="SVE" && !expanded || item.Pack=="RSV" && !ridge ||
                item.Mail=="willyBackRoomInvitation" && reported.Contains("3872126")) continue;
            bool inbox=p.mailbox.Contains(item.Mail);
            if (!full && !inbox || !definitions.TryGetValue(item.Mail,out var text) || string.IsNullOrWhiteSpace(text)) continue;
            var page=item.Observe(full,inbox,p.mailForTomorrow.Contains(item.Mail),Has(item.Mail),
                facts.FreeSlots>0 || !text.Contains("%item",StringComparison.OrdinalIgnoreCase),reachable,townBalloon,SilentMail(item.Mail));
            if (page==null) continue;
            if (page.Trip!=null) (activeLetters??=new()).Add((item.Mail,true,null));
            Pages.Add(page);
        }
    }
    private void StoryLetters(EventFacts facts,Dictionary<string,(bool Ready,EntryBlocks? Blocks)> keys,HashSet<string> reported)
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
            if (!keys.TryGetValue(l.Id,out var key) && !facts.Seen(l.Id)) continue;
            var status=new StoryLetter.Status(l.Pack=="SVE"?sve:age,
                mail.TryGetValue(l.Mail,out string? text) && !string.IsNullOrWhiteSpace(text),
                farm && (l.Place=="Farm" || home) && key.Ready && !JournalFestival,
                p.mailbox.Contains(l.Mail),p.mailForTomorrow.Contains(l.Mail),overhaul,olivia,conflict,
                facts.FreeSlots>0 || text!=null && !text.Contains("%item",StringComparison.OrdinalIgnoreCase),SilentMail(l.Mail));
            if (l.Observe(facts,status) is not { } page) continue;
            if (page.Trip is { } trip)
            {
                // Earlier scenes can interrupt a send condition, never a mailbox read.
                if (trip.Entry && key.Blocks!=null) page=page with {EntryBlocks=key.Blocks};
                int walk=RouteTravel.Approach(RouteFacts.Origin(Game1.currentLocation?.Name ?? ""),trip,ReadTravelAccess());
                int arrival=RouteFacts.StartMinute(trip,time,walk);
                int start=page.EntryStart(arrival);
                if (!farm || !RouteFacts.Fits(trip,time,funds,walk) || start>RouteFacts.Minutes(trip.Close)-trip.Minutes)
                    page=page with {Trip=null,EntryBlocks=null,GuideOnly=true,Action="",State=State.Check};
                else
                {
                    if (start>arrival)
                    {
                        // A grouped route may reach a different opening than a direct visit.
                        string advice=$"On a direct trip, aim to enter at {EntryBlocks.Time(start)}. Wait outside until then.";
                        page=page with {Steps=page.Steps!.Prepend("Wait outside until the entry window clears.").ToArray(),
                            Body=advice+"\n"+page.Body};
                    }
                    (activeLetters??=new()).Add((l.Mail,status.InMailbox,l.Id));
                }
            }
            reported.Add(l.Id);
            Pages.Add(page);
        }
    }
    private bool LetterChanged()
    {
        if (activeLetters==null) return false;
        foreach (var (mail,inbox,marker) in activeLetters)
        {
            var current=new LetterDelivery(p.mailbox.Contains(mail),p.mailForTomorrow.Contains(mail),Has(mail),SilentMail(mail));
            if (!current.Matches(inbox,marker==null ? null : p.eventsSeen.Contains(marker))) return true;
        }
        return false;
    }
}
