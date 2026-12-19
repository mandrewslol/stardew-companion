namespace StardewCompanion;

internal sealed partial class TaskBoard
{
    private Page? GoalPage(string id) => book?.Pages.GetValueOrDefault(id);

    private static string? CollectionPrefix(string id) => id switch
    {
        "perfection" => "perfection:",
        "perfection:shipping" => "ship:",
        "perfection:fishing" => "fish:",
        "perfection:cooking" => "cook:",
        "perfection:crafting" => "craft:",
        "perfection:monsters" => "slay:",
        "perfection:friendship" => "person:",
        "perfection:obelisks" or "perfection:clock" => "build:",
        "perfection:level" => "skill:",
        "perfection:stardrops" => "drop:",
        "perfection:walnuts" => "walnut:",
        "achievement:18" or "achievement:19" => "home",
        _ => null
    };

    private IEnumerable<string> OpenDonations()
    {
        if (travel?.Community != CommunityBranch.Open) yield break;
        foreach (var other in book!.Ordered)
            if (other.Subject == Subject.Bundles && other.BundleRoom != null && !other.Hidden && !other.GuideOnly &&
                other.Place == "CommunityCenter" && other.History == History.Incomplete && !other.PriorCompletion &&
                other.Id.StartsWith("bundle:", StringComparison.Ordinal)) yield return other.Id;
    }

    // Only traverse directed dependencies. Ordinary page links can point to
    // rewards, mutually exclusive choices, related villagers or later quests.
    private IEnumerable<string> GoalChildren(Page page)
    {
        if (page.Subject == Subject.Achievements && PerfectionRules.PersonalTracker(page.Id) is { } tracker &&
            page.Links?.Contains(tracker) == true) yield return tracker;
        if (page.RequiresEvent is { } scene && page.Subject == Subject.Events) yield return scene;
        if (page.GoalSteps != null)
            foreach (string step in page.GoalSteps)
            {
                if (step != "community:open") yield return step;
                else foreach (var other in OpenDonations()) yield return other;
            }
        if (CollectionPrefix(page.Id) is { } prefix && page.Links != null)
            foreach (string link in page.Links)
                if (link.StartsWith(prefix, StringComparison.Ordinal)) yield return link;
        if (page.Id == "quest:1" && travel?.Community != CommunityBranch.Open)
            yield return CommunityProgress.PersonalWizard;
        else if (page.Id is "quest:1" or "quest:26") yield return "community:next";
        string? room = page.Id switch
        {
            "unlock:bus" => "Vault", "unlock:greenhouse" => "Pantry", "unlock:minecarts" => "BoilerRoom", _ => null
        };
        if (room == null || page.History != History.Incomplete ||
            travel?.Community is CommunityBranch.Joining or CommunityBranch.Check) yield break;
        string project = "project:cc" + room;
        if (GoalPage(project) != null) { yield return project; yield break; }
        if (travel?.Community == CommunityBranch.Joja) yield break;
        if (book!.NeedsOpenRoom(room))
            foreach (var other in OpenDonations()) yield return other;
        foreach (var bundle in book.Ordered)
            if (bundle.BundleRoom == room && bundle.Subject == Subject.Bundles) yield return bundle.Id;
        if (GoalPage("community:next") != null) yield return "community:next";
    }
}
