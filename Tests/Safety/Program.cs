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
int jsonWrites = 0, pathWrites = 0, menuWrites = 0;
foreach (var (caller, instruction) in ops)
{
    var owner = caller.DeclaringType.Name + "." + caller.Name;
    if (caller.IsPInvokeImpl || instruction.OpCode.Code == Code.Calli) violations.Add(owner);
    if (instruction.Operand is FieldReference field)
    {
        if (field.Name == "path" && field.DeclaringType.Name == "Session" && instruction.OpCode.Code == Code.Stfld)
        {
            pathWrites++;
            if (!field.Resolve().IsInitOnly || owner != "Session..ctor" ||
                instruction.Previous.Operand is not MethodReference { Name: "For", DeclaringType.Name: "PreferenceFiles" })
                violations.Add("Unexpected preference path setter");
        }
        if (field.Name == "random" && field.DeclaringType.Name == "Game1") violations.Add("Game RNG");
    }
    if (instruction.Operand is not MethodReference call) continue;
    var host = call.DeclaringType;
    string name = call.Name;
    if (Regex.IsMatch(host.Namespace, @"^(System\.(IO|Net|Runtime\.InteropServices)|Microsoft\.Win32|HarmonyLib)(\.|$)") ||
        host.Namespace.StartsWith("System.Reflection") && (host.Name, name) is not
            (("MemberInfo", "get_Name") or ("Assembly", "GetName") or ("AssemblyName", "get_Version")) ||
        host.Name is "SaveGame" or "Process" or "Thread" or "Task" or "ItemRegistry" or "TokenParser" or "GameStateQuery")
        violations.Add(call.FullName);
    if (host.Name == "IDataHelper" && name == "WriteJsonFile")
    {
        jsonWrites++;
        if (owner != "Session.Persist" || call is not GenericInstanceMethod generic ||
            generic.GenericArguments.Single().FullName != "StardewCompanion.Preferences" ||
            instruction.Previous.Operand is not MethodReference { Name: "get_Prefs" } ||
            instruction.Previous.Previous.Previous.Operand is not FieldReference { Name: "path" })
            violations.Add("Unreviewed preference write at " + owner);
    }
    else if (host.Name == "IDataHelper" && name != "ReadJsonFile" ||
        host.Name == "IModHelper" && name is "ReadConfig" or "WriteConfig" ||
        host.Name.StartsWith("IReflected") && name != "GetValue" ||
        host.Name == "IReflectionHelper" && name != "GetField" ||
        host.Name == "IGameLoopEvents" && name is not ("add_DayStarted" or "add_TimeChanged" or "add_UpdateTicked" or "add_ReturnedToTitle" or "add_SaveLoaded"))
        violations.Add(call.FullName);
    if (host.Name == "Game1" && name == "set_activeClickableMenu")
    {
        menuWrites++;
        if (instruction.Previous.OpCode.Code != Code.Newobj ||
            instruction.Previous.Operand is not MethodReference { DeclaringType.Name: "CompanionConfig" or "JournalMenu" })
            violations.Add("Unreviewed menu replacement in " + owner);
    }
}
if (jsonWrites != 1 || pathWrites != 1 || menuWrites != 3 || types.SelectMany(t => t.Methods).Any(m => m.IsPInvokeImpl))
    violations.Add("Unexpected write, menu or native API surface");
foreach (string violation in violations) Console.WriteLine("Unexpected boundary: " + violation);
bool Reader(MethodReference m) => m.DeclaringType.Scope.Name is "Stardew Valley" or "StardewValley.GameData" &&
    (m.DeclaringType.Namespace != "StardewValley.Menus" || m.DeclaringType.Name == "LevelUpMenu") &&
    m.Name != "set_activeClickableMenu";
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
foreach (var root in roots) Enqueue(root, "", 0);
while (queue.TryDequeue(out var entry))
{
    var (method,chain,level) = entry;
    depth = Math.Max(depth, level);
    if (!method.HasBody) continue;
    foreach (var op in method.Body.Instructions)
    {
        if (op.Operand is FieldReference field)
        {
            if (op.OpCode.Code is Code.Stfld or Code.Stsfld && !field.DeclaringType.Name.StartsWith("<"))
                issues.TryAdd("write " + field.DeclaringType.GetElementType().FullName + "." + field.Name, chain);
            if (field.DeclaringType.Name == "Game1" && field.Name == "random")
                issues.TryAdd("game RNG", chain);
        }
        if (op.Operand is not MethodReference called) continue;
        var type = called.DeclaringType;
        if (type.Name == "SaveGame" || type.Namespace.StartsWith("System.IO") ||
            Regex.IsMatch(called.Name, @"^(set_|Add$|Remove|Insert|Clear$|TryAdd$|CopyFrom|Set$|Enqueue|Dequeue|Pop$|Push$|Poll$|CancelInterpolation|Sort$|AddRange|RemoveAll)"))
            issues.TryAdd("call " + method.DeclaringType.Name + "." + method.Name + " -> " + type.Name + "." + called.Name, chain);
        if (type.Scope.Name is not ("Stardew Valley.dll" or "StardewValley.GameData.dll" or "Stardew Valley" or "StardewValley.GameData")) continue;
        if (type.IsArray) continue;
        var next = called.Resolve() ?? throw new Exception("Unresolved " + called);
        Enqueue(next, chain, level+1);
    }
}
Console.WriteLine($"Read closure: {roots.Length} roots, {visited.Count} method bodies/signatures, depth {depth}, {dispatch} virtual targets, {issues.Count} review points.");
// Exact effects on temporary parsers, collection iterators, lists and asset
// caches reviewed on 1.6.15. Unknown writes and mutation calls fail the build.
var reviewed = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "ReviewedEffects.txt")).ToHashSet();
var unknown = issues.Where(pair => !reviewed.Contains(pair.Key)).ToArray();
foreach (var hit in unknown.Take(12)) Console.WriteLine(hit.Key + " via " + hit.Value);
if (unknown.Length != 0 || violations.Count != 0) return 1;
// Exercise real, unsafe accessors on a separate call graph using IL only.
var character = allTypes.Single(t => t.FullName == "StardewValley.Character");
visited.Clear();
issues.Clear();
foreach (string name in new[] { "get_TilePoint", "get_currentLocation", "get_displayName" })
    Enqueue(character.Methods.Single(m => m.Name == name), "", 0);
while (queue.TryDequeue(out var control))
{
    if (!control.Method.HasBody || control.Depth > 5) continue;
    foreach (var op in control.Method.Body.Instructions)
    {
        if (op.Operand is FieldReference f && f.DeclaringType.Name == "Game1" && f.Name == "random") issues["rng"] = "";
        if (op.Operand is FieldReference { DeclaringType.Name: "NetLocationRef" } && op.OpCode.Code == Code.Stfld)
            issues["location"] = "";
        if (op.Operand is not MethodReference c || c.DeclaringType.IsArray ||
            c.DeclaringType.Scope.Name is not ("Stardew Valley.dll" or "Stardew Valley")) continue;
        if (c.Name == "CancelInterpolation") issues["position"] = "";
        if (c.Resolve() is { } step) Enqueue(step, "", control.Depth + 1);
    }
}
if (issues.Count != 3) throw new InvalidOperationException("Read controls no longer match the installed game.");
Console.WriteLine("Write boundary and reader checks passed. Detected all three position, location and token parsing controls.");
return 0;
