# Metadata and the installed puzzle data only. Never construct a pedestal or run a patch.
function Assert-ShrineEvidence($assembly, [string]$root, [string]$moduleRoot) {
    $shrine = $assembly.MainModule.GetType('RidgesideVillage.SpiritShrine')
    Assert-MethodEvidence $shrine '.ctor' @('ldstr assets/PedestalInfo.json','ldstr RSV.Opened_Portal',
        'callvirt StardewValley.Farmer::get_IsMainPlayer')
    Assert-MethodEvidence $shrine 'OnOneSecondUpdateTicked' @('ldstr Custom_Ridgeside_RidgeFalls',
        'ldstr 75160256/H/n InexistentMailFlag','ldstr 75160256','ldfld StardewValley.Objects.ItemPedestal::match',
        'ldfld StardewValley.Objects.ItemPedestal::locked','call StardewModdingAPI.Context::get_CanPlayerMove',
        'call RidgesideVillage.UtilFunctions::StartEvent')
    Assert-MethodEvidence $shrine 'AddMissingPedestals' @('ldfld RidgesideVillage.PedestalTemplate::RequiredItemName',
        'ldfld StardewValley.Objects.ItemPedestal::requiredItem','ldfld StardewValley.Objects.ItemPedestal::lockOnSuccess')
    $sites = $dll.GetType('StardewCompanion.RidgeShrine').GetField('Ring', 'NonPublic,Static').GetValue($null)
    $data = Get-Content -LiteralPath (Join-Path $moduleRoot 'assets/PedestalInfo.json') -Raw | ConvertFrom-Json
    Assert-Story ($sites.Length -eq 9 -and $data.Count -eq 9) 'nine shrine slots'
    $tools = $assembly.MainModule.GetType('RidgesideVillage.TreasureItems')
    Assert-MethodEvidence $tools 'OnDayStarted' @('ldsfld StardewValley.Game1::dayOfMonth','call RidgesideVillage.TreasureItems::ResetArtifacts')
    $reset = @()
    $points = @{}
    foreach ($site in $sites) {
        $id = 'Rafseazz.RSVCP_' + $site.Object
        $marker = 'RSV.' + $site.Flag
        $reset += "ldstr $marker"
        $entry = @($data | Where-Object RequiredItemName -CEQ $id)
        Assert-Story ($entry.Count -eq 1 -and $entry[0].tilePosition -ceq "$($site.Column), $($site.Row)") "shrine position $id"
        $method = switch ($site.Method.ToString()) {
            'Hoe' { 'Hoe_DoFunction_Postfix' }
            'Axe' { 'Axe_DoFunction_Postfix' }
            'Rod' { 'FishingRod_DoFunction_Postfix' }
            'Water' { 'WateringCan_DoFunction_Postfix' }
            'Watch' { 'OnTimeChanged' }
            'Cast' { 'FishingRod_PullFishFromWater_PostFix' }
        }
        $required = @("ldstr $id","ldstr $marker")
        if ($site.Method.ToString() -ne 'Cast') { $required += @('ldstr 75160259',"ldstr $($site.Map)") }
        Assert-MethodEvidence $tools $method $required
        if ($method -like '*DoFunction*') {
            $ops = ($tools.Methods | Where-Object Name -CEQ $method).Body.Instructions
            $position = ($ops | Where-Object Operand -CEQ $site.Map).Offset
            $coords = @()
            foreach ($op in $ops) {
                if ($op.Offset -ge $position) { break }
                if ($op.OpCode.Name -in 'ldc.i4','ldc.i4.s') { $coords += [int]$op.Operand }
                elseif ($op.OpCode.Name -match '^ldc\.i4\.([0-8])$') { $coords += [int]$Matches[1] }
            }
            Assert-Story ($coords[-2] -eq $site.X -and $coords[-1] -eq $site.Y) "tool target $id"
        }
        $dir = switch ($site.Map) {
            'Custom_Ridgeside_RSVGreenhouse2' { 'EventMaps' }
            'Custom_Ridgeside_LogCabinHotel3rdFloor' { 'IndoorMaps' }
            'Custom_Ridgeside_AlissaShed' { 'IndoorMaps' }
            default { 'OutdoorMaps' }
        }
        [xml]$map = [IO.File]::ReadAllText((Join-Path $root "Assets/Maps/$dir/$($site.Map).tmx"))
        $layer = if ($site.Method.ToString() -in 'Water','Axe','Rod') { 'Buildings' } else { 'Back' }
        $csv = ($map.map.layer | Where-Object name -CEQ $layer).data.'#text'.Trim().Split(',')
        Assert-Story ([long]$csv[[int]$map.map.width * $site.Y + $site.X] -ne 0) "target layer $id"
        $points[$site.Flag] = $site
    }
    Assert-MethodEvidence $tools 'ResetArtifacts' $reset
    Assert-MethodEvidence $tools 'OnTimeChanged' @('ldstr RSV.FoxMask','call System.Math::Abs',
        'call RidgesideVillage.UtilFunctions::SpawnDebris')
    $timer = ($tools.Methods | Where-Object Name -CEQ 'OnTimeChanged').Body.Instructions
    Assert-Story ($timer.Operand -contains 12 -and $timer.Operand -contains 18 -and $timer.Operand -contains 10 -and
        $points.FoxMask.X -eq 18 -and $points.FoxMask.Y -eq 10) 'shrine wait tile and tick count'
    $fish = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root 'Data/Fish/FishData.json'))) 'FishData.json'
    $matchesFound = 0
    foreach ($patch in $fish['Changes']) {
        if ([string]$patch['Target'] -cne 'Data/Locations') { continue }
        foreach ($spawn in $patch['Fields']['Custom_Ridgeside_RidgesideVillage']['Fish']) {
            if ([string]$spawn['ItemId'] -cne 'Rafseazz.RSVCP_Sapphire_Pearl') { continue }
            $matchesFound++
            $bob = $spawn['BobberPosition']
            Assert-Story ([string]$spawn['SetFlagOnCatch'] -ceq 'RSV.Sapphire' -and [int]$spawn['Precedence'] -eq -1000 -and
                [double]$spawn['Chance'] -eq 1 -and [string]$spawn['Condition'] -ceq '!PLAYER_HAS_MAIL Current RSV.Sapphire, PLAYER_HAS_SEEN_EVENT Current 75160259' -and
                [int]$bob['X'] -eq $points.Sapphire.X -and [int]$bob['Y'] -eq $points.Sapphire.Y -and
                [int]$bob['Width'] -eq 2 -and [int]$bob['Height'] -eq 2) 'pearl fishing rule'
        }
    }
    Assert-Story ($matchesFound -eq 1) 'one pearl rule'
    Write-Output 'Ridgeside verified nine pedestal targets, tool and timer hooks, season resets and the pearl area.'
}
