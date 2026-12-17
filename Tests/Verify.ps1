# Run in a fresh PowerShell 7 process. No game instance, save or mod loader is started.
param(
    [Parameter(Mandatory)][string]$GamePath,
    [Parameter(Mandatory)][string]$Output
)
$ErrorActionPreference = 'Stop'
$manifest = Get-Content -Raw -LiteralPath (Join-Path $Output 'manifest.json') | ConvertFrom-Json
$binary = Join-Path $Output $manifest.EntryDll
if ($manifest.UniqueID -ne 'Local.StardewCompanion' -or $manifest.EntryDll -ne 'StardewCompanion.dll') { throw 'Unexpected identity' }
[void][Reflection.Assembly]::LoadFrom((Join-Path $GamePath 'smapi-internal\Mono.Cecil.dll'))
$mod = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($binary)
try {
    if ($mod.Name.Version.ToString(3) -ne $manifest.Version) { throw 'Manifest and assembly version mismatch' }
    $refs = $mod.MainModule.GetMemberReferences()
    $deny = 'System\.Net\.|System\.IO\.File|System\.Diagnostics\.Process|HarmonyLib|::(SaveGame|WriteSaveData|WriteGlobalData|checkEventPrecondition|CheckPrecondition|GetItemsForPlayer|GetOrCreateGlobalInventory|GetWeatherForLocation|GetMoney|set_modData|MarkAsViewed|OnMoneyRewardClaimed|GetQuestFromId|reloadDescription|reloadObjective|MigrateLegacyItemId|questComplete|set_Value$)'
    foreach ($ref in $refs) {
        $name = $ref.DeclaringType.FullName + '::' + $ref.Name
        if ($name -match $deny -and $name -notmatch 'StardewModdingAPI.Utilities.PerScreen') { throw "Unexpected reference $name" }
        if ($name -match 'StardewValley\.(Farmer::get_Money|Item::get_(Qualified)?ItemId|Network.NetWorldState::get_BundleData|Game1::random|SaveGame::)') { throw "Unsafe accessor $name" }
        if ($name -match 'StardewValley\.(Farmer::get_(Fishing|Farming|Foraging|Luck|Mining|Combat)Level|Buffs\.BuffManager::|SpecialOrders.SpecialOrder::(Parse|GetData|HasMoneyReward|GetMoneyReward)|GameLocation::(GetSeason|GetLocationContextId)|ItemRegistry::Create|GameStateQuery::CheckConditions)') { throw "Side-effect risk $name" }
        if ($name -match '^(Netcode\.|StardewValley\.Network\.).*::(set_|Add|Remove|Clear|Insert|TryAdd|Set|CopyFrom)') { throw "Disallowed net mutation $name" }
        if ($name -match '^StardewValley\..*::set_' -and $name -notmatch 'Game1::set_activeClickableMenu|Menus.TextBox::set_(Selected|Text)') { throw "Unexpected game setter $name" }
    }
    foreach ($type in $mod.MainModule.GetTypes()) {
        foreach ($method in $type.Methods) {
            if (!$method.HasBody) { continue }
            foreach ($op in $method.Body.Instructions) {
                if ($op.OpCode.Code -in @('Stfld','Stsfld') -and $op.Operand.DeclaringType.Namespace -match '^(Netcode|StardewValley)' -and
                    $op.Operand.DeclaringType.Name -notin @('IClickableMenu','TextBox')) { throw "Unexpected field write $op" }
            }
        }
    }
    Write-Output "Static guard passed for $($refs.Count) member references."
    & (Join-Path $PSScriptRoot 'ReadPaths.ps1') -Mod $mod -GamePath $GamePath
} finally { $mod.Dispose() }

