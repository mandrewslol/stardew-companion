using Mono.Cecil;
using Mono.Cecil.Cil;
using System.Text.RegularExpressions;

// Static analysis only. Never initialize Stardew, SMAPI or a save.
if (args.Length != 2) throw new ArgumentException("Expected game folder and mod assembly.");
using var resolver = new DefaultAssemblyResolver();
resolver.AddSearchDirectory(args[0]);
resolver.AddSearchDirectory(Path.Combine(args[0], "smapi-internal"));
var options = new ReaderParameters { AssemblyResolver = resolver };
using var mod = ModuleDefinition.ReadModule(args[1], options);
var refs = mod.GetMemberReferences().OfType<MethodReference>().ToList();
var types = mod.GetTypes().ToList();
var ops = types.SelectMany(t => t.Methods).Where(m => m.HasBody)
    .SelectMany(m => m.Body.Instructions.Select(i => (m,i))).ToList();
// The only storage write is the mod-local preferences object. Check the compiled
// call site, its model, the immutable path field and its single initialization.
var violations = new HashSet<string>();
int jsonWrites = 0, pathWrites = 0, menuWrites = 0, configReads = 0, prefReads = 0;
var privateReads = new HashSet<string>(StringComparer.Ordinal);
var subscriptions = new HashSet<string>(StringComparer.Ordinal);
var events = new HashSet<string>(StringComparer.Ordinal)
{
    "IGameLoopEvents.add_DayStarted", "IGameLoopEvents.add_TimeChanged", "IGameLoopEvents.add_UpdateTicked",
    "IGameLoopEvents.add_ReturnedToTitle", "IGameLoopEvents.add_SaveLoaded", "IContentEvents.add_AssetsInvalidated",
    "IDisplayEvents.add_Rendered", "IDisplayEvents.add_RenderedHud", "IInputEvents.add_ButtonPressed", "IInputEvents.add_MouseWheelScrolled",
    "IPlayerEvents.add_InventoryChanged", "IPlayerEvents.add_Warped", "IWorldEvents.add_ChestInventoryChanged"
};
static bool Game(TypeReference type) => type.Scope.Name is
    "Stardew Valley" or "Stardew Valley.dll" or "StardewValley.GameData" or "StardewValley.GameData.dll";
static bool Netcode(TypeReference type) => type.GetElementType().FullName.StartsWith("Netcode.", StringComparison.Ordinal);
static bool Mutator(MethodReference method) =>
    Regex.IsMatch(method.Name, @"^(set_|Add$|Remove|Insert|Clear$|TryAdd$|CopyFrom|Set$|Increment|TryRemove|UnionWith|ExceptWith|IntersectWith|Enqueue|Dequeue|Pop$|Push$|Poll$|CancelInterpolation|Sort$|AddRange|RemoveAll|SymmetricExceptWith|Reverse$|Exchange|CompareExchange|MarkDirty|MarkClean|Fire$|SetDirty|SetParent|Tick$)") ||
    Netcode(method.DeclaringType) && Regex.IsMatch(method.Name, @"^(Read|Write|add_|remove_|[Ss]et|[Cc]lean|[Rr]eset|[Tt]ick|[Cc]opy|[Ff]ire)");
static bool CollectionWrite(MethodReference method) =>
    method.DeclaringType.Namespace.StartsWith("System.Collections", StringComparison.Ordinal) &&
    method.DeclaringType.Name.StartsWith("I", StringComparison.Ordinal) && Mutator(method);
