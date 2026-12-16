using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace StardewCompanion;

internal sealed partial class CompanionConfig
{
    private sealed record RouteLine(string Heading, string Detail, string Button = "", Action? Select = null);
    private readonly List<RouteLine> routeRows = new();
    private int routeRevision, routesScroll;
    private bool routing, following, routeReady;
    private RoutePlan? preview;
    private string routeNotice = "";

    private void SelectRoute(RoutePlan? trip, bool current)
    {
        routesScroll = first;
        following = current;
        preview = trip;
        first = 0;
        routeNotice = "";
        Resize();
    }

    private void RebuildRoutes()
    {
        var board = session.Board;
        routeRevision = board.Revision;
        routeReady = session.RouteReady;
        routeRows.Clear();
        if (!routeReady)
        {
            routeRows.Add(new("Checking today's routes", "Waiting for the latest time, inventory and tasks."));
            return;
        }
        if (following)
        {
            preview = board.CurrentTrip;
            if (!board.HasTrip) following = false;
        }
        else if (preview != null)
        {
            var previous = preview;
            preview = board.Trips.FirstOrDefault(p => p.Existing == previous.Existing && p.Ids.SequenceEqual(previous.Ids));
            if (preview == null) { first = 0; routeNotice = "The available routes changed. Review the new list."; }
        }
        if (preview == null && !following)
        {
            if (board.HasTrip)
                routeRows.Add(new("Current route", board.CurrentTrip?.Estimate ?? "Paused. Review the remaining stops.",
                    "Review", () => SelectRoute(board.CurrentTrip, true)));
            foreach (var trip in board.Trips)
            {
                string prefix = trip.Existing ? "Active" : "Upcoming";
                routeRows.Add(new(prefix + "   /   " + trip.Title, trip.Estimate, "Preview", () => SelectRoute(trip, false)));
            }
            if (routeRows.Count == 0)
            {
                routeRows.Add(new("No combined trip right now", "Look for two ready stops with time to reach both."));
                routeRows.Add(new("Try again after a change", "Pick up supplies or enable more task categories."));
                routeRows.Add(new("Access matters", "Unknown paths and competing offers stay separate."));
            }
            return;
        }
        if (preview == null)
        {
            routeRows.Add(new("Your route is paused", board.TripMessage));
            routeRows.Add(new("Tracked tasks are safe", "A new scan can resume your route today."));
            return;
        }

        var plan = preview;
        var path = plan.Path;
        routeRows.Add(new(plan.Title, plan.Estimate));
        if (!following && board.HasTrip)
            routeRows.Add(new("Switching routes", "The previous tasks will stay in Active."));
        if (session.Partial)
            routeRows.Add(new("Partial scan", "Double-check your supplies and access to each stop."));
        void Paragraph(string heading, string body)
        {
            // Use the same font metrics and wrapping as the field guide.
            var parts = JournalMenu.Wrap(body, Inner - 80).ToArray();
            if (parts.Length > 0) routeRows.Add(new(heading, parts[0]));
            for (int j = 1; j < parts.Length; j += 2)
                routeRows.Add(new(parts[j], parts.ElementAtOrDefault(j + 1) ?? ""));
        }
        if (path.Pickups.Length > 0)
            Paragraph("Collect before leaving", string.Join("  >  ", path.Pickups.Select(RouteTravel.Label)));
        foreach (string line in plan.Packing) Paragraph("Bring", line);
        for (int i = 0; i < path.Order.Length; i++)
        {
            var page = path.Order[i];
            var facts = page.Trip!;
            string when = "~" + Rules.Time(path.Arrival[i]);
            string destination = RouteTravel.Label(facts.Map);
            string label = page.Action != "" ? page.Action : page.Title;
            routeRows.Add(new($"{i + 1}.  {label}", $"{when}   /   {destination}" +
                (facts.Close < 2600 ? "   /   by " + Rules.Time(facts.Close) : ""),
                following ? "Skip" : "", !following ? null : () =>
                {
                    if (board.SkipStop(page.Id)) { first = 0; Resize(); }
                }));
            string walk = plan.Walk(i);
            if (walk != "") Paragraph("Walk", walk);
            if (facts.Note != "") Paragraph("At " + destination, facts.Note);
        }
        routeRows.Add(new("Finish around " + Rules.Time(path.Finish),
            "Walking estimate versus separate trips. Allow for delays."));
    }

    private void DrawRouteRow(SpriteBatch b, Rectangle r, int n)
    {
        var entry = routeRows[n];
        int side = entry.Select == null ? 0 : Math.Min(122, r.Width / 3);
        int w = r.Width - 32 - side;
        if (entry.Select != null)
        {
            // A current stop has a Skip button. Reading its text must
            // never silently remove a stop from the route.
            if (!following)
            {
                if (r.Contains(mouse)) Fill(b, r, Glow);
                targets.Add((r, entry.Select));
            }
            Button(b, new(r.Right - side - 8, r.Center.Y - 21, side, 42), entry.Button, entry.Select, !following);
        }
        Text(b, new(r.X + 12, r.Y + 2, w, 30), entry.Heading, Ink);
        Text(b, new(r.X + 12, r.Y + 31, w, 29), entry.Detail, Leaf, .88f);
    }

    private void DrawRouteTitle(SpriteBatch b)
    {
        bool details = following || preview != null;
        int side = details ? Math.Min(174, Inner * 2 / 5) : 0;
        Text(b, new(Left, Top, Inner - side - 8, 44), following ? "Current route" :
            details ? "Trip preview" : "Routes", Bark, 1.16f);
        if (!details) return;
        var board = session.Board;
        Button(b, new(Left + Inner - side, Top, side, 44), following ? "End route" :
            board.HasTrip ? "Switch route" : preview?.Existing == true ? "Follow route" : "Add to Active", () =>
        {
            if (!session.RouteReady || routeRevision != board.Revision) { Resize(); return; }
            if (following)
            {
                board.EndTrip();
                preview = null;
                following = false;
                routeNotice = "Route ended. Your tasks stay in Active.";
                first = 0;
                Resize();
            }
            else if (preview != null && board.StartTrip(preview))
            {
                session.Overlay.StartRoute();
                if (session.Prefs.PanelVisible && !session.Prefs.Collapsed) exitThisMenu();
                else { following = true; first = 0; Resize(); }
            }
            else
            {
                preview = null;
                routeNotice = "Conditions changed. Review the available routes.";
                first = 0;
                Resize();
            }
        }, !following, routeReady);
    }

    private string RouteStatus()
    {
        if (routeNotice != "") return routeNotice;
        if (following && session.Board.TripMessage != "") return session.Board.TripMessage;
        if (following) return "Skip and End route keep your tasks in Active.";
        if (preview != null) return "Tracking never accepts or completes a quest.";
        return "Review the stops before starting a trip.";
    }
}
