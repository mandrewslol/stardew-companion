using System.Text.Json;
using static StardewCompanion.GuideCategory;

namespace StardewCompanion;

internal static class GuideCategoryChecks
{
    private static Page Visit(Subject subject, string id) =>
        new(id, subject, id, "", State.Today, History.Incomplete, "Town", Action: "Visit " + id, Trip: new("Town"));

    private static readonly TravelState StateAtTown = new("Town", 1000, 8, new(), 0, Season: "spring")
        { FreeSlots = 4 };

    private static void Show(TaskBoard board, params Page[] pages) =>
        board.Publish(new Index(pages, dayOfMonth: StateAtTown.Day, here: StateAtTown.Origin), StateAtTown);

    private static bool Only(TaskBoard board, params Page[] expected) =>
        board.Rows.Length == expected.Length && expected.All(p => board.Rows.Any(r => r.Id == p.Id));

    public static void Run(Action<bool, string> check)
    {
        GuideCategory[] choices = [Progress, Relationships, Perfection];
        check(TaskBoard.Choices.Length == choices.Length && choices.ToHashSet().SetEquals(TaskBoard.Choices),
            "the checklist offers exactly three distinct purposes");
        Migration(check);

        var prefs = new Preferences();
        prefs.StartAutomaticPanel();
        var board = new TaskBoard(prefs);
        check(prefs.Walkthrough && board.Category == Progress, "a new farm starts with automatic progression");
        // Four separate crops are ready at the same stop. Their intended use
        // determines which pair belongs in the checklist.
        static Page Crop(Subject subject, string id, string action) =>
            new(id, subject, action, "", State.Today, History.Incomplete, "Farm", Action: action, Trip: new("Farm"));
        var bundle = Crop(Subject.Bundles, "bundle:root", "Pick a root for the Community Center");
        var farm = Crop(Subject.Farm, "farm:seed", "Pick a root for the seed maker");
        var shipment = Crop(Subject.Shipping, "ship:root", "Pick a root for shipping");
        var cooking = Crop(Subject.Cooking, "cook:soup", "Pick a root for soup");
        Show(board, shipment, bundle, cooking, farm);
        check(Only(board, bundle, farm) && board.Expand(bundle.Id),
            "Progress groups crops for the Community Center and farm at the same stop");
        board.SelectCategory(Perfection);
        check(Only(board, shipment, cooking) && board.Expanded == null && !board.Contains(bundle.Id),
            "Perfection replaces the previous trip and instructions with shipping and cooking at the same stop");
        board.SelectCategory(Relationships);
        check(Only(board) && !board.HasTrip, "an empty category cannot borrow a different category's route");
        board.SelectCategory(Progress);
        check(Only(board, bundle, farm), "returning to Progress restores the still-eligible pair");

        var tower = Visit(Subject.Buildings, "build:Example");
        var unrelated = Visit(Subject.Buildings, "build:Other");
        var goal = new Page("perfection:obelisks", Subject.Perfection, "Towers", "", History: History.Incomplete,
            Links: [tower.Id], GuideOnly: true);
        board.SelectCategory(Perfection);
        Show(board, goal, tower, unrelated);
        check(Only(board, tower), "a farm project can directly serve a missing Perfection goal");
        Show(board, goal with { History = History.Complete }, tower, unrelated);
        check(Only(board), "once the goal is complete it no longer brings in building plans");

        // Use one eligible visit per snapshot so the three-row limit cannot
        // conceal a row admitted by two different categories.
        (GuideCategory Category, Subject[] Subjects)[] groups =
        [
            (Progress, [Subject.Journal, Subject.Bundles, Subject.Unlocks, Subject.Farm, Subject.Buildings,
                Subject.Calendar, Subject.Events]),
            (Perfection, [Subject.Fishing, Subject.Shipping, Subject.Museum, Subject.Cooking, Subject.Crafting,
                Subject.Skills, Subject.Achievements, Subject.Perfection])
        ];
        foreach (var (owner, subjects) in groups)
        foreach (var subject in subjects)
        {
            var page = Visit(subject, "sample:" + subject);
            Show(board, page);
            foreach (var choice in choices)
            {
                board.SelectCategory(choice);
                check(board.Category == choice && (choice == owner ? Only(board, page) : Only(board)),
                    $"{subject} belongs only to {owner} when viewing {choice}");
            }
        }

        board.SelectCategory(Progress);
        var ivy = Visit(Subject.People, "person:Ivy");
        var max = Visit(Subject.People, "person:Max");
        var birthday = Visit(Subject.Calendar, "birthday:Ivy") with { Days = 0 };
        var visit = Visit(Subject.Events, "event:friend") with { Relationships = ["Ivy"] };
        var joint = Visit(Subject.Events, "event:friends") with { Relationships = ["Ivy", "Max"] };
        var calendar = Visit(Subject.Calendar, "books:local");
        var eventPage = Visit(Subject.Events, "event:public");
        Show(board, ivy, max, birthday, visit, joint, calendar, eventPage);
        board.TogglePerson("Ivy");
        check(board.Category == Progress && Only(board, calendar, eventPage),
            "selecting a person leaves public calendar and story visits in Progress");
        board.SelectCategory(Relationships);
        check(Only(board, birthday, visit),
            "the selected birthday replaces the regular visit and a joint event still needs both people");
        Show(board, ivy, max, visit, joint);
        check(Only(board, ivy, visit), "ordinary relationship visits honor individual choices");
        board.TogglePerson("Ivy");
        check(Only(board) && board.Category == Relationships, "deselecting the last person clears relationship visits");
        board.TogglePerson("Ivy");
        Show(board, ivy, max, joint);
        check(Only(board, ivy), "a shared event waits for the second selected person");
        board.TogglePerson("Max");
        check(Only(board, ivy, max, joint), "a shared event opens when every participant is selected");

        var secret = Visit(Subject.Secrets, "secret:local") with { Hidden = true };
        var hiddenFish = Visit(Subject.Fishing, "fish:local") with { Hidden = true };
        board.SelectCategory(Progress);
        Show(board, secret, hiddenFish);
        check(Only(board, secret), "Progress includes available exploration tasks on the first scan");
        board.SelectCategory(Perfection);
        check(Only(board, hiddenFish), "an eligible catch belongs to Perfection");
        var walnut = Visit(Subject.Secrets, "walnut:sample") with { Hidden = true };
        var stardrop = Visit(Subject.Secrets, "drop:sample") with { Hidden = true };
        var dig = Visit(Subject.Secrets, "secret:dig:4") with { Hidden = true };
        Show(board, secret, walnut, stardrop, dig);
        check(Only(board, walnut, stardrop, dig), "Perfection includes walnuts, their digs and stardrops");
        board.SelectCategory(Progress);
        check(Only(board, secret), "returning to Progress keeps collection goals separate");
    }