// Also recognize a concrete collection loaded straight from a game field or
// getter, followed by zero or more simple arguments. This is not alias analysis.
static bool DirectGameCollection(Instruction op, MethodReference method)
{
    if (!method.HasThis || !method.DeclaringType.Namespace.StartsWith("System.Collections", StringComparison.Ordinal)
        || !Mutator(method)) return false;
    var receiver = op.Previous;
    for (int i = 0; i < method.Parameters.Count; i++)
    {
        if (receiver == null || receiver.OpCode.StackBehaviourPop != StackBehaviour.Pop0 ||
            receiver.OpCode.StackBehaviourPush is StackBehaviour.Push0 or StackBehaviour.Varpush) return false;
        receiver = receiver.Previous;
    }
    return receiver?.Operand switch
    {
        FieldReference source => Game(source.DeclaringType),
        MethodReference source => Game(source.DeclaringType) && source.Name.StartsWith("get_", StringComparison.Ordinal),
        _ => false
    };
}
static bool MenuOperation(MethodReference method) => method.DeclaringType.Namespace == "StardewValley.Menus" &&
    (method.DeclaringType.Name, method.Name) is
        ("IClickableMenu", ".ctor" or "update" or "cleanupBeforeExit" or "drawTextureBox" or "drawMouse" or "exitThisMenu") or
        ("TextBox", ".ctor" or "set_Selected" or "set_Text");
static bool MenuStore(MethodDefinition caller, FieldReference field) =>
    caller.DeclaringType.Name is "JournalMenu" or "CompanionConfig" && field.DeclaringType.Namespace == "StardewValley.Menus" &&
    (field.DeclaringType.Name, field.Name) is
        ("IClickableMenu", "height" or "width" or "xPositionOnScreen" or "yPositionOnScreen") or
        ("TextBox", "textLimit" or "limitWidth");
static bool ReadAddress(FieldReference field, Instruction op)
{
    // Taking the address of a game field could bypass a direct store guard.
    // Permit only the specific read-only struct calls used by this build.
    var next = op.Next?.OpCode.Code == Code.Constrained ? op.Next.Next : op.Next;
    return next?.OpCode.Code is Code.Call or Code.Callvirt && next.Operand is MethodReference m &&
        (field.DeclaringType.Name, field.Name, m.Name) is
            ("Game1", "uiViewport", "get_Width" or "get_Height") or
            ("CharacterData", "BirthSeason", "get_HasValue") or
            ("LocationContextData", "SeasonOverride", "get_HasValue") or
            ("MachineItemAdditionalConsumedItems", "RequiredCount", "ToString") or
            ("FarmAnimalData", "HarvestType", "ToString") or
            ("SpecialOrderData", "Duration", "ToString");
}
// A split-screen write must pair the current session's path with its own
// preferences. Matching field names alone could allow another screen's data.
static bool PreferencePath(Instruction? op) => op?.OpCode.Code == Code.Ldfld &&
    op.Previous?.OpCode.Code == Code.Ldarg_0 &&
    op.Operand is FieldReference { Name: "path", DeclaringType.FullName: "StardewCompanion.Session" };
