using StardewCompanion;
using Index = StardewCompanion.Index;

if (args is ["--realm", var file])
{
    SpiritWalk.Verify(file);
    return;
}
if (args is ["--journal-routes", ..])
{
    if (args.Length != 5) throw new ArgumentException("Expected journal, item, selection and harvest evidence files.");
    JournalRouteAudit.Run(args[1], args[2], args[3], args[4]);
    return;
}

int count = 0;
void Check(bool ok, string name)
{
    if (!ok) throw new Exception("Failed " + name);
    count++;
}
(State State, string Action) Beets(int bag, int? stored, int time = 1400, bool? access = true)
    => Rules.Delivery(10, bag, stored, "farmhouse chest", Rules.Window(time, 900, 1700, access));
Check(Beets(2, 8).Action.Contains("Retrieve 8 from farmhouse chest"), "retrieve");
Check(Beets(10, 0).Action == "Deliver now.", "deliver");
Check(Beets(2, 5).Action.Contains("Find 3"), "missing");
Check(Beets(10, 0, 1700).State == State.Blocked, "closed");
Check(Beets(2, null).State == State.Check, "unknown inventory");
Check(Beets(10, 0, 1400, null).State == State.Check, "unknown destination");
var pages = new[] {
    new Page("quest:3", Subject.Journal, "Beets", "Deliver", Links:new[]{"item:(O)284","concealed"}),
    new Page("item:(O)284", Subject.Items,"Beet","Root",Links:new[]{"quest:3"}),
    new Page("concealed",Subject.Events,"SENTINEL","SENTINEL",Place:"SENTINEL",Hidden:true,Item:"SENTINEL"),
    new Page("r:pack.x_1",Subject.Journal,"Repeat","Today",State.Now,History.Complete)
};
var prefs = new Preferences();
prefs.Pins.Add("concealed");
var index = new Index(pages, false);
Check(index.Ordered.Length == 3 && index.Neighbors("quest:3", prefs).Single().Id == "item:(O)284",
    "reciprocal links appear once without disclosing hidden neighbors");
Check(!index.Filter(prefs, View.All, null, "SENTINEL", "").Any() && !index.Filter(prefs, View.Pinned, null, "", "").Any(), "spoiler");
Check(index.Pages["quest:3"].History == History.Unknown && !new Index(pages.Skip(1), false, index).Pages.ContainsKey("quest:3"), "absent quest");
Check(index.Filter(prefs, View.Complete, null, "", "").Single().Active, "repeatable");
Check(new Index(pages, true).Pages.Count == 4 && new Index(pages, false).Pages.Count == 3, "session reset");
Check(Rules.Time(600) == "6:00 am" && Rules.Time(1210) == "12:10 pm" && Rules.Time(2510) == "1:10 am", "game time");
Check(Rules.Window(850, 900, 1700) == State.Today && Rules.Window(900, 900, 1700) == State.Now, "window");
Check(index.New.Count == 0, "no load alert");
var changed = new Index(pages.Append(new Page("offer", Subject.Journal, "Offer", "Town", State.Today)), false, index);
Check(changed.New.SetEquals(new[] { "offer" }), "new offer");
Check(new Index(pages, false).New.Count == 0, "new session");
Check(!index.Filter(prefs, View.Dismissed, null, "", "").Any(), "initial restore list");
prefs.Pin("quest:3");
Check(index.Filter(prefs, View.Pinned, null, "", "").Single().Title == "Beets", "pin isolation");
prefs.Dismiss("quest:3");
Check(!index.Filter(prefs, View.All, Subject.Journal, "beets", "").Any() &&
      index.Filter(prefs, View.Dismissed, null, "", "").Single().History == History.Unknown, "dismissed history");
