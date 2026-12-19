using StardewValley;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    // The location index may be several updates old. A duplicate actor,
    // transfer in progress or an active controller invalidates the sighting.
    private int ObservedWindow(string person, string map, int close)
    {
        if (!RouteFacts.ValidClock(close) || !UniqueLocation(map) || !npcs.TryGetValue(person, out var npc) ||
            npcMaps.GetValueOrDefault(person) != map || npc.IsInvisible || npc.isSleeping.Value ||
            npc.controller != null || npc.isMovingOnPathFindPath.Value || npc.queuedSchedulePaths is { Count: > 0 }) return 0;
        bool found = false;
        foreach (var actor in firstLocation[map].characters)
        {
            if (actor?.Name != person) continue;
            if (found || !ReferenceEquals(actor, npc)) return 0;
            found = true;
        }
        // Only the keys of the existing schedule. Never load a schedule,
        // inspect path positions or ask the NPC to advance its route.
        return found ? GroupHints.PresenceEnd(time, close, false, npc.Schedule?.Keys) : 0;
    }

    // These lookup keys and references are discarded with the scanner.
    private Dictionary<NpcMeeting, (string Person, string Map)>? meetingChecks;

    private NpcMeeting? MeetingPosition(string person, string map)
    {
        if (!npcs.TryGetValue(person, out var npc) || npcMaps.GetValueOrDefault(person) != map) return null;
        // Use the backing vectors, as in DistanceTo. Character.TilePoint and
        // the NetPosition accessors can process pending events.
        var position = npc.position.Field.Value / Game1.tileSize;
        (float X, float Y)? here = null;
        if (Game1.currentLocation?.Name == map)
        {
            var player = p.position.Field.Value / Game1.tileSize;
            here = (player.X, player.Y);
        }
        return NpcMeeting.Observe(position.X, position.Y, here);
    }

    private Trip MeetingTrip(string person, Trip visit)
    {
        if (MeetingPosition(person, visit.Map) is not { } point) return visit with { Close = 0 };
        (meetingChecks ??= new(ReferenceEqualityComparer.Instance))[point] = (person, visit.Map);
        return point.Attach(visit, time);
    }

    // Discard a stale stop without discarding every other task or forcing
    // the entire scan to retry whenever one villager walks away.
    private void ReviewMeetings()
    {
        if (meetingChecks == null) return;
        for (int i = 0; i < Pages.Count; i++)
        {
            var page = Pages[i];
            if (page.Trip is not { Meeting: { } point } trip) continue;
            if (meetingChecks.TryGetValue(point, out var sighting) && sighting.Map == trip.Map &&
                ObservedWindow(sighting.Person, trip.Map, trip.Close) >= trip.Close &&
                MeetingPosition(sighting.Person, trip.Map) is { } now && point.StillNear(now))
            {
                if (point == now) continue;
                var revised = now.Attach(trip, time);
                if (RouteFacts.Fits(revised, time, funds))
                {
                    Pages[i] = page with { Trip = revised, Gift = page.Gift is { } gift ? gift with { Visit = revised } : null };
                    continue;
                }
            }
            Pages[i] = page with { Trip = null, Gift = null };
        }
    }
}