// Only the farmhouse bed check enumerates the existing collection. Require
// both getters to remain plain reads of their respective backing fields.
static bool BedFields(MethodDefinition caller,Instruction op,MethodReference call)
{
    if (caller.DeclaringType.FullName!="StardewCompanion.Scanner" || caller.Name!="HomeBed" ||
        call.DeclaringType.FullName!="Netcode.NetFields" || call.Name!="GetFields" ||
        op.Previous?.Operand is not MethodReference {Name:"get_NetFields",DeclaringType.FullName:"StardewValley.Item"} item) return false;
    static bool Direct(MethodDefinition method,string field) =>
        (!method.IsVirtual || method.IsFinal) && !method.HasParameters && method.HasBody && method.Body.Instructions.Count==3 &&
        method.Body.Instructions[0].OpCode.Code==Code.Ldarg_0 && method.Body.Instructions[1].OpCode.Code==Code.Ldfld &&
        method.Body.Instructions[1].Operand is FieldReference f && f.Name==field &&
        method.Body.Instructions[2].OpCode.Code==Code.Ret;
    return Direct(item.Resolve(),"<NetFields>k__BackingField") && Direct(call.Resolve(),"fields");
}
foreach (var (caller, instruction) in ops)
{
    var owner = caller.DeclaringType.Name + "." + caller.Name;
    if (caller.IsPInvokeImpl || instruction.OpCode.Code is Code.Calli or Code.Cpblk or Code.Initblk or Code.Localloc)
        violations.Add("Unreviewed indirect or native operation at " + owner);
    if (instruction.Operand is FieldReference field)
    {
        if (Boundary.Smapi(field.DeclaringType)) violations.Add("Unexpected SMAPI field " + field.FullName);
        if (Boundary.Tile(field.DeclaringType)) violations.Add("Unexpected xTile field " + field.FullName);
        if (Game(field.DeclaringType))
        {
            if (field.FieldType.Namespace == "System" && field.FieldType.Name is "Delegate" or "MulticastDelegate" or "Action" ||
                field.FieldType.FullName.StartsWith("System.Action`") || field.FieldType.FullName.StartsWith("System.Func`"))
                violations.Add("Game callback field " + field.FullName);
            if (instruction.OpCode.Code is Code.Stfld or Code.Stsfld && !MenuStore(caller, field))
                violations.Add("Game field write " + field.FullName);
            if (instruction.OpCode.Code is Code.Ldflda or Code.Ldsflda && !ReadAddress(field, instruction))
                violations.Add("Game field by reference " + field.FullName + " at " + owner);
        }
        if (field.Name == "path" && field.DeclaringType.Name == "Session" && instruction.OpCode.Code is Code.Ldflda or Code.Ldsflda)
            violations.Add("Preference path by reference");
        if (field.Name == "path" && field.DeclaringType.Name == "Session" && instruction.OpCode.Code == Code.Stfld)
        {
            pathWrites++;
            if (!field.Resolve().IsInitOnly || owner != "Session..ctor" ||
                instruction.Previous.Operand is not MethodReference { Name: "For", DeclaringType.Name: "PreferenceFiles" })
                violations.Add("Unexpected preference path setter");
        }
        if (Game(field.DeclaringType) && field.FieldType.FullName == "System.Random") violations.Add("Shared game RNG");
    }
    if (instruction.Operand is not MethodReference call) continue;
    var host = call.DeclaringType;
    string name = call.Name;
    if (Boundary.Tile(host) && !Boundary.TileReader(call))
        violations.Add("Unreviewed xTile call " + call.FullName);
    if (Boundary.Smapi(host) && !Boundary.ApprovedApi(call, events))
        violations.Add("Unreviewed SMAPI call " + call.FullName);
    if (Netcode(host) && !Boundary.NetReader(call) && !BedFields(caller,instruction,call))
        violations.Add("Unreviewed Netcode call " + call.FullName);
    if (CollectionWrite(call) || DirectGameCollection(instruction, call))
        violations.Add("Unreviewed collection mutation " + call.FullName);
    if (host.Name == "IInputHelper" && name is "Suppress" or "SuppressScrollWheel" &&
        caller.DeclaringType.DeclaringType?.FullName != "StardewCompanion.ModEntry")
        violations.Add("Unreviewed input suppression " + owner);
    if (host.Namespace == "System" && (host.Name is "Activator" or "AppDomain" ||
        host.Name == "Type" && name is not ("get_Assembly" or "GetTypeFromHandle" or "op_Equality") ||
        host.Name is "Delegate" or "MulticastDelegate" && name != "get_Method"))
        violations.Add("Unreviewed runtime dispatch " + call.FullName);
    if (instruction.OpCode.Code is Code.Ldftn or Code.Ldvirtftn &&
        (Boundary.Smapi(host) || Game(host) && (MenuOperation(call) || name == "set_activeClickableMenu")))
        violations.Add("Indirect API or menu operation " + call.FullName);
    if (host.Namespace == "StardewModdingAPI.Events" && name.StartsWith("add_") &&
        (owner != (name is "add_UpdateTicked" or "add_Rendered" or "add_SaveLoaded" or "add_ReturnedToTitle"
            ? "ModEntry.Entry" : "ModEntry.WatchFarm") ||
         !subscriptions.Add(host.Name + "." + name)))
        violations.Add("Unexpected subscription site " + owner + " for " + name);
    if (Regex.IsMatch(host.Namespace, @"^(System\.(IO|Net|Threading|Runtime\.InteropServices)|Microsoft\.Win32|HarmonyLib)(\.|$)") ||
        host.Namespace.StartsWith("System.Reflection") && (host.Name, name) is not
            (("MemberInfo", "get_Name") or ("Assembly", "GetName") or ("AssemblyName", "get_Version")) ||
        host.Name is "SaveGame" or "Process" or "Thread" or "Task" or "ItemRegistry" or "TokenParser" or "GameStateQuery" or "Unsafe" or "MemoryMarshal")
        violations.Add(call.FullName);
    if (Game(host) && !MenuOperation(call) && name != "set_activeClickableMenu" &&
        (name.StartsWith("set_", StringComparison.Ordinal) || host.Namespace == "StardewValley.Menus" &&
            (host.Name, name) is not (("LevelUpMenu", "getProfessionTitleFromNumber") or ("ChatBox", "isActive") or ("TextBox", "get_Text" or "get_Selected"))))
        violations.Add("Unreviewed setter or menu access " + call.FullName);
    if (host.Namespace == "StardewModdingAPI.Events" && name.StartsWith("add_") && !events.Contains(host.Name + "." + name))
        violations.Add("Unexpected event " + call.FullName);
    if (host.Name == "IDataHelper" && name == "WriteJsonFile")
    {
        jsonWrites++;
        if (owner != "Session.Persist" || !caller.HasThis || call is not GenericInstanceMethod generic ||
            generic.GenericArguments.Single().FullName != "StardewCompanion.Preferences" ||
            instruction.Previous.Operand is not MethodReference { Name: "get_Prefs", DeclaringType.FullName: "StardewCompanion.Session" } ||
            instruction.Previous.Previous?.OpCode.Code != Code.Ldarg_0 ||
            !PreferencePath(instruction.Previous?.Previous?.Previous))
            violations.Add("Unreviewed preference write at " + owner);
    }
    else if (host.Name == "IDataHelper")
    {
        string? model = (call as GenericInstanceMethod)?.GenericArguments.SingleOrDefault()?.FullName;
        if (name == "ReadJsonFile" && owner == "Session..ctor" && model == "StardewCompanion.Preferences" &&
            PreferencePath(instruction.Previous)) prefReads++;
        else if (name == "ReadJsonFile" && owner == "ModEntry.Entry" && model == "StardewCompanion.Settings" &&
            instruction.Previous is { OpCode.Code: Code.Ldstr, Operand: "config.json" }) configReads++;
        else violations.Add("Unreviewed data call at " + owner);
    }
    else if (host.Name == "IReflectionHelper")
    {
        string? key = instruction.Previous?.Previous?.Operand as string;
        string? target = (call as GenericInstanceMethod)?.GenericArguments.SingleOrDefault()?.FullName;
        var reader = caller.DeclaringType.DeclaringType?.Name;
        if (caller.DeclaringType.FullName == "StardewCompanion.Scanner" && caller.Name == "MuseumCounter")
            reader = "MuseumCounter";
        if (caller.DeclaringType.FullName == "StardewCompanion.ShopCounts" && caller.IsConstructor && caller.HasThis)
            reader = "ShopCounts..ctor";
        if (name != "GetField" || instruction.Next?.Operand is not MethodReference { Name: "GetValue" } ||
            (reader, key, target) is not
                (("Scanner", "netBundleData", "StardewValley.Network.NetStringDictionary`2<System.String,Netcode.NetString>") or
                 ("MuseumCounter", "mutex", "StardewValley.Network.NetMutex") or
                 ("ShopCounts..ctor", "stockDictionary", "StardewValley.Network.NetStringDictionary`2<System.Int32,Netcode.NetInt>")) ||
            !privateReads.Add(key!)) violations.Add("Unreviewed private field lookup at " + owner);
    }
    else if (host.Name == "IModHelper" && name is "ReadConfig" or "WriteConfig" or "get_Multiplayer" or "get_ConsoleCommands" ||
        host.Name == "IModRegistry" && name == "GetApi" ||
        host.Name.StartsWith("IReflected") && (name != "GetValue" ||
            instruction.Previous?.Operand is not MethodReference { Name: "GetField", DeclaringType.Name: "IReflectionHelper" }))
        violations.Add(call.FullName);
    if (host.Name == "Game1" && name == "set_activeClickableMenu")
    {
        menuWrites++;
        if (instruction.Previous?.OpCode.Code != Code.Newobj ||
            instruction.Previous.Operand is not MethodReference { DeclaringType.Name: "CompanionConfig" or "JournalMenu" })
            violations.Add("Unreviewed menu replacement in " + owner);
    }
}
if (jsonWrites != 1 || pathWrites != 1 || prefReads != 1 || configReads != 1 || privateReads.Count != 3 ||
    menuWrites != 3 || !subscriptions.SetEquals(events) || types.SelectMany(t => t.Methods).Any(m => m.IsPInvokeImpl))
    violations.Add("Unexpected read, write, reflection, menu or native API surface");