prefs.Dismiss("quest:3");
Check(index.Filter(prefs, View.All, Subject.Journal, "beets", "").Single().Id == "quest:3", "restore");
Check(index.Ordered.Select(x => x.Title).SequenceEqual(new[] { "Beet", "Beets", "Repeat" }), "neutral order");
var tmp = Path.Combine(AppContext.BaseDirectory, "fixture-preferences.json");
File.WriteAllText(tmp, System.Text.Json.JsonSerializer.Serialize(prefs));
var copied = System.Text.Json.JsonSerializer.Deserialize<Preferences>(File.ReadAllText(tmp))!;
Check(copied.Pins.SetEquals(prefs.Pins) && copied.Dismissed.SetEquals(prefs.Dismissed), "preference round trip");
Check(!index.Filter(copied, View.Pinned, null, "", "").Any(), "hidden pins on reload");
var stock = new Stock();
var bin = new object();
Check(stock.Visit(bin) && !stock.Visit(bin) && stock.Visit(new object()), "container identity");
stock.Add(new("(O)284", 2, 0, -75, "Beet", "", "Backpack", true));
stock.Add(new("(O)284", 8, 2, -75, "Beet", "Farm", "Farm chest [1,2]", false));
Check(stock.Count("284") == 10 && stock.Count("(O)284", 2) == 8 && stock.Bag("284") == 2, "qualified quantity");
Check(stock.Count("-75") == 10 && stock.Bag("-75", 2) == 0 && stock.Count("284", 4) == 0, "quality and category");
Check(stock.Summary("284").Contains("Farm chest [1,2]") && stock.Summary("284").Contains("8 stored"), "retrieval location");
stock.Add(new("(O)495", 4, 0, -74, "Spring Seeds", "Town", "Town chest", false));
Check(stock.Count("-777") == 4, "wild seed category");
stock.Complete = false;
Check(stock.Summary("284").Contains("could not be checked"), "partial coverage");
var search = new Index(new[]{new Page("stock:(O)284",Subject.Storage,"Beet x10","Farm chest",Place:"Town|Farm"),
    new Page("x",Subject.Journal,"Summer request","Carry beets",State.Now,History.Incomplete,"Farm")}, false);
Check(search.Filter(prefs, View.All, null, "where are my beets?", "Farm").Single().Subject == Subject.Storage, "inventory question");
Check(search.Filter(prefs, View.All, null, "what can I do here today?", "Farm").Single().Id == "x", "location question");
Check(search.Filter(prefs, View.All, null, "what am I missing?", "Farm").Single().Id == "x", "missing question");
Check(search.Filter(prefs, View.Here, null, "", "Town").Count() == 1 && !search.Filter(prefs, View.Here, null, "", "Mine").Any(), "map filter");
Check(Conditions.CanGive(0, 2, true, false) && !Conditions.CanGive(1, 1, true, true) && !Conditions.CanGive(0, 2, false, false), "birthday exception");
Check(Conditions.Duration(1) == "Last day", "deadline");
Check(!Conditions.TooLate(24, 4, false, false) && Conditions.TooLate(25, 4, false, false) &&
    !Conditions.TooLate(27, 9, true, false) && !Conditions.TooLate(27, 9, false, true), "last planting day");
Check(Conditions.BundleProgress(7, "6", new[] { true, true, true, true, true, true, false, false }) == (6, 6), "six choices");
Check(Conditions.BundleProgress(3, "", new[] { true, false, false, true, true }) == (3, 1), "padded bundle flags");
var seen = new HashSet<string> { "15389722", "first", "7502582", "8050109" };
Check(Rules.Board("", seen.Contains, false, 58) && !Rules.Board("RSVTownSO", seen.Contains, false, 58), "separate boards");
seen.Add("75160207");
Check(Rules.Board("RSVTownSO", seen.Contains, false, 58) && !Rules.Board("RSVNinjaSO", seen.Contains, false, 58), "village unlocked");
Check(!Rules.Board("Qi", seen.Contains, false, 58) && Rules.Board("Qi", seen.Contains, true, 58) && !Rules.Board("other", seen.Contains, true, 58), "unknown board");
Check(!EventRules.Grove(seen.Contains, x => x == "galaxySword"), "SVE missing event");
seen.Add("6951319");
Check(EventRules.Grove(seen.Contains, x => x == "galaxySword") && !EventRules.Grove(seen.Contains, _ => false), "SVE full chain");
EventFacts facts = new(2, "summer", 14, 1400, 100, 50000, 6000, true, null, seen.Contains, x => x == "RSV.FixedMinecart",
    who => who == "Friend" ? 800 : null, id => stock.Bag(id), id => id, id => id == "348" ? 500 : 0, _ => false, true);
