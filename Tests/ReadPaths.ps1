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

    # Ordinary framework dictionaries aren't traversed as game methods. Match
    # the concrete container signatures used for live sales and typed game
    # data, including aliases held in locals. Mod-owned copies of these exact
    # types also require review. Untyped dictionaries need separate inspection.
    $shared = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($field in $types['StardewValley.Menus.ShopMenu'].Fields) {
        if ($field.Name -in 'itemPriceAndStock','forSale') { [void]$shared.Add($field.FieldType.FullName) }
    }
    foreach ($loader in $types['StardewValley.DataLoader'].Methods) {
        if ($loader.ReturnType.FullName -match '^System\.Collections\.Generic\..*<System\.String,StardewValley\.GameData\.') {
            [void]$shared.Add($loader.ReturnType.FullName)
        }
    }
    $mutator = '^(set_|add_|remove_|Add|Remove|Insert|Clear|TryAdd|TryRemove|Set|CopyFrom|CancelInterpolation|Increment|UnionWith|ExceptWith|IntersectWith|Sort$|Reverse$|Fire$|Poll$|RequestLock$|ReleaseLock$)'
    function Test-CollectionMutation([Mono.Cecil.MethodReference] $method) {
        if ($method.Name -notmatch $mutator) { return $false }
        $owner = $method.DeclaringType
        return $shared.Contains($owner.FullName) -or
            $owner.FullName -match '^System\.Collections\.Generic\.I(List|Collection|Dictionary)\x60[12]<.*StardewValley\.' -or
            $owner.GetElementType().FullName -match '^(Netcode\.|StardewValley\.(Network|Inventories)\.)'
    }

    function Test-ReadPaths($roots) {
        $queue = [Collections.Generic.Queue[object]]::new()
        $visited = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
        foreach ($ref in $roots) {
            if ($ref -isnot [Mono.Cecil.MethodReference]) { continue }
            if ($ref.Name -match $mutator -and (Test-CollectionMutation $ref)) {
                return @{ Risk = "Direct mutation $($ref.FullName)"; Count = $visited.Count }
            }
            if (!$types.ContainsKey($ref.DeclaringType.GetElementType().FullName)) { continue }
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
                              'StardewValley.Farmer','StardewValley.FarmerTeam','StardewValley.Stats','StardewValley.Network.NetLocationRef',
                              'StardewValley.Network.NetWorldState','StardewValley.Network.NetMutex','StardewValley.SpecialOrders.SpecialOrder',
                              'StardewValley.Menus.ShopMenu','StardewValley.Util.SynchronizedShopStock','StardewValley.ItemStockInformation')) {
                            return @{ Risk = "$chain$($field.DeclaringType.Name).$($field.Name)"; Count = $visited.Count }
                        }
                    }
                    if ($op.Operand -isnot [Mono.Cecil.MethodReference]) { continue }
                    $next = $op.Operand
                    $target = $next.DeclaringType.GetElementType().FullName
                    if (($next.Name -match $mutator -and (Test-CollectionMutation $next)) -or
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

    # Examine each control independently so a finding in one cannot make
    # another pass. Only read the installed method bodies and references.
    $controls = @(
        'Farmer.get_FishingLevel','Farmer.get_FarmingLevel','Farmer.get_Money','Utility.getFarmerItemsShippedPercent',
        'FarmerTeam.GetFriendship','FarmerTeam.GetOrCreateGlobalInventory',
        'Network.NetWorldState.GetWeatherForLocation','Network.NetMutex.RequestLock',
        'SpecialOrders.SpecialOrder.HasMoneyReward','Util.SynchronizedShopStock.UpdateLocalStockWithSyncedQuanitities'
    )
    foreach ($control in $controls) {
        $class, $name = $control -split '\.(?=[^.]+$)'
        $getter = $types["StardewValley.$class"].Methods | Where-Object Name -eq $name
        if (!$getter -or !(Test-ReadPaths @($getter)).Risk) { throw "Missing read guard control for $control." }
    }
    $sync = $types['StardewValley.Util.SynchronizedShopStock'].Methods | Where-Object Name -eq 'UpdateLocalStockWithSyncedQuanitities'
    $stockSetter = $sync.Body.Instructions.Operand | Where-Object {
        $_ -is [Mono.Cecil.MethodReference] -and $_.Name -eq 'set_Item' -and
        $_.DeclaringType.Namespace -eq 'System.Collections.Generic'
    } | Select-Object -First 1
    $inventoryClear = $types['StardewValley.Inventories.Inventory'].Methods | Where-Object Name -eq 'Clear'
    $shops = $types['StardewValley.DataLoader'].Methods | Where-Object Name -eq 'Shops'
    # A synthetic call signature uses the actual data-loader return type.
    # Construct no shop or game data dictionary and never call its methods.
    $dataClear = [Mono.Cecil.MethodReference]::new('Clear', $game.MainModule.TypeSystem.Void, $shops.ReturnType)
    foreach ($direct in @($stockSetter, $inventoryClear, $dataClear)) {
        if (!$direct -or (Test-ReadPaths @($direct)).Risk -notlike 'Direct mutation*') {
            throw "Missing direct game collection mutation control for $direct."
        }
    }
    $result = Test-ReadPaths $Mod.MainModule.GetMemberReferences()
    if ($result.Risk) { throw "Potential indirect progression write through $($result.Risk)" }
    Write-Output "Indirect read guard passed for $($result.Count) game signatures through three nested calls. Detected $($controls.Count + 3) independent controls."
} finally { $game.Dispose() }
