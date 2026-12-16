namespace StardewCompanion;

internal static class CatalogStability
{
    public static void Run(Action<bool, string> check)
    {
        string? Recipe(string raw, bool cooking = false) => CatalogInput.Output(raw.Split('/'), cooking);
        check(Recipe("broken") == null && Recipe("x 1/y/  ") == null && Recipe("/y/A 2") == null &&
            Recipe("x 1/y/(O)") == null && Recipe("x 1/y/(BCA") == null &&
            Recipe("x 1/y/A -1") == null && Recipe("x 1/y/A 9999999999999") == null,
            "truncated recipes and invalid output quantities do not enter the source index");
        check(Recipe("x 1/y/A 2/true") == "(BC)A" && Recipe("x 1/y/A/true", true) == "(O)A" &&
            Recipe("x 1/y/(O)Pack.Dish 2/false") == "(O)Pack.Dish",
            "normal recipes retain explicit item types and cooking outputs");
        bool BadTrap(string raw) => CatalogInput.IncompleteTrap(raw.Split('/'));
        check(BadTrap("Fish/trap") && BadTrap("Fish/trap/1/2/  /6") &&
            !BadTrap("Fish/trap/1/2/ocean/6") && !BadTrap("Fish/50") && !BadTrap(""),
            "a truncated crab pot definition cannot fall through to rod directions");
        check(CatalogInput.GrowthDays(null) == null && CatalogInput.GrowthDays(Array.Empty<int>()) == null &&
            CatalogInput.GrowthDays(new[] { 4, -1 }) == null && CatalogInput.GrowthDays(new[] { 0, 0 }) == null &&
            CatalogInput.GrowthDays(new[] { int.MaxValue - 112, 1 }) == null &&
            CatalogInput.GrowthDays(new[] { 1, 0, 3 }) == 4,
            "unsafe growing periods are rejected while zero-length individual crop phases remain valid");
    }
}
