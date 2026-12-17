# Read only the installed item definitions, doors and IL. Never generate
# a level, roll a drop, break a rock or invoke an interaction.
function Assert-MineralMethods($game) {
    $mine = $game.MainModule.GetType('StardewValley.Locations.MineShaft')
    Assert-MethodEvidence $mine 'checkStoneForItems' @('ldstr (O)749','call StardewValley.Locations.MineShaft::getMineArea',
        'callvirt System.Random::NextDouble','call StardewValley.Game1::createObjectDebris')
    Assert-MethodEvidence $mine 'getTreasureRoomItem' @('ldstr (O)74','ldstr (O)749')
    Assert-MethodEvidence $mine 'createLitterObject' @('ldstr 765','callvirt System.Random::NextDouble')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.GameLocation')) 'breakStone' @(
        'ldstr 765','ldstr (O)386','ldstr (O)74','ldstr (O)535','ldstr (O)536','ldstr (O)537','ldstr (O)749')
    $west = $game.MainModule.GetType('StardewValley.Locations.IslandWest')
    Assert-MethodEvidence $west 'checkAction' @('ldstr untitled tile sheet','ldstr QiNutRoom',
        'call StardewValley.Locations.IslandWest::IsQiWalnutRoomDoorUnlocked')
    Assert-MethodEvidence $west 'IsQiWalnutRoomDoorUnlocked' @('callvirt StardewValley.Network.NetWorldState::get_GoldenWalnutsFound')
    # Keep the reviewed thresholds tied to their branches. Changes to these
    # installed bodies need a fresh inspection of the floor and drop rules.
    foreach ($set in @(
        @($mine,'getMineArea',@{ 35=80; 40=120; 56=40; 52=121 }),
        @($mine,'checkStoneForItems',@{ 750=535; 762=40; 773=80; 808=121; 898=20 }),
        @($west,'checkAction',@{ 305=1470 }),
        @($west,'IsQiWalnutRoomDoorUnlocked',@{ 27=100 })
    )) {
        $owner,$method,$expected = $set
        $body = $owner.Methods | Where-Object Name -CEQ $method
        foreach ($op in $body.Body.Instructions) {
            if ($expected.ContainsKey($op.Offset) -and $op.OpCode.Name -cin 'ldc.i4','ldc.i4.s') {
                Assert-Story ([int]$op.Operand -eq $expected[$op.Offset]) "$method threshold at $($op.Offset)"
                $expected.Remove($op.Offset)
            }
        }
        Assert-Story (!$expected.Count) "$method thresholds"
    }
}

function Assert-MineralData($job, $items, $reader) {
    $expected = @{ '535'='Geode'; '536'='Frozen Geode'; '537'='Magma Geode'; '749'='Omni Geode'; '74'='Prismatic Shard' }
    foreach ($id in $expected.Keys) {
        $row = $items[$id]
        $shape = if ($id -eq '74') { $row.Type -ceq 'Minerals' -and $row.Category -eq -2 }
            else { $row.Type -ceq 'Basic' -and $row.Category -eq 0 }
        Assert-Story ($shape -and $row.Name -ceq $expected[$id]) "mineral definition $id"
    }
    $pick = $job.RandomizedElements[0]
    $take,$give = $job.Objectives
    Assert-Story ($job.Requester -ceq 'Qi' -and $job.Repeatable -and $job.OrderType -ceq 'Qi' -and
        $job.Duration.ToString() -ceq 'Month' -and $job.RequiredTags -ceq '!dropbox_QiChallengeBox' -and
        !$job.Condition -and !$job.SpecialRule -and $job.RandomizedElements.Count -eq 1 -and $pick.Name -ceq 'Treasure' -and
        $pick.Values.Count -eq 1 -and !$pick.Values[0].RequiredTags -and
        $pick.Values[0].Value -cmatch '^Target\|item_prismatic_shard\|LocalizedName\|[^|]+\|Count\|4$' -and
        $job.Objectives.Count -eq 2 -and $take.Type -ceq 'Collect' -and $take.RequiredCount -ceq '{Treasure:Count}' -and
        $take.Data['AcceptedContextTags'] -ceq '{Treasure:Target}' -and $give.Type -ceq 'Donate' -and
        $give.RequiredCount -ceq '4' -and $give.Data['AcceptedContextTags'] -ceq 'item_prismatic_shard' -and
        $give.Data['DropBox'] -ceq 'QiChallengeBox' -and $give.Data['DropBoxGameLocation'] -ceq 'QiNutRoom') 'shard order'
    $room = $reader.Load[xTile.Map]('Maps/QiNutRoom')
    $door = $reader.Load[xTile.Map]('Maps/Island_W').GetLayer('Buildings').Tiles[20,22]
    Assert-Story ($door.GetType().FullName -ceq 'xTile.Tiles.StaticTile' -and $door.TileSheet.Id -ceq 'untitled tile sheet' -and
        $door.TileIndex -eq 1470 -and $room.Properties['Warp'].ToString() -ceq '7 9 IslandWest 20 23' -and
        $room.GetLayer('Buildings').Tiles[1,4].Properties['Action'].ToString() -ceq 'DropBox QiChallengeBox') 'walnut room box'
}

