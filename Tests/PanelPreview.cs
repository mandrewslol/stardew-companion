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
        var need = Acquisition.FromStock(stock, "24", "Parsnip", 1, 0);
        var session = new Session(new Page[]
        {
            new("offer", Subject.Journal, "Help Wanted", "", State.Today, History.Incomplete,
                Action: "Read the Help Wanted board", Trip: new("Town", Choice: "board:Town", Note: RouteFacts.Board)),
            new("room", Subject.Bundles, "Spring Crops", "", State.Today, History.Incomplete,
                Action: "Donate to Spring Crops", Needs: new[] { need }, Options: 1, Trip: new("CommunityCenter")),
            new("delivery", Subject.Journal, "Town errand", "", State.Today, History.Incomplete,
                Action: "Talk to Lewis in town", Trip: new("Town", 800, 1500, Note: RouteFacts.Moving))
        });
        session.Board.Publish(session.Book, new("Farm", 930, 12, stock, 1000));
        var settings = new Settings();
        var overlay = session.Overlay;
        var panel = PanelLayout.At(890, 810, settings.HudX, settings.HudY, false);
        SpriteBatch Draw()
        {
            var frame = new SpriteBatch();
            overlay.Draw(frame, settings, default);
            return frame;
        }
        Draw();
        overlay.Click(new(panel.Caption.X + 6, panel.Caption.Y + 8));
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
        }, false), new("Farm", 1030, 12, new(), 1000));
        var group = Draw();
        overlay.Click(new(panel.Row(0).X + 40, panel.Row(0).Y + 10));
        return new[] { list, expanded, group, Draw() };
    }

    public static SpriteBatch[] Capture()
    {
        Game1.uiViewport = (1280, 720);
        var settings = new Settings();
        var session = new Session(new Page[]
        {
            new("request", Subject.Journal, "Winter produce", "", State.Now,
                Action: "Bring 2 yams to Robin", Hint: "1 carried, 1 stored",
                Steps: new[] { "Open the red farm chest.", "Take 1 more yam.",
                    "Go to the carpenter's shop.", "Give both yams to Robin.", "Claim the journal reward." }),
            new("room", Subject.Bundles, "Crafts Room", "", State.Today,
                Action: "Donate to Winter Foraging", Hint: "Crafts Room / 3 of 4"),
            new("catch", Subject.Journal, "Sunfish", "", State.Blocked, History.Incomplete,
                Action: "Bring a sunfish", Hint: "River, sunny days", Days: 2,
                Seasonal: new SeasonWindow(2, 2, "Spring", true)),
            new("mine", Subject.Unlocks, "Mines", "", State.Today,
                Action: "Reach mine floor 45", Hint: "Mine"),
            new("iron", Subject.Journal, "Iron bars", "", State.Now,
                Action: "Deliver 3 iron bars", Hint: "Already carrying"),
            new("board", Subject.Journal, "Town", "", State.Today,
                Action: "Check the Help Wanted board", Hint: "Town"),
            new("room2", Subject.Bundles, "River fish", "", State.Today,
                Action: "Donate to River Fish", Hint: "Fish Tank / 2 of 4"),
            new("spring", Subject.Bundles, "Spring forage", "", State.Blocked, History.Incomplete,
                Action: "Prepare Spring Foraging", Hint: "Crafts Room", Days: 2,
                Seasonal: new SeasonWindow(2, 2, "Spring", true))
        });
        session.Prefs.TaskIds.AddRange(new[] { "request", "room", "mine", "catch" });
        session.Board.Sync(session.Book);
        var overlay = new TaskOverlay(session);
        var panel = PanelLayout.At(1280, 720, settings.HudX, settings.HudY, false);
        SpriteBatch Render()
        {
            var batch = new SpriteBatch();
            overlay.Draw(batch, settings, default);
            return batch;
        }
        SpriteBatch Press(Box box)
        {
            overlay.Click(new Point(box.X + box.Width / 2, box.Y + box.Height / 2));
            return Render();
        }
        int Slot(string id)
        {
            int slot = Array.FindIndex(session.Board.Active, task => task.Id == id);
            if (slot < 0 || slot >= panel.Capacity) throw new InvalidOperationException("Expected a visible preview task.");
            return slot;
        }
        var upcoming = Render();
        var seasonal = Press(panel.Active);
        var crossed = Press(panel.Eye(Slot("catch")));
        Press(panel.Eye(Slot("catch")));
        var active = Press(panel.Row(Slot("request")));
        Press(panel.Upcoming);
        Press(panel.Gear);
        return new[] { upcoming, active, seasonal, crossed, Render() };
    }
}
