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
    private Preparation? prep;
    private bool browsing;
    private string? anchor;

    private void ChooseTask(string id)
    {
        var board = session.Board;
        anchor = id;
        preview = board.FindTrip(id);
        prep = preview == null ? board.FindPrep(id) : null;
        if (preview == null && prep == null)
        {
            anchor = null;
            routeNotice = "No compatible partner yet. Check time, access and supplies.";
        }
        else
        {
            routesScroll = first;
            first = 0;
            routeNotice = "";
        }
        Resize();
    }
    private string routeNotice = "";

    private void SelectRoute(RoutePlan? trip, bool current)
    {
        routesScroll = first;
        following = current;
        anchor = null;
        prep = null;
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
            prep = board.CurrentPrep;
            if (!board.HasTrip) following = false;
        }
        else if (anchor != null)
        {
            var old = preview?.Ids ?? prep?.Order.Select(p => p.Id).ToArray() ?? Array.Empty<string>();
            if (preview != null) preview = board.FindTrip(anchor);
            else prep = board.FindPrep(anchor);
            var current = preview?.Ids ?? prep?.Order.Select(p => p.Id).ToArray() ?? Array.Empty<string>();
            if (!old.SequenceEqual(current))
            {
                anchor = null;
                first = routesScroll;
                preview = null;
                prep = null;
                routeNotice = "Groups changed. Pick a task again.";
            }
        }
        else if (preview != null)
        {
            var previous = preview;
            preview = board.Trips.FirstOrDefault(p => p.Existing == previous.Existing && p.Ids.SequenceEqual(previous.Ids));
            if (preview == null) { first = 0; routeNotice = "The available routes changed. Review the new list."; }
        }
        void Stop(Page p, string title, string detail)
        {
            routeRows.Add(new(title, detail, following ? "Skip" : "", !following ? null : () =>
            {
                if (board.SkipStop(p.Id)) { first = 0; Resize(); }
            }));
        }
        if (preview == null && prep == null && !browsing && board.CanRetry)
            routeRows.Add(new("Steps set aside", "No progress detected. Retry these steps today.", "Retry", () =>
            {
                board.RetryGuide();
                first = 0;
                routeNotice = "Checking these steps again.";
                Resize();
            }));
        if (prep != null)
        {
            routeRows.Add(new("Gather supplies", prep.Reason));
            routeRows.Add(new("Preparation only", "Check each requirement. No travel time or stock reserved."));
            for (int i = 0; i < prep.Order.Length; i++)
            {
                var page = prep.Order[i];
                Stop(page, $"{i + 1}.  {page.Title}", page.Action);
            }
            return;
        }
        if (preview == null && !following)
        {
            if (browsing)
            {
                foreach (var p in board.GroupChoices().OrderBy(p => p.Title, StringComparer.CurrentCultureIgnoreCase))
                    routeRows.Add(new(p.Title, p.Subject is Subject.Perfection or Subject.Achievements ?
                        "Group available steps for this goal" : p.Action, "Group", () => ChooseTask(p.Id)));
                if (routeRows.Count == 0) routeRows.Add(new("No other tasks today", "Try another category or return later."));
                return;
            }
            if (board.Walkthrough && !board.HasTrip)
                routeRows.Add(new("Walkthrough on", board.GuidePaused ? "Scan incomplete. Waiting for the next check." :
                    session.Partial ? "Some records are missing. Waiting for a verified step." :
                    "Waiting for a reachable stop or supplies to gather."));
            if (board.HasTrip)
                routeRows.Add(new("Current route", board.CurrentTrip?.Estimate ?? board.CurrentPrep?.Reason ?? "Paused. Review the remaining stops.",
                    "Review", () => SelectRoute(board.CurrentTrip, true)));
            foreach (var trip in board.Trips)
            {
                string prefix = trip.Mixed ? "Combined" : trip.Existing ? "Active" : "Upcoming";
                routeRows.Add(new(prefix + "   /   " + trip.Title, trip.Estimate, "Preview", () => SelectRoute(trip, false)));
            }
            if (routeRows.Count == 0)
            {
                routeRows.Add(new("No combined trip right now", "Look for two ready stops with time to reach both."));
                routeRows.Add(new("Try again after a change", "Pick up supplies or enable more task categories."));
                routeRows.Add(new("Access matters", "Unknown paths and competing offers stay separate."));
            }
            routeRows.Add(new("Walkthrough", board.Walkthrough ? "Using your enabled categories." : "Start guide fills Active as you finish each group."));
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
            routeRows.Add(new("Switching routes", "Manually tracked tasks stay in Active."));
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
            Paragraph("Collect before leaving", string.Join("  /  ", plan.Collect()));
        foreach (string line in plan.Packing) Paragraph("Bring", line);
        for (int i = 0; i < path.Order.Length; i++)
        {
            var page = path.Order[i];
            var facts = page.Trip!;
            string when = "~" + Rules.Time(path.Arrival[i]);
            string destination = RouteTravel.Label(facts.Map);
            string label = page.Action != "" ? page.Action : page.Title;
            Stop(page, $"{i + 1}.  {label}", $"{when}   /   {destination}" +
                (facts.Close < 2600 ? "   /   by " + Rules.Time(facts.Close) : ""));
            string walk = plan.Walk(i);
            if (walk != "") Paragraph("Travel", walk);
            if (facts.Note != "") Paragraph("At " + destination, facts.Note);
        }
        routeRows.Add(new("Finish around " + Rules.Time(path.Finish),
            "Travel estimate versus separate trips. Allow for delays."));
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
        bool details = following || preview != null || prep != null;
        int side = Math.Min(174, Inner * 2 / 5);
        var board = session.Board;
        if (!details)
        {
            int by = Math.Min(130, Inner / 3);
            Text(b, new(Left, Top, Inner - side - by - 16, 44), browsing ? "By task" : "Routes", Bark, 1.12f);
            Button(b, new(Left + Inner - side - by - 8, Top, by, 44), browsing ? "Routes" : "By task", () =>
            {
                browsing = !browsing;
                routeNotice = "";
                first = 0;
                Resize();
            });
            Button(b, new(Left + Inner - side, Top, side, 44), board.Walkthrough ? "Stop guide" : "Start guide", () =>
            {
                if (routeRevision != board.Revision || !session.RouteReady && !board.Walkthrough) { Resize(); return; }
                board.SetWalkthrough(!board.Walkthrough);
                routeNotice = board.Walkthrough ? "The guide will choose your next steps." : "Walkthrough off. Manual tasks kept.";
                browsing = false;
                first = 0;
                if (board.Walkthrough && board.HasTrip && session.Prefs.PanelVisible && !session.Prefs.Collapsed) exitThisMenu();
                else Resize();
            }, board.Walkthrough, board.Walkthrough || routeReady);
            return;
        }
        Text(b, new(Left, Top, Inner - side - 8, 44), following ? "Current route" :
            prep != null ? "Gathering" : "Trip preview", Bark, 1.16f);
        Button(b, new(Left + Inner - side, Top, side, 44), following ? board.Walkthrough ? "Stop guide" : "End route" :
            board.HasTrip ? "Switch route" : preview?.Existing == true ? "Follow route" : "Add to Active", () =>
        {
            if (!session.RouteReady || routeRevision != board.Revision) { Resize(); return; }
            if (following)
            {
                board.EndTrip();
                preview = null;
                prep = null;
                anchor = null;
                browsing = false;
                following = false;
                routeNotice = "Route ended. Manual tasks stay in Active.";
                first = 0;
                Resize();
            }
            else if (preview != null && board.StartTrip(preview) || prep != null && board.StartPrep(prep))
            {
                anchor = null;
                browsing = false;
                session.Overlay.StartRoute();
                if (session.Prefs.PanelVisible && !session.Prefs.Collapsed) exitThisMenu();
                else { following = true; first = 0; Resize(); }
            }
            else
            {
                preview = null;
                prep = null;
                anchor = null;
                routeNotice = "Conditions changed. Review the available routes.";
                first = 0;
                Resize();
            }
        }, !following, routeReady);
    }

    private string RouteStatus()
    {
        if (routeNotice != "") return routeNotice;
        if (following && session.Board.CanRetry) return "Steps set aside. Go back to Routes to retry.";
        if (following && session.Board.TripMessage != "") return session.Board.TripMessage;
        if (following && session.Board.Walkthrough) return "Skip for today. Stop guide keeps manual tasks.";
        if (following) return "Skip and End route keep your tasks in Active.";
        if (preview != null || prep != null) return "Tracking never accepts or completes a quest.";
        if (browsing) return "Pick a task to look for a compatible group.";
        return session.Board.Walkthrough ? "Walkthrough on. The next group goes to Active." : "Start guide to fill Active automatically.";
    }
}
