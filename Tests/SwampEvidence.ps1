# Inspect installed Content Patcher entries and map metadata. No warps,
# patch evaluation, quest constructors or other gameplay actions.
function Assert-SwampOrder($order) {
    $lines = $order['Objectives']
    Assert-Story ($lines.Count -eq 5 -and [string]$order['OrderType'] -ceq 'StardewValleyExpanded' -and
        [string]$order['SpecialRule'] -ceq '' -and [string]$order['Duration'] -ceq 'Month' -and
        [string]$order['RequiredTags'] -ceq 'event_1337730, !event_1337731') 'repair terms'
    $tags = 'item_swamp_flower','item_red_mushroom','item_purple_mushroom','item_morel','item_chanterelle'
    for ($i=0; $i -lt 5; $i++) {
        $data = $lines[$i]['Data']
        $count = if ($i) { 12 } else { 50 }
        Assert-Story ([string]$lines[$i]['Type'] -ceq 'Donate' -and [int]$lines[$i]['RequiredCount'] -eq $count -and
            [string]$data['AcceptedContextTags'] -ceq $tags[$i] -and [string]$data['DropBox'] -ceq 'HenchmanDoor' -and
            [string]$data['DropBoxGameLocation'] -ceq 'Custom_ForbiddenMaze') "repair line $i"
    }
}

# The two Tiled layers contain compressed grids of 32-bit tile IDs. Count
# static steps with solid buildings and water excluded. Do not model enemies.
function Read-MazeFloor([xml]$source, [int]$size, [int]$height=$size) {
    Assert-Story ($source.map.width -eq $size -and $source.map.height -eq $height) "map size $size by $height"
    $tiles = @{}
    $water = [Collections.Generic.HashSet[uint32]]::new()
    foreach ($set in $source.map.tileset) {
        foreach ($tile in $set.tile) {
            foreach ($property in $tile.properties.property) {
                if ($property.name -ceq 'Water') { [void]$water.Add([uint32]$set.firstgid + [uint32]$tile.id) }
            }
        }
    }
    foreach ($layer in $source.map.layer) {
        if ($layer.name -cnotin 'Back','Buildings') { continue }
        Assert-Story ($layer.data.compression -ceq 'zlib' -and $layer.data.encoding -ceq 'base64') 'maze tile format'
        $packed = [IO.MemoryStream]::new([Convert]::FromBase64String($layer.data.'#text'))
        $z = [IO.Compression.ZLibStream]::new($packed,[IO.Compression.CompressionMode]::Decompress)
        $numbers = [IO.BinaryReader]::new($z)
        try {
            $values = [uint32[]]::new($size*$height)
            for ($i=0; $i -lt $values.Length; $i++) { $values[$i] = $numbers.ReadUInt32() -band 268435455 }
            $tiles[$layer.name] = $values
        } finally { $numbers.Dispose(); $z.Dispose(); $packed.Dispose() }
    }
    $walk = [bool[]]::new($size*$height)
    for ($i=0; $i -lt $walk.Length; $i++) {
        $walk[$i] = $tiles.Back[$i] -and !$tiles.Buildings[$i] -and !$water.Contains($tiles.Back[$i])
    }
    return ,$walk
}

function Measure-MazePaths([bool[]]$floor, [int]$start) {
    $q = [Collections.Generic.Queue[int]]::new()
    Assert-Story ($floor[$start]) 'maze starting tile'
    $q.Enqueue($start)
    $dist = @{$start=0}
    while ($q.Count) {
        $i = $q.Dequeue()
        foreach ($d in 156,-156,1,-1) {
            $j = $i+$d
            if ($j -lt 0 -or $j -ge $floor.Length -or $dist.ContainsKey($j) -or !$floor[$j] -or
                [Math]::Abs($j%156-$i%156) -gt 1) { continue }
            $q.Enqueue($j)
            $dist[$j] = 1+$dist[$i]
        }
    }
    return $dist
}

