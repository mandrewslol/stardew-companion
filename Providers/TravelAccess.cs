using StardewValley;
using StardewValley.GameData.Minecarts;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    // The fishing selector and the final itinerary must use the same
    // observed shortcuts. Each scanner belongs to one observation only.
    private TravelAccess? observedTravel;
    internal TravelAccess ReadTravelAccess() => observedTravel ??= ObserveTravelAccess();

    private bool PlayerWarp(string from, string to)
    {
        if (!firstLocation.TryGetValue(from, out var location)) return false;
        foreach (var warp in location.warps)
            if (warp != null && !warp.npcOnly.Value && warp.TargetName == to) return true;
        return false;
    }

    private TravelAccess ObserveTravelAccess()
    {
        try
        {
            if (JournalFestival) return default;
            const string cliff = "Custom_Ridgeside_RSVCliff";
            const string summit = "Custom_AdventurerSummit";
            bool HostMail(string flag) => Game1.MasterPlayer.mailReceived.Contains(flag);
            GameLocation? Loaded(string name) => firstLocation.GetValueOrDefault(name);
            bool Connected(string a, string b) => PlayerWarp(a, b) && PlayerWarp(b, a);

            // Check existing player warps, never force a map load. SVE's
            // railroad link instead uses paired LoadMap tiles and event 1000077.
            bool original = Connected("Mountain", "Mine");
            bool ladder = Mod("FlashShifter.StardewValleyExpandedCP") && Loaded(summit) != null &&
                JournalVisited(summit) && JournalVisited("Railroad") && Utility.HasAnyPlayerSeenEvent("1000077");
            bool station = Mod("Rafseazz.RSVCP") && Mod("Rafseazz.RidgesideVillage") &&
                Connected("BusStop", CartStop.Cable.Map);
            bool cable = station && Connected(CartStop.Cable.Map, cliff) && Connected(cliff, CartStop.Heaps.Map);
            bool direct = !Mod("FlashShifter.StardewValleyExpandedCP") && JournalVisited("Railroad") &&
                InteriorAccess(SwampRoute.Swamp);
            var paths = RidgePaths();
            observedRidge = paths;
            bool emporium = EmporiumEntrance();
            observedEmporium = emporium;
            var access = new TravelAccess(CableCar: cable, SummitShortcut: ladder, OriginalMine: original,
                DirectSwamp: direct, HutExit: HutExit(), ReefEntrance: ReefEntrance(),
                FallsBridge: paths.Bridge, PondEntrance: paths.Pond,
                EmporiumDoor: emporium,
                VolcanoGate: SummitGate(Game1.currentLocation?.Name ?? ""));

            bool valley = HostMail("ccBoilerRoom");
            bool ridge = station && HostMail("RSV.FixedMinecart");
            bool train = ExpandedRoutesInstalled() && UniqueLocation("Railroad") && JournalVisited("Railroad") &&
                UniqueLocation(Pondwood.Station) && Utility.HasAnyPlayerSeenEvent(Pondwood.Unlock);
            if (!valley && !ridge && !train) return access;
            var networks = Data<Dictionary<string, MinecartNetworkData>>("Minecarts");
            CartStop? Ticket(string key)
            {
                if (!networks.TryGetValue(key, out var network) || network == null ||
                    !string.IsNullOrEmpty(network.UnlockCondition) || network.Destinations is not { Count: 1 } stops ||
                    stops[0] is not { } stop) return null;
                var tile = stop.TargetTile;
                return new(stop.Id, stop.TargetLocation, tile.X, tile.Y, stop.Condition, stop.Price);
            }
            if (train)
            {
                try { access = access with { PondwoodTrain = Pondwood.Tickets(Ticket("GrampletonSuburbs"), Ticket("Railroad"), InteriorTile) }; }
                catch (Exception ex) { Error("train signs", ex); }
            }
            bool Free(string key, string flag, CartStop expected)
            {
                if (Loaded(expected.Map) == null || !networks.TryGetValue(key, out var network) ||
                    network?.UnlockCondition != $"PLAYER_HAS_MAIL Host {flag} Received" ||
                    network.Destinations == null) return false;
                bool found = false;
                foreach (var stop in network.Destinations)
                {
                    if (stop?.Id != expected.Id) continue;
                    var tile = stop.TargetTile;
                    if (found || new CartStop(stop.Id, stop.TargetLocation, tile.X, tile.Y, stop.Condition, stop.Price) != expected)
                        return false;
                    found = true;
                }
                return found;
            }
            bool Valley(CartStop stop) => Free("Default", "ccBoilerRoom", stop);
            bool Ridge(CartStop stop) => Free("RSV.MinecartNetwork", "RSV.FixedMinecart", stop);
            valley = valley && Valley(CartStop.Bus) && Valley(CartStop.Town);
            ridge = ridge && Ridge(CartStop.Cable) && Ridge(CartStop.Heaps);
            return access with
            {
                ValleyCarts = valley,
                MineCarts = valley && (Has("landslideDone") || HostMail("landslideDone")) && Valley(CartStop.Mines),
                RidgeCarts = ridge,
                SummitFarmCarts = ridge && JournalVisited(CartStop.WestSummit.Map) && Ridge(CartStop.WestSummit)
            };
        }
        catch (Exception ex)
        {
            Error("travel access", ex);
            return default;
        }
    }
}
