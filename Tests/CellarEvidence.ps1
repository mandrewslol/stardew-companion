# Verify static item and map data and the tag branch without calling the
# game tag builder, performing a tile action or instantiating an order.
function Assert-WineMethod($game) {
    $type = $game.MainModule.GetType('StardewValley.Object')
    Assert-MethodEvidence $type '_PopulateContextTags' @('ldfld StardewValley.Object::preserve','ldstr wine_item')
    $preserve = $type.NestedTypes | Where-Object Name -ceq 'PreserveType'
    $wine = $preserve.Fields | Where-Object Name -ceq 'Wine'
    $method = $type.Methods | Where-Object Name -ceq '_PopulateContextTags'
    $branches = 0
    foreach ($op in $method.Body.Instructions) {
        if ($op.OpCode.Name -cne 'switch') { continue }
        if ($op.Operand[0].Next.Operand -ceq 'wine_item') { $branches++ }
    }
    Assert-Story ($wine.HasConstant -and $wine.Constant -eq 0 -and $branches -eq 1) 'observed wine preserve produces wine_item'
}

function Assert-CellarOrder($order) {
    $rows = $order['Objectives']
    Assert-Story ($rows.Count -eq 3 -and [string]$order['OrderType'] -ceq '' -and
        [string]$order['SpecialRule'] -ceq '' -and [string]$order['Duration'] -ceq 'Month' -and
        [string]$order['RequiredTags'] -ceq '!season_winter, !event_5407916') 'cellar terms'
    $tags = 'wine_item','item_cheese','item_goat_cheese'
    $counts = '20','10','10'
    for ($i=0; $i -lt 3; $i++) {
        $data = $rows[$i]['Data']
        Assert-Story ([string]$rows[$i]['Type'] -ceq 'Donate' -and [string]$rows[$i]['RequiredCount'] -ceq $counts[$i] -and
            [string]$data['AcceptedContextTags'] -ceq $tags[$i] -and [string]$data['DropBox'] -ceq 'OliviaDropoff' -and
            [string]$data['DropBoxGameLocation'] -ceq 'Custom_OliviaCellar') "cellar line $i"
    }
}

function Assert-CellarMaps([string]$root, $objects, [string]$gamePath) {
    Assert-Story ($objects['348'].Type -ceq 'Basic' -and $objects['348'].Category -eq -26 -and
        $objects['424'].Name -ceq 'Cheese' -and $objects['426'].Name -ceq 'Goat Cheese') 'cellar product definitions'
    [void][Reflection.Assembly]::LoadFrom((Join-Path $gamePath 'xTile.dll'))
    $maps = Join-Path $root 'assets/Maps'
    [xml]$town = [IO.File]::ReadAllText((Join-Path $maps 'Locations/Town.tmx'))
    $door = $town.SelectNodes('/map/objectgroup[@name="Buildings"]/object[@x="944" and @y="816"]/properties/property[@name="Action"]')
    Assert-Story ($door.Count -eq 1 -and $door[0].value -ceq 'LockedDoorWarp 20 41 Custom_JenkinsHouse 900 2200') 'Jenkins door'
    $house = [xTile.Format.FormatManager]::Instance.LoadMap((Join-Path $maps 'NewLocations/JenkinsHouse.tbin'))
    $room = [xTile.Format.FormatManager]::Instance.LoadMap((Join-Path $maps 'NewLocations/OliviaCellar.tbin'))
    Assert-Story ([string]$house.Properties['Warp'] -ceq '32 31 Custom_OliviaCellar 12 5 33 31 Custom_OliviaCellar 13 5 20 43 Town 59 52' -and
        [string]$room.Properties['Warp'] -ceq '12 4 Custom_JenkinsHouse 32 29 13 4 Custom_JenkinsHouse 33 29') 'Jenkins stair and town exits'
    $tiles = $room.GetLayer('Buildings').Tiles
    Assert-Story ([string]$tiles[8,5].Properties['Action'] -ceq 'DropBox OliviaDropoff' -and
        [string]$tiles[9,5].Properties['Action'] -ceq 'DropBox OliviaDropoff') 'cellar donation tiles'
    Write-Output 'SVE cellar verified the town door, stairs, return warps, two box tiles and three donation terms.'
}
