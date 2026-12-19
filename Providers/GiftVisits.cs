using StardewValley;
using StardewValley.Quests;
using StardewValley.SpecialOrders;
using StardewValley.SpecialOrders.Objectives;
using StardewValley.Tools;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private int giftQuest = -1, giftOrder = -1;
    private List<GiftRecipient>? giftRecipients;

    private void ObserveGifts(string key, string name, NPC npc, string map, int close, bool birthday, string tastes)
    {
        if (giftQuest < 0 && giftOrder < 0 || prefs.HiddenSubjects.Contains(nameof(Subject.People)) ||
            !prefs.FocusedPeople.Contains(key) || prefs.Dismissed.Contains("person:" + key) ||
            JournalFestival || LocalWeather(map).Green != false || npc.SimpleNonVillagerNPC || npc.controller != null ||
            key == "Dwarf" && !Game1.MasterPlayer.mailReceived.Contains("HasDwarvishTranslationGuide"))
            return;
        // A quest delivery can consume the selected item before ordinary gifting.
        if (p.team.specialOrders.Any(order => order?.questState.Value == SpecialOrderStatus.InProgress &&
                order.objectives.Any(part => part is DeliverObjective d && d.targetName.Value == key &&
                    d.currentCount.Value < d.maxCount.Value))) return;
        var fields = tastes.Split('/');
        string[] Personal(int index) => (fields.ElementAtOrDefault(index) ?? "")
            .Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Rules.ObjectId).Distinct()
            .Where(id => GiftVisit.Ordinary(id) && stock.Count(id) > 0 &&
                Game1.objectData.TryGetValue(id[3..], out var obj) && obj.CanBeGivenAsGift &&
                !p.questLog.Any(q => q is ItemDeliveryQuest d && !d.completed.Value && !d.destroy.Value &&
                    d.target.Value == key && d.ItemId.Value is { Length: > 0 } item &&
                    (item.StartsWith('-') || Rules.ObjectId(item) == id))).ToArray();
        var loves = Personal(1);
        var likes = giftQuest >= 0 ? Personal(3) : Array.Empty<string>();
        if (loves.Length + likes.Length == 0) return;
        (giftRecipients ??= new()).Add(new(key, name, MeetingTrip(key, new(map, Close: close, Choice: "social:" + key,
            Note: RouteFacts.Moving)), birthday, loves, likes));
    }

    private void PublishGifts()
    {
        if (giftRecipients == null) return;
        string here = RouteFacts.Origin(Game1.currentLocation?.Name ?? "");
        var state = new TravelState(here, time, day, stock, funds, Access: ReadTravelAccess());
        var permit = AccessChecks(here, Carried<Axe>());
        var people = new List<GiftRecipient>();
        foreach (var person in giftRecipients)
            if (permit(person.Visit, "person:" + person.Key) is { } trip)
                people.Add(person with { Visit = trip });
        var matches = GiftVisit.Match(people, state, giftOrder >= 0).ToArray();
        if (matches.Length == 0 && giftQuest >= 0 && giftOrder >= 0)
            matches = GiftVisit.Match(people, state, false).ToArray();
        if (matches.Length == 0) return;
        var byKey = matches.ToDictionary(m => m.Key, StringComparer.Ordinal);
        for (int i = 0; i < Pages.Count; i++)
        {
            var page = Pages[i];
            GiftVisit visit;
            if (i == giftQuest || i == giftOrder) visit = matches[0];
            else
            {
                string? key = page.Subject switch
                {
                    Subject.People when page.Id.StartsWith("person:", StringComparison.Ordinal) => page.Id[7..],
                    Subject.Calendar when page.Id.StartsWith("birthday:", StringComparison.Ordinal) => page.Id[9..],
                    _ => null
                };
                if (key == null || !page.Active || !byKey.TryGetValue(key, out var match)) continue;
                visit = match;
            }
            Pages[i] = visit.Project(page, ForTask(visit.Item, 1));
        }
    }
}
