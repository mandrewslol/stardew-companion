# Verify the installed definitions and static method bodies without spawning
# items, generating chests, evaluating tags or opening the donation menu.
function Assert-LolaMethods($game) {
    $module = $game.MainModule
    $can = $module.GetType('StardewValley.Tools.WateringCan')
    Assert-MethodEvidence $can 'get_WaterLeft' @('call StardewValley.Tools.WateringCan::get_IsBottomless',
        'ldfld StardewValley.Tools.WateringCan::waterLeft','ldfld StardewValley.Tools.WateringCan::waterCanMax')
    Assert-MethodEvidence $can 'get_IsBottomless' @('ldfld StardewValley.Tools.WateringCan::isBottomless')
    Assert-MethodEvidence ($module.GetType('StardewValley.Objects.Ring')) '.ctor' @(
        'ldstr (O)','stfld StardewValley.Objects.Ring::<TypeDefinitionId>k__BackingField')
    $chest = $module.GetType('StardewValley.Locations.VolcanoDungeon').Methods | Where-Object Name -CEQ 'PopulateChest'
    $drops = New-StringSet
    foreach ($op in $chest.Body.Instructions) {
        if ($op.OpCode.Name -ceq 'ldstr' -and $op.Next.OpCode.Name -ceq 'newobj' -and
            $op.Next.Operand.DeclaringType.FullName -ceq 'StardewValley.Objects.Ring') { [void]$drops.Add($op.Operand) }
    }
    Assert-Story ($drops.Contains('861') -and $drops.Contains('862')) 'two possible volcano chest rings'
    $donate = $module.GetType('StardewValley.SpecialOrders.Objectives.DonateObjective').Methods | Where-Object Name -CEQ 'IsValidItem'
    $alternatives = 0
    foreach ($op in $donate.Body.Instructions) {
        if ($op.OpCode.Name -ceq 'ldc.i4.s' -and $op.Operand -eq 47 -and $op.Next.OpCode.Name -ceq 'ldc.i4.0' -and
            $op.Next.Next.Operand.Name -ceq 'Split' -and $op.Next.Next.Next.OpCode.Name -ceq 'ldarg.1' -and
            $op.Next.Next.Next.Next.Operand.Name -ceq 'GetContextTags' -and
            $op.Next.Next.Next.Next.Next.Operand.Name -ceq 'DoAnyTagsMatch') { $alternatives++ }
    }
    Assert-Story ($alternatives -eq 1) 'alternative donation tags separated by slash'
}

function Assert-LolaOrder($order) {
    $rows = $order['Objectives']
    Assert-Story ($rows.Count -eq 4 -and [string]$order['OrderType'] -ceq 'RSVTownSO' -and
        [string]$order['Requester'] -ceq 'Lola' -and [string]$order['Repeatable'] -eq 'true' -and
        [string]$order['SpecialRule'] -ceq '' -and [string]$order['Duration'] -ceq 'TwoWeeks' -and
        [string]$order['RequiredTags'] -ceq 'event_75160093') 'ring board terms'
    $tags = 'item_thorns_ring/item_ring_of_thorns','item_iridium_band','item_protection_ring','item_soul_sapper_ring'
    for ($i=0; $i -lt 4; $i++) {
        $data = $rows[$i]['Data']
        Assert-Story ([string]$rows[$i]['Type'] -ceq 'Donate' -and [string]$rows[$i]['RequiredCount'] -ceq '1' -and
            [string]$data['AcceptedContextTags'] -ceq $tags[$i] -and [string]$data['DropBox'] -ceq 'RSVLolaShed' -and
            [string]$data['DropBoxGameLocation'] -ceq 'Custom_Ridgeside_LolaShed') "ring donation $i"
    }
}

function Assert-LolaMaps($maps, $warps, $objects, $content) {
    $recipes = $content.Load[Collections.Generic.Dictionary[string,string]]('Data/CraftingRecipes')
    Assert-Story ($recipes['Thorns Ring'] -clike '881 50 390 50 336 1/Home/839/Ring/s Combat 7/*' -and
        $recipes['Iridium Band'] -clike '337 5 768 50 769 50/Home/527/false/s Combat 9/*') 'two combat recipes'
    $names = @{ '839'='Thorns Ring'; '527'='Iridium Band'; '861'='Protection Ring'; '862'='Soul Sapper Ring' }
    foreach ($id in $names.Keys) {
        Assert-Story ($objects[$id].Type -ceq 'Ring' -and $objects[$id].Name -ceq $names[$id]) "ring $id"
    }
    [xml]$village = [IO.File]::ReadAllText((Join-Path $maps 'OutdoorMaps/Custom_Ridgeside_RidgesideVillage.tmx'))
    $door = $village.SelectNodes('/map/objectgroup[@name="Buildings"]/object[@x="112" and @y="752"]/properties/property[@name="Action"]')
    Assert-Story ($door.Count -eq 1 -and $door[0].value -ceq 'LockedDoorWarp 9 16 Custom_Ridgeside_LolaShed 800 2000 Lola 2000' -and
        $warps.Contains('Maps/Custom_Ridgeside_LolaShed 9 18 Custom_Ridgeside_RidgesideVillage 7 48')) 'shed entrance and exit'
    $file = Join-Path $maps 'EventMaps/Custom_Ridgeside_LolaShed.tmx'
    [xml]$shed = [IO.File]::ReadAllText($file)
    $box = $shed.SelectNodes('/map/objectgroup[@name="Buildings"]/object[@x="176" and @y="64"]/properties/property[@name="Action"]')
    $walk = Measure-RidgeWalk $file 19 18 9 16
    Assert-Story ($box.Count -eq 1 -and $box[0].value -ceq 'DropBox RSVLolaShed' -and
        ($walk[5*19+11] -or $walk[4*19+10] -or $walk[3*19+11] -or $walk[4*19+12])) 'walk to the shed donation box'
}