Route? Route(string conditions, bool? rain = false) => EventRules.Read(facts, "Town", conditions.Split('/'), rain);
Check(Route("f Friend 750/t 1200 1400/w sunny") is { Safe: true, State: State.Now }, "event end included");
Check(Route("f Friend 1000")?.State == State.Blocked && Route("f Stranger 100")?.Safe == false, "friendship gate");
Check(Route("e first alt/e second")?.State == State.Blocked && Route("e absent first")?.State == State.Now, "event alternatives");
Check(Route("k first")?.State == State.Blocked && Route("!e first")?.State == State.Blocked, "negation");
Check(Route("z summer")?.State == State.Blocked && Route("d Sun")?.State == State.Blocked, "excluded dates");
Check(Route("j 100")?.State == State.Blocked && Route("y 1")?.State == State.Blocked, "strict year and day checks");
Check(Route("t 1800 2200")?.State == State.Today && Route("t 600 900")?.State == State.Blocked, "time transitions");
Check(Route("w sunny", null)?.State == State.Check && Route("r 0.4")?.State == State.Check, "no random or weather guessing");
Check(Route("x irreversible") is null && Route("SendMail test") is null && Route("mod_command arg")?.State == State.Check, "no script execution");
Check(Route("w sunny/H/n RSV.FixedMinecart")?.State == State.Now && Route("w sunny/H/n RSV.FixedMinecart", true)?.State == State.Blocked, "RSV weather");
Check(Route("s 348 500/t 600 1150")?.State == State.Blocked && Route("s 348 500")?.State == State.Now, "SVE shipment");
Check(Route("e first/i supert_SlimeSoul")?.State == State.Blocked, "AGE prerequisite missing");
stock.Add(new("(O)supert_SlimeSoul", 1, 0, 0, "Synthetic item", "Farm", "Chest", false));
Check(Route("e first/i supert_SlimeSoul")?.State == State.Blocked, "stored is not carried");
stock.Add(new("(O)supert_SlimeSoul", 1, 0, 0, "Synthetic item", "", "Bag", true));
Check(Route("e first/i supert_SlimeSoul")?.State == State.Now, "AGE carried item");
Check(Route("M 6001")?.State == State.Blocked && EventRules.Read(facts with { Money = null }, "Town", new[] { "M 1" }, false)?.State == State.Check, "missing wallet");
Check(DispatcherTest(), "scan cancellation");

bool DispatcherTest()
{
    // Do not expose results from an interrupted enumerator.
    var published = new List<int>();
    IEnumerable<int> Steps(int id)
    {
        yield return 1;
        published.Add(id);
    }
    using var work = new ScanWork();
    work.Begin(Steps(1));
    if (work.Advance(0) || !work.Running) return false;
    work.Begin(Steps(2));
    while (!work.Advance(0)) { }
    return !work.Running && published.SequenceEqual(new[] { 2 });
}

