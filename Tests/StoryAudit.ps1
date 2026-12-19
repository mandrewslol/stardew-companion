# PowerShell 7. Metadata only. Does not evaluate patches, dialogue, scripts
# or queries, construct quests, start the game, or read any save.
param(
    [Parameter(Mandatory)][string] $GamePath,
    [Parameter(Mandatory)][string] $Output
)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\ReadPack.ps1"
foreach ($lib in 'MonoGame.Framework','StardewValley.GameData','smapi-internal\Mono.Cecil') {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $GamePath "$lib.dll"))
}
$dll = [Reflection.Assembly]::LoadFrom((Join-Path $Output 'StardewCompanion.dll'))
$rules = $dll.GetType('StardewCompanion.StoryRules')
function Read-Rule([string]$method, [string]$id) {
    $rules.GetMethod($method).Invoke($null, [object[]]@($id))
}
function Assert-Story([bool]$valid, [string]$label) {
    if (!$valid) { throw "Story audit failed for $label" }
}
function New-StringSet {
    return ,([Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal))
}

# A board's requester, a counter tile and a delivery recipient can be
# different. Pin the direct targets independently of charted travel times.
$deliveryChecks = @{
    'RSV.SpecialOrder.PikaDeliver' = @('Richard 1 item_zesty_tuna','Ezekiel 1 item_arugula_roll',
        'Lorenzo 1 item_fried_fish_a_la_ridge','Maive 1 item_fried_mountain_greens','Olga 1 item_ridge_fruity_plate')
    'MarlonFay2' = @('MarlonFay 100 item_void_essence','MarlonFay 80 item_solar_essence','MarlonFay 50 item_slime',
        'MarlonFay 40 item_bat_wing','MarlonFay 30 item_bug_meat')
    'MorrisTod2' = @('MorrisTod 60 item_iron_bar')
    'MorrisTod3' = @('MorrisTod 1 item_aurora_vineyard_property_deed')
}
$directOrders = New-StringSet
. "$PSScriptRoot\OrderChoices.ps1"
. "$PSScriptRoot\HarvestEvidence.ps1"
. "$PSScriptRoot\MineEvidence.ps1"
. "$PSScriptRoot\ForestEvidence.ps1"
. "$PSScriptRoot\PondwoodEvidence.ps1"
. "$PSScriptRoot\BadlandsEvidence.ps1"
. "$PSScriptRoot\HighlandsEvidence.ps1"
. "$PSScriptRoot\TownhouseEvidence.ps1"
. "$PSScriptRoot\CeremonyEvidence.ps1"
. "$PSScriptRoot\CinemaEvidence.ps1"
. "$PSScriptRoot\ReefEvidence.ps1"
. "$PSScriptRoot\VolcanoEvidence.ps1"
. "$PSScriptRoot\ScriptEvidence.ps1"
. "$PSScriptRoot\DayMailEvidence.ps1"
. "$PSScriptRoot\MarlonEvidence.ps1"
. "$PSScriptRoot\TrioEvidence.ps1"
. "$PSScriptRoot\MonsterCropEvidence.ps1"
. "$PSScriptRoot\MineralEvidence.ps1"
. "$PSScriptRoot\CollectionEvidence.ps1"
. "$PSScriptRoot\PotEvidence.ps1"
. "$PSScriptRoot\RidgeForageEvidence.ps1"
. "$PSScriptRoot\RidgeErrandEvidence.ps1"
. "$PSScriptRoot\RidgePondEvidence.ps1"
. "$PSScriptRoot\LinkedFishEvidence.ps1"
. "$PSScriptRoot\ShrineEvidence.ps1"
. "$PSScriptRoot\GuideEvidence.ps1"
. "$PSScriptRoot\MachineEvidence.ps1"
. "$PSScriptRoot\FriendshipEvidence.ps1"
. "$PSScriptRoot\KiarraEvidence.ps1"
. "$PSScriptRoot\KiarraDoors.ps1"
. "$PSScriptRoot\KiwiEvidence.ps1"
. "$PSScriptRoot\HuntEvidence.ps1"
. "$PSScriptRoot\CellarEvidence.ps1"
. "$PSScriptRoot\LolaEvidence.ps1"
. "$PSScriptRoot\SwampEvidence.ps1"
. "$PSScriptRoot\GuildRecipeEvidence.ps1"
. "$PSScriptRoot\FishEvidence.ps1"
. "$PSScriptRoot\ExpandedFishEvidence.ps1"
. "$PSScriptRoot\EmporiumEvidence.ps1"
. "$PSScriptRoot\EmporiumDoorEvidence.ps1"
. "$PSScriptRoot\VineyardLedgerEvidence.ps1"
. "$PSScriptRoot\VineyardEvidence.ps1"
. "$PSScriptRoot\JojaDayEvidence.ps1"
. "$PSScriptRoot\StarfruitEvidence.ps1"
. "$PSScriptRoot\ApplesEvidence.ps1"
. "$PSScriptRoot\VictorEvidence.ps1"
. "$PSScriptRoot\BridgeEvidence.ps1"
. "$PSScriptRoot\FirstYearEvidence.ps1"
. "$PSScriptRoot\FirstTownEvidence.ps1"
. "$PSScriptRoot\ClaireEvidence.ps1"
. "$PSScriptRoot\SlotEvidence.ps1"
. "$PSScriptRoot\RidgeSlotEvidence.ps1"
. "$PSScriptRoot\FirstVineyardEvidence.ps1"
# Preserve exact case and leading zeros. Patches can reuse an ID across
# multiple maps or replace a base row, so collect their evidence together.
$records = [Collections.Generic.Dictionary[string,object]]::new([StringComparer]::Ordinal)
function Add-StoryDefinition([string]$source, [string]$pack, [string]$id, [bool]$conditional = $false) {
    $key = "$source/$id"
    if (!$records.ContainsKey($key)) {
        Assert-Story ($id -cmatch '\A[A-Za-z0-9_][A-Za-z0-9_.:-]{0,511}\z') "unsafe $source identifier"
        $records[$key] = [pscustomobject]@{
            Source=$source; Pack=$pack; Id=$id; Map=''; After=''; ExampleRoute='Untested'
            Shape=[Collections.Generic.List[string]]::new(); Variants=0
            Class=[Collections.Generic.SortedSet[string]]::new([StringComparer]::Ordinal)
            Starts=[Collections.Generic.SortedSet[string]]::new([StringComparer]::Ordinal)
            Ends=[Collections.Generic.SortedSet[string]]::new([StringComparer]::Ordinal)
            Next=[Collections.Generic.SortedSet[string]]::new([StringComparer]::Ordinal)
            Flags=[Collections.Generic.SortedSet[string]]::new([StringComparer]::Ordinal)
        }
    } else {
        [void]$records[$key].Flags.Add('multiple-rows')
        if ($records[$key].Pack -cne $pack) { [void]$records[$key].Flags.Add("patched-by-$pack") }
    }
    if ($conditional) { [void]$records[$key].Flags.Add('patch-condition') }
    return $records[$key]
}
function Add-QuestEvidence([string]$pack, [string]$id, [string]$body, [bool]$conditional = $false) {
    $record = Add-StoryDefinition Quest $pack $id $conditional
    $parts = $body.Split('/')
    if ($pack -ceq 'RSV') { Assert-RidgeErrand $id $parts[0] $parts[4] }
    if ($parts[0] -ceq 'Monster') { Assert-HuntQuest $pack $id $parts[4] }
    if ($pack -ceq 'Base' -and $parts[0] -ceq 'ItemHarvest') {
        Add-HarvestQuest $id $parts[4]
    }
    if ($parts[0] -cmatch '\A[A-Za-z][A-Za-z0-9_.:-]{0,127}\z') {
        [void]$record.Class.Add($parts[0])
    } else { [void]$record.Flags.Add('unresolved-class') }
    if ($parts[0] -cin 'LostItem','Location') {
        $argsList = ([string]$parts[4]).Trim() -split '\s+'
        $map = if ($parts[0] -ceq 'LostItem' -and $argsList.Count -eq 5) { $argsList[2] }
            elseif ($parts[0] -ceq 'Location' -and $argsList.Count -eq 1) { $argsList[0] }
        if ($map -cnotmatch '\A[A-Za-z_][A-Za-z0-9_.:-]*\z' -or
            ($record.Map -and $record.Map -cne $map)) { [void]$record.Flags.Add('ambiguous-map') }
        $record.Map = if ($record.Flags.Contains('ambiguous-map')) { '' } else { $map }
    }
    foreach ($next in $rules.GetMethod('Next').Invoke($null, [object[]]@([string]$parts[5]))) {
        [void]$record.Next.Add($next.Item1)
        if ($next.Item2) { [void]$record.Flags.Add('host-successor') }
    }
}
function Add-OrderEvidence([string]$pack, [string]$id, [string]$type, [string]$tags, $objectives, $elements, [bool]$conditional = $false) {
    $record = Add-StoryDefinition Order $pack $id $conditional
    if ($rules.GetMethod('DormantOrder').Invoke($null, [object[]]@($id,$type,$tags))) {
        [void]$record.Flags.Add('dormant')
    }
    if ($tags) { [void]$record.Flags.Add('required-tags') }
    if ($type -eq '') { $type = 'Town' }
    [void]$record.Class.Add($type)
    # A separate shape per patch variant. Preserve equivalent input tags
    # within a variant without exporting names, queries or descriptions.
    $record.Shape.Add('Variant')
    $variableTag = $variableCount = ''
    $inputs = [Collections.Generic.Dictionary[string,int]]::new([StringComparer]::OrdinalIgnoreCase)
    foreach ($objective in $objectives) {
        if ($objective -is [Newtonsoft.Json.Linq.JObject]) {
            $kind = [string]$objective['Type']
            $data = $objective['Data']
            $qty = [string]$objective['RequiredCount']
            $fail = [string]$objective['FailOnCompletion']
        } else {
            $kind = [string]$objective.Type
            $data = $objective.Data
            $qty = [string]$objective.RequiredCount
            $fail = [string]$objective.FailOnCompletion
        }
        if ($kind -cmatch '\A[A-Za-z][A-Za-z0-9_.:-]{0,127}\z') {
            [void]$record.Flags.Add("objective-$kind")
        } else { [void]$record.Flags.Add('unresolved-objective'); $kind = 'Unknown' }
        $tag = $map = ''
        if ($null -ne $data) {
            $tag = ([string]$data['AcceptedContextTags']).Trim()
            if ($kind -ceq 'Donate' -and [string]$data['DropBox']) { $map = [string]$data['DropBoxGameLocation'] }
            if ($kind -ceq 'Deliver' -and [string]$data['TargetName']) { $map = 'Person' }
            if ($kind -ceq 'Ship' -and [string]$data['UseShipmentValue'] -eq 'true') { $kind = 'Value' }
        }
        if ($map -cnotmatch '\A[A-Za-z_][A-Za-z0-9_.]*\z') { $map = 'None' }
        if ($fail -eq 'true') { $kind = 'Failure' }
        if ($pack -ceq 'Base' -and $kind -ceq 'Collect') {
            if ($id -ceq 'Gus') {
                Assert-Story ($tag -ceq 'egg_item' -and $qty -ceq '24') 'egg collection terms'
                foreach ($entry in $baseObjects.GetEnumerator()) {
                    if ($entry.Value.ContextTags -ccontains 'egg_item') {
                        Assert-Story ($entry.Value.Category -eq -5 -or
                            ($entry.Key -ceq '107' -and $entry.Value.Category -eq 0)) 'egg collection category'
                        Add-HarvestTarget Order $id $qty $entry.Key
                    }
                }
            } elseif ($id -ceq 'Evelyn') {
                Assert-Story ($tag -ceq 'item_leek' -and $qty -ceq '12' -and $choiceObjects['Leek'] -ceq '20') 'leek collection terms'
                Add-HarvestTarget Order $id $qty '20'
            }
        }
        if ($pack -ceq 'RSV' -and $id -ceq 'RSV.UntimedSpecialOrder.HauntedGH' -and $tag -ceq 'item_sweet_gem_berry') {
            Assert-Story ($kind -ceq 'Collect') 'haunted greenhouse collection'
            Add-HarvestTarget Order $id $qty $choiceObjects['Sweet Gem Berry']
        }
        $form = if ($tag -match '\A(?:item_|id_o_|id_\(o\))[a-z0-9_.-]+\z') { 'Exact' }
            elseif ($kind -ceq 'Donate' -and $tag -cmatch '\A(?:color_[a-z_]+(?:/color_[a-z_]+)*|id_c_[0-9]+|egg_item|milk_item|trash_item|bone_item|wine_item)\z') {
                'Group.' + $tag.Replace('/','.')
            }
            elseif ($kind -ceq 'Donate' -and $tag -ceq 'juice_item, preserve_sheet_index_192') { 'Group.Juice' }
            elseif ($kind -ceq 'Donate' -and $tag -ceq '!forage_item, category_vegetable, quality_gold') { 'Group.Vegetable' }
            elseif ($tag.Contains('{')) { 'Variable' } else { 'Other' }
        if ($form -ceq 'Variable') {
            Assert-Story (!$variableTag -or ($tag -ceq $variableTag -and $qty -ceq $variableCount)) "different variable counters $id"
            $variableTag = $tag
            $variableCount = $qty
        }
        if ($qty -cnotmatch '\A[1-9][0-9]{0,6}\z') { $qty = '0' }
        if (!$inputs.ContainsKey($tag)) { $inputs.Add($tag, $inputs.Count) }
        $record.Shape.Add(($kind,$form,$qty,$map,$inputs[$tag] -join ':'))
    }
    if ($variableTag) {
        Add-OrderChoiceSet $id $record.Variants $variableTag $variableCount $elements
    }
    $record.Variants++
}
$mods = Join-Path $GamePath 'Mods'
$roots = [ordered]@{
    AGE = "[CP] Adventurer's Guild Expanded for 1.6"
    RSV = 'Ridgeside Village\[CP] Ridgeside Village'
    SVE = 'Stardew Valley Expanded\[CP] Stardew Valley Expanded'
}
$quests = [Collections.Generic.Dictionary[string,object]]::new([StringComparer]::Ordinal)
$orders = [Collections.Generic.Dictionary[string,object]]::new([StringComparer]::Ordinal)
$starts = New-StringSet
$mailStarts = New-StringSet
$entries = New-StringSet
$deletions = New-StringSet
$commands = [Collections.Generic.List[object]]::new()
$stats = @{ Conditional=0; ScriptBranches=0; Mail=0; Successors=0; Stubs=0; Removed=0; Other=0; Hooks=0 }
function Read-Entry([string]$key, [string]$body, [string]$pack, [bool]$conditional = $false) {
    $id = $key.Split('/')[0]
    $entry = $key.Contains('/') -or $key -match '^\d+$'
    if ($entry) {
        [void]$entries.Add($id)
        $record = Add-StoryDefinition Event $pack $id $conditional
    }
    foreach ($hit in [regex]::Matches($body, '(?i)(?:^|/)(addQuest|removeQuest)\s+([\w.]+)')) {
        if (!$entry) { $stats.ScriptBranches++ }
        else { [void]$record.Flags.Add('quest-command') }
        $commands.Add([pscustomobject]@{Id=$hit.Groups[2].Value; Scene=$id.Split('_')[0]; Action=$hit.Groups[1].Value; Branch=!$entry})
    }
}
function Read-Letter([string]$letter) {
    $id = Read-Rule QuestMail $letter
    if ($id) { [void]$starts.Add($id); [void]$mailStarts.Add($id); $stats.Mail++ }
}
function New-ContentReader([string]$path) {
    [Microsoft.Xna.Framework.Content.ContentManager]::new([Microsoft.Xna.Framework.GameServiceContainer]::new(), $path)
}
$cm = New-ContentReader (Join-Path $GamePath 'Content')
# Keep only fields needed to supply the matching tests. Never construct an
# item or run the game's tag, objective or donation handlers.
$tagRows = [Collections.Generic.List[string]]::new()
$baseObjects = $cm.Load[System.Collections.Generic.Dictionary[string,StardewValley.GameData.Objects.ObjectData]]('Data/Objects')
$fruit = $cm.Load[System.Collections.Generic.Dictionary[string,StardewValley.GameData.Crops.CropData]]('Data/Crops')['486']
Assert-Story ($baseObjects['268'].Name -ceq 'Starfruit' -and $baseObjects['268'].Category -eq -79 -and
    $fruit.HarvestItemId -ceq '268' -and $fruit.Seasons.Count -eq 1 -and [string]$fruit.Seasons[0] -ceq 'Summer' -and
    ($fruit.DaysInPhase | Measure-Object -Sum).Sum -eq 13) 'Starfruit identity, season and base growth'
