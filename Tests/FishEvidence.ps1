# Read installed definitions and method references. Do not roll a catch,
# resolve an item query, invoke a game getter or evaluate a patch.
function Assert-CastMethods($game) {
    $rod = $game.MainModule.GetType('StardewValley.Tools.FishingRod')
    Assert-MethodEvidence $rod 'GetBait' @('ldfld StardewValley.Tool::attachments')
    Assert-MethodEvidence $rod 'HasMagicBait' @('call StardewValley.Tools.FishingRod::GetBait','ldstr (O)908')
    $map = $game.MainModule.GetType('StardewValley.GameLocation')
    Assert-MethodEvidence $map 'GetFishFromLocationData' @(
        'callvirt StardewValley.Tools.FishingRod::HasMagicBait',
        'callvirt StardewValley.GameData.Locations.SpawnFishData::get_Season',
        'callvirt StardewValley.GameData.Locations.SpawnFishData::get_RequireMagicBait')
    Assert-MethodEvidence $map 'CheckGenericFishRequirements' @(
        'ldsfld StardewValley.Game1::timeOfDay','ldstr string weather')
}

function Assert-RidgeFish([string]$root) {
    $path = Join-Path $root 'Data/Fish/FishData.json'
    $data = Read-CompanionPackJson ([IO.File]::ReadAllText($path)) 'Ridge fish'
    $trout = New-StringSet
    $rose = New-StringSet
    $pond = New-StringSet
    foreach ($patch in $data['Changes']) {
        if ([string]$patch['Target'] -cne 'Data/Locations') { continue }
        foreach ($map in $patch['Fields'].Properties()) {
            foreach ($spawn in $map.Value['Fish']) {
                $id = [string]$spawn['ItemId']
                $condition = [string]$spawn['Condition']
                if ($id -ceq 'Rafseazz.RSVCP_Cutthroat_Trout') {
                    Assert-Story ($trout.Add($map.Name) -and $condition -ceq 'SEASON spring summer fall' -and
                        $null -eq $spawn['Season']) 'Ridge trout calendar'
                }
                if ($map.Name -ceq 'Custom_Ridgeside_RidgePond') {
                    Assert-Story ($pond.Add($id) -and $condition -ceq '' -and $null -eq $spawn['Season']) 'Ridge pond alternatives'
                } elseif ($id -ceq 'Rafseazz.RSVCP_Golden_Rose_Fin') {
                    Assert-Story ($rose.Add($map.Name) -and $condition -ceq 'SEASON spring fall winter') 'Ridge seasonal alternative'
                }
            }
        }
    }
    Assert-Story ($trout.Count -eq 5 -and $rose.Count -eq 1 -and $pond.Count -eq 10 -and
        $pond.Contains('Rafseazz.RSVCP_Golden_Rose_Fin')) 'Ridge seasonal and year-round sites'
}