foreach (string violation in violations) Console.WriteLine("Unexpected boundary: " + violation);
bool Reader(MethodReference m) => Game(m.DeclaringType) && !MenuOperation(m) && m.Name != "set_activeClickableMenu";
var roots = refs.Where(Reader).Select(m => m.Resolve() ?? throw new Exception("Unresolved " + m)).Distinct().ToArray();
var allTypes = roots.Select(r => r.Module).Distinct().SelectMany(m => m.GetTypes()).ToArray();
var overrides = allTypes.SelectMany(t => t.Methods).Where(m => m.IsVirtual && !m.IsNewSlot)
    .ToLookup(m => (m.Name, m.Parameters.Count));
var implementations = allTypes.SelectMany(t => t.Interfaces.Select(i => (Contract: i.InterfaceType.GetElementType().FullName, Type: t)))
    .ToLookup(i => i.Contract, i => i.Type);
static bool Derives(TypeDefinition t, TypeDefinition ancestor)
{
    for (var parent = t.BaseType; parent?.Scope.Name is "Stardew Valley.dll" or "StardewValley.GameData.dll" or "Stardew Valley" or "StardewValley.GameData"; parent = parent.Resolve()?.BaseType)
        if (parent.GetElementType().FullName == ancestor.FullName) return true;
    return false;
}
var visited = new HashSet<MethodDefinition>();
var queue = new Queue<(MethodDefinition Method,string Chain,int Depth)>();
var issues = new Dictionary<string,string>();
int depth = 0, dispatch = 0, interfaces = 0, diagnostics = 0;
int delegates = ops.Count(pair => pair.i.OpCode.Code is Code.Ldftn or Code.Ldvirtftn &&
    pair.i.Operand is MethodReference member && Reader(member));