foreach ($file in @('MonoGame.Framework','StardewValley.GameData','xTile','smapi-internal\SMAPI.Toolkit.CoreInterfaces','StardewModdingAPI','Stardew Valley')) {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $GamePath "$file.dll"))
}
$dll=[Reflection.Assembly]::LoadFrom($binary)
# The hut's hint method has the authoritative set of fixed locations and capped drops.
$sources = $dll.GetType('StardewCompanion.WalnutRules').GetField('Sources').GetValue($null)
$gameAssembly = [Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $GamePath 'Stardew Valley.dll'))
try {
    $hint = ($gameAssembly.MainModule.Types | Where-Object Name -eq 'IslandHut').Methods | Where-Object Name -eq 'ShowNutHint'
    $literals = @($hint.Body.Instructions | Where-Object { $_.OpCode.Name -eq 'ldstr' })
    $keys = $literals.Operand | Where-Object { $_ -notmatch '^(Strings|Island_Upgrade|Island_Turtle|Island_Resort|islandNorthCaveOpened|talkedToGourmand)' }
    $actual = $sources.Key | Where-Object { $_ -ne 'GoldenCoconutCracked' }
    if (!$keys -or (Compare-Object $keys $actual -CaseSensitive)) { throw 'Island hint keys do not match' }
    foreach ($source in $sources | Where-Object { $_.Record.ToString() -eq 'Limited' }) {
        $limit = ($literals | Where-Object Operand -eq $source.Key).Next
        if ($limit.OpCode.Name -ne "ldc.i4.$($source.Count)" -or $limit.Next.Operand.Name -ne 'MissingLimitedNutDrops') {
            throw "Drop count drift for $($source.Key)"
        }
    }
    Write-Output "Island hunt verified against $($actual.Count) keyed sources and the Golden Coconut record."
} finally { $gameAssembly.Dispose() }
$entry = @($dll.GetExportedTypes() | Where-Object { $_.BaseType.FullName -eq 'StardewModdingAPI.Mod' })
if ($entry.Count -ne 1 -or $entry[0].IsAbstract -or !$entry[0].GetMethod('Entry')) { throw 'SMAPI entry point missing' }
Write-Output "Loaded $($dll.GetTypes().Length) types. Entry $($entry[0].FullName)."
if ($dll.GetType('StardewCompanion.Rules').GetMethod('Time').Invoke($null,@(1200)) -ne '12:00 pm') { throw 'Runtime clock regression' }

# Supply invented player facts to the shipping DLL. Only the keys of local event assets are evaluated.
$falseFlag = [Func[string,bool]]{ param($id) return $false }
$points = [Func[string,Nullable[int]]]{ param($id) return 1000 }
$zero = [Func[string,int]]{ param($id) return 0 }
$label = [Func[string,string]]{ param($id) return $id }
$facts = $dll.GetType('StardewCompanion.EventFacts').GetConstructors()[0].Invoke(
    [object[]]@(2,'summer',14,1400,[uint32]126,[uint32]10000,1200,$true,$null,$falseFlag,$falseFlag,$points,$zero,$label,$zero,$falseFlag,$false))