foreach ($pair in $baseObjects.GetEnumerator()) {
    $data = $pair.Value
    Add-ChoiceObject $pair.Key $data.Name $data.Type
    if ($pair.Key -cnotmatch '^\d+$' -or $data.Type -cnotin 'Basic','Fish' -or $data.Category -ge 0) { continue }
    $facts = foreach ($term in $data.ContextTags) {
        if ($term -cmatch '\A(?:color_[a-z_]+|forage_item|trash_item|egg_item|milk_item|bone_item|juice_item|fish_river|fish_ocean|fish_lake|fish_crab_pot)\z') { $term }
    }
    if ($facts) { $tagRows.Add(('O',$pair.Key,$data.Type,('cat' + $data.Category),($facts -join ',') -join [char]9)) }
}
foreach ($pair in $cm.Load[System.Collections.Generic.Dictionary[string,StardewValley.GameData.Shirts.ShirtData]]('Data/Shirts').GetEnumerator()) {
    if ($pair.Key -cmatch '^\d+$') { $tagRows.Add(('S',$pair.Key,'Clothing','cat0','' -join [char]9)) }
}
foreach ($pair in $cm.Load[System.Collections.Generic.Dictionary[string,StardewValley.GameData.Pants.PantsData]]('Data/Pants').GetEnumerator()) {
    if ($pair.Key -cmatch '^\d+$') { $tagRows.Add(('P',$pair.Key,'Clothing','cat0','' -join [char]9)) }
}
$game = [Mono.Cecil.AssemblyDefinition]::ReadAssembly((Join-Path $GamePath 'Stardew Valley.dll'))
try {
    Assert-MachineMethods $game
    Assert-FriendshipEvidence $game
    Assert-HuntMethods $game
    Assert-CastMethods $game
    # Compare personal collections with local fields. In particular, never
    # call the game's shipping percentage helper to obtain a count.
    $awards = $game.MainModule.GetType('StardewValley.Stats')
    Assert-MethodEvidence $awards 'checkForCookingAchievements' @('call StardewValley.Game1::get_player',
        'ldfld StardewValley.Farmer::cookingRecipes','ldfld StardewValley.Farmer::recipesCooked')
    Assert-MethodEvidence $awards 'checkForCraftingAchievements' @('call StardewValley.Game1::get_player',
        'ldfld StardewValley.Farmer::craftingRecipes','ldstr Wedding Ring')
    Assert-MethodEvidence $awards 'checkForFishingAchievements' @('call StardewValley.Game1::get_player',
        'ldfld StardewValley.Farmer::fishCaught','ldfld StardewValley.GameData.Objects.ObjectData::ExcludeFromFishingCollection')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.Utility')) 'getFarmerItemsShippedPercent' @(
        'call StardewValley.Game1::get_player','ldfld StardewValley.Farmer::basicShipped',
        'stsfld StardewValley.Utility::recentlyDiscoveredMissingBasicShippedItem')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.SpecialOrders.SpecialOrder')) 'GetDaysLeft' @(
        'ldfld StardewValley.SpecialOrders.SpecialOrder::dueDate','callvirt StardewValley.WorldDate::get_TotalDays')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.WorldDate')) 'get_TotalDays' @(
        'call StardewValley.WorldDate::GetDaysPlayed')
    # The pack's condition spelling differs from the actual save flag.
    # Pin the exact membership key and the pending farm-wide delivery.
    $mart = $game.MainModule.GetType('StardewValley.Locations.JojaMart')
    Assert-MethodEvidence $mart 'buyMovieTheater' @('ldstr ccMovieTheater','ldstr ccMovieTheaterJoja',
        'call StardewValley.Game1::addMailForTomorrow')
    # Completing the Missing Bundle queues a silent farm-wide flag.
    # A queued restoration and a theater already open are distinct.
    $abandoned = $game.MainModule.GetType('StardewValley.Locations.AbandonedJojaMart')
    Assert-MethodEvidence $abandoned 'doRestoreAreaCutscene' @('ldstr ccMovieTheater',
        'call StardewValley.Game1::addMailForTomorrow')
    $restorations = 0
    foreach ($op in ($abandoned.Methods | Where-Object Name -CEQ 'doRestoreAreaCutscene').Body.Instructions) {
        if ($op.OpCode.Name -cne 'ldstr' -or $op.Operand -cne 'ccMovieTheater') { continue }
        $call = $op.Next.Next.Next
        if ($op.Next.OpCode.Name -ceq 'ldc.i4.1' -and $op.Next.Next.OpCode.Name -ceq 'ldc.i4.1' -and
            $call.OpCode.Name -ceq 'call' -and $call.Operand.DeclaringType.FullName -ceq 'StardewValley.Game1' -and
            $call.Operand.Name -ceq 'addMailForTomorrow' -and $call.Operand.Parameters.Count -eq 3) { $restorations++ }
    }
    Assert-Story ($restorations -eq 1) 'Missing Bundle queues ccMovieTheater for everyone without a letter'
    Assert-MethodEvidence $mart 'answerDialogue' @('ldstr JojaMember','call StardewValley.Game1::addMailForTomorrow',
        'ldstr 26','callvirt StardewValley.Farmer::removeQuest')
    $member = ($mart.Methods | Where-Object Name -CEQ 'answerDialogue').Body.Instructions |
        Where-Object { $_.OpCode.Name -ceq 'ldstr' -and $_.Operand -ceq 'JojaMember' }
    Assert-Story ($member.Next.OpCode.Name -ceq 'ldc.i4.1' -and $member.Next.Next.OpCode.Name -ceq 'ldc.i4.1' -and
        $member.Next.Next.Next.Operand.Name -ceq 'addMailForTomorrow') 'membership is queued for all players without a letter'
    $form = $game.MainModule.GetType('StardewValley.Menus.JojaCDMenu')
    $repairs = @('ldstr ccVault','ldstr ccPantry','ldstr ccBoilerRoom','ldstr ccCraftsRoom','ldstr ccFishTank')
    $purchases = @('ldstr jojaVault','ldstr jojaPantry','ldstr jojaBoilerRoom','ldstr jojaCraftsRoom','ldstr jojaFishTank')
    Assert-MethodEvidence $form '.ctor' ($repairs + 'call StardewValley.Utility::doesAnyFarmerHaveOrWillReceiveMail')
    Assert-MethodEvidence $form 'receiveLeftClick' ($repairs + $purchases + 'call StardewValley.Game1::addMailForTomorrow')
    Assert-CeremonyMethods $game
    Assert-WineMethod $game
    Assert-LolaMethods $game
    Assert-MineralMethods $game
    $mountain=$game.MainModule.GetType('StardewValley.Locations.Mountain')
    Assert-MethodEvidence $mountain 'DayUpdate' @('callvirt StardewValley.Stats::get_DaysPlayed','ldstr landslideDone')
    $days=($mountain.Methods | Where-Object Name -CEQ 'DayUpdate').Body.Instructions | Where-Object Offset -EQ 49
    Assert-Story ($days.OpCode.Name -ceq 'ldc.i4.5' -and $days.Next.OpCode.Name -ceq 'blt.un.s') 'landslide day five'
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.Locations.FishShop')) 'performAction' @(
        'ldstr WarpBoatTunnel','ldfld StardewValley.Farmer::mailReceived','ldstr willyBackRoomInvitation','ldstr BoatTunnel')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.Menus.TitleMenu')) 'createdNewCharacter' @('ldstr 60367')
    Assert-CinemaMethods $game
    Assert-VolcanoMethods $game
    Assert-SendMail $game
    Assert-QueryMethods $game
    $preconditions=$game.MainModule.GetType('StardewValley.Preconditions')
    Assert-MethodEvidence $preconditions 'DaysPlayed' @('call StardewValley.Game1::get_stats','callvirt StardewValley.Stats::get_DaysPlayed')
    $dayOps=($preconditions.Methods | Where-Object Name -ceq 'DaysPlayed').Body.Instructions
    Assert-Story (($dayOps -join ' ') -match '::get_DaysPlayed.{0,110}: cgt IL_....: ret') 'strict day threshold'
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.Game1')) 'get_stats' @(
        'call StardewValley.Game1::get_player','ldfld StardewValley.Farmer::stats')
    Assert-MethodEvidence $preconditions 'DayOfMonth' @('ldsfld StardewValley.Game1::dayOfMonth')
    Assert-MethodEvidence $preconditions 'Weather' @('ldstr sunny','callvirt StardewValley.GameLocation::IsRainingHere')
    Assert-MethodEvidence $preconditions 'FreeInventorySlots' @('callvirt StardewValley.Farmer::freeSpotsInInventory')
    $yearOps=($preconditions.Methods | Where-Object Name -ceq 'Year').Body.Instructions
    Assert-Story (($yearOps -join ' ') -match '::year IL_....: ldc.i4.1 IL_....: ceq IL_....: ret') 'first-year equality'
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.Event/DefaultCommands')) 'Mail' @(
        'callvirt StardewValley.Farmer::hasOrWillReceiveMail','call StardewValley.Game1::addMailForTomorrow')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.Dialogue')) 'prepareCurrentDialogueForDisplay' @(
        'call StardewValley.ItemRegistry::GetData','call StardewValley.ItemRegistry::Create',
        'callvirt StardewValley.Farmer::addItemToInventoryBool','callvirt StardewValley.Farmer::addItemByMenuIfNecessary')
    $festivalOps=($game.MainModule.GetType('StardewValley.GameLocation').Methods | Where-Object Name -ceq 'AreStoresClosedForFestival').Body.Instructions
    Assert-Story (($festivalOps -join ' ') -match '::getStartTimeOfFestival.{0,28}ldc.i4 1900 IL_....: clt') 'only early festivals close shops'
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.Event')) 'tryToLoadFestival' @(
        'callvirt StardewValley.GameLocation::get_Name','ldsfld StardewValley.Game1::timeOfDay')
    Assert-MethodEvidence $preconditions 'NpcVisible' @('call StardewValley.Game1::getCharacterFromName','call StardewValley.NPC::get_IsInvisible')
    Assert-MethodEvidence $preconditions 'MissingPet' @('callvirt StardewValley.Farmer::hasPet','ldfld StardewValley.Farmer::whichPetType',
        'call StardewValley.Extensions.StringExtensions::EqualsIgnoreCase')
    Assert-MethodEvidence $preconditions 'SpouseBed' @('callvirt StardewValley.Locations.FarmHouse::GetSpouseBed')
    Assert-MethodEvidence $preconditions 'NotUpcomingFestival' @('call StardewValley.Preconditions::UpcomingFestival')
    Assert-MethodEvidence $preconditions 'UpcomingFestival' @('ldsfld StardewValley.Game1::dayOfMonth','call StardewValley.Utility::isFestivalDay')
    Assert-MethodEvidence $preconditions 'Skill' @('callvirt StardewValley.Farmer::GetUnmodifiedSkillLevel')
    $farmerType=$game.MainModule.GetType('StardewValley.Farmer')
    Assert-MethodEvidence $farmerType 'GetUnmodifiedSkillLevel' @('ldfld StardewValley.Farmer::fishingLevel')
    Assert-MethodEvidence $farmerType 'hasPet' @('call StardewValley.Game1::getFarm','call StardewValley.Game1::getAllFarmers',
        'call StardewValley.Utility::getHomeOfFarmer','ldfld StardewValley.GameLocation::characters')
    $houseType=$game.MainModule.GetType('StardewValley.Locations.FarmHouse')
    Assert-MethodEvidence $houseType 'GetSpouseBed' @('ldstr Krobus','callvirt StardewValley.Farmer::hasCurrentOrPendingRoommate',
        'call StardewValley.Locations.FarmHouse::GetBed')
    Assert-MethodEvidence $houseType 'GetBed' @('ldfld StardewValley.GameLocation::furniture','callvirt StardewValley.Objects.BedFurniture::get_bedType')
    $bedType=$game.MainModule.GetType('StardewValley.Objects.BedFurniture')
    Assert-MethodEvidence $bedType 'get_bedType' @('ldstr double','ldstr child','call StardewValley.Objects.Furniture::getData')
    Assert-MethodEvidence $bedType 'initNetFields' @('ldfld StardewValley.Objects.BedFurniture::_bedType','ldstr _bedType')
    $enum=$game.MainModule.GetType('StardewValley.Objects.BedFurniture/BedType')
    Assert-Story (($enum.Fields | Where-Object Name -ceq 'Double').Constant -eq 1 -and
        ($enum.Fields | Where-Object Name -ceq 'Any').Constant -eq -1) 'bed values'
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.Preconditions')) 'Tile' @(
        'ldsfld StardewValley.Game1::xLocationAfterWarp','ldsfld StardewValley.Game1::yLocationAfterWarp')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.SpecialOrders.Objectives.DonateObjective')) 'GetDropboxLocationName' @(
        'ldstr Trailer','ldstr pamHouseUpgrade','callvirt StardewValley.Farmer::hasOrWillReceiveMail','ldstr Trailer_Big')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.Game1')) 'warpFarmer' @(
        'ldstr Trailer','ldstr pamHouseUpgrade','ldfld StardewValley.Farmer::mailReceived','ldstr Trailer_Big')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.Crop')) 'harvest' @(
        'callvirt StardewValley.TerrainFeatures.HoeDirt::GetFertilizerQualityBoostLevel',
        'callvirt StardewValley.Farmer::get_FarmingLevel','callvirt System.Random::NextDouble',
        'ldfld StardewValley.GameData.Crops.CropData::HarvestMinQuality','ldfld StardewValley.GameData.Crops.CropData::HarvestMaxQuality')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.TerrainFeatures.HoeDirt')) 'GetFertilizerQualityBoostLevel' @(
        'ldfld StardewValley.TerrainFeatures.HoeDirt::fertilizer','ldstr 368','ldstr 369','ldstr 919')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.Item')) '_PopulateContextTags' @(
        'ldstr quality_gold','ldstr quality_iridium')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.ItemContextTagManager')) 'GetBaseContextTags' @(
        'ldstr category_vegetable')
    $collect = $game.MainModule.GetType('StardewValley.SpecialOrders.Objectives.CollectObjective')
    Assert-MethodEvidence $collect '_Register' @('ldfld StardewValley.SpecialOrders.SpecialOrder::onItemCollected',
        'ldvirtftn StardewValley.SpecialOrders.Objectives.CollectObjective::OnItemShipped')
    Assert-MethodEvidence $collect 'OnItemShipped' @('callvirt StardewValley.Item::GetContextTags',
        'call StardewValley.ItemContextTagManager::DoAnyTagsMatch')
    $desert = $game.MainModule.GetType('StardewValley.Locations.DesertFestival')
    Assert-MethodEvidence $desert 'SetupFestivalDay' @('ldstr DesertFestivalMarlon',
        'call StardewValley.SpecialOrders.SpecialOrder::UpdateAvailableSpecialOrders')
    Assert-MethodEvidence $desert 'CleanupFestival' @('ldstr DesertFestivalMarlon',
        'call StardewValley.SpecialOrders.SpecialOrder::RemoveAllSpecialOrders')
    Assert-MethodEvidence $desert 'performAction' @('ldstr DesertMarlon','ldstr Desert_Festival_Marlon',
        'ldstr DesertFestivalMarlon','ldfld StardewValley.FarmerTeam::acceptedSpecialOrderTypes',
        'ldftn StardewValley.Locations.DesertFestival/<>c::<performAction>b__70_2')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.Locations.DesertFestival/<>c')) '<performAction>b__70_2' @(
        'ldstr DesertFestivalMarlon','newobj StardewValley.Menus.SpecialOrdersBoard::.ctor')
    $board = $game.MainModule.GetType('StardewValley.Menus.SpecialOrdersBoard')
    Assert-MethodEvidence $board 'receiveLeftClick' @('ldfld StardewValley.FarmerTeam::acceptedSpecialOrderTypes',
        'ldfld StardewValley.SpecialOrders.SpecialOrder::generationSeed','ldfld StardewValley.SpecialOrders.SpecialOrder::questKey')
    $slots = foreach ($ctor in $board.Methods | Where-Object Name -CEQ '.ctor') {
        foreach ($op in $ctor.Body.Instructions) {
            if ($op.Operand.Name -ceq 'GetAvailableSpecialOrder') { $op.Previous.Previous.Previous.OpCode.Name }
        }
    }
    Assert-Story (($slots -join ',') -ceq 'ldc.i4.0,ldc.i4.1') 'left and right special order slots'
    $bus = $game.MainModule.GetType('StardewValley.Locations.BusStop')
    Assert-MethodEvidence $bus 'checkAction' @('ldstr ccVault','call StardewValley.Locations.BusStop::get_TicketPrice')
    Assert-MethodEvidence $bus 'answerDialogue' @('ldstr Pam','ldfld StardewValley.Network.NetWorldState::canDriveYourselfToday',
        'call StardewValley.Locations.BusStop::get_TicketPrice','callvirt StardewValley.Farmer::get_Money')
    $fare = ($bus.Methods | Where-Object Name -CEQ 'get_TicketPrice').Body.Instructions
    Assert-Story ($fare.Count -eq 3 -and $fare[1].OpCode.Name -ceq 'ldfld' -and
        $fare[1].Operand.Name -ceq '<TicketPrice>k__BackingField') 'read-only bus fare'
    $drivers = ($bus.Methods | Where-Object Name -CEQ 'answerDialogue').Body.Instructions |
        Where-Object { $_.Operand.Name -ceq 'get_TilePoint' }
    Assert-Story ($drivers.Count -eq 2 -and $drivers[0].Next.Next.Operand -eq 21 -and
        $drivers[1].Next.Next.Operand -eq 10) 'Pam boarding tile'
    $kart = $game.MainModule.GetType('StardewValley.Minigames.MineCart')
    $score = $game.MainModule.GetType('StardewValley.SpecialOrders.Objectives.JKScoreObjective')
    Assert-MethodEvidence $score '_Register' @('ldfld StardewValley.SpecialOrders.SpecialOrder::onJKScoreAchieved',
        'ldvirtftn StardewValley.SpecialOrders.Objectives.JKScoreObjective::OnNewValue')
    Assert-MethodEvidence $score 'OnNewValue' @('ldfld StardewValley.SpecialOrders.Objectives.OrderObjective::currentCount',
        'call System.Math::Max','call System.Math::Min','callvirt StardewValley.SpecialOrders.Objectives.OrderObjective::SetCount')
    Assert-MethodEvidence $kart 'submitHighScore' @('ldfld StardewValley.SpecialOrders.SpecialOrder::onJKScoreAchieved',
        'ldfld StardewValley.Minigames.MineCart::score')
    $submit = ($kart.Methods | Where-Object Name -CEQ 'Die').Body.Instructions |
        Where-Object { $_.Operand -is [Mono.Cecil.MethodReference] -and $_.Operand.Name -ceq 'submitHighScore' }
    Assert-Story ($submit.Previous.Previous.OpCode.Name -clike 'bne.un*' -and
        $submit.Previous.Previous.Previous.OpCode.Name -ceq 'ldc.i4.2') 'endless mode submits the score'
    foreach ($award in @(@('CollectFruit',1000),@('UpdateFruitsSummary',5000),@('CollectCoin',30))) {
        $ops = ($kart.Methods | Where-Object Name -CEQ $award[0]).Body.Instructions
        $bonus = $ops | Where-Object { $_.OpCode.Name -like 'ldc.i4*' -and $_.Operand -eq $award[1] }
        Assert-Story ($bonus.Next.OpCode.Name -ceq 'add' -and $bonus.Next.Next.Operand.Name -ceq 'score') "arcade scoring $($award[0])"
    }
    $item = $game.MainModule.GetType('StardewValley.Object')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.CraftingRecipe')) 'createItem' @(
        'ldfld StardewValley.CraftingRecipe::isCookingRecipe','ldstr QI_COOKING',
        'callvirt StardewValley.FarmerTeam::SpecialOrderRuleActive','ldfld StardewValley.Object::orderData')
    Assert-MethodEvidence $item '_PopulateContextTags' @('ldstr quality_qi','ldstr QI_COOKING','ldfld StardewValley.Object::orderData')
    Assert-MethodEvidence $item 'sellToStorePrice' @('ldfld StardewValley.Object::price','call StardewValley.Item::get_Quality',
        'ldfld StardewValley.Farmer::difficultyModifier')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.Game1/<_newDayAfterFade>d__784')) 'MoveNext' @(
        'callvirt StardewValley.Item::sellToStorePrice','callvirt StardewValley.Item::get_Stack',
        'ldfld StardewValley.SpecialOrders.SpecialOrder::onItemShipped')
    $shipping = $game.MainModule.GetType('StardewValley.SpecialOrders.Objectives.ShipObjective')
    Assert-MethodEvidence $shipping 'OnItemShipped' @('callvirt StardewValley.Item::GetContextTags',
        'ldfld StardewValley.SpecialOrders.Objectives.ShipObjective::useShipmentValue',
        'callvirt StardewValley.SpecialOrders.Objectives.OrderObjective::IncrementCount')
    $credit = ($shipping.Methods | Where-Object Name -CEQ 'OnItemShipped').Body.Instructions |
        Where-Object { $_.OpCode.Name -ceq 'ldarg.3' -and $_.Next.Operand.Name -ceq 'IncrementCount' }
    Assert-Story (@($credit).Count -eq 1 -and $credit.Previous.Previous.OpCode.Name -clike 'brfalse*') 'shipment value branch'
    Assert-MethodEvidence $item 'checkForAction' @('ldstr (BC)159','callvirt StardewValley.Object::CheckForActionOnJunimoKartArcadeSystem')
    Assert-MethodEvidence $item 'CheckForActionOnJunimoKartArcadeSystem' @('ldstr Endless','ldstr MinecartGame')
    $museum = $game.MainModule.GetType('StardewValley.Locations.LibraryMuseum')
    Assert-MethodEvidence $museum 'IsItemSuitableForDonation' @('ldstr museum_donatable','ldstr not_museum_donatable',
        'ldstr item_type_arch','ldstr item_type_minerals','call StardewValley.Locations.LibraryMuseum::HasDonatedArtifact')
    Assert-MethodEvidence $museum 'OpenGuntherDialogueMenu' @('ldfld StardewValley.Locations.LibraryMuseum::mutex',
        'callvirt StardewValley.Network.NetMutex::IsLocked')
    Assert-MethodEvidence $museum 'isTileSuitableForMuseumPiece' @('ldstr Buildings','ldstr untitled tile sheet',
        'call StardewValley.Locations.LibraryMuseum::HasDonatedArtifactAt')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.Menus.MuseumMenu')) 'receiveLeftClick' @(
        'ldstr 24','callvirt StardewValley.Farmer::completeQuest','callvirt StardewValley.Item::ConsumeStack')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.TerrainFeatures.Bush')) 'shake' @(
        'ldstr 520702','callvirt StardewValley.Farmer::get_hasMagnifyingGlass','callvirt StardewValley.Locations.Town::initiateMagnifyingGlassGet')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.Locations.Town')) 'mgThief_afterSpeech' @(
        'ldstr 31','callvirt StardewValley.Farmer::set_hasMagnifyingGlass','callvirt StardewValley.Farmer::removeQuest')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.Preconditions')) 'Tile' @(
        'ldsfld StardewValley.Game1::xLocationAfterWarp','ldsfld StardewValley.Game1::yLocationAfterWarp')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.GameLocation')) 'startEvent' @(
        'call StardewValley.GameLocation::get_NameOrUniqueName','call StardewValley.Game1::getLocationRequest',
        'stfld StardewValley.Event::exitLocation')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.Game1')) 'eventFinished' @(
        'ldfld StardewValley.Event::exitLocation','call StardewValley.Game1::warpFarmer')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.Event')) 'endBehaviors' @(
        'ldstr dialogue','call StardewValley.Event::exitEvent')
    $endOps = ($game.MainModule.GetType('StardewValley.Event').Methods | Where-Object Name -ceq 'endBehaviors').Body.Instructions
    $dialogue = $null
    foreach ($op in $endOps) {
        if ($op.OpCode.Name -ceq 'ldstr' -and $op.Operand -ceq 'dialogue') { $dialogue = $op.Next.Next.Operand }
    }
    $calls = [Collections.Generic.List[string]]::new()
    for ($op = $dialogue; $null -ne $op -and $op.Offset -lt $dialogue.Offset + 180; $op = $op.Next) {
        if ($op.Operand -is [Mono.Cecil.MethodReference]) {
            $calls.Add($op.Operand.DeclaringType.Name + '.' + $op.Operand.Name)
        }
    }
    Assert-Story (($calls -join ' ') -cmatch 'Game1\.getCharacterFromName .*NPC\.get_CurrentDialogue Stack.1\.Clear NPC\.get_CurrentDialogue Dialogue\.\.ctor Stack.1\.Push') 'end dialogue replaces the previous line'
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.Event')) 'changeLocation' @(
        'call StardewValley.Game1::getLocationRequest','call StardewValley.Game1::warpFarmer')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.Event')) 'answerDialogue' @(
        'ldstr fork','call System.Convert::ToInt32','ldfld StardewValley.Event::specialEventVariable1',
        'stfld StardewValley.Event::specialEventVariable1')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.Event/DefaultCommands')) 'Fork' @(
        'ldfld StardewValley.Event::specialEventVariable1','stfld StardewValley.Event::forked')
    $person = $game.MainModule.GetType('StardewValley.NPC')
    $donate = $game.MainModule.GetType('StardewValley.SpecialOrders.Objectives.DonateObjective')
    Assert-MethodEvidence $donate 'GetAcceptCount' @(
        'callvirt StardewValley.SpecialOrders.Objectives.DonateObjective::IsValidItem',
        'call StardewValley.SpecialOrders.Objectives.OrderObjective::GetMaxCount',
        'call StardewValley.SpecialOrders.Objectives.OrderObjective::GetCount','call System.Math::Min')
    Assert-MethodEvidence $donate 'Confirm' @('call StardewValley.SpecialOrders.Objectives.OrderObjective::GetCount',
        'call StardewValley.SpecialOrders.Objectives.OrderObjective::GetMaxCount',
        'ldfld StardewValley.SpecialOrders.Objectives.DonateObjective::confirmed')
    Assert-MethodEvidence $donate 'IsValidItem' @('ldfld StardewValley.SpecialOrders.Objectives.DonateObjective::acceptableContextTagSets',
        'callvirt StardewValley.Item::GetContextTags')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.SpecialOrders.SpecialOrder')) 'UpdateDonationCounts' @(
        'ldfld StardewValley.SpecialOrders.SpecialOrder::donatedItems',
        'callvirt StardewValley.SpecialOrders.Objectives.DonateObjective::IsValidItem',
        'callvirt StardewValley.Item::get_Stack','callvirt StardewValley.SpecialOrders.Objectives.OrderObjective::SetCount')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.GameLocation')) 'performAction' @(
        'ldstr DropBox','callvirt StardewValley.SpecialOrders.SpecialOrder::UsesDropBox',
        'ldfld StardewValley.SpecialOrders.SpecialOrder::donateMutex','callvirt StardewValley.Network.NetMutex::RequestLock')
    Assert-MethodEvidence $person 'checkAction' @('callvirt StardewValley.NPC::tryToReceiveActiveObject')
    $receive = ($person.Methods | Where-Object Name -ceq 'tryToReceiveActiveObject').Body.Instructions -join ' '
    $delivery = $receive.IndexOf('SpecialOrder::onItemDelivered')
    Assert-Story ($delivery -gt 0 -and $delivery -lt $receive.IndexOf('NPC::CanReceiveGifts') -and
        $delivery -lt $receive.IndexOf('not_giftable') -and $delivery -lt $receive.IndexOf('Item::canBeGivenAsGift')) 'special order handoff before gift rejection'
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.Internal.ShopBuilder')) 'GetShopStock' @(
        'callvirt StardewValley.GameData.GenericSpawnItemData::get_Id','newobj StardewValley.ItemStockInformation::.ctor')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.Util.SynchronizedShopStock')) 'GetQualifiedSyncedKey' @(
        'ldstr /Global/','ldfld StardewValley.ItemStockInformation::SyncedKey','call System.String::Concat')
    Assert-MethodEvidence $person 'tryToReceiveActiveObject' @('ldstr 130','ldstr accept_',
        'ldstr (O)864','ldstr (O)865','ldstr (O)866','ldstr (O)867','ldstr (O)868','ldstr (O)869',
        'callvirt StardewValley.Farmer::hasQuest','call StardewValley.NPC::TryGetDialogue','stfld StardewValley.Dialogue::onFinish')
    $exchange = $game.MainModule.GetType('StardewValley.NPC/<>c__DisplayClass233_0')
    Assert-MethodEvidence $exchange '<tryToReceiveActiveObject>b__2' @('callvirt StardewValley.Item::get_ParentSheetIndex',
        'ldfld StardewValley.Object::questItem','callvirt StardewValley.Farmer::reduceActiveItemByOne')
    $callback = $exchange.Methods | Where-Object Name -CEQ '<tryToReceiveActiveObject>b__2'
    $increment = $callback.Body.Instructions | Where-Object { $_.Operand -is [Mono.Cecil.MethodReference] -and $_.Operand.Name -ceq 'get_ParentSheetIndex' }
    Assert-Story ($increment.Next.OpCode.Name -ceq 'ldc.i4.1' -and $increment.Next.Next.OpCode.Name -ceq 'add') 'next trade item'
    $west = $game.MainModule.GetType('StardewValley.Locations.IslandWest')
    Assert-MethodEvidence $west 'checkAction' @('ldstr Birdie','ldstr birdieQuestBegun','ldstr 130','ldstr (O)870',
        'ldstr birdieQuestFinished','callvirt StardewValley.Farmer::hasQuest','callvirt StardewValley.NPC::get_IsInvisible')
    Assert-MethodEvidence $west 'resetLocalState' @('ldstr Birdie','call StardewValley.GameLocation::IsRainingHere',
        'callvirt StardewValley.NPC::set_IsInvisible')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.Event/DefaultCommands')) 'AwardFestivalPrize' @(
        'ldstr memento','ldstr (O)864','ldfld StardewValley.Object::questItem','ldstr birdiereward')
    Assert-MethodEvidence $person 'tryToReceiveActiveObject' @('ldstr 25','callvirt StardewValley.Farmer::completeQuest',
        'call StardewValley.Friendship::get_GiftsThisWeek','callvirt StardewValley.Friendship::get_GiftsToday')
    Assert-MethodEvidence $person 'receiveGift' @('callvirt StardewValley.Farmer::onGiftGiven')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.Farmer')) 'get_canUnderstandDwarves' @(
        'call StardewValley.Game1::get_MasterPlayer','ldstr HasDwarvishTranslationGuide')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.SpecialOrders.Objectives.GiftObjective')) 'OnGiftGiven' @(
        'ldfld StardewValley.SpecialOrders.Objectives.GiftObjective::acceptableContextTagSets',
        'ldfld StardewValley.SpecialOrders.Objectives.GiftObjective::minimumLikeLevel',
        'callvirt StardewValley.NPC::getGiftTasteForThisItem','callvirt StardewValley.SpecialOrders.Objectives.OrderObjective::IncrementCount')
    Assert-MethodEvidence $person 'checkAction' @('ldstr Krobus','ldstr 28','ldstr krobusUnseal',
        'callvirt StardewValley.Farmer::hasQuest','callvirt StardewValley.Farmer::removeQuest',
        'ldstr Henchman','ldstr Henchman1','ldstr 27','callvirt StardewValley.Farmer::addQuest')
    Assert-MethodEvidence $person 'tryToReceiveActiveObject' @('ldstr Henchman','ldstr WitchSwamp','ldstr (O)308',
        'ldfld StardewValley.Character::controller','ldfld StardewValley.NPC::removeHenchmanEvent')
    Assert-MethodEvidence $person 'performRemoveHenchman' @('ldstr 27','ldstr henchmanGone',
        'callvirt StardewValley.Farmer::removeQuest','callvirt StardewValley.Network.NetWorldState::set_IsGoblinRemoved')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.Locations.Railroad')) 'MakeMapModifications' @(
        'ldfld StardewValley.Locations.Railroad::witchStatueGone','ldstr witchStatueGone',
        'ldfld StardewValley.Farmer::mailReceived','call StardewValley.GameLocation::removeTile')
    $location = $game.MainModule.GetType('StardewValley.GameLocation')
    Assert-MethodEvidence $location 'performAction' @('ldstr MinecartTransport','call StardewValley.GameLocation::ShowMineCartMenu')
    Assert-MethodEvidence $location 'ShowMineCartMenu' @(
        'ldfld StardewValley.GameData.Minecarts.MinecartNetworkData::UnlockCondition',
        'ldfld StardewValley.GameData.Minecarts.MinecartDestinationData::Condition',
        'ldfld StardewValley.GameData.Minecarts.MinecartDestinationData::Price')
    $payment = $game.MainModule.GetType('StardewValley.GameLocation/<>c__DisplayClass398_1')
    Assert-MethodEvidence $payment '<ShowMineCartMenu>b__1' @('callvirt StardewValley.Farmer::get_Money',
        'callvirt StardewValley.Farmer::set_Money','call StardewValley.GameLocation::MinecartWarp')
    $ops = ($payment.Methods | Where-Object Name -CEQ '<ShowMineCartMenu>b__1').Body.Instructions
    Assert-Story (($ops | Where-Object Offset -EQ 25).OpCode.Name -ceq 'blt.s') 'exact ticket price is affordable'
    Assert-MethodEvidence $location 'performAction' @('ldstr Arcade_Minecart','callvirt StardewValley.Farmer::get_hasSkullKey',
        'ldstr Endless','ldstr MinecartGame')
    Assert-MethodEvidence $location 'answerDialogueAction' @('ldstr MinecartGame_Endless','newobj StardewValley.Minigames.MineCart::.ctor')
    $choice = ($location.Methods | Where-Object Name -CEQ 'answerDialogueAction').Body.Instructions |
        Where-Object { $_.OpCode.Name -ceq 'ldstr' -and $_.Operand -ceq 'MinecartGame_Endless' }
    Assert-Story ($choice.Next.Next.Operand.Next.OpCode.Name -ceq 'ldc.i4.2' -and
        $choice.Next.Next.Operand.Next.Next.Operand.DeclaringType.Name -ceq 'MineCart') 'Endless starts mode 2'
    Assert-MethodEvidence $location 'performTouchAction' @('ldstr MagicalSeal','ldstr krobusUnseal')
    Assert-MethodEvidence $location 'setUpLocationSpecificFlair' @('ldstr BugLand',
        'callvirt StardewValley.Farmer::get_hasDarkTalisman','callvirt StardewValley.GameLocation::CanItemBePlacedHere',
        'ldfld StardewValley.GameLocation::overlayObjects','newobj StardewValley.Objects.SpecialItem::.ctor')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.Objects.SpecialItem')) 'actionWhenReceived' @(
        'callvirt StardewValley.Farmer::set_hasDarkTalisman')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.Farmer')) 'get_hasDarkTalisman' @('ldstr HasDarkTalisman')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.Locations.Railroad')) 'checkAction' @(
        'callvirt StardewValley.Farmer::get_hasDarkTalisman','ldfld StardewValley.Locations.Railroad::witchStatueGone','ldstr witchStatueGone')
    Assert-MethodEvidence $location 'performAction' @('ldstr MagicInk','ldstr hasPickedUpMagicInk','callvirt StardewValley.Farmer::set_hasMagicInk')
    foreach ($kind in 'Shirt','Pants') {
        $definition = $game.MainModule.GetType("StardewValley.ItemTypeDefinitions.$($kind)DataDefinition")
        $descriptor = $definition.Methods | Where-Object Name -eq 'get_StandardDescriptor'
        Assert-Story ($descriptor.Body.Instructions[0].Operand -ceq 'C') "clothing descriptor $kind"
    }
} finally { $game.Dispose() }
$baseQuests = $cm.Load[System.Collections.Generic.Dictionary[string,string]]('Data/Quests')
foreach ($id in '24','25','27','28','29','31','127','130') {
    Assert-Story ($baseQuests[$id].StartsWith('Basic/')) "passage or story quest class $id"
}
$tradeLocations = $cm.Load[System.Collections.Generic.Dictionary[string,string]]('Strings/Locations')
$intro = $tradeLocations['IslandSecret_Event_BirdieIntro'].Split('/')
$finish = $tradeLocations['IslandSecret_Event_BirdieFinished'].Split('/')
Assert-Story ($intro -ccontains 'awardFestivalPrize memento true' -and $intro -ccontains 'addQuest 130' -and
    $finish -ccontains 'removeQuest 130' -and $finish -ccontains 'awardFestivalPrize birdieReward true') 'island trade scenes'