void Enqueue(MethodDefinition method, string chain, int level)
{
    if (!visited.Add(method)) return;
    queue.Enqueue((method, chain + method.DeclaringType.Name + "." + method.Name + " > ", level));
    // Follow concrete game implementations, including explicit implementations
    // and inherited methods. Matching by name and arity errs toward extra review.
    if (method.DeclaringType.IsInterface)
    {
        bool found = false;
        foreach (var implementation in implementations[method.DeclaringType.FullName])
            for (var t = implementation; t != null; t = t.BaseType is { } parent && Game(parent) ? parent.Resolve() : null)
                foreach (var target in t.Methods.Where(m => m.Parameters.Count == method.Parameters.Count &&
                    (m.Name == method.Name || m.Overrides.Any(o => o.Name == method.Name &&
                        o.DeclaringType.GetElementType().FullName == method.DeclaringType.FullName))))
                {
                    found = true;
                    interfaces++;
                    Enqueue(target, chain, level);
                }
        if (!found) issues.TryAdd("unresolved game interface " + method.FullName, chain);
    }
    if (method.IsVirtual && !method.IsFinal)
        foreach (var alt in overrides[(method.Name, method.Parameters.Count)])
            if (Derives(alt.DeclaringType, method.DeclaringType))
            {
                dispatch++;
                Enqueue(alt, chain, level);
            }
    if (method.Name == ".ctor" && method.DeclaringType.Name.Contains(">d__"))
        foreach (var step in method.DeclaringType.Methods.Where(m => m.Name == "MoveNext"))
            Enqueue(step, chain, level);
}
void Walk(IEnumerable<MethodDefinition> entries, int limit = int.MaxValue)
{
    visited.Clear();
    issues.Clear();
    foreach (var root in entries) Enqueue(root, "", 0);
    while (queue.TryDequeue(out var entry))
    {
        var (method,chain,level) = entry;
        depth = Math.Max(depth, level);
        if (!method.HasBody || level > limit) continue;
        foreach (var op in method.Body.Instructions)
        {
            if (op.OpCode.Code is Code.Calli or Code.Cpblk or Code.Initblk)
                issues.TryAdd("indirect operation " + method.FullName, chain);
            if (op.Operand is FieldReference field)
            {
                if (op.OpCode.Code is Code.Stfld or Code.Stsfld && !field.DeclaringType.Name.StartsWith("<"))
                    issues.TryAdd("write " + field.DeclaringType.GetElementType().FullName + "." + field.Name, chain);
                if (Game(field.DeclaringType) && field.FieldType.FullName == "System.Random")
                    issues.TryAdd("game RNG", chain);
            }
            if (op.Operand is not MethodReference called) continue;
            var type = called.DeclaringType;
            if (type.Name == "SaveGame" || type.Namespace.StartsWith("System.IO") || Mutator(called) ||
                called.Name is "Invoke" or "DynamicInvoke" or "BeginInvoke")
                issues.TryAdd("call " + method.DeclaringType.Name + "." + method.Name + " -> " + type.Name + "." + called.Name, chain);
            if (!Game(type)) continue;
            if (type.IsArray) continue;
            // Only the manifest loader's four diagnostic signatures are an
            // external sink. SMAPI can replace the logger. Enumerating every
            // logger for these sites would also follow unrelated chat loggers
            // and the stock logger's disk and platform setup. A direct mod
            // reference or any other caller still traverses implementations.
            if (op.OpCode.Code == Code.Callvirt && method.DeclaringType.FullName == "StardewValley.LocalizedContentManager" &&
                type.FullName == "StardewValley.Logging.IGameLogger" &&
                (method.Name, called.Name, called.Parameters.Count) is
                    ("EnsureManifestInitialized", "Verbose", 1) or
                    ("PlatformEnsureManifestInitialized", "Warn" or "Verbose", 1) or
                    ("PlatformEnsureManifestInitialized", "Error", 2))
            {
                diagnostics++;
                continue;
            }
            if (op.OpCode.Code is Code.Ldftn or Code.Ldvirtftn) delegates++;
            var next = called.Resolve() ?? throw new Exception("Unresolved " + called);
            Enqueue(next, chain, level+1);
        }
    }
}
Walk(roots);
// The SVE shrine condition must remain a direct test of set membership.
var flagRead = roots.Single(m=>m.DeclaringType.FullName=="StardewValley.Network.NetWorldState" && m.Name=="hasWorldStateID");
var flagCode = flagRead.Body.Instructions;
if (!flagCode.Select(i=>i.OpCode.Code).SequenceEqual(new[] {
        Code.Ldarg_0,Code.Ldfld,Code.Ldarg_1,Code.Callvirt,Code.Ret }) ||
    flagCode[1].Operand is not FieldReference { Name:"worldStateIDs", FieldType.FullName:"Netcode.NetStringHashSet" } ||
    flagCode[3].Operand is not MethodReference { Name:"Contains", ReturnType.FullName:"System.Boolean" })
    throw new Exception("Review the world state membership check before use.");
