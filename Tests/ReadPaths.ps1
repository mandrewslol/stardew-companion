# Parse IL only. Check game methods reachable from readers without instantiating a game object.
param(
    [Parameter(Mandatory)] $Mod,
    [Parameter(Mandatory)] [string] $GamePath
)
$ErrorActionPreference = 'Stop'
$game = [Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $GamePath 'Stardew Valley.dll'))
try {
    $types = @{}
    foreach ($type in $game.MainModule.GetTypes()) { $types[$type.FullName] = $type }

    function Test-ReadPaths($roots) {
        $queue = [Collections.Generic.Queue[object]]::new()
        $visited = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
        foreach ($ref in $roots) {
            if ($ref -isnot [Mono.Cecil.MethodReference] -or !$types.ContainsKey($ref.DeclaringType.FullName)) { continue }
            # Opening/closing menus, input and cursor handling are reviewed separately as UI behavior.
            if ($ref.DeclaringType.Namespace -match '^StardewValley\.Menus' -or $ref.Name -eq 'set_activeClickableMenu') { continue }
            $queue.Enqueue(@($ref, 0, ''))
        }
        while ($queue.Count) {
            $ref, $depth, $chain = $queue.Dequeue()
            if (!$visited.Add($ref.FullName)) { continue }
            $type = $types[$ref.DeclaringType.FullName]
            $chain += "$($type.Name).$($ref.Name) > "
            foreach ($method in $type.Methods) {
                if (!$method.HasBody -or $method.Name -cne $ref.Name -or $method.Parameters.Count -ne $ref.Parameters.Count) { continue }
                foreach ($op in $method.Body.Instructions) {
                    if ($op.Operand -isnot [Mono.Cecil.MethodReference]) { continue }
                    $next = $op.Operand
                    $target = $next.DeclaringType.FullName
                    if (($target -match '^(Netcode\.|StardewValley\.Network\.)' -and $next.Name -match '^(set_|Add|Remove|Insert|Clear|TryAdd|Set|CopyFrom)') -or
                        ($target -match '^StardewValley\.(Farmer|FarmerTeam|Item|Object|NPC|GameLocation|Quest|Stats)$' -and $next.Name -match '^set_') -or
                        $target -eq 'StardewValley.SaveGame') {
                        return @{ Risk = "$chain$($next.DeclaringType.Name).$($next.Name)"; Count = $visited.Count }
                    }
                    if ($depth -lt 3 -and $types.ContainsKey($target)) {
                        $queue.Enqueue(@($next, ($depth + 1), $chain))
                    }
                }
            }
        }
        return @{ Risk = $null; Count = $visited.Count }
    }

    # Keep a positive control. This apparently harmless property can rebuild buff state and adjust stamina.
    $getter = $types['StardewValley.Farmer'].Methods | Where-Object Name -eq 'get_FishingLevel'
    $unsafe = Test-ReadPaths @($getter)
    if (!$unsafe.Risk) { throw 'Indirect-write positive control failed. Recheck the installed buff manager.' }
    $result = Test-ReadPaths $Mod.MainModule.GetMemberReferences()
    if ($result.Risk) { throw "Potential indirect progression write through $($result.Risk)" }
    Write-Output "Indirect read guard passed for $($result.Count) game signatures through three nested calls. Positive control detected."
} finally { $game.Dispose() }