$tradeItem = 864
foreach ($recipient in 'Kent','Gus','Sandy','George','Wizard','Willy') {
    $tradeLines = $cm.Load[System.Collections.Generic.Dictionary[string,string]]("Characters/Dialogue/$recipient")
    Assert-Story ($tradeLines.ContainsKey("accept_$tradeItem") -and $baseObjects["$tradeItem"].Type -ceq 'Quest') "trade $tradeItem"
    $tradeItem++
}
Assert-Story ($baseObjects['870'].Type -ceq 'Quest') 'last trade'
$townScenes = $cm.Load[System.Collections.Generic.Dictionary[string,string]]('Data/Events/Town')
$timedKeys = @($townScenes.Keys -cmatch '^(831125|2481135)/')
Assert-Story ($timedKeys.Count -eq 2 -and $timedKeys[0] -cmatch '^831125/.*/t 1000 1600($|/)' -and
    $timedKeys[1] -cmatch '^2481135/.*/t 900 1600($|/)') "Town event priority and entry times ($timedKeys)"
Assert-Story ($townScenes.ContainsKey('611439/j 4/t 800 1300/w sunny/a 0 54/H')) 'Community opening and landing'
$journalDoors = @{
    WizardHouse = @('112/n seenJunimoNote')
    AnimalShop = @('92/e 91/i 78/t 900 1700')
    SamHouse = @('95/e 93/k 94/t 1800 1950/i 136/y 2','94/e 93/k 95/t 1800 1950/i 136/y 1')
    Beach = @('739330/t 600 1710/*n spring_2_1','733330/f Sam 750/w sunny/t 700 1500/z winter/y 1')
}
foreach ($place in $journalDoors.Keys) {
    $localScenes = $cm.Load[System.Collections.Generic.Dictionary[string,string]]("Data/Events/$place")
    foreach ($key in $journalDoors[$place]) {
        Assert-Story ($localScenes.ContainsKey($key)) "Journal visit at $place"
    }
}
$beds=$cm.Load[Collections.Generic.Dictionary[string,string]]('Data/Furniture')
Assert-Story (($beds.Values -cmatch '/bed double/').Count -gt 0 -and ($beds.Values -cmatch '/bed child/').Count -gt 0) 'furniture definitions'
$tour=$cm.Load[Collections.Generic.List[StardewValley.GameData.TriggerActionData]]('Data/TriggerActions') |
    Where-Object Id -ceq 'Mail_Elliott_Tour1'