function Assert-SwampMaps([string]$root, $reader, $mod) {
    $maps = Join-Path $root 'assets/Maps'
    $forageFile = Join-Path (Split-Path -Parent $root) '[FTM] Stardew Valley Expanded/content.json'
    if (Test-Path -LiteralPath $forageFile -PathType Leaf) {
        $ftm = Read-CompanionPackJson ([IO.File]::ReadAllText($forageFile)) 'SVE forage'
        $areas = @($ftm['Forage_Spawn_Settings']['Areas'] | Where-Object { [string]$_['UniqueAreaID'] -ceq 'Forbidden Maze swamp forage Spawns' })
        Assert-Story ([string]$ftm['ForageSpawnEnabled'] -eq 'true' -and $areas.Length -eq 1 -and
            [string]$areas[0]['MapName'] -ceq 'Custom_ForbiddenMaze') 'maze forage source'
        foreach ($season in 'Spring','Summer','Fall','Winter') {
            $pool = foreach ($item in $areas[0][$season+'ItemIndex']) { [string]$item }
            foreach ($name in 'Swamp Flower','420','422','257','281') {
                Assert-Story ($pool -ccontains $name) "maze forage $season $name"
            }
        }
    }
    foreach ($file in 'Locations/Railroad.tmx','MapPatches/Railroad_Joja.tmx') {
        [xml]$rail = [IO.File]::ReadAllText((Join-Path $maps $file))
        Assert-Story ($rail.SelectSingleNode('/map/properties/property[@name="Warp"]').value -cmatch
            '\b54 33 WitchWarpCave 4 9\b') "railroad entrance $file"
    }
    $cave = $reader.Load[xTile.Map]('Maps/WitchWarpCave')
    $house = [xTile.Format.FormatManager]::Instance.LoadMap((Join-Path $maps 'NewLocations/HenchmanHouse.tbin'))
    Assert-Story ([string]$cave.Properties['Warp'] -ceq '4 10 Railroad 54 34' -and
        [string]$house.Properties['Warp'] -ceq '5 11 Custom_ForbiddenMaze 116 10') 'maze return warps'
    $patches = @{}
    foreach ($file in 'code/Locations/MapPatches.json','code/NPCs/Henchman.json') {
        $doc = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
        foreach ($change in $doc['Changes']) {
            if ([string]$change['Action'] -cne 'EditMap') { continue }
            $patches[[string]$change['FromFile']] = $change
        }
    }
    $tower = [xTile.Format.FormatManager]::Instance.LoadMap((Join-Path $maps 'Locations/WizardHouse.tbin'))
    $basement = [xTile.Format.FormatManager]::Instance.LoadMap((Join-Path $maps 'NewLocations/WizardBasement.tbin'))
    $file = 'assets/Maps/MapPatches/WitchHut_Warp.tbin'
    $portal = [xTile.Format.FormatManager]::Instance.LoadMap((Join-Path $root $file))
    $patch = $patches[$file]
    Assert-Story ([string]$tower.Properties['Warp'] -cmatch '\b2 33 Custom_WizardBasement 4 4\b' -and
        [string]$basement.Properties['Warp'] -cmatch '\b4 2 WizardHouse 2 31\b' -and
        [string]$patch['Target'] -ceq 'Maps/WitchHut' -and [int]$patch['ToArea']['X'] -eq 11 -and
        [int]$patch['ToArea']['Y'] -eq 11 -and
        [string]$portal.GetLayer('Back').Tiles[0,0].Properties['TouchAction'] -ceq 'MagicWarp Custom_WizardBasement 11 18') 'Expanded hut exit and tower stairs'
    foreach ($name in 'WitchWarpCave','WitchSwamp') {
        $file = "assets/Maps/MapPatches/$($name)_Patch.tbin"
        $patch = $patches[$file]
        $area = $patch['ToArea']
        $portal = [xTile.Format.FormatManager]::Instance.LoadMap((Join-Path $root $file))
        $where = if ($name -ceq 'WitchWarpCave') { '4 5' } else { '20 42' }
        $to = if ($name -ceq 'WitchWarpCave') { '39 147' } else { '141 10' }
        $target = [string]$patch['Target']
        $offset = "$([int]$area['X']) $([int]$area['Y'])"
        $action = [string]$portal.GetLayer('Back').Tiles[0,0].Properties['TouchAction']
        Assert-Story ($target -ceq "Maps/$name" -and $offset -ceq $where -and
            $action -ceq "MagicWarp Custom_ForbiddenMaze $to") "maze $name ($target $offset $action)"
    }
    $file = 'Assets/Maps/MapPatches/ForbiddenMaze_HenchmanHouseOvergrown.tmx'
    $patch = $patches[$file]
    $area = $patch['ToArea']
    $when = $patch['When']
    Assert-Story ([string]$patch['Target'] -ceq 'Maps/Custom_ForbiddenMaze' -and [int]$area['X'] -eq 115 -and [int]$area['Y'] -eq 8 -and
        [string]$when['HasSeenEvent: anyPlayer|contains=418172'] -eq 'true' -and
        [string]$when['HasFlag: anyPlayer|contains=HenchmanHouseFixed'] -eq 'false' -and
        [string]$when['HasMod|contains=Aimon111.WitchSwampOverhaulCP'] -eq 'false') 'overgrown door conditions'
    [xml]$maze = [IO.File]::ReadAllText((Join-Path $maps 'NewLocations/ForbiddenMaze.tmx'))
    [xml]$door = [IO.File]::ReadAllText((Join-Path $root $file))
    Assert-Story ($maze.SelectSingleNode('/map/objectgroup[@name="Back"]/object[@x="624" and @y="2352"]/properties/property[@name="TouchAction"]').value -ceq 'MagicWarp WitchWarpCave 4 5' -and
        $maze.SelectSingleNode('/map/objectgroup[@name="Back"]/object[@x="2256" and @y="160"]/properties/property[@name="TouchAction"]').value -ceq 'MagicWarp WitchSwamp 20 42' -and
        $maze.SelectSingleNode('/map/objectgroup[@name="Buildings"]/object[@x="1856" and @y="144"]/properties/property[@name="Action"]').value -ceq 'Warp 5 10 Custom_HenchmanHouse' -and
        $door.SelectSingleNode('/map/objectgroup[@name="Buildings"]/object[@x="16" and @y="16"]/properties/property[@name="Action"]').value -ceq 'DropBox HenchmanDoor') 'maze portals, home and repair box'
    $floor = Read-MazeFloor $maze 156
    $overlay = Read-MazeFloor $door 3
    for ($i=0; $i -lt 9; $i++) { $floor[115+$i%3+156*(8+[int][Math]::Floor($i/3))] = $overlay[$i] }
    $south = Measure-MazePaths $floor (39+156*147)
    $east = Measure-MazePaths $floor (141+156*10)
    $clearing = Measure-MazePaths $floor (116+156*10)
    Assert-Story ($south[116+156*10] -eq 284 -and $south[141+156*10] -eq 335 -and $east[116+156*10] -eq 93) 'maze distances'
    $clear=[Func[int,int,bool]]{ param($x,$y) $floor[$x+156*$y] }
    Assert-TrioPath $mod 'Maze' 156 156 39 147 116 10 284 $clear
    foreach ($point in (50+156*66),(82+156*72),(99+156*48),(87+156*43)) {
        Assert-Story ($south[$point]+$clearing[$point] -eq 284) 'southern path marker'
    }
    foreach ($point in (140+156*35),(131+156*38),(128+156*25),(120+156*10)) {
        Assert-Story ($east[$point]+$clearing[$point] -eq 93) 'eastern path marker'
    }
    Write-Output 'SVE repair verified five counters, the railroad, portals, door states and three static maze distances.'
}
