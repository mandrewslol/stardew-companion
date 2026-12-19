namespace StardewCompanion;

internal static class MarlonLetterChecks
{
    internal static void Run(Action<bool, string> check)
    {
        var status = new StoryLetter.Status(true, true, true, false, false, false, false, false, true);
        EventFacts Facts(int? original, int? expanded) => new(2, "spring", 7, 900, 120, 5000, 1000, true, null,
            _ => false, _ => false, key => key switch
            {
                "Marlon" => original,
                "MarlonFay" => expanded,
                _ => null
            }, _ => 0, id => id, _ => 0, _ => false, false) { Festival = false };
        var visits = new List<Page>();
        for (int i = 1; i <= 5; i++)
        {
            int target = i * 500;
            var letter = StoryLetter.All.Single(l => l.Id == (1337000 + i).ToString());
            var start = letter.Observe(Facts(target, null), status)!;
            check(letter.Person == "Marlon" && letter.Before == $"f Marlon {target}" &&
                start is { Hidden: true, Trip.Entry: true, Relationships: ["Marlon"], Links: ["person:Marlon"] } &&
                StoryLetter.Valid(start) && letter.Observe(Facts(target, 0), status)?.Trip == start.Trip,
                "original Marlon friendship unlocks its own supply letter " + i);
            check(letter.Observe(Facts(null, 2500), status) == null &&
                letter.Observe(Facts(target - 1, 2500), status) == null &&
                !StoryLetter.Valid(start with { Relationships = ["MarlonFay"] }),
                "Expanded friendship cannot replace the original key for supply letter " + i);
            var sent = Facts(null, 2500) with { Seen = id => id == letter.Id };
            check(letter.Observe(sent, status with { InMailbox = true, Ready = false }) is
                { Trip.Entry: false, Relationships: ["Marlon"], Hidden: true } &&
                letter.Observe(sent with { Mail = id => id == letter.Mail }, status) is
                { History: History.Complete, Trip: null },
                "real delivery and receipt evidence survives a changed relationship " + i);
            visits.Add(start);
        }

        var original = new Page("person:Marlon", Subject.People, "Marlon", "");
        var expanded = original with { Id = "person:MarlonFay" };
        var prefs = new Preferences { CategoriesConfigured = true, SelectedCategory = GuideCategory.Relationships };
        var board = new TaskBoard(prefs);
        var travel = new TravelState("Town", 900, 7, new Stock(), 1000);
        void Show(Page a, Page b) =>
            board.Publish(new Index(visits.Append(a).Append(b), dayOfMonth: 7, here: "Town"), travel);
        Show(original, expanded);
        check(board.People.Length == 2 && board.People.Contains(("Marlon", "Marlon (base)")) &&
            board.People.Contains(("MarlonFay", "Marlon (SVE)")) && board.Upcoming.Length == 0,
            "the focus roster distinguishes two known characters sharing a displayed name");
        board.TogglePerson("MarlonFay");
        check(board.Upcoming.Length == 0, "focusing Expanded Marlon never selects the original's letters");
        board.TogglePerson("Marlon");
        check(visits.All(p => board.Active.Concat(board.Upcoming).Any(row => row.Id == p.Id)),
            "the separate original focus permits all five qualifying visits");
        check(board.Rows is [{ Together: 1 }] && board.Rows[0].Cue.StartsWith("5 goals / "),
            "all five supply letters can share a single return to the farm");
        board.SelectCategory(GuideCategory.Progress);
        check(board.Rows.Length == 0 && board.Upcoming.Length == 0, "Progress excludes personal supply letters");
        board.SelectCategory(GuideCategory.Relationships);
        Show(original with { Hidden = true }, expanded);
        check(board.People is [("MarlonFay", "Marlon")] && board.Rows.Length == 0,
            "an unknown original Marlon leaves the displayed name unchanged and cannot supply letters");
        Show(original, expanded with { Hidden = true });
        check(board.People is [("Marlon", "Marlon")], "a hidden Expanded record leaves the displayed name unchanged");
        Show(original, expanded with { Title = "Guild Captain" });
        check(board.People.Contains(("Marlon", "Marlon")) && board.People.Contains(("MarlonFay", "Guild Captain")),
            "distinct installed labels need no qualifier");
    }
}