Assert-Story ($tour.Trigger -ceq 'DayStarted' -and $tour.Condition -ceq 'PLAYER_HAS_SEEN_EVENT Current 3912125, !PLAYER_HAS_CONVERSATION_TOPIC Current ElliottGone1' -and
    $tour.Actions -ccontains 'MarkEventSeen Current 3912126') 'first tour letter marks the farmhouse prerequisite'
$winterStart = $cm.Load[System.Collections.Generic.Dictionary[string,string]]('Data/Events/BusStop')
$museumStart = $cm.Load[System.Collections.Generic.Dictionary[string,string]]('Data/Events/ArchaeologyHouse')
Assert-Story ($winterStart['520702/a 11 23 11 24/t 600 1600/z spring/z fall/z summer'].Split('/') -ccontains 'addQuest 31' -and
    $museumStart['0/n somethingToDonate/l somethingWasDonated'].Split('/') -ccontains 'addQuest 24') 'town quest starts'
$woodsScenes = $cm.Load[System.Collections.Generic.Dictionary[string,string]]('Data/Events/Woods')
$cake = $townScenes['6184644/e 8675611/O Haley/A haleyCakewalk2/t 600 1500/w sunny/i 220'].Split('/')
$syrup = $woodsScenes['2120303/S 23/i 724/t 600 1900'].Split('/')
Assert-Story ($cake -ccontains 'removeQuest 127' -and $cake -ccontains 'removeItem 220' -and
    $syrup -ccontains 'removeQuest 29' -and $syrup -ccontains 'removeItem 724') 'base story handoffs'