EventChecks.Run(Check);
HostStoryChecks.Run(Check);
CatalogStability.Run(Check);
StoryStabilityChecks.Run(Check);
StabilityChecks.Run(Check);
PerfectionChecks.Run(Check);
AcquisitionGuideChecks.Run(Check);
GuildRecipeChecks.Run(Check);
CompletionChecks.Run(Check);
StoryChecks.Run(Check);
WalnutChecks.Run(Check);
CartChecks.Run(Check);
PackGoalChecks.Run(Check);
WorldGoalsChecks.Run(Check);
PerformanceChecks.Run(Check);
StockPerfChecks.Run(Check);
StoryPerfChecks.Run(Check);
RouteBudgetChecks.Run(Check);
RouteFactsChecks.Run(Check);
RouteTravelChecks.Run(Check);
RoutePlannerChecks.Run(Check);
SharedActionChecks.Run(Check);
SharedPlanningChecks.Run(Check);
ReentryChecks.Run(Check);
InteriorChecks.Run(Check);
RidgeVisitChecks.Run(Check);
ForestVisitChecks.Run(Check);
PondwoodChecks.Run(Check);
BadlandsChecks.Run(Check);
HighlandsChecks.Run(Check);
HighlandKeyChecks.Run(Check);
MonsterCropChecks.Run(Check);
MonsterPlantingChecks.Run(Check);
TrioChecks.Run(Check);
FieldHuntChecks.Run(Check);
SeedChecks.Run(Check);
CavernChecks.Run(Check);
TownhouseChecks.Run(Check);
CinemaChecks.Run(Check);
MovieSharedChecks.Run(Check);
MovieBudgetChecks.Run(Check);
MovieGoalChecks.Run(Check);
ReefChecks.Run(Check);
VolcanoChecks.Run(Check);
LetterChecks.Run(Check);
MarlonChecks.Run(Check);
RidgeLandingChecks.Run(Check);
RidgeCalendarChecks.Run(Check);
HomeVisitChecks.Run(Check);
DayLetterChecks.Run(Check);
StoryEntranceChecks.Run(Check);
ExpandedFollowUpChecks.Run(Check);
FarmOrderChecks.Run(Check);
GoalGuideChecks.Run(Check);
OrderSelectionChecks.Run(Check);
DeliveryReviewChecks.Run(Check);
StoryOrderChecks.Run(Check);
RidgeErrandChecks.Run(Check);
CellarChecks.Run(Check);
SwampChecks.Run(Check);
PassageChecks.Run(Check);
InkTrailChecks.Run(Check);
TownVisitChecks.Run(Check);
GiftVisitChecks.Run(Check);
IslandTradeChecks.Run(Check);
RidgeShrineChecks.Run(Check);
RidgePondChecks.Run(Check);
EmporiumChecks.Run(Check);
EmporiumGuardChecks.Run(Check);
MorrisProjectChecks.Run(Check);
GuardedPickupChecks.Run(Check);
VineyardChecks.Run(Check);
StarfruitChecks.Run(Check);
StarfruitPackingChecks.Run(Check);
ApplesChecks.Run(Check);
ApplesSlotChecks.Run(Check);
ApplesQueueChecks.Run(Check);
VictorChecks.Run(Check);
VictorQueueChecks.Run(Check);
ClaireChecks.Run(Check);
ClaireBundleChecks.Run(Check);
FriendReopenChecks.Run(Check);
KiarraDoorChecks.Run(Check);
KiarraChecks.Run(Check);
NinjaDoorChecks.Run(Check);
KiwiChecks.Run(Check);
FirstYearChecks.Run(Check);
FirstYearPriorityChecks.Run(Check);
FirstTownQueueChecks.Run(Check);
MorrisStoryChecks.Run(Check);
SlotRewardChecks.Run(Check);
LinkedFishChecks.Run(Check);
SpiritChecks.Run(Check);
KartChecks.Run(Check);
FreshChecks.Run(Check);
FestivalChecks.Run(Check);
IntroductionChecks.Run(Check);
StackDeliveryChecks.Run(Check);
OrderVisitChecks.Run(Check);
OrderScheduleChecks.Run(Check);
HandoffRouteChecks.Run(Check);
HandoffBoardChecks.Run(Check);
PendingChecks.Run(Check);
HarvestChecks.Run(Check);
MineRunChecks.Run(Check);
HuntChecks.Run(Check);
WizardChecks.Run(Check);
LolaChecks.Run(Check);
VegetableChecks.Run(Check);
MineralChecks.Run(Check);
CollectionChecks.Run(Check);
MineDropChecks.Run(Check);
DaiaChecks.Run(Check);
PotWalkChecks.Run(Check);
PotOrderChecks.Run(Check);
MachineChecks.Run(Check);
PoolChecks.Run(Check);
DonationRuleChecks.Run(Check);
TravelAccessChecks.Run(Check);
GroupHintChecks.Run(Check);
GroupCoverageChecks.Run(Check);
WalkthroughChecks.Run(Check);
ForageChecks.Run(Check);
ForageBreakChecks.Run(Check);
AcquisitionChoiceChecks.Run(Check);
CrowdedRouteChecks.Run(Check);
StoryImpactChecks.Run(Check);
OutlookChecks.Run(Check);
WeekPlanChecks.Run(Check);
CropPlanChecks.Run(Check);
FutureStockChecks.Run(Check);
NpcMeetingChecks.Run(Check);
ScriptEventChecks.Run(Check);
RouteModeChecks.Run(Check);
GuideProgressChecks.Run(Check);
ExpansionWalkthroughChecks.Run(Check);
DayPlanChecks.Run(Check);
BatchPlanChecks.Run(Check);
TripFeasibilityChecks.Run(Check);
InterleaveChecks.Run(Check);
RouteCoverageChecks.Run(Check);
VisitSafetyChecks.Run(Check);
PackRouteChecks.Run(Check);
CatalogChecks.Run(Check);
WorldChecks.Run(Check);
GuideChecks.Run(Check);
OverlayChecks.Run(Check);
PanelInteractionChecks.Run(Check);
ConfigInteractionChecks.Run(Check);
PathChecks.Run(Check);
FishSeasonChecks.Run(Check);
ExpandedFishChecks.Run(Check);
SeasonChecks.Run(Check);
WorldCompletionChecks.Run(Check);
TaskPriorityChecks.Run(Check);
EffortChecks.Run(Check);
DragChecks.Run(Check);
ExpansionSecretChecks.Run(Check);
SecretChecks.Run(Check);
CommunityChecks.Run(Check);
ExpandedPathChecks.Run(Check);
EventEligibilityChecks.Run(Check);
ArrivalChecks.Run(Check);
FishingScheduleChecks.Run(Check);
FishingBoardChecks.Run(Check);
CastChoiceChecks.Run(Check);
ApproachChecks.Run(Check);
MarlonLetterChecks.Run(Check);
EntryPriorityChecks.Run(Check);
JournalEntryChecks.Run(Check);
TownCeremonyChecks.Run(Check);
CeremonyEntryChecks.Run(Check);
RoutineChecks.Run(Check);
TaskAccessChecks.Run(Check);
EligibilityChecks.Run(Check);
PrerequisiteChecks.Run(Check);
OfferChecks.Run(Check);