    private static void Migration(Action<bool, string> check)
    {
        static Preferences Legacy(params Subject[] enabled)
        {
            var prefs = new Preferences { CategoriesConfigured = true, FocusedPeople = ["Ivy"],
                PanelX = 78, PanelY = 105, PanelRows = 3, Collapsed = true };
            foreach (var subject in Enum.GetValues<Subject>())
                if (subject is not (Subject.Items or Subject.Storage or Subject.Secrets) && !enabled.Contains(subject))
                    prefs.HiddenSubjects.Add(subject.ToString());
            prefs.StartAutomaticPanel();
            return prefs;
        }
        var previous = Legacy(Subject.Cooking, Subject.Crafting, Subject.Shipping);
        check(previous.SelectedCategory == Perfection &&
            Legacy(Subject.Fishing).SelectedCategory == Perfection &&
            Legacy(Subject.People).SelectedCategory == Relationships &&
            Legacy(Subject.People, Subject.Calendar, Subject.Events).SelectedCategory == Relationships &&
            Legacy(Subject.Farm, Subject.Buildings).SelectedCategory == Progress,
            "a legacy selection within a single category migrates to that category");
        check(Legacy(Subject.Farm, Subject.Shipping).SelectedCategory == Progress &&
            Legacy().SelectedCategory == Progress, "mixed and empty legacy selections default to Progress");
        var board = new TaskBoard(previous);
        board.SelectCategory(Relationships);
        var path = Path.Combine(AppContext.BaseDirectory, "fixture-category.json");
        File.WriteAllText(path, JsonSerializer.Serialize(previous));
        var restored = JsonSerializer.Deserialize<Preferences>(File.ReadAllText(path))!;
        restored.StartAutomaticPanel();
        check(restored.SelectedCategory == Relationships && new TaskBoard(restored).Category == Relationships &&
            restored.FocusedPeople.SetEquals(["Ivy"]) && restored is { PanelX: 78, PanelY: 105, PanelRows: 3, Collapsed: true },
            "a saved choice survives reload with layout and people");
    }
}