$baseOrders = $cm.Load[System.Collections.Generic.Dictionary[string,StardewValley.GameData.SpecialOrders.SpecialOrderData]]('Data/SpecialOrders')
Assert-MineEvidence $baseQuests $baseOrders
Assert-HuntOrders $baseOrders
Assert-WizardOrders $baseOrders $baseObjects
$festivalDays = $cm.Load[Collections.Generic.Dictionary[string,StardewValley.GameData.PassiveFestivalData]]('Data/PassiveFestivals')
$day = $festivalDays['DesertFestival']
Assert-Story ($day.Season.ToString() -ceq 'Spring' -and $day.StartDay -eq 15 -and $day.EndDay -eq 17 -and
    $day.StartTime -eq 1000 -and $day.Condition -ceq 'LOCATION_ACCESSIBLE Desert' -and
    $day.MapReplacements['Desert'] -ceq 'DesertFestival') 'festival board dates and map'
[void][Reflection.Assembly]::LoadFrom((Join-Path $GamePath 'xTile.dll'))
$festivalMap = $cm.Load[xTile.Map]('Maps/Desert-Festival')
Assert-MineralData $baseOrders['QiChallenge4'] $baseObjects $cm
$pierre = $baseOrders['Pierre']
Assert-Story ($pierre.Requester -ceq 'Pierre' -and !$pierre.Repeatable -and !$pierre.RequiredTags -and
    !$pierre.OrderType -and !$pierre.SpecialRule -and !$pierre.Condition -and $pierre.Duration.ToString() -ceq 'Month' -and
    $pierre.Objectives.Count -eq 2 -and $pierre.Objectives[0].Type -ceq 'Collect' -and $pierre.Objectives[1].Type -ceq 'Donate' -and
    $pierre.Objectives[1].Data['DropBox'] -ceq 'PierreBox' -and $pierre.Objectives[1].Data['DropBoxGameLocation'] -ceq 'SeedShop') 'vegetable order terms'
foreach ($row in $pierre.Objectives) {
    Assert-Story ($row.RequiredCount -ceq '25' -and $row.Data['AcceptedContextTags'] -ceq '!forage_item, category_vegetable, quality_gold') 'vegetable requirements'
}
$town = $cm.Load[xTile.Map]('Maps/Town').GetLayer('Buildings')
$shop = $cm.Load[xTile.Map]('Maps/SeedShop').GetLayer('Buildings')
foreach ($x in 43,44) { Assert-Story ($town.Tiles[$x,56].Properties['Action'].ToString() -ceq 'LockedDoorWarp 6 29 SeedShop 900 2100') 'shop door' }
foreach ($x in 18,19) { Assert-Story ($shop.Tiles[$x,28].Properties['Action'].ToString() -ceq 'DropBox PierreBox') 'vegetable box' }
Assert-Story ($festivalMap.GetLayer('Buildings').Tiles[19,7].Properties['Action'].ToString() -ceq 'DesertMarlon' -and
    $festivalMap.Properties['Warp'].ToString() -ceq '8 5 SkullCave 7 8') 'festival counter and cave'
foreach ($key in 'DesertFestivalMarlon1','DesertFestivalMarlon2','DesertFestivalMarlon3') {
    $offer = $baseOrders[$key]
    Assert-Story ($offer.Requester -ceq 'Marlon' -and $offer.OrderType -ceq 'DesertFestivalMarlon' -and
        $offer.Duration.ToString() -ceq 'OneDay' -and !$offer.Condition -and !$offer.RequiredTags -and
        !$offer.SpecialRule -and $offer.Objectives.Count -eq 1 -and $offer.Objectives[0].Data.Count -eq 1) "festival offer $key"
}
$giftOrder = $baseOrders['QiChallenge7']
$food = $baseOrders['QiChallenge6']
Assert-Story ($food.OrderType -ceq 'Qi' -and $food.SpecialRule -ceq 'QI_COOKING' -and $food.Duration.ToString() -ceq 'TwoWeeks' -and
    $food.Objectives.Count -eq 1 -and $food.Objectives[0].Type -ceq 'Ship' -and $food.Objectives[0].RequiredCount -ceq '100000' -and
    $food.Objectives[0].Data['AcceptedContextTags'] -ceq 'quality_qi' -and $food.Objectives[0].Data['UseShipmentValue'] -ceq 'True') 'fresh food earnings'
$arcade = $baseOrders['QiChallenge3']
Assert-Story ($arcade.OrderType -ceq 'Qi' -and !$arcade.SpecialRule -and $arcade.Duration.ToString() -ceq 'Week' -and
    $arcade.Objectives.Count -eq 1 -and $arcade.Objectives[0].Type -ceq 'JKScore' -and
    $arcade.Objectives[0].RequiredCount -ceq '50000' -and $arcade.Objectives[0].Data['AcceptedContextTags'] -ceq 'placeholder') 'best run goal'
Assert-Story ($giftOrder.OrderType -ceq 'Qi' -and !$giftOrder.SpecialRule -and $giftOrder.Objectives.Count -eq 1 -and
    $giftOrder.Objectives[0].Type -ceq 'Gift' -and $giftOrder.Objectives[0].RequiredCount -ceq '50' -and
    $giftOrder.Objectives[0].Data.Count -eq 1 -and $giftOrder.Objectives[0].Data['MinimumLikeLevel'] -ceq 'Loved') 'loved gift goal'
