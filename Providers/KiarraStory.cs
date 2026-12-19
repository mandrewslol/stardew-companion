using StardewValley;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private KiarraStory.Progress? kiarraScan;

    private KiarraStory.Progress ReadKiarra()
    {
        const string name = "Kiarra";
        p.friendshipData.TryGetValue(name, out var friend);
        npcs.TryGetValue(name, out var npc);
        return new(friend?.Points, friend?.IsDating() == true, p.spouse == name, friend?.IsMarried() == true,
            p.DialogueQuestionsAnswered.Contains(KiarraStory.Oppose),
            p.DialogueQuestionsAnswered.Contains(KiarraStory.Support),
            Game1.MasterPlayer.eventsSeen.Contains("502261"),
            Game1.characterData.TryGetValue(name, out var data) ? data.CanBeRomanced : null, npc?.datable.Value);
    }

    internal bool KiarraChanged()
    {
        try { return kiarraScan.HasValue && kiarraScan.Value != ReadKiarra() || KiarraDoorsChanged(); }
        catch (Exception ex) { Error("Ridgeside friendship refresh", ex); return true; }
    }
}
