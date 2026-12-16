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
var events = new HashSet<string>(StringComparer.Ordinal)
{
    "IGameLoopEvents.add_DayStarted", "IGameLoopEvents.add_TimeChanged", "IGameLoopEvents.add_UpdateTicked",
    "IGameLoopEvents.add_ReturnedToTitle", "IGameLoopEvents.add_SaveLoaded", "IContentEvents.add_AssetsInvalidated",
    "IDisplayEvents.add_RenderedHud", "IInputEvents.add_ButtonPressed", "IInputEvents.add_MouseWheelScrolled",
    "IPlayerEvents.add_InventoryChanged", "IPlayerEvents.add_Warped"
};
static bool Game(TypeReference type) => type.Scope.Name is
    "Stardew Valley" or "Stardew Valley.dll" or "StardewValley.GameData" or "StardewValley.GameData.dll";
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
static bool PreferencePath(Instruction? op) => op?.OpCode.Code == Code.Ldfld &&
    op.Operand is FieldReference { Name: "path", DeclaringType.FullName: "StardewCompanion.Session" };
foreach (var (caller, instruction) in ops)
{
    var owner = caller.DeclaringType.Name + "." + caller.Name;
    if (caller.IsPInvokeImpl || instruction.OpCode.Code is Code.Calli or Code.Cpblk or Code.Initblk or Code.Localloc)
        violations.Add("Unreviewed indirect or native operation at " + owner);
    if (instruction.Operand is FieldReference field)
    {
        if (Game(field.DeclaringType))
        {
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
        if (owner != "Session.Persist" || call is not GenericInstanceMethod generic ||
            generic.GenericArguments.Single().FullName != "StardewCompanion.Preferences" ||
            instruction.Previous.Operand is not MethodReference { Name: "get_Prefs", DeclaringType.Name: "Session" } ||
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
        if (name != "GetField" || instruction.Next?.Operand is not MethodReference { Name: "GetValue" } ||
            (reader, key, target) is not
                (("Scanner", "netBundleData", "StardewValley.Network.NetStringDictionary`2<System.String,Netcode.NetString>") or
                 ("CartStock", "stockDictionary", "StardewValley.Network.NetStringDictionary`2<System.Int32,Netcode.NetInt>")) ||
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
if (jsonWrites != 1 || pathWrites != 1 || prefReads != 1 || configReads != 1 || privateReads.Count != 2 ||
    menuWrites != 3 || types.SelectMany(t => t.Methods).Any(m => m.IsPInvokeImpl))
    violations.Add("Unexpected read, write, reflection, menu or native API surface");
foreach (string violation in violations) Console.WriteLine("Unexpected boundary: " + violation);
bool Reader(MethodReference m) => Game(m.DeclaringType) && !MenuOperation(m) && m.Name != "set_activeClickableMenu";
var roots = refs.Where(Reader).Select(m => m.Resolve() ?? throw new Exception("Unresolved " + m)).Distinct().ToArray();
var allTypes = roots.Select(r => r.Module).Distinct().SelectMany(m => m.GetTypes()).ToArray();
var overrides = allTypes.SelectMany(t => t.Methods).Where(m => m.IsVirtual && !m.IsNewSlot)
    .ToLookup(m => (m.Name, m.Parameters.Count));
static bool Derives(TypeDefinition t, TypeDefinition ancestor)
{
    for (var parent = t.BaseType; parent?.Scope.Name is "Stardew Valley.dll" or "StardewValley.GameData.dll" or "Stardew Valley" or "StardewValley.GameData"; parent = parent.Resolve()?.BaseType)
        if (parent.GetElementType().FullName == ancestor.FullName) return true;
    return false;
}
var visited = new HashSet<MethodDefinition>();
var queue = new Queue<(MethodDefinition Method,string Chain,int Depth)>();
var issues = new Dictionary<string,string>();
int depth = 0, dispatch = 0;
void Enqueue(MethodDefinition method, string chain, int level)
{
    if (!visited.Add(method)) return;
    queue.Enqueue((method, chain + method.DeclaringType.Name + "." + method.Name + " > ", level));
    // CreateRandomSeed and the traveling cart go through the game's hash interface.
    // Follow its installed implementation too, including its private byte-array helper.
    if (method.DeclaringType.FullName == "StardewValley.Hashing.IHashUtility")
        foreach (var implementation in allTypes.Where(t => t.Interfaces.Any(i => i.InterfaceType.FullName == method.DeclaringType.FullName)))
            foreach (var target in implementation.Methods.Where(m => m.Name == method.Name &&
                m.Parameters.Select(p => p.ParameterType.FullName).SequenceEqual(method.Parameters.Select(p => p.ParameterType.FullName))))
                Enqueue(target, chain, level);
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
            if (op.Operand is FieldReference field)
            {
                if (op.OpCode.Code is Code.Stfld or Code.Stsfld && !field.DeclaringType.Name.StartsWith("<"))
                    issues.TryAdd("write " + field.DeclaringType.GetElementType().FullName + "." + field.Name, chain);
                if (Game(field.DeclaringType) && field.FieldType.FullName == "System.Random")
                    issues.TryAdd("game RNG", chain);
            }
            if (op.Operand is not MethodReference called) continue;
            var type = called.DeclaringType;
            if (type.Name == "SaveGame" || type.Namespace.StartsWith("System.IO") ||
                Regex.IsMatch(called.Name, @"^(set_|Add$|Remove|Insert|Clear$|TryAdd$|CopyFrom|Set$|Increment|TryRemove|UnionWith|ExceptWith|IntersectWith|Enqueue|Dequeue|Pop$|Push$|Poll$|CancelInterpolation|Sort$|AddRange|RemoveAll)"))
                issues.TryAdd("call " + method.DeclaringType.Name + "." + method.Name + " -> " + type.Name + "." + called.Name, chain);
            if (!Game(type)) continue;
            if (type.IsArray) continue;
            var next = called.Resolve() ?? throw new Exception("Unresolved " + called);
            Enqueue(next, chain, level+1);
        }
    }
}
Walk(roots);
Console.WriteLine($"Read closure: {roots.Length} roots, {visited.Count} method bodies/signatures, depth {depth}, {dispatch} virtual targets, {issues.Count} review points.");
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
    var root = allTypes.Single(t => t.FullName == "StardewValley." + type).Methods.Single(m => m.Name == method);
    Walk(new[] { root }, 5);
    if (!issues.Keys.Any(key => key.Contains(marker, StringComparison.Ordinal) && !reviewed.Contains(key)))
        throw new InvalidOperationException($"Missing safety control {type}.{method} ({marker}).");
}
Detect("Character", "get_TilePoint", "CancelInterpolation");
Detect("Character", "get_currentLocation", "NetLocationRef.");
Detect("Character", "get_displayName", "game RNG");
Detect("Farmer", "get_Money", "GetMoney ->");
Detect("Utility", "getFarmerItemsShippedPercent", "recentlyDiscoveredMissingBasicShippedItem");
Console.WriteLine("Verified preference paths, restricted reflection and menu operations. Detected all five unsafe reader controls.");
return 0;