foreach ($pair in $baseQuests.GetEnumerator()) {
    $quests[$pair.Key] = @{ Pack='Base' }
    Add-QuestEvidence Base $pair.Key $pair.Value
}
foreach ($pair in $baseOrders.GetEnumerator()) {
    $orders[$pair.Key] = @{ Pack='Base'; Type=$pair.Value.OrderType; Tags=$pair.Value.RequiredTags }
    Add-OrderEvidence Base $pair.Key $pair.Value.OrderType $pair.Value.RequiredTags $pair.Value.Objectives $pair.Value.RandomizedElements
}
foreach ($letter in $cm.Load[System.Collections.Generic.Dictionary[string,string]]('Data/Mail').Values) { Read-Letter $letter }
foreach ($file in Get-ChildItem -LiteralPath (Join-Path $GamePath 'Content\Data\Events') -File -Filter '*.xnb') {
    if ($file.BaseName.Contains('.')) { continue }
    foreach ($pair in $cm.Load[System.Collections.Generic.Dictionary[string,string]]('Data/Events/' + $file.BaseName).GetEnumerator()) {
        Read-Entry $pair.Key $pair.Value Base
    }
}
Write-Output "Story Base: $($quests.Count) quests, $($orders.Count) orders, $($entries.Count) event IDs"
foreach ($id in $entries) { Assert-Story ((Read-Rule EventPack $id) -eq 'Base') "base event $id" }
$known = @{}
$scriptIndex = New-ScriptEvidence $dll $cm
$dayEvidence = New-DayEvidence $cm $dll
$expandedHandoffs = New-StringSet
$ceremonyPatches = @{}
foreach ($pack in $roots.Keys) {
    $path = Join-Path $mods $roots[$pack]
    if (!(Test-Path -LiteralPath $path -PathType Container)) { Write-Warning "Skipping unavailable $pack"; continue }
    $known[$pack] = $path
    if ($pack -ceq 'SVE') {
        $morris = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $path 'code/NPCs/Morris.json'))) 'Morris'
        $desk = 0
        foreach ($patch in $morris['Changes']) {
            if ($null -eq $patch['FromFile'] -or $patch['FromFile'].ToString() -notlike '*/MorrisDeskSpeak.tbin') { continue }
            Assert-Story ($patch['Target'].ToString() -ieq 'Maps/JojaMart' -and
                $patch['When']['HasSeenEvent'].ToString() -ceq '502261' -and
                $patch['When']['HasSeenEvent |contains=6665290'].ToString() -ieq 'false') 'Expanded theater desk lock'
            $desk++
        }
        Assert-Story ($desk -eq 1) 'one Expanded desk replacement'
    }
    if ($pack -ceq 'RSV') { Read-RidgeChoiceObjects $path }
    $reader = New-ContentReader $path
    $q = $quests.Count
    $o = $orders.Count
    $n = $entries.Count
    foreach ($file in Get-ChildItem -LiteralPath $path -Recurse -File -Filter '*.json') {
        if ($file.FullName -match '[\\/](i18n|Translations)[\\/]' -or $file.Name -eq 'CutContent.json') { continue }
        $raw = [IO.File]::ReadAllText($file.FullName)
        if ($raw -notmatch 'data/(events/|quests|specialorders|mail|triggeractions)') { continue }
        $doc = Read-CompanionPackJson $raw $file.Name
        if ($null -eq $doc) { continue }
        foreach ($target in $doc.SelectTokens('$..Target')) {
            $name = $target.ToString()
            if ($name -ieq 'data/triggeractions') {
                Read-DayPatch $dayEvidence $pack $target.Parent.Parent
                continue
            }
            if ($name -notmatch '^data/(events/.+|quests|specialorders|mail)$') { continue }
            $patch = $target.Parent.Parent
            $conditional = $null -ne $patch['When']
            if ($name -match '^data/events/' -and $patch['Action'].ToString() -eq 'Load') {
                $from = $patch['FromFile'].ToString()
                if ($from -match '^assets/XNBs/[\w.]+\.xnb$') {
                    $asset = $from.Substring(0, $from.Length - 4)
                    foreach ($pair in $reader.Load[System.Collections.Generic.Dictionary[string,string]]($asset).GetEnumerator()) {
                        if ($pair.Key -like '100000000000/*FlashShifter.StardewValleyExpandedCP.0000') { $stats.Stubs++; continue }
                        Read-Entry $pair.Key $pair.Value $pack $conditional
                    }
                }
                continue
            }
            if ($patch['Entries'] -isnot [Newtonsoft.Json.Linq.JObject]) { continue }
            foreach ($row in $patch['Entries'].Properties()) {
                $id = $row.Name
                if ($pack -ceq 'SVE' -and $name -match '^data/events/' -and $id -cmatch '^(191393|502261)(/|$)') {
                    $sceneId = $Matches[1]
                    Assert-Story (!$ceremonyPatches.ContainsKey($sceneId)) "unique Expanded ceremony $sceneId"
                    $ceremonyPatches[$sceneId] = @{ Patch = $patch; File = [IO.Path]::GetRelativePath($path,$file.FullName).Replace('\','/') }
                }
                if ($pack -ceq 'SVE' -and $name -eq 'Data/Events/BusStop' -and $id -ceq '520702/t 600 1600/z spring/z fall/z summer') {
                    Assert-Story ($row.Value.ToString().Split('/') -ccontains 'addQuest 31') 'Expanded bus stop request'
                }
                if ($pack -ceq 'SVE' -and $name -eq 'Data/Events/ArchaeologyHouse' -and $id -ceq '0/n somethingToDonate/l somethingWasDonated') {
                    Assert-Story ($row.Value.ToString().Split('/') -ccontains 'addQuest 24') 'Expanded archaeology request'
                }
                if ($pack -ceq 'SVE' -and $name -match '^data/events/' -and $id -match '^(6184644|2120303)/') {
                    $eventsForMap = if ($name -eq 'Data/Events/Town') { $townScenes } else { $woodsScenes }
                    $expandedActions = $row.Value.ToString().Split('/')
                    Assert-Story ($eventsForMap.ContainsKey($id)) "Expanded entry key $id"
                    foreach ($command in $eventsForMap[$id].Split('/')) {
                        if ($command -match '^remove(Item|Quest) ') {
                            Assert-Story ($expandedActions -ccontains $command) "Expanded handoff $command"
                        }
                    }
                    [void]$expandedHandoffs.Add($id)
                }
                if ($pack -ceq 'AGE' -and $name -eq 'Data/Events/Sewer' -and $id.StartsWith('9280020/')) {
                    $sewerActions = $row.Value.ToString().Split('/')
                    Assert-Story ([string]$patch['When']['sewerChanges'] -eq 'true' -and
                        $sewerActions -ccontains 'removeQuest 928000111' -and $sewerActions -ccontains 'addQuest 928000121') 'guild sewer progression'
                    foreach ($item in 'supert_TrueSlimeEnergy','421','269','557') {
                        Assert-Story ($sewerActions -ccontains "removeItem $item") "guild sewer item $item"
                    }
                }
                if ($row.Value.Type -eq 'Null') {
                    $stats.Removed++
                    if ($name -match '^data/events/') { [void]$deletions.Add('Event/' + $id.Split('/')[0]) }
                    elseif ($name -eq 'data/quests') { [void]$deletions.Add("Quest/$id") }
                    elseif ($name -eq 'data/specialorders') { [void]$deletions.Add("Order/$id") }
                    continue
                }
                if ($conditional) { $stats.Conditional++ }
                switch -Regex ($name) {
                    '^data/quests$' {
                        if (!$quests.ContainsKey($id)) { $quests[$id] = @{Pack=$pack} }
                        Add-QuestEvidence $pack $id $row.Value.ToString() $conditional
                    }
                    '^data/specialorders$' {
                        if (!$orders.ContainsKey($id)) { $orders[$id] = @{Pack=$pack} }
                        if ($deliveryChecks.Keys -ccontains $id) {
                            $counterKeys = [Collections.Generic.List[string]]::new()
                            foreach ($line in $row.Value['Objectives']) {
                                Assert-Story ([string]$line['Type'] -ceq 'Deliver') "direct delivery $id"
                                $counterKeys.Add(('{0} {1} {2}' -f [string]$line['Data']['TargetName'],
                                    [string]$line['RequiredCount'],[string]$line['Data']['AcceptedContextTags']))
                            }
                            Assert-Story (($counterKeys -join '|') -ceq ($deliveryChecks[$id] -join '|')) "delivery recipients and amounts $id"
                            [void]$directOrders.Add($id)
                        }
                        if ($pack -ceq 'SVE' -and $id -ceq 'Olivia') { Assert-CellarOrder $row.Value }
                        if ($pack -ceq 'SVE' -and $id -ceq 'Lance') { Assert-MonsterCrops $row.Value $path }
                        if ($pack -ceq 'SVE' -and $id -ceq 'HenchmanHouseRepaired') { Assert-SwampOrder $row.Value }
                        if ($pack -ceq 'RSV') {
                            Assert-RidgePotOrder $id $row.Value
                            if ($id -ceq 'RSV.SpecialOrder.LolaRings') { Assert-LolaOrder $row.Value }
                            if ($id -ceq 'RSV.SpecialOrder.AguarGeodes') { Assert-GeodeOrder $row.Value }
                            Assert-RidgeForageOrder $id $row.Value
                            if ($id -ceq 'RSV.SpecialOrder.SlayViperial') { Assert-RidgeHunt $row.Value }
                        }
                        if ($pack -ceq 'SVE' -and $id -ceq 'Susan') { Assert-SusanMachineOrder $row.Value }
                        $orders[$id].Type = [string]$row.Value['OrderType']
                        $orders[$id].Tags = [string]$row.Value['RequiredTags']
                        Add-OrderEvidence $pack $id $orders[$id].Type $orders[$id].Tags $row.Value['Objectives'] $row.Value['RandomizedElements'] $conditional
                    }
                    '^data/mail$' {
                        if ($row.Value.ToString().Length -gt 0) { [void]$scriptIndex.Mail.Add("$pack/$id") }
                        Read-Letter $row.Value.ToString()
                    }
                    '^data/events/' {
                        Register-Script $scriptIndex $pack $name $id $row.Value.ToString() $patch['When']
                        Read-Entry $id $row.Value.ToString() $pack $conditional
                    }
                }
            }
        }
    }
    Write-Output "Story $pack additions: $($quests.Count-$q) quests, $($orders.Count-$o) orders, $($entries.Count-$n) event IDs"
}
Assert-CeremonyEntries $townScenes $dll $known['SVE'] $ceremonyPatches
$baseFish = $cm.Load[System.Collections.Generic.Dictionary[string,string]]('Data/Fish')
Assert-PotEvidence $baseOrders $baseObjects $baseFish ($known.ContainsKey('RSV'))
if ($known['RSV']) { Assert-RidgeFish $known['RSV'] }
if ($known['SVE']) {
    Assert-ExpandedFish $known['SVE']
    Assert-Emporium $known['SVE']
    Assert-EmporiumDoor $known['SVE']
    Assert-VineyardLedger $known['SVE'] $dll
    Assert-Vineyard $known['SVE']
    Assert-JojaDay $known['SVE']
    Assert-Starfruit $known['SVE']
    Assert-Apples $known['SVE']
    Assert-Victor $known['SVE']
    Assert-Bridge $known['SVE'] $GamePath
    Assert-FirstYear $known['SVE']
    Assert-FirstTown $known['SVE']
    Assert-Claire $known['SVE']
    Assert-SlotRewards $known['SVE'] $known['AGE']
    Assert-FirstVineyard $known['SVE'] $GamePath
    $summerEnd = $cm.Load[Collections.Generic.Dictionary[string,string]]('Data/Festivals/summer28')
    Assert-Story ($summerEnd['conditions'] -ceq 'Beach/2200 2400' -and $baseObjects['621'].Name -ceq 'Quality Sprinkler' -and
        $baseObjects['188'].Name -ceq 'Green Bean' -and $baseObjects['336'].Name -ceq 'Gold Bar' -and
        $baseObjects['268'].Name -ceq 'Starfruit' -and
        $baseObjects['745'].Name -ceq 'Strawberry Seeds') 'night festival and first-year reward identities'
}
Assert-RidgeForageEvidence $known['RSV'] $baseObjects
if ($known['RSV']) { Assert-RidgeWalks $known['RSV'] }
if ($known['RSV']) { Assert-RidgeSlotRewards $known['RSV'] }
if ($known['RSV']) {
    Assert-Kiarra $known['RSV']
    Assert-KiarraDoors $known['RSV']
    Assert-Kiwi $known['RSV'] $known['SVE']
}
if ($known['RSV']) { Assert-RidgePond $known['RSV'] }
if ($known['RSV']) { Assert-LinkedFish $known['RSV'] }
if ($known['SVE']) {
    Assert-Story ($expandedHandoffs.Count -eq 2) 'Expanded forest and town event replacements'
    Assert-CellarMaps $known['SVE'] $baseObjects $GamePath
    $shop = [xTile.Format.FormatManager]::Instance.LoadMap((Join-Path $known['SVE'] 'assets/Maps/Locations/SeedShop.tbin')).GetLayer('Buildings')
    foreach ($x in 18,19) { Assert-Story ($shop.Tiles[$x,28].Properties['Action'].ToString() -ceq 'DropBox PierreBox') 'expanded vegetable box' }
    [xml]$desertMap = [IO.File]::ReadAllText((Join-Path $known['SVE'] 'assets/Maps/FestivalMaps/Desert-Festival.tmx'))
    $counter = $desertMap.SelectNodes('/map/objectgroup[@name="Buildings"]/object[@x="304" and @y="112"]/properties/property[@name="Action"]')
    Assert-Story ($counter.Count -eq 1 -and $counter[0].value -ceq 'DesertMarlon' -and
        $desertMap.SelectSingleNode('/map/properties/property[@name="Warp"]').value -ceq '8 5 SkullCave 7 8') 'SVE festival counter and cave'
}
if ($known['SVE']) { Assert-SwampMaps $known['SVE'] $cm $dll }
if ($known['SVE']) { Assert-ForestVisits $known['SVE'] $dll }
if ($known['SVE']) { Assert-Pondwood $known['SVE'] }
if ($known['SVE']) { Assert-Badlands $known['SVE'] $dll }
if ($known['SVE']) { Assert-Highlands $known['SVE'] $dll }
if ($known['SVE']) { Assert-Townhouse $known['SVE'] $dll }
Assert-VanillaCinema $dll $cm
if ($known['SVE']) { Assert-Cinema $known['SVE'] $dll $cm }
if ($known['SVE']) { Assert-Reef $known['SVE'] $dll }
if ($known['SVE']) { Assert-Volcano $known['SVE'] $dll $cm }
if ($known['SVE']) { Assert-TrioEvidence $known['SVE'] }
if ($known['SVE']) { Assert-MarlonEvidence $known['SVE'] $dll }
if ($known['AGE']) { Assert-GuildRecipeEvidence $known['AGE'] }
foreach ($job in $deliveryChecks.Keys) {
    $packId = if ($job.StartsWith('RSV.')) { 'RSV' } else { 'SVE' }
    if ($known[$packId]) { Assert-Story ($directOrders.Contains($job)) "installed delivery $job" }
}
Assert-HuntInventory $known
Assert-MachineEvidence $cm $baseOrders $baseObjects ($known.ContainsKey('SVE'))
Assert-CollectionEvidence $cm $baseOrders $known['SVE']
# Compare both directions against the compiled index. Its map and prior
# scene are one known example, never a claim that a door is open today.
$eventIndex = $dll.GetType('StardewCompanion.StorySources').GetField('Events', [Reflection.BindingFlags]'Static,NonPublic').GetValue($null)
$expectedEvents = New-StringSet
foreach ($eventRow in $eventIndex.GetEnumerator()) {
    $scene = $eventRow.Value
    if ($scene.Pack -ceq 'Base' -or $known.ContainsKey($scene.Pack)) {
        [void]$expectedEvents.Add($eventRow.Key)
    }
}
if (!$entries.SetEquals($expectedEvents)) {
    $extra = foreach ($id in $entries) {
        if (!$expectedEvents.Contains($id)) { "$($records["Event/$id"].Pack)/$id" }
    }
    $absent = foreach ($id in $expectedEvents) { if (!$entries.Contains($id)) { $id } }
    throw "Story event inventory differs. Raw IDs outside the index: $extra. Indexed IDs missing in raw data: $absent."
}
# Join against the independent board fixture for this build. Only the
# example map is exercised. Keep untested tasks and missing definitions explicit.
$doors = [Collections.Generic.Dictionary[string,object]]::new([StringComparer]::Ordinal)
foreach ($row in Import-Csv -LiteralPath (Join-Path $PSScriptRoot 'Lifecycle/bin/Release/net10.0/scene-doors.tsv') -Delimiter "`t") {
    Assert-Story ($row.Result -cin 'Grouped','Linked','Separate','Script','NoDoor','LocalOnly','NoWalk') 'example result'
    $doors.Add($row.Id, $row)
}
Assert-Story ($doors.Count -eq $eventIndex.Count) 'all example IDs'
foreach ($id in $entries) {
    $scene = $eventIndex[$id]
    $record = $records["Event/$id"]
    Assert-Story ($record.Pack -ceq $scene.Pack) "event origin $id"
    $sample = $doors["event:$id"]
    Assert-Story ($sample.Pack -ceq $scene.Pack -and $sample.ExampleMap -ceq $scene.Map -and
        ($sample.Result -ceq 'Script') -eq $scene.Script) "route fixture $id"
    $record.ExampleRoute = $sample.Result
    $record.Map = $scene.Map
    $record.After = $scene.After
    if ($record.After -and !$entries.Contains($record.After)) { [void]$record.Flags.Add('external-prior') }
    if ($scene.Optional) { [void]$record.Flags.Add('optional') }
    if ($scene.Script) {
        [void]$record.Class.Add('ScriptOrRepeat')
        [void]$record.Flags.Add('script-or-repeat')
        if (Read-Rule ScriptGuide $id) { [void]$record.Flags.Add('script-guide') }
    } else { [void]$record.Class.Add('Entry') }
}
foreach ($pair in $quests.GetEnumerator()) {
    Assert-Story ((Read-Rule QuestPack $pair.Key) -eq $pair.Value.Pack) "source for quest $($pair.Key)"
    $record = $records['Quest/' + $pair.Key]
    foreach ($next in $record.Next) {
        Assert-Story ($quests.ContainsKey($next)) "continuation $next"
        [void]$starts.Add($next)
        $stats.Successors++
    }
}
foreach ($cmd in $commands) {
    Assert-Story ($quests.ContainsKey($cmd.Id)) "event uses undefined quest $($cmd.Id)"
    $record = $records['Quest/' + $cmd.Id]
    if ($cmd.Branch) { [void]$record.Flags.Add('script-branch') }
    if ($cmd.Action -eq 'addQuest') {
        $first = Read-Rule QuestStart $cmd.Id
        Assert-Story ($first -eq $cmd.Scene -or ($cmd.Id -eq '92800082' -and $cmd.Scene -eq '9280012')) "opening scene $($cmd.Scene) for $($cmd.Id)"
        [void]$starts.Add($cmd.Id)
        [void]$record.Starts.Add($cmd.Scene)
        [void]$record.Flags.Add('added-by-script')
    } else {
        # Explicit script cleanup and optional refusal do not prove completion.
        [void]$record.Flags.Add('removed-by-script')
        if ($cmd.Scene -eq '1028000' -or ($cmd.Id -eq '8280020' -and $cmd.Branch)) { continue }
        $last = Read-Rule QuestEnd $cmd.Id
        $alternative = Read-Rule AlternateEnd $cmd.Id
        Assert-Story ($last -eq $cmd.Scene -or $alternative -eq $cmd.Scene) "closing scene $($cmd.Scene) for $($cmd.Id)"
    }
}
foreach ($id in $quests.Keys) {
    $record = $records["Quest/$id"]
    $first = Read-Rule QuestStart $id
    $hint = Read-Rule QuestHint $id
    if ($first -or $hint) { [void]$starts.Add($id) }
    if ($first) { [void]$record.Starts.Add($first) }
    foreach ($method in 'QuestEnd','AlternateEnd') {
        $last = Read-Rule $method $id
        if ($last) { [void]$record.Ends.Add($last) }
    }
    if ($hint) { [void]$record.Flags.Add('guide-hint') }
    if ($mailStarts.Contains($id)) { [void]$record.Flags.Add('mail-start') }
    if (Read-Rule DailyQuest $id) { [void]$record.Flags.Add('rotating') }
    if (Read-Rule DormantQuest $id) { [void]$record.Flags.Add('dormant') }
    if (Read-Rule ChoiceQuest $id) { [void]$record.Flags.Add('choice') }
    Assert-Story ($starts.Contains($id)) "no start or guidance for quest $id"
}
foreach ($pair in $orders.GetEnumerator()) {
    $id = $pair.Key
    $type = [string]$pair.Value.Type
    $origin = $rules.GetMethod('OrderPack').Invoke($null,[object[]]@([string]$id,$type))
    Assert-Story ($origin -eq $pair.Value.Pack) "order source $id"
    $start = Read-Rule OrderStart $id
    if ($start) {
        Assert-Story ((Read-Rule OrderTags $id) -ceq [string]$pair.Value.Tags) "story order definition tags $id"
        $record = $records["Order/$id"]
        [void]$record.Flags.Add('scripted-start')
        [void]$record.Starts.Add($start)
        Assert-Story ($entries.Contains($start)) "unknown trigger $start for order $id"
        $last = Read-Rule OrderEnd $id
        if ($last) {
            Assert-Story ($entries.Contains($last)) "unknown follow-up $last for order $id"
            [void]$record.Ends.Add($last)
        }
        $stats.Hooks++
    } else {
        Assert-Story ($type -in '','Qi','RSVTownSO','RSVNinjaSO','DesertFestivalMarlon','QF:RSVNonexistent') "unknown board for order $id"
    }
}
# Verify the concrete dialogue keys used by NPC.tryToReceiveActiveObject.
foreach ($item in 864..869) {
    $who = Read-Rule TradeRecipient $item
    $lines = $cm.Load[System.Collections.Generic.Dictionary[string,string]]("Characters/Dialogue/$who")
    Assert-Story ($lines.ContainsKey("accept_$item")) "island exchange $item"
}
# Read the installed extension assemblies as metadata. Never load or invoke
# extension code. SVE's handler table has additional cross-pack hooks that
# are not installed order definitions. RSV adds direct orders by literal ID.
$missing = New-StringSet
$verified = New-StringSet
$modules = New-StringSet
foreach ($pack in 'SVE','RSV') {
    if (!$known.ContainsKey($pack)) { continue }
    $folder = Split-Path -Parent $known[$pack]
    $fileName = if ($pack -eq 'SVE') { 'StardewValleyExpanded.dll' } else { 'RidgesideVillage.dll' }
    $file = Get-ChildItem -LiteralPath $folder -Recurse -File -Filter $fileName | Select-Object -First 1
    if ($null -eq $file) { Write-Warning "$pack code module unavailable"; continue }
    [void]$modules.Add($pack)
    $asm = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($file.FullName)
    try {
        Assert-ScriptModule $scriptIndex $pack $asm $file.DirectoryName
        Assert-GuideEvidence $pack $asm $known[$pack]
        if ($pack -ceq 'SVE') { Assert-ShadowConditions $asm }
        if ($pack -ceq 'RSV') {
            Assert-ShrineEvidence $asm $known['RSV'] $file.DirectoryName
            Assert-ProposalEvidence $asm
        }
        foreach ($type in $asm.MainModule.Types) {
            foreach ($method in $type.Methods) {
                if (!$method.HasBody) { continue }
                if ($type.Name -eq 'AddSpecialOrdersAfterEvents' -and $method.Name -eq '.cctor') {
                    $table = @($method.Body.Instructions | Where-Object { $_.OpCode.Code -eq 'Ldstr' } | ForEach-Object { $_.Operand })
                    Assert-Story ($table.Count % 3 -eq 0) 'SVE hook table layout'
                    for ($i=0; $i -lt $table.Count; $i+=3) {
                        $key = $table[$i]
                        if (!$orders.ContainsKey($key)) {
                            Assert-Story ($missing.Add($key)) 'duplicate unmatched hook'
                            $record = Add-StoryDefinition UnmatchedHook $pack $key
                            $record.ExampleRoute = 'NoDefinition'
                            [void]$record.Class.Add('OrderHook')
                            [void]$record.Flags.Add('no-order-definition')
                            if ($table[$i+1]) { [void]$record.Starts.Add($table[$i+1]) }
                            if ($table[$i+2]) { [void]$record.Ends.Add($table[$i+2]) }
                            continue
                        }
                        Assert-Story ((Read-Rule OrderStart $key) -eq $table[$i+1] -and (Read-Rule OrderEnd $key) -eq $table[$i+2]) "SVE hook $key"
                        [void]$verified.Add($key)
                    }
                } elseif ($method.Name -eq 'OnEventFinished' -and $type.Name -in 'QuestController','SpecialOrders') {
                    foreach ($i in $method.Body.Instructions) {
                        if ($i.OpCode.Code -ne 'Ldstr' -or $i.Operand -notlike 'RSV.UntimedSpecialOrder.*') { continue }
                        Assert-Story ($orders.ContainsKey($i.Operand) -and (Read-Rule OrderStart $i.Operand)) 'RSV direct order'
                        [void]$verified.Add($i.Operand)
                    }
                }
            }
        }
    } finally { $asm.Dispose() }
}
foreach ($id in $verified) { [void]$records["Order/$id"].Flags.Add('verified-hook') }
foreach ($key in $deletions) {
    if ($records.ContainsKey($key)) { [void]$records[$key].Flags.Add('removal-row') }
}
Write-Output "Story code hooks with local definitions $($verified.Count), optional farm hooks checked separately $($missing.Count)"
# Check other installed mod folders for additional direct patches. They are
# reported separately, never evaluated as enabled content or copied to disk.
foreach ($dir in Get-ChildItem -LiteralPath $mods -Directory) {
    if ($dir.Name -in @($roots.Values | ForEach-Object { $_.Split('\')[0] })) { continue }
    foreach ($file in Get-ChildItem -LiteralPath $dir.FullName -Recurse -File -Filter '*.json') {
        if ($file.FullName -match '[\\/](i18n|Translations)[\\/]') { continue }
        if ([IO.File]::ReadAllText($file.FullName) -match '"Target"\s*:\s*"Data/(Quests|SpecialOrders)"') { $stats.Other++ }
    }
}
Write-Output "Story audit: $($quests.Count) quests, $($orders.Count) orders, $($stats.Hooks) scripted orders, $($stats.Mail) mail starts, $($stats.Successors) continuations"
Write-Output "Event commands $($commands.Count), branch commands $($stats.ScriptBranches), patch-local conditional rows $($stats.Conditional), removal keys $($stats.Removed), stubs $($stats.Stubs), other direct patch files $($stats.Other)"
# Expected source counts for this installation. A missing optional pack
# remains a warning above. Losing records in a present pack fails the audit.
$expectedCounts = [ordered]@{ Base=@(66,33,177); AGE=@(24,0,51); RSV=@(40,35,333); SVE=@(0,15,335) }
foreach ($pack in $expectedCounts.Keys) {
    if ($pack -cne 'Base' -and !$known.ContainsKey($pack)) { continue }
    $n = $expectedCounts[$pack]
    $actual = @(0,0,0)
    foreach ($value in $quests.Values) { if ($value.Pack -ceq $pack) { $actual[0]++ } }
    foreach ($value in $orders.Values) { if ($value.Pack -ceq $pack) { $actual[1]++ } }
    foreach ($id in $entries) { if ($eventIndex[$id].Pack -ceq $pack) { $actual[2]++ } }
    Assert-Story (($n -join ',') -ceq ($actual -join ',')) "$pack quests/orders/events expected $n found $actual"
}
if ($known.Count -eq 3) { Assert-Story ($entries.Count -eq 896) 'all expansion event IDs' }
if ($modules.Contains('SVE')) { Assert-Story ($missing.Count -eq 7) 'standalone SVE hook count' }
Assert-ScriptInventory $scriptIndex $eventIndex $known $modules $entries $records $missing
Assert-DayEvidence $dayEvidence $known $scriptIndex $Output
if ($modules.Count -eq 2) { Assert-Story ($verified.Count -eq 22) 'verified order hook count' }

# One ID per source. Namespace collisions (e.g. a quest and a scene with
# the same number) are legitimate. Each list is sorted ordinally. Allow
# only plain ID tokens in cells, rejecting spreadsheet formula prefixes,
# quotes, control characters and any accidentally selected text or scripts.
function Test-StoryCell([string]$value) {
    return $value.Length -eq 0 -or $value -cmatch '\A[A-Za-z0-9_][A-Za-z0-9_.:-]*(?:,[A-Za-z0-9_][A-Za-z0-9_.:-]*)*\z'
}
foreach ($bad in '=1','+2','-3','@name',' =key',('id' + [char]9 + 'text'),('line' + [char]10),'x,=1') {
    Assert-Story (!(Test-StoryCell $bad)) 'unsafe TSV sample'
}
$expectedIds = New-StringSet
foreach ($id in $quests.Keys) { [void]$expectedIds.Add("Quest/$id") }
foreach ($id in $orders.Keys) { [void]$expectedIds.Add("Order/$id") }
foreach ($id in $entries) { [void]$expectedIds.Add("Event/$id") }
foreach ($id in $missing) { [void]$expectedIds.Add("UnmatchedHook/$id") }
Assert-Story ($expectedIds.SetEquals($records.Keys)) 'evidence keys must match the raw ID inventory'
$keys = [string[]]@($records.Keys)
[Array]::Sort($keys, [StringComparer]::Ordinal)
$lines = [Collections.Generic.List[string]]::new()
$lines.Add(('Source','Pack','Id','Class','Map','After','Starts','Ends','Next','Flags','ExampleRoute','Shape','BoardRoute' -join [char]9))
foreach ($key in $keys) {
    $r = $records[$key]
    $fields = @($r.Source,$r.Pack,$r.Id,($r.Class -join ','),$r.Map,$r.After,
        ($r.Starts -join ','),($r.Ends -join ','),($r.Next -join ','),($r.Flags -join ','),$r.ExampleRoute,($r.Shape -join ','),'')
    foreach ($cell in $fields) { Assert-Story (Test-StoryCell $cell) "unsafe field for $key" }
    $lines.Add(($fields -join [char]9))
}
# Build.ps1 uses a fresh local obj directory and explicitly stages only the
# DLL and manifest. Refuse writes to an installation, a package, or links.
$obj = Join-Path (Split-Path -Parent $PSScriptRoot) 'obj'
$destination = Get-Item -LiteralPath $Output
$parent = $destination
while ($null -ne $parent) {
    Assert-Story ($parent -is [IO.DirectoryInfo] -and !($parent.Attributes -band [IO.FileAttributes]::ReparsePoint)) 'output directory'
    if ([StringComparer]::OrdinalIgnoreCase.Equals($parent.FullName,$obj)) { break }
    $parent = $parent.Parent
}
Assert-Story ($null -ne $parent) 'output must be under workspace obj'
$report = Join-Path $destination.FullName 'story-ids.tsv'
$choiceFile = Join-Path $destination.FullName 'order-choices.tsv'
$harvestFile = Join-Path $destination.FullName 'harvest-evidence.tsv'
$scriptFile = Join-Path $destination.FullName 'story-scripts.tsv'
foreach ($file in $report,$choiceFile,$harvestFile,$scriptFile) {
    if (!(Test-Path -LiteralPath $file)) { continue }
    $prior = Get-Item -LiteralPath $file -Force
    Assert-Story (!$prior.PSIsContainer -and !$prior.LinkType -and !($prior.Attributes -band [IO.FileAttributes]::ReparsePoint)) 'existing TSV path'
}
$utf8 = [Text.UTF8Encoding]::new($false,$true)
$inputFile = Join-Path $destination.FullName ("journal-" + [guid]::NewGuid().ToString('N') + '.tsv')
$stream = [IO.File]::Open($inputFile,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write)
try {
    $bytes = $utf8.GetBytes(($lines -join [char]10) + [char]10)
    $stream.Write($bytes,0,$bytes.Length)
} finally { $stream.Dispose() }
$tagFile = Join-Path $destination.FullName ("matches-" + [guid]::NewGuid().ToString('N') + '.tsv')
foreach ($row in $tagRows) {
    foreach ($cell in $row.Split([char]9)) { Assert-Story (Test-StoryCell $cell) 'item evidence field' }
}
$stream = [IO.File]::Open($tagFile,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write)
try {
    $bytes = $utf8.GetBytes(($tagRows -join [char]10) + [char]10)
    $stream.Write($bytes,0,$bytes.Length)
} finally { $stream.Dispose() }
# One target slot per row, retaining repeated selections in distinct
# seasonal pools. Keep the original thirteen-column ID report stable.
foreach ($id in $choiceSizes.Keys) {
    if ($id.StartsWith('RSV.') -and !$known.ContainsKey('RSV')) { continue }
    Assert-Story ($choiceOrders.Contains($id) -and $records["Order/$id"].Variants -eq 1) "missing or changed order variant $id"
}
$expectedSlots = if ($known.ContainsKey('RSV')) { 76 } else { 45 }
Assert-Story ($choiceRows.Count -eq $expectedSlots) 'variable target count'
foreach ($row in $choiceRows) {
    $fields = $row.Split([char]9)
    Assert-Story ($fields.Length -eq 9) 'variable target columns'
    foreach ($cell in $fields) { Assert-Story ($cell -and (Test-StoryCell $cell)) 'variable target field' }
    if ($fields[0] -cin 'Lewis','Caroline') {
        Assert-Story ($fields[2] -ceq 'Crop' -and $fields[6] -ceq 'Item') 'crop target choice'
        Add-HarvestTarget Order $fields[0] $fields[8] $fields[7]
    }
}
$choiceRows.Sort([StringComparer]::Ordinal)
$choiceRows.Insert(0,('Id','Variant','Variable','Pool','Option','Gate','Form','Target','Count' -join [char]9))
$choiceText = ($choiceRows -join [char]10) + [char]10
[IO.File]::WriteAllText($choiceFile,$choiceText,$utf8)
Assert-Story ([StringComparer]::Ordinal.Equals($choiceText,[IO.File]::ReadAllText($choiceFile,$utf8))) 'selection TSV round trip'
$choiceFingerprint = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($utf8.GetBytes($choiceText)))
Write-Output "Local order-choices.tsv verified $expectedSlots target slots across $($choiceOrders.Count - 1) orders"
Write-Output "Journal choice fingerprint $choiceFingerprint"
if ($known.ContainsKey('RSV')) {
    Assert-Story ($choiceFingerprint -ceq '10CF46A2E4A667A6AC2AADE02482660BAFC9B7484E1850D3A56D8DD08FD14F86') "changed randomized selections, review $choiceFile"
}
Write-HarvestEvidence $harvestFile $utf8
$results = @(dotnet (Join-Path $PSScriptRoot 'bin/Release/net10.0/Checks.dll') --journal-routes $inputFile $tagFile $choiceFile $harvestFile)
Assert-Story ($LASTEXITCODE -eq 0 -and $results.Count -eq $quests.Count + $orders.Count) 'journal route fixtures'
$index = 0
$counts = @{}
for ($i=1; $i -lt $lines.Count; $i++) {
    $fields = $lines[$i].Split([char]9)
    if ($fields[0] -cnotin 'Quest','Order') { continue }
    $answer = $results[$index++].Split([char]9)
    Assert-Story ($answer.Length -eq 4 -and $answer[0] -ceq $fields[0] -and $answer[1] -ceq $fields[2] -and
        $answer[2] -and (Test-StoryCell $answer[2]) -and (Test-StoryCell $answer[3])) "fixture row $i"
    $fields[10] = $answer[2]
    $fields[12] = $answer[3]
    $lines[$i] = $fields -join [char]9
    $counts[$fields[0] + '.' + $answer[2]]++
    if ($answer[3]) { $counts['Posting.' + $answer[3]]++ }
}
foreach ($name in $counts.Keys | Sort-Object) { Write-Output "$name $($counts[$name])" }
if ($known.Count -eq 3) {
    # The response rows use ordinal source/ID order. A new pairing for one
    # task cannot hide a lost group, changed phase or board on a different ID.
    $fingerprint = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData(
        $utf8.GetBytes(($results -join [char]10) + [char]10)))
    Write-Output "Journal phase fingerprint $fingerprint"
}
[IO.File]::WriteAllText($report, ($lines -join [char]10) + [char]10, $utf8)
Write-ScriptEvidence $scriptIndex $scriptFile $utf8
$saved = [IO.File]::ReadAllLines($report, $utf8)
Assert-Story ($saved.Length -eq $expectedIds.Count + 1 -and $saved[0] -ceq $lines[0]) 'TSV header and row count'
for ($i=1; $i -lt $saved.Length; $i++) {
    $fields = $saved[$i].Split([char]9)
    Assert-Story ($fields.Length -eq 13 -and [StringComparer]::Ordinal.Equals($saved[$i],$lines[$i])) "TSV round trip at row $i"
    Assert-Story ($expectedIds.Remove($fields[0] + '/' + $fields[2])) "unexpected or duplicate ID at row $i"
}
Assert-Story ($expectedIds.Count -eq 0) 'missing ID after TSV round trip'
if ($known.Count -eq 3) {
    Assert-Story ($fingerprint -ceq 'F448AED5490443728668B3D512E98CF1410AD2D3DCB99ADFFD0A9E163CD08CCB') "changed journal IDs or phases, compare $report with the previous report"
}
Write-Output "Local story-ids.tsv verified $($records.Count) rows: $($quests.Count) quests, $($orders.Count) orders, $($entries.Count) events, $($missing.Count) hooks from optional farm packs"
Write-Output 'Static reach only. Include conditions, settings, randomized board offers, removals and DLL behavior can change live availability.'
if ($known.Count -eq 3) {
    pwsh -NoProfile -File (Join-Path $PSScriptRoot 'StoryLinks.ps1') -Journal $report -GamePath $GamePath
    if ($LASTEXITCODE) { throw 'Story reference review failed' }
}
