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
            if ($ref -isnot [Mono.Cecil.MethodReference] -or !$types.ContainsKey($ref.DeclaringType.GetElementType().FullName)) { continue }
            # Opening/closing menus, input and cursor handling are reviewed separately as UI behavior.
            if (($ref.DeclaringType.Namespace -eq 'StardewValley.Menus' -and
                ($ref.DeclaringType.Name -eq 'IClickableMenu' -or
                ($ref.DeclaringType.Name -eq 'TextBox' -and $ref.Name -notlike 'get_*'))) -or
                $ref.Name -eq 'set_activeClickableMenu') { continue }
            $queue.Enqueue(@($ref, 0, ''))
        }
        while ($queue.Count) {
            $ref, $depth, $chain = $queue.Dequeue()
            if (!$visited.Add($ref.FullName)) { continue }
            $type = $types[$ref.DeclaringType.GetElementType().FullName]
            $chain += "$($type.Name).$($ref.Name) > "
            foreach ($method in $type.Methods) {
                if (!$method.HasBody -or $method.Name -cne $ref.Name -or $method.Parameters.Count -ne $ref.Parameters.Count) { continue }
                foreach ($op in $method.Body.Instructions) {
                    if ($op.Operand -is [Mono.Cecil.FieldReference]) {
                        $field = $op.Operand
                        if (($field.FieldType.FullName -eq 'System.Random' -and $field.DeclaringType.Namespace -eq 'StardewValley') -or
                            ($op.OpCode.Code -in 'Stfld','Stsfld' -and $field.DeclaringType.FullName -in
                              'StardewValley.Game1','StardewValley.Utility','StardewValley.Character','StardewValley.GameLocation',
                              'StardewValley.Farmer','StardewValley.FarmerTeam','StardewValley.Stats','StardewValley.Network.NetLocationRef')) {
                            return @{ Risk = "$chain$($field.DeclaringType.Name).$($field.Name)"; Count = $visited.Count }
                        }
                    }
                    if ($op.Operand -isnot [Mono.Cecil.MethodReference]) { continue }
                    $next = $op.Operand
                    $target = $next.DeclaringType.GetElementType().FullName
                    if (($target -match '^(Netcode\.|StardewValley\.Network\.)' -and $next.Name -match '^(set_|Add|Remove|Insert|Clear|TryAdd|Set|CopyFrom|CancelInterpolation|Increment|UnionWith)') -or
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

    # Independent controls for an indirect buff refresh, wallet insertion and an
    # apparently read-only collection helper that assigns to a game static.
    foreach ($control in 'Farmer.get_FishingLevel','Farmer.get_Money','Utility.getFarmerItemsShippedPercent') {
        $class, $name = $control.Split('.')
        $getter = $types["StardewValley.$class"].Methods | Where-Object Name -eq $name
        if (!$getter -or !(Test-ReadPaths @($getter)).Risk) { throw "Missing read guard control for $control." }
    }
    $result = Test-ReadPaths $Mod.MainModule.GetMemberReferences()
    if ($result.Risk) { throw "Potential indirect progression write through $($result.Risk)" }
    Write-Output "Indirect read guard passed for $($result.Count) game signatures through three nested calls. All three positive controls detected."
} finally { $game.Dispose() }