// This game's rectangular array indexer uses Address. Require the exact
// boolean field read and return, with no other use of the element address.
var waterRead = roots.Single(m=>m.DeclaringType.FullName=="StardewValley.WaterTiles" && m.Name=="get_Item");
var waterCode = waterRead.Body.Instructions;
if (waterRead.IsVirtual || !waterCode.Select(i=>i.OpCode.Code).SequenceEqual(new[] {
        Code.Ldarg_0,Code.Ldfld,Code.Ldarg_1,Code.Ldarg_2,Code.Call,Code.Ldfld,Code.Ret }) ||
    waterCode[1].Operand is not FieldReference { Name:"waterTiles" } ||
    waterCode[4].Operand is not MethodReference { Name:"Address",DeclaringType.IsArray:true } ||
    waterCode[5].Operand is not FieldReference { Name:"isWater",FieldType.FullName:"System.Boolean" })
    throw new Exception("Review the water tile lookup before use.");
Console.WriteLine($"Read closure: {roots.Length} roots, {visited.Count} method bodies/signatures, depth {depth}, {dispatch} virtual targets, {interfaces} interface targets, {delegates} delegate references, {diagnostics} manifest log calls at boundary, {issues.Count} review points.");
// Exact effects on temporary parsers, collection iterators, lists and asset
// caches reviewed on 1.6.15. Unknown writes and mutation calls fail the build.
var reviewed = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "ReviewedEffects.txt")).ToHashSet();
var unknown = issues.Where(pair => !reviewed.Contains(pair.Key)).ToArray();
foreach (var hit in unknown.Take(12)) Console.WriteLine(hit.Key + " via " + hit.Value);
if (unknown.Length != 0 || violations.Count != 0) return 1;
// Drive the same traversal with independent positive controls. Only inspect
// instructions, never invoke the game methods. A control must be unreviewed.
void Detect(string type, string method, string marker)
{
    var fullName = type.StartsWith("Netcode.") ? type : "StardewValley." + type;
    var root = allTypes.Single(t => t.FullName == fullName).Methods.Single(m => m.Name == method);
    Walk(new[] { root }, 5);
    if (!issues.Keys.Any(key => key.Contains(marker, StringComparison.Ordinal) && !reviewed.Contains(key)))
        throw new InvalidOperationException($"Missing safety control {type}.{method} ({marker}).");
}
Detect("Character", "get_TilePoint", "CancelInterpolation");
Detect("Character", "get_currentLocation", "NetLocationRef.");
Detect("Character", "get_displayName", "game RNG");
Detect("Farmer", "get_Money", "GetMoney ->");
Detect("Farmer", "get_FarmingLevel", "write StardewValley.Buffs.BuffManager.Dirty");
Detect("Objects.BedFurniture", "get_bedType", "set_Value");
Detect("Utility", "getFarmerItemsShippedPercent", "recentlyDiscoveredMissingBasicShippedItem");
Detect("Item", "get_DisplayName", "write StardewValley.Object.displayName");
Detect("IKeyboardSubscriber", "set_Selected", "write StardewValley.Menus.TextBox._selected");
Detect("Netcode.AbstractNetSerializable", "MarkDirty", "SetDirtySooner");
Detect("Netcode.AbstractNetSerializable", "SetChildParents", "<SetChildParents>b__");
var clear = allTypes.Single(t => t.FullName == "Netcode.NetHashSet`1").Methods.Single(m => m.Name == "Clear");
if (!Netcode(clear.DeclaringType) || Boundary.NetReader(clear))
    throw new InvalidOperationException("Netcode collection mutation escaped the read allowlist.");
