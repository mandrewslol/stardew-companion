# SVE uses an off-map indicator for this order. Check the actual action,
# its replacement history and the walk to the original room separately.
function Assert-Starfruit([string]$root) {
    $file = 'code/OtherEvents/SpecialOrder.json'
    $data = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
    $orders = 0
    foreach ($patch in $data['Changes']) {
        if ([string]$patch['Target'] -ine 'Data/SpecialOrders' -or $null -eq $patch['Entries']) { continue }
        $order = $patch['Entries']['Apples']
        if ($null -eq $order) { continue }
        $line = $order['Objectives'][0]
        $terms = $line['Data']
        Assert-Story ($order['Objectives'].Count -eq 1 -and [string]$line['Type'] -ceq 'Donate' -and
            [string]$line['RequiredCount'] -ceq '200' -and @($terms.Properties()).Count -eq 4 -and
            [string]$terms['DropBox'] -ceq 'ApplesJunimoTile' -and [string]$terms['DropBoxGameLocation'] -ceq 'Custom_AuroraVineyard' -and
            [string]$terms['DropBoxIndicatorLocation'] -ceq '50 50' -and [string]$terms['AcceptedContextTags'] -ceq 'item_starfruit') 'Apples donation and off-map indicator'
        $orders++
    }
    Assert-Story ($orders -eq 1) 'one Apples donation'

    $reader = [xTile.Format.FormatManager]::Instance
    $file = 'code/Locations/MapPatches.json'
    $data = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
    $sources = 'JunimoPlaqueFake','JunimoPlaque','AuroraVineyardOvergrown','AuroraVineyardOvergrown','AuroraVineyardStarfruits'
    $conditions = @(
        @{ 'HasSeenEvent: anyPlayer|contains=77759254' = 'true'; 'HasSeenEvent: anyPlayer|contains=7775926' = 'false' }
        @{ 'HasSeenEvent: anyPlayer|contains=7775926' = 'true' }
        @{ 'HasSeenEvent: anyPlayer|contains=7775925' = 'true'; 'HasSeenEvent: anyPlayer|contains=7776001' = 'false' }
        @{ 'Relationship:Apples' = 'Friendly'; 'HasSeenEvent: anyPlayer|contains=7775925, 7776001' = 'false' }
        @{ 'HasSeenEvent: anyPlayer|contains=7776001' = 'true' }
    )
    $box = 'DropBox ApplesJunimoTile'
    $index = 0
    $warps = 0
    foreach ($patch in $data['Changes']) {
        $target = [string]$patch['Target']
        if ($target -ieq 'Maps/Forest' -and $null -ne $patch['TextOperations']) {
            foreach ($edit in $patch['TextOperations']) {
                if ([string]$edit['Value'] -notlike '*Custom_ForestWest *') { continue }
                Assert-Story ([string]$patch['Action'] -ceq 'EditMap' -and $null -eq $patch['When'] -and
                    [string]$edit['Operation'] -ceq 'Append' -and [string]$edit['Target'][0] -ceq 'MapProperties' -and
                    [string]$edit['Target'][1] -ceq 'Warp' -and ([string]$edit['Value']).Contains(' -1 85 Custom_ForestWest 154 26 ')) 'Cindersap west edge'
                $warps++
            }
        }
        if ($target -ine 'Maps/Custom_AuroraVineyard') { continue }
        $path = [string]$patch['FromFile']
        $when = $patch['When']
        $expected = $conditions[$index]
        Assert-Story ([string]$patch['Action'] -ceq 'EditMap' -and [string]$patch['Update'] -ceq 'OnLocationChange' -and
            $null -eq $patch['FromArea'] -and $null -eq $patch['Enabled'] -and
            $path -ceq "assets/Maps/MapPatches/$($sources[$index]).tbin" -and @($when.Properties()).Count -eq $expected.Count) "vineyard overlay $index"
        foreach ($key in $expected.Keys) {
            Assert-Story ([string]$when[$key] -ieq $expected[$key]) "vineyard overlay $index condition $key"
        }
        $area = $patch['ToArea']
        $overlay = $reader.LoadMap((Join-Path $root $path))
        $walls = $overlay.GetLayer('Buildings')
        if ($index -lt 2) {
            Assert-Story ([int]$area['X'] -eq 20 -and [int]$area['Y'] -eq 7 -and
                [int]$area['Width'] -eq 1 -and [int]$area['Height'] -eq 1) 'plaque at 20,7'
            $action = [string]$walls.Tiles[0,0].Properties['Action']
            if ($index -eq 0) { Assert-Story ($action.StartsWith('Message ')) 'first plaque only displays a message' }
            else { Assert-Story ($action -ceq $box) 'real Starfruit donation action' }
        } else {
            Assert-Story ([int]$area['X'] -eq 0 -and [int]$area['Y'] -eq 0 -and
                [int]$area['Width'] -eq 27 -and [int]$area['Height'] -eq 24) 'whole-room replacement'
            Assert-Story ($null -eq $walls.Tiles[20,7]) "no donation tile supplied by vineyard overlay $index"
        }
        $index++
    }
    Assert-Story ($index -eq $sources.Length -and $warps -eq 1) 'plaque and later overlays in patch order'

    [xml]$forest = [IO.File]::ReadAllText((Join-Path $root 'assets/Maps/Locations/Forest.tmx'))
    $path = Read-MazeFloor $forest 120 120
    Assert-Story ($path[120*85] -and $path[120*85+1]) 'Forest west edge and return landing'
    $west = $reader.LoadMap((Join-Path $root 'assets/Maps/NewLocations/ForestWest.tbin'))
    $room = $reader.LoadMap((Join-Path $root 'assets/Maps/NewLocations/AuroraVineyard.tbin'))
    Assert-Story (" $($west.Properties['Warp']) ".Contains(' 156 26 Forest 1 85 ') -and
        [string]$west.GetLayer('Buildings').Tiles[58,17].Properties['Action'] -ceq 'Warp 14 22 Custom_AuroraVineyard' -and
        " $($room.Properties['Warp']) ".Contains(' 14 23 Custom_ForestWest 58 18 ')) 'original vineyard round trip'

    # Trace the unmodified floors from both landings to the tiles directly
    # south of the entrance and plaque. Live patches can change either one.
    foreach ($map in $west,$room) {
        $back = $map.GetLayer('Back')
        $walls = $map.GetLayer('Buildings')
        if ($map -eq $west) {
            $path = (154,26),(58,26),(58,18)
        } else {
            $plaque = $walls.Tiles[20,7]
            Assert-Story ($walls.LayerWidth -eq 27 -and $walls.LayerHeight -eq 24 -and
                ($null -eq $plaque -or !$plaque.Properties.ContainsKey('Action') -or [string]$plaque.Properties['Action'] -cne $box)) 'room needs donation overlay'
            $path = (14,22),(14,21),(12,21),(12,18),(11,18),(11,11),(14,11),(14,8),(20,8)
        }
        $x,$y = $path[0]
        foreach ($stop in $path) {
            $u,$v = $stop
            Assert-Story ($x -eq $u -or $y -eq $v) 'straight Starfruit approach'
            do {
                $x += [Math]::Sign($u-$x)
                $y += [Math]::Sign($v-$y)
                $tile = $back.Tiles[$x,$y]
                Assert-Story ($null -ne $tile -and $null -eq $walls.Tiles[$x,$y] -and
                    !$tile.Properties.ContainsKey('TouchAction') -and !$tile.TileIndexProperties.ContainsKey('Water')) "Starfruit approach $x,$y"
            } until ($x -eq $u -and $y -eq $v)
        }
    }
    Write-Output 'Starfruit order, plaque changes and walk from the Forest edge to the donation box verified.'
}