var sw = System.Diagnostics.Stopwatch.StartNew();
long bytes = GC.GetAllocatedBytesForCurrentThread();
var world = new List<Page>();
for (int i = 0; i < 300; i++)
{
    for (int j = 0; j < 3; j++) world.Add(new($"crop:{i}.{j}", Subject.Farm, $"Crop {j}", "Water today", State.Today, Place: "Map" + i));
    for (int j = 0; j < 10; j++) world.Add(new($"object:{i}.{j}", Subject.Items, $"Item {j}", "Source " + i, Hidden: j == 9));
}
var sample = new Index(world, false);
double build = sw.Elapsed.TotalMilliseconds;
Check(sample.Ordered.Length == 3600 && sample.Filter(prefs, View.Today, null, "", "").Count() == 900, "large snapshot");
sw.Restart();
for (int j = 0; j < 20; j++)
    Check(sample.Filter(prefs, View.All, null, "crop", "").Count() == 900, "repeat search " + j);
Console.WriteLine($"Synthetic index {build:F2} ms, search {sw.Elapsed.TotalMilliseconds / 20:F2} ms average, total test allocation {GC.GetAllocatedBytesForCurrentThread() - bytes:N0} bytes");
var board = new TaskBoard(new Preferences());
board.SetAll(true);
sw.Restart();
board.Sync(sample);
double panelCost = sw.Elapsed.TotalMilliseconds;
Check(board.Upcoming.Length == 900 && board.Upcoming.Select(t => t.Id).Distinct().Count() == 900, "large panel has no duplicates");
string lastId = board.Upcoming[899].Id;
Check(board.Add(lastId) && board.Active.Single().Id == lastId && board.Upcoming.Length == 899, "last prediction selectable");
Console.WriteLine($"Synthetic panel prepared 900 suggestions in {panelCost:F2} ms.");
Console.WriteLine($"{count} checks passed");