function Assert-GeodeOrder($order) {
    $rows = $order['Objectives']
    $pick = $order['RandomizedElements'][0]
    Assert-Story ($rows.Count -eq 2 -and [string]$order['Requester'] -ceq 'Aguar' -and [string]$order['Repeatable'] -eq 'true' -and
        [string]$order['OrderType'] -ceq 'RSVTownSO' -and [string]$order['Duration'] -ceq 'TwoWeeks' -and
        [string]$order['SpecialRule'] -ceq '' -and [string]$order['RequiredTags'] -ceq 'event_75160061' -and
        $order['RandomizedElements'].Count -eq 1 -and [string]$pick['Name'] -ceq 'GeodeType' -and
        $pick['Values'].Count -eq 1 -and [string]$pick['Values'][0]['RequiredTags'] -ceq '' -and
        [string]$pick['Values'][0]['Value'] -ceq 'PICK_ITEM Geode, Frozen Geode, Magma Geode, Omni Geode' -and
        [string]$rows[0]['Type'] -ceq 'Collect' -and [string]$rows[1]['Type'] -ceq 'Donate' -and
        [string]$rows[1]['Data']['DropBox'] -ceq 'RSVAguarLab' -and
        [string]$rows[1]['Data']['DropBoxGameLocation'] -ceq 'Custom_Ridgeside_AguarLab') 'geode order'
    foreach ($part in $rows) {
        Assert-Story ([string]$part['RequiredCount'] -ceq '30' -and
            [string]$part['Data']['AcceptedContextTags'] -ceq '{GeodeType:Tags}') 'geode counters'
    }
}

function Assert-LabMaps($maps, $warps) {
    [xml]$village = [IO.File]::ReadAllText((Join-Path $maps 'OutdoorMaps/Custom_Ridgeside_RidgesideVillage.tmx'))
    $door = $village.SelectNodes('/map/objectgroup[@name="Buildings"]/object[@x="1568" and @y="1744"]/properties/property[@name="Action"]')
    Assert-Story ($door.Count -eq 1 -and $door[0].value -ceq 'LockedDoorWarp 6 12 Custom_Ridgeside_AguarLab 800 2000' -and
        $warps.Contains('Maps/Custom_Ridgeside_AguarLab 6 14 Custom_Ridgeside_RidgesideVillage 98 110')) 'lab entrance and exit'
    $file = Join-Path $maps 'IndoorMaps/Custom_Ridgeside_AguarLab.tmx'
    [xml]$lab = [IO.File]::ReadAllText($file)
    $box = $lab.SelectNodes('/map/objectgroup[@name="Buildings"]/object[@x="272" and @y="112"]/properties/property[@name="Action"]')
    $walk = Measure-RidgeWalk $file 30 18 6 12
    Assert-Story ($box.Count -eq 1 -and $box[0].value -ceq 'DropBox RSVAguarLab' -and
        ($walk[7*30+16] -or $walk[7*30+18] -or $walk[6*30+17] -or $walk[8*30+17])) 'walk from lab entrance to box'
}
