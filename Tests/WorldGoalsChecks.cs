namespace StardewCompanion;

internal static class WorldGoalsChecks
{
    public static void Run(Action<bool, string> check)
    {
        var projects = WorldGoals.Projects;
        check(projects.Length == 11 && projects.Select(p => p.Mail).Distinct().Count() == 11 &&
            projects.Sum(p => p.Cost) == 116, "Eleven one-time parrot projects cost 116 walnuts");
        check(projects.All(project => project.Prerequisite.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .All(flag => flag == "reachedCaldera" || projects.Any(x => x.Mail == flag && x.Key != project.Key))),
            "Perch prerequisites reference tracked projects or the volcano summit");
        check(WorldGoals.Missing(0, 6, _ => false).Count(id => id == "823") == 2 &&
            WorldGoals.Missing(6, 3, i => i == 6).SequenceEqual(new[] { "826", "825" }) &&
            WorldGoals.Missing(6, 3, _ => true).Length == 0, "Duplicate bones require separate slots and donations stay credited");
        check(WorldGoals.RequestWait(0, 1, 0) == 0 && WorldGoals.RequestWait(1, 22, 16) == 1 &&
            WorldGoals.RequestWait(2, 23, 16) == 0, "Only repeat requests wait seven days");
        check(WorldGoals.Request(89, 0, -1).Length == 0 && WorldGoals.Request(89, 2, 4).Length == 0,
            "A request must have a recorded season");
        bool valid = true;
        for (int seed = 0; seed < 32; seed++)
        for (int n = 0; n < 9; n++)
        for (int season = 0; season < 4; season++)
        {
            var items = WorldGoals.Request(seed, n, season);
            valid &= items.Length == 2 && items[0].Id != items[1].Id && items.All(item => item.Count > 0)
                && items.SequenceEqual(WorldGoals.Request(seed, n, season)) && (n switch
                {
                    0 => items[0].Count == 5 && items[1].Id == "SmokedFish",
                    1 => items[0].Id == "DriedFruit" && items[1].Id == "344" && items[0].Ingredient != items[1].Ingredient,
                    2 => items[0].Id == "DriedMushrooms" && items[1].Count == 5,
                    3 => items[0].Id == "350" && items[1].Id == "342" && items[0].Ingredient != items[1].Ingredient,
                    4 => items.All(x => x.Ingredient == ""),
                    _ => true
                });
        }
        check(valid, "Raccoon requests use a local reproducible stream with distinct items and preserve flavors");
        string Gate(bool host = true, int timer = 0, int gold = 500000, int wood = 950, bool first = true) =>
            WorldGoals.RobinGate(host, 3, true, false, timer, first, gold, 500000, wood, 950);
        check(Gate() == "" && Gate(false) != "" && Gate(timer: 1) != "" && Gate(gold: 499999) != "" &&
            Gate(wood: 949) != "" && Gate(first: false) != "" &&
            WorldGoals.RobinGate(true, 3, true, false, 0, true, 300000, 300000, 0, 0) == "",
            "Town upgrades require the host, funds, wood and no outstanding work");
    }
}