$read = $dll.GetType('StardewCompanion.EventRules').GetMethod('Read')
$isEntry = $dll.GetType('StardewCompanion.EventRules').GetMethod('IsEntryKey')
$content = [Microsoft.Xna.Framework.Content.ContentManager]::new([Microsoft.Xna.Framework.GameServiceContainer]::new(),(Join-Path $GamePath 'Content'))
try {
    $checked = 0
    $skipped = 0
    $branches = 0
    $files = Get-ChildItem -LiteralPath (Join-Path $GamePath 'Content\Data\Events') -File -Filter '*.xnb' | Where-Object { $_.BaseName -notmatch '\.' }
    foreach ($file in $files) {
        $events = $content.Load[System.Collections.Generic.Dictionary[string,string]]("Data/Events/$($file.BaseName)")
        foreach ($key in $events.Keys) {
            if (!$isEntry.Invoke($null,@($key))) { $branches++; continue }
            $conditions = [string[]]@([StardewValley.Event]::SplitPreconditions($key) | Select-Object -Skip 1)
            $result = $read.Invoke($null,[object[]]@($facts,"$($file.BaseName)",$conditions,$false))
            if (!$result) { $skipped++ }
            $checked++
        }
    }
    if ($checked -lt 1) { throw 'No event keys checked' }
    $objects=$content.Load[System.Collections.Generic.Dictionary[string,StardewValley.GameData.Objects.ObjectData]]('Data/Objects')
    $shops=$content.Load[System.Collections.Generic.Dictionary[string,StardewValley.GameData.Shops.ShopData]]('Data/Shops')
    $ticket=$dll.GetType('StardewCompanion.Scanner').GetMethod('NormalOffice',[Reflection.BindingFlags]'Static,NonPublic')
    if (!$ticket.Invoke($null,@($shops['BoxOffice'])) -or $objects['809'].Name -cne 'Movie Ticket' -or
        $objects['809'].Price -ne 500 -or $objects['809'].Type -cne 'Basic' -or $objects['809'].Category -ne 0) {
        throw 'Movie Ticket or box office terms changed.'
    }
    $supported = $dll.GetType('StardewCompanion.CartStock').GetMethod('Standard', [Reflection.BindingFlags]'Static,NonPublic')
    if (!$supported.Invoke($null, @($shops['Traveler'].Items[0]))) { throw 'Traveler query changed' }
    $rowType=$dll.GetType('StardewCompanion.CartObject')
    $cartData=[Array]::CreateInstance($rowType,$objects.Count)
    $slot=0
    foreach ($pair in $objects.GetEnumerator()) {
        $item=$pair.Value
        $cartData.SetValue($rowType.GetConstructors()[0].Invoke(@($pair.Key,$item.Price,$item.Category,$item.Type,$item.ExcludeFromRandomSale)),$slot++)
    }
    $stockRead=[Func[string,Nullable[int]]]{param($key) return $null}
    $forecast=$dll.GetType('StardewCompanion.CartRules').GetMethod('Predict').Invoke($null,
        @($cartData,[Random]::new(19191),$false,$false,$false,$stockRead))
    $slots=($forecast|ForEach-Object { "$($_.Item.Substring(3))/$($_.Price)/$($_.Units)" }) -join ' '
    if ($slots -ne '347/1000/1 212/1500/1 219/1000/5 637/420/1 250/550/1 240/600/1 288/600/1 729/1000/1 137/600/1 335/700/1') {
        throw "Daily cart seed regression $slots"
    }
    Write-Output 'Traveler query signature and ten synthetic seeded object prices and quantities passed.'
    $locations=$content.Load[System.Collections.Generic.Dictionary[string,StardewValley.GameData.Locations.LocationData]]('Data/Locations')
    if ($objects['284'].Name -ne 'Beet' -or !$locations.ContainsKey('Town')) { throw 'Unexpected base data for fixtures' }
    Write-Output "Read $($objects.Count) object records and $($locations.Count) map records. Evaluated $checked event keys from $($files.Count) assets. Excluded $branches script branches or reserved keys and $skipped other pseudo-events."
    # These checks are specific to the locally inspected content packs. Keep pack text out of artifacts.
    $packs = @{
        "[CP] Adventurer's Guild Expanded for 1.6\Data\Events\events.json" = @('9280008')
        'Ridgeside Village\[CP] Ridgeside Village\Data\Events\Events.json' = @('75160191','75160207','75160264')
        'Stardew Valley Expanded\[CP] Stardew Valley Expanded\code\OtherEvents\EnchantedGrove.json' = @('908070')
        'Stardew Valley Expanded\[CP] Stardew Valley Expanded\code\OtherEvents\Other.json' = @('8402752')
    }
    $tested=0
    foreach($relative in $packs.Keys) {
        $file=Join-Path $GamePath "Mods\$relative"
        if (!(Test-Path -LiteralPath $file -PathType Leaf)) { Write-Warning "Pack fixture unavailable. Skipped $relative"; continue }
        $raw=Get-Content -Raw -LiteralPath $file
        foreach($id in $packs[$relative]) {
            $fixture=[regex]::Match($raw,'"' + $id + '(/[^"]+)"\s*:')
            if (!$fixture.Success) { throw "Recheck expansion fixture $id" }
            $conditions = [string[]]@([StardewValley.Event]::SplitPreconditions($fixture.Groups[1].Value.TrimStart('/')))
            $result = $read.Invoke($null,[object[]]@($facts,'TestMap',$conditions,$false))
            if ("$($result.State)" -ne 'Blocked') { throw "Expected a blocked route for fixture $id" }
            $tested++
        }
    }
    Write-Output "Tested $tested expansion trigger keys against invented unmet requirements."
    & (Join-Path $PSScriptRoot 'ContentChecks.ps1') -GamePath $GamePath -Dll $dll -Content $content
} finally { $content.Dispose() }
