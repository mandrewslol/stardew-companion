# Read only the installed pack. The warps exist even on a closed path.
function Read-RidgePondData([string]$root, [string]$file) {
    $data = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
    return ,$data
}

function Read-RidgePondLayers([string]$file, [int]$width, [int]$height) {
    [xml]$map = [IO.File]::ReadAllText($file)
    Assert-Story ([int]$map.map.width -eq $width -and [int]$map.map.height -eq $height -and
        $null -eq $map.SelectSingleNode('/map/properties/property[@name="Warp"]')) 'Ridge pond map bounds and CP warps'
    $layers = @{}
    foreach ($name in 'Back', 'Buildings') {
        $data = $map.SelectSingleNode("/map/layer[@name='$name']/data")
        Assert-Story ($data.encoding -ceq 'csv') "Ridge pond $name layer format"
        $layers[$name] = [long[]]$data.InnerText.Trim().Split(',')
        Assert-Story ($layers[$name].Length -eq $width*$height) "Ridge pond $name layer size"
    }
    return $layers
}

function Assert-RidgePond([string]$root) {
    $ridge = 'Custom_Ridgeside_Ridge'
    $falls = 'Custom_Ridgeside_RidgeFalls'
    $pond = 'Custom_Ridgeside_RidgePond'
    $warps = New-StringSet
    $data = Read-RidgePondData $root 'Data/MapData/MapWarps.json'
    foreach ($patch in $data['Changes']) {
        if ([string]$patch['Action'] -cne 'EditMap') { continue }
        $source = [string]$patch['Target']
        foreach ($definition in $patch['AddWarps']) {
            $warp = [string]$definition
            $destination = $warp.Split(' ')[2]
            if ($source -cne "Maps/$pond" -and $destination -cne $pond -and
                !($source -ceq "Maps/$ridge" -and $destination -ceq $falls) -and
                !($source -ceq "Maps/$falls" -and $destination -ceq $ridge)) { continue }
            Assert-Story ($null -eq $patch['When'] -and $warps.Add("$source $warp")) 'unconditional Ridge crossing'
        }
    }
    Assert-Story ($warps.Count -eq 10) 'only active Ridge bridge and pond warp pairs'
    foreach ($lane in 0..2) {
        Assert-Story ($warps.Contains("Maps/$ridge -1 $(21+$lane) $falls 78 33") -and
            $warps.Contains("Maps/$falls 80 $(32+$lane) $ridge 1 22")) "Ridge bridge lane $lane"
    }
    foreach ($lane in 0..1) {
        Assert-Story ($warps.Contains("Maps/$falls $(21+$lane) 61 $pond 18 3") -and
            $warps.Contains("Maps/$pond $(18+$lane) 0 $falls 21 60")) "Ridge pond lane $lane"
    }

    $changes = Read-RidgePondData $root 'Data/DynamicChanges/MapChanges.json'
    $patches = @{}
    foreach ($patch in $changes['Changes']) {
        if ([string]$patch['Action'] -ceq 'EditMap') { $patches[[string]$patch['LogName']] = $patch }
    }
    $bridge = $patches['RSV: Ridge Falls unlocked']
    $opening = $patches['RSV: Ridge Pond unlocked']
    Assert-Story ([string]$bridge['When']['HasSeenEvent: hostPlayer |contains=75160259'] -eq 'true' -and
        [string]$opening['When']['HasFlag: hostPlayer'] -ceq 'LinkedFishesLetter') 'distinct host bridge and pond conditions'
    foreach ($spec in @(
        @($bridge, $ridge, 'EventMaps/RidgeOpenBridge.tmx', 0, 20, 2, 5),
        @($opening, $falls, 'DynamicMaps/RSVPondEntrance.tmx', 18, 54, 9, 7)
    )) {
        $patch, $map, $file, $x, $y, $width, $height = $spec
        $from = $patch['FromArea']
        $to = $patch['ToArea']
        Assert-Story ([string]$patch['Target'] -ceq "Maps/$map" -and [string]$patch['FromFile'] -ceq "Assets/Maps/$file" -and
            [string]$patch['Update'] -ceq 'OnLocationChange' -and [string]$patch['PatchMode'] -ceq 'Replace' -and
            @($patch['When'].Properties()).Count -eq 1 -and [int]$from['X'] -eq 0 -and [int]$from['Y'] -eq 0 -and
            [int]$from['Width'] -eq $width -and [int]$from['Height'] -eq $height -and
            [int]$to['X'] -eq $x -and [int]$to['Y'] -eq $y -and [int]$to['Width'] -eq $width -and
            [int]$to['Height'] -eq $height) "Ridge crossing replacement on $map"
    }

    $maps = Join-Path $root 'Assets/Maps'
    $ridgeFile = Join-Path $maps "OutdoorMaps/$ridge.tmx"
    $fallsFile = Join-Path $maps "OutdoorMaps/$falls.tmx"
    $pondFile = Join-Path $maps "QuestMaps/$pond.tmx"
    $closed = Read-RidgePondLayers $ridgeFile 110 50
    $open = Read-RidgePondLayers (Join-Path $maps 'EventMaps/RidgeOpenBridge.tmx') 2 5
    $blockers = 911, 0, 935, 936, 960, 961
    foreach ($lane in 0..2) {
        foreach ($x in 0..1) {
            $at = $lane*2+$x
            Assert-Story ($closed.Buildings[(21+$lane)*110+$x] -eq $blockers[$at] -and
                !$open.Buildings[2+$at] -and $open.Back[2+$at] -eq (9620+99*$x)) "Ridge west bridge $x,$lane"
        }
    }
    # Measure each side separately. The outgoing Falls warp is one tile beyond
    # the map edge. The return warp sits on a solid tile inside the pond map.
    $closed = Read-RidgePondLayers $fallsFile 80 61
    $openingFile = Join-Path $maps 'DynamicMaps/RSVPondEntrance.tmx'
    $open = Read-RidgePondLayers $openingFile 9 7
    $inside = Read-RidgePondLayers $pondFile 30 22
    [xml]$pondMap = [IO.File]::ReadAllText($pondFile)
    $grass = $pondMap.SelectSingleNode('/map/tileset[@name="outdoors" and @firstgid="37"]')
    foreach ($tile in 150,151) {
        $frames = $grass.SelectNodes("tile[@id='$tile']/animation/frame").tileid | Sort-Object -Unique
        $expected = if ($tile -eq 150) { '150,420,421,422,423' } else { '151,152' }
        Assert-Story (($frames -join ',') -ceq $expected) "Ridge pond grass animation $tile"
    }
    $approachFloor = 352,175,352,1964,377,1964,1966,1964,1966,1965,1965,1966,1965,1966
    $landingFloor = 150,175,255,175,151,175
    foreach ($n in 0..13) {
        $at = [int][math]::Floor($n/2)*9+3+$n%2
        Assert-Story (!$open.Buildings[$at] -and $open.Back[$at] -eq (37+$approachFloor[$n])) "Ridge approach $n"
        if ($n -ge 6) { continue }
        $at = (1+[int][math]::Floor($n/2))*30+18+$n%2
        Assert-Story (!$inside.Buildings[$at] -and $inside.Back[$at] -eq (37+$landingFloor[$n])) "Ridge landing $n"
    }
    foreach ($n in 78,79) {
        Assert-Story (!$closed.Buildings[33*80+$n] -and $closed.Back[33*80+$n]) "Falls bridge landing $n"
    }
    $approach = Measure-RidgeWalk $fallsFile 80 61 78 33 -Shrine
    $entrance = Measure-RidgeWalk $openingFile 9 7 3 0
    $returnWalk = Measure-RidgeWalk $pondFile 30 22 18 3
    foreach ($lane in 0..1) {
        $x = 21+$lane
        $at = 6*9+3+$lane
        Assert-Story ($approach[53*80+$x] -and $approach[59*80+$x] -and
            $closed.Buildings[60*80+$x] -eq 271 -and !$approach[60*80+$x] -and
            $entrance[$at] -and !$open.Buildings[$at] -and $open.Back[$at] -eq (2002+$lane)) "Falls approach and cleared lane $x"
        Assert-Story ($returnWalk[30+18+$lane] -and $inside.Buildings[18+$lane] -eq 212) "pond return approach $lane"
    }

    $board = $patches['RSV:Add Ninja Special Board']
    Assert-Story ([string]$board['Target'] -ceq 'Maps/Custom_Ridgeside_RSVNinjaHouse' -and
        [string]$board['When']['HasSeenEvent'] -ceq '75160264' -and
        [string]$board['MapTiles'][0]['Layer'] -ceq 'Buildings' -and
        [int]$board['MapTiles'][0]['Position']['X'] -eq 3 -and
        [int]$board['MapTiles'][0]['Position']['Y'] -eq 4 -and
        [string]$board['MapTiles'][0]['SetProperties']['Action'] -ceq 'RSVSpecialOrderBoard RSVNinjaSO') 'personal Ninja board interaction'
    $events = Read-RidgePondData $root 'Data/Events/Events.json'
    $required = @{
        '75160259/H/e 75160258/t 2000 2600' = $ridge
        '75160261/e 75160259/t 2400 2600/f Lenny 500' = $falls
        '75160260' = $falls
        '75160264/H/e 75160263' = $falls
        '75160382/H/n LinkedFishesLetter' = $falls
    }
    $seen = New-StringSet
    foreach ($patch in $events['Changes']) {
        if ($null -eq $patch['Entries']) { continue }
        if ($null -ne $patch['Entries']['75160260']) {
            $keys = @($patch['Entries'].Properties().Name)
            $midnight = $keys.IndexOf('75160261/e 75160259/t 2400 2600/f Lenny 500')
            $intro = $keys.IndexOf('75160260')
            Assert-Story ($midnight -ge 0 -and $midnight -lt $intro -and
                $intro -lt $keys.IndexOf('75160382/H/n LinkedFishesLetter')) 'Ridge introduction priority'
        }
        foreach ($key in $required.Keys) {
            if ($null -eq $patch['Entries'][$key]) { continue }
            Assert-Story ($seen.Add($key) -and [string]$patch['Target'] -ceq "Data/Events/$($required[$key])" -and
                $null -eq $patch['When']) "Ridge host event $key"
        }
    }
    Assert-Story ($seen.Count -eq $required.Count) 'Ridge board, bridge and reward scenes'

    $orders = Read-RidgePondData $root 'Data/SpecialOrders/SpecialOrders.json'
    $id = 'RSV.UntimedSpecialOrder.LinkedFishes'
    $order = $null
    foreach ($patch in $orders['Changes']) {
        if ([string]$patch['Target'] -cne 'Data/SpecialOrders' -or $null -eq $patch['Entries'][$id]) { continue }
        Assert-Story ($null -eq $order -and $null -eq $patch['When'] -and
            [string]$patch['Entries']['RSV.SpecialOrder.LinkedFishes']['OrderType'] -ceq 'QF:RSVNonexistent') 'Linked Fishes legacy order excluded'
        $order = $patch['Entries'][$id]
    }
    Assert-Story ($null -ne $order -and [string]$order['Duration'] -ceq 'Month' -and [string]$order['Repeatable'] -eq 'true' -and
        [string]$order['OrderType'] -ceq 'RSVNinjaSO' -and [string]$order['RequiredTags'] -ceq '' -and
        $order['Objectives'].Count -eq 10) 'repeatable Ninja posting'
    $fish = 'bladetail_sturgeon','caped_tree_frog','cardia_septal_jellyfish','crimson_spiked_clam','fairytale_lionfish',
        'fixer_eel','golden_rose_fin','harvester_trout','lullaby_carp','pebble_back_crab'
    foreach ($i in 0..9) {
        $goal = $order['Objectives'][$i]
        $box = $goal['Data']
        Assert-Story ([string]$goal['Type'] -ceq 'Donate' -and [int]$goal['RequiredCount'] -eq 1 -and
            [string]$box['AcceptedContextTags'] -ceq "item_$($fish[$i])" -and [string]$box['DropBox'] -ceq 'RSVNinja' -and
            [string]$box['DropBoxGameLocation'] -ceq 'Custom_Ridgeside_RSVNinjaHouse' -and
            [string]$box['DropBoxIndicatorLocation'] -ceq '13.5 4.4') "Linked Fishes donation $i"
    }
    $rewards = $order['Rewards']
    Assert-Story ($rewards.Count -eq 2 -and [string]$rewards[0]['Type'] -ceq 'Money' -and [int]$rewards[0]['Data']['Amount'] -eq 69000 -and
        [string]$rewards[1]['Type'] -ceq 'Mail' -and [string]$rewards[1]['Data']['MailReceived'] -ceq 'LinkedFishesLetter' -and
        [string]$rewards[1]['Data']['NoLetter'] -eq 'false') 'Linked Fishes money and letter reward'
}
