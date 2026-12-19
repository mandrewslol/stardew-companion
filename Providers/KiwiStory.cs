using StardewValley;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private KiwiStory.Progress? kiwiScan;
    private Page? kiwiIntroduction;
    private bool? kiwiCliff;
    private readonly HashSet<string> confirmedKiwi = new(StringComparer.Ordinal);

    private KiwiStory.Progress ReadKiwi()
    {
        var host = Game1.MasterPlayer;
        bool closed = !host.eventsSeen.Contains(NinjaHouse.Reopen) && NinjaFlag(host);
        p.friendshipData.TryGetValue("Kiwi", out var friend);
        bool found = Game1.characterData.TryGetValue("Kiwi", out var data);
        bool? social = found ? TaskAccess.Social(data!.CanSocialize, p.eventsSeen.Contains,
            host.eventsSeen.Contains, id => Game1.getAllFarmers().Any(farmer => farmer.eventsSeen.Contains(id))) : null;
        return new(friend?.Points, social, data?.CanSocialize == KiwiStory.SocialGate, closed,
            closed && Game1.IsMasterGame && Has(DaiaOrder.End));
    }

    private bool ReadKiwiCliff() => ShrineInstalled() && !JournalFestival && UniqueLocation(RidgeCalendar.Cliff) &&
        (JournalVisited(RidgeCalendar.Cliff) || CableVisit(RidgeVisits.Village));

    private bool KiwiCliff() => kiwiCliff ??= ReadKiwiCliff();

    internal bool KiwiChanged()
    {
        try { return kiwiScan.HasValue && kiwiScan.Value != ReadKiwi() || kiwiCliff.HasValue && kiwiCliff.Value != ReadKiwiCliff(); }
        catch (Exception ex) { Error("Ridgeside cliff refresh", ex); return true; }
    }
}