using var core = ModuleDefinition.ReadModule(typeof(List<>).Assembly.Location, options);
var collection = core.GetType("System.Collections.Generic.ICollection`1");
if (!CollectionWrite(collection.Methods.Single(m => m.Name == "Clear")))
    throw new InvalidOperationException("Collection interface mutation escaped review.");
using var smapi = ModuleDefinition.ReadModule(Path.Combine(args[0], "StardewModdingAPI.dll"), options);
foreach (var (type, name) in new[] { ("IDataHelper", "WriteSaveData"), ("IGameContentHelper", "InvalidateCache"),
                                     ("IMultiplayerHelper", "SendMessage") })
{
    var examples = smapi.GetType("StardewModdingAPI." + type).Methods.Where(m => m.Name == name).ToArray();
    if (examples.Length == 0 || examples.Any(m => !Boundary.Smapi(m.DeclaringType) || Boundary.ApprovedApi(m, events)))
        throw new InvalidOperationException("Missing SMAPI control " + name);
}
using var tiles = ModuleDefinition.ReadModule(Path.Combine(args[0], "xTile.dll"), options);
foreach (var dimension in new[] { "Width", "Height" })
{
    var reader = tiles.GetType("xTile.Layers.Layer").Methods.Single(m => m.Name == "get_Layer" + dimension);
    var body = reader.Body.Instructions;
    if (!Boundary.TileReader(reader) || reader.IsVirtual || body.Count != 4 || body[0].OpCode != OpCodes.Ldarg_0 ||
        body[1].OpCode != OpCodes.Ldflda || body[1].Operand is not FieldReference { Name: "m_layerSize" } ||
        body[2].OpCode != OpCodes.Ldfld || body[2].Operand is not FieldReference field || field.Name != dimension ||
        field.DeclaringType.FullName != "xTile.Dimensions.Size" || body[3].OpCode != OpCodes.Ret)
        throw new InvalidOperationException("Recheck the layer dimension reader " + dimension);
}
var dataGetter = roots.Single(m => m.DeclaringType.FullName == "StardewValley.GameLocation" && m.Name == "get_modData");
var dataRead = dataGetter.Body.Instructions;
if (!dataGetter.IsFinal || !dataGetter.IsVirtual || dataRead.Count != 3 || dataRead[0].OpCode != OpCodes.Ldarg_0 ||
    dataRead[1].OpCode != OpCodes.Ldfld || dataRead[1].Operand is not FieldReference { Name: "<modData>k__BackingField" } ||
    dataRead[2].OpCode != OpCodes.Ret)
    throw new InvalidOperationException("Recheck the read-only location data getter");
