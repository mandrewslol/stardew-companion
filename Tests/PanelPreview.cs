using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace StardewCompanion;

// The actual overlay draws into the recording batch used in the headless checks.
internal static class PanelPreview
{
    public static SpriteBatch[] CaptureRoutes()
    {
        Game1.uiViewport = (890, 810);
        var stock = new Stock();
        stock.Add(new("(O)24", 1, 0, -75, "Parsnip", "Farm", "Red farm chest", false));
        stock.Add(new("(O)18", 1, 0, -81, "Daffodil", "", "Bag", true));
        var need = Acquisition.FromStock(stock, "24", "Parsnip", 1, 0);
        var flower = Acquisition.FromStock(stock, "18", "Daffodil", 1, 0);
        var session = new Session(new Page[]
        {
            new("offer", Subject.Journal, "Help Wanted", "", State.Today, History.Incomplete,
                Action: "Read the Help Wanted board", Trip: new("Town", Choice: "board:Town", Note: RouteFacts.Board)),
            new("room", Subject.Bundles, "Spring Crops", "", State.Today, History.Incomplete,
                Action: "Donate to Spring Crops", Needs: new[] { need }, Options: 1, Trip: new("CommunityCenter")),
            new("delivery", Subject.Journal, "Flower request", "", State.Today, History.Incomplete,
                Action: "Bring Leah a Daffodil", Needs: new[] { flower }, Trip: new("Forest", 800, 1500, Note: RouteFacts.Moving))
        });
        session.Board.Publish(session.Book, new("Farm", 930, 12, stock, 1000, Season: "spring"));
        var settings = new Settings();
        var overlay = session.Overlay;
        var panel = PanelLayout.At(890, 810, settings.HudX, settings.HudY, false);
        SpriteBatch Draw()
        {
            var frame = new SpriteBatch();
            overlay.Draw(frame, settings, default);
            return frame;
        }
        var list = Draw();
        overlay.Click(new(panel.Row(0).X + 40, panel.Row(0).Y + 10));
        var expanded = Draw();
        var forage = new[] { "Forest" };
        Page Search(string id, string title, string item) => new(id, Subject.Journal, title, "", State.Blocked,
            History.Incomplete, Action: "Find " + item) { GatherToday = new[] {
                new Requirement("(O)" + id, item, 1, 0, 0, "", ForageMaps: forage) } };
        session.Board.Publish(new Index(new[] {
            Search("root", "A spring errand", "Wild Horseradish"),
            Search("leaf", "An afternoon snack", "Leek"),
            Search("bloom", "Garden request", "Dandelion")
        }), new("Farm", 1030, 12, new(), 1000, Season: "spring"));
        var group = Draw();
        overlay.Click(new(panel.Row(0).X + 40, panel.Row(0).Y + 10));
        return new[] { list, expanded, group, Draw() };
    }
}