// The trail only reads the two virtual getters on exact StaticTile instances.
// Pin all three implementations to a single field load before accepting them.
foreach (var (owner, getter, field) in new[] {
    ("xTile.Tiles.StaticTile", "get_TileSheet", "m_tileSheet"),
    ("xTile.Tiles.StaticTile", "get_TileIndex", "m_tileIndex"),
    ("xTile.ObjectModel.Component", "get_Id", "m_id") })
{
    var method = tiles.GetType(owner).Methods.Single(m => m.Name == getter);
    var readerOps = method.Body.Instructions;
    if (readerOps.Count != 3 || readerOps[0].OpCode != OpCodes.Ldarg_0 || readerOps[1].OpCode != OpCodes.Ldfld ||
        readerOps[1].Operand is not FieldReference source || source.Name != field || readerOps[2].OpCode != OpCodes.Ret)
        throw new InvalidOperationException("Recheck the xTile field reader " + getter);
}
var setters = tiles.GetType("xTile.Tiles.TileArray").Methods.Where(m => m.Name == "set_Item").ToArray();
if (setters.Length != 2 || setters.Any(m => !Boundary.Tile(m.DeclaringType) || Boundary.TileReader(m)) ||
    !refs.Any(m => Boundary.Tile(m.DeclaringType) && m.Name == "GetLayer"))
    throw new InvalidOperationException("Check xTile access controls.");
Console.WriteLine("Verified preference paths, reflection and menu operations. Detected six unsafe readers, virtual, interface, net and delegate mutations, two tile setters and three SMAPI controls.");
return 0;
