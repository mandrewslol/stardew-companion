# PowerShell 7. Read vanilla map metadata without starting the game or executing tile actions.
param([string]$GamePath = 'C:\Program Files (x86)\Steam\steamapps\common\Stardew Valley')
$ErrorActionPreference = 'Stop'

function Assert-TileAction([string]$MapName, [int]$X, [int]$Y, [string]$Expected) {
    $map = $content.Load[xTile.Map]("Maps/$MapName")
    $actual = [string]$map.GetLayer('Buildings').Tiles[$X,$Y].Properties['Action']
    if ($actual -cne $Expected) {
        throw "Review $MapName ($X,$Y) Action. Expected '$Expected', found '$actual'."
    }
}

function Assert-PlayerWarps([string]$MapName, [string[]]$Expected) {
    $map = $content.Load[xTile.Map]("Maps/$MapName")
    # Warp contains five fields per exit. Exclude NPC-only warps and preserve negative coordinates.
    $fields = ([string]$map.Properties['Warp']).Trim() -split '\s+'
    if ($fields.Count % 5) { throw "Unexpected Warp format in $MapName." }
    $exits = for ($i = 0; $i -lt $fields.Count; $i += 5) {
        $fields[$i..($i + 4)] -join ' '
    }
    foreach ($exit in $Expected) {
        if ($exits -cnotcontains $exit) { throw "Review $MapName. Missing player Warp '$exit'." }
    }
}

foreach ($assembly in 'MonoGame.Framework','xTile') {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $GamePath "$assembly.dll"))
}
$content = [Microsoft.Xna.Framework.Content.ContentManager]::new(
    [Microsoft.Xna.Framework.GameServiceContainer]::new(), (Join-Path $GamePath 'Content'))
try {
    Assert-TileAction Town 43 56 'LockedDoorWarp 6 29 SeedShop 900 2100'
    Assert-TileAction Town 45 70 'LockedDoorWarp 14 24 Saloon 1200 2400'
    Assert-TileAction Saloon 35 17 'Arcade_Minecart'
    Assert-PlayerWarps Saloon '14 25 Town 45 71'
    Assert-TileAction Town 101 89 'LockedDoorWarp 3 14 ArchaeologyHouse 800 1800'
    Assert-TileAction ArchaeologyHouse 3 9 Gunther
    Assert-PlayerWarps ArchaeologyHouse '3 15 Town 101 90'
    Assert-TileAction Mine 23 9 'Mine'
    Assert-PlayerWarps Mountain '54 4 Mine 18 13'
    Assert-PlayerWarps Town '54 110 Beach 38 0','81 -1 Mountain 15 40','-1 90 Forest 118 25'
    Assert-PlayerWarps Beach '38 -1 Town 54 108'
    Assert-PlayerWarps Mountain '15 41 Town 81 0','-1 13 Backwoods 49 14'
    Assert-PlayerWarps Backwoods '50 13 Mountain 0 13'
    Assert-PlayerWarps Farm '41 65 Forest 68 0'
    Assert-PlayerWarps Forest '120 25 Town 0 90','68 -1 Farm 41 64'
    Assert-PlayerWarps Mine '18 14 Mountain 54 5'
    Assert-TileAction Beach 30 33 'LockedDoorWarp 5 9 FishShop 900 1700'
    Assert-TileAction FishShop 4 3 'WarpBoatTunnel'
    Assert-PlayerWarps FishShop '5 10 Beach 30 34'
    Assert-PlayerWarps BoatTunnel '6 13 FishShop 4 4'
    Assert-PlayerWarps QiNutRoom '7 9 IslandWest 20 23'
    $maps = Join-Path $GamePath 'Mods/Stardew Valley Expanded/[CP] Stardew Valley Expanded/Assets/Maps/Locations'
    $museums = @($content.Load[xTile.Map]('Maps/ArchaeologyHouse'))
    if (Test-Path -LiteralPath $maps -PathType Container) {
        $mine=[xTile.Format.FormatManager]::Instance.LoadMap((Join-Path $maps 'Mine.tbin'))
        $fishShop=[xTile.Format.FormatManager]::Instance.LoadMap((Join-Path $maps 'FishShop.tbin'))
        [xml]$beach=[IO.File]::ReadAllText((Join-Path $maps 'Beach.tmx'))
        [xml]$summit=[IO.File]::ReadAllText((Join-Path $maps '../NewLocations/AdventurerSummit.tmx'))
        [xml]$mountain=[IO.File]::ReadAllText((Join-Path $maps 'Mountain.tmx'))
        [xml]$forest=[IO.File]::ReadAllText((Join-Path $maps 'Forest.tmx'))
        $forestExits = $forest.SelectSingleNode('/map/properties/property[@name="Warp"]').value
        if ($beach.SelectSingleNode('/map/properties/property[@name="Warp"]').value -cnotmatch '\b38 -1 Town 58 115\b' -or
            $forestExits -cnotmatch '\b120 25 Town 0 90\b' -or $forestExits -cnotmatch '\b68 -1 Farm 41 64\b' -or
            $mountain.SelectSingleNode('/map/properties/property[@name="Warp"]').value -cnotmatch '(?:^| )-1 13 Backwoods 49 14\b') {
            throw 'Review Expanded return paths on public first visits.'
        }
        $edits=[IO.File]::ReadAllText((Join-Path $maps '../../../code/Locations/MapPatches.json'))
        if ($mountain.SelectSingleNode('/map/properties/property[@name="Warp"]').value -cnotmatch '\b79 -1 Custom_AdventurerSummit 32 41\b' -or
            $summit.SelectSingleNode('/map/properties/property[@name="Warp"]').value -cnotmatch '\b32 43 Mountain 79 1\b.*\b19 14 Mine 18 13\b' -or
            [string]$mine.Properties['Warp'] -cnotmatch '\b18 14 Custom_AdventurerSummit 19 16\b' -or
            [string]$mine.GetLayer('Buildings').Tiles[23,9].Properties['Action'] -cne 'Mine' -or
            !$edits.Contains('"55 4 Mine 18 13"') -or !$edits.Contains('"18 15 Mountain 55 6"')) {
            throw 'Review Expanded mine and alternate entrance.'
        }
        if ($beach.SelectSingleNode('//object[@x="480" and @y="528"]/properties/property[@name="Action"]').value -cne 'LockedDoorWarp 5 9 FishShop 900 1700' -or
            [string]$fishShop.GetLayer('Buildings').Tiles[4,3].Properties['Action'] -cne 'WarpBoatTunnel' -or
            [string]$fishShop.Properties['Warp'] -cnotmatch '\b5 10 Beach 30 34\b') { throw 'Review Expanded beach and shop.' }
        $saloon = [xTile.Format.FormatManager]::Instance.LoadMap((Join-Path $maps 'Saloon.tbin'))
        if ([string]$saloon.Properties['Warp'] -cnotmatch '\b14 25 Town 45 71\b' -or
            [string]$saloon.GetLayer('Buildings').Tiles[35,17].Properties['Action'] -cne 'Arcade_Minecart') {
            throw 'Review the Expanded Saloon cabinet and exit.'
        }
        $expanded = [xTile.Format.FormatManager]::Instance.LoadMap((Join-Path $maps 'ArchaeologyHouse.tbin'))
        if ([string]$expanded.Properties['Warp'] -cnotmatch '\b3 15 Town 101 90\b' -or
            [string]$expanded.GetLayer('Buildings').Tiles[5,9].Properties['Action'] -cne 'Gunther') {
            throw 'Review the Expanded museum exit and desk.'
        }
        foreach ($file in 'Town.tmx','Town_Joja.tmx') {
            [xml]$town = [IO.File]::ReadAllText((Join-Path $maps $file))
            $outdoors = $town.SelectSingleNode('/map/properties/property[@name="Warp"]').value
            if ($outdoors -cnotmatch '\b58 116 Beach 38 0\b' -or $outdoors -cnotmatch '\b81 -1 Mountain 15 40\b' -or
                $outdoors -cnotmatch '(?:^| )-1 90 Forest 118 25\b') { throw "Review first visits in $file" }
            $door = $town.SelectSingleNode('//object[@x="720" and @y="1120"]/properties/property[@name="Action"]')
            if ($door.value -cne 'LockedDoorWarp 14 24 Saloon 1200 2400') { throw "Review Saloon entrance in $file" }
            $path = '//object[@x="1616" and @y="1424"]/properties/property[@name="Action"]'
            if ($town.SelectSingleNode($path).value -cne 'LockedDoorWarp 3 14 ArchaeologyHouse 800 1800') {
                throw "Review museum entrance in $file"
            }
        }
        $museums += $expanded
    }
    foreach ($museum in $museums) {
        $walls = $museum.GetLayer('Buildings')
        $spots = 0
        for ($x = 0; $x -lt $walls.LayerWidth; $x++) {
            for ($y = 0; $y -lt $walls.LayerHeight; $y++) {
                $tile = $walls.Tiles[$x,$y]
                if ($null -eq $tile -or $tile.TileSheet.Id -cne 'untitled tile sheet' -or
                    $tile.TileIndex -notin 1072,1073,1074,1237,1238) { continue }
                if ($x -lt 26 -or $x -ge 50 -or $y -ge 20 -or $tile.GetType() -ne [xTile.Tiles.StaticTile]) {
                    throw 'Recheck display search bounds.'
                }
                $spots++
            }
        }
        if ($spots -notin 102,104) { throw 'Review the museum displays.' }
    }
    foreach ($layout in 'Farm','Farm_Combat','Farm_Fishing','Farm_Foraging','Farm_Mining','Farm_FourCorners','Farm_Island','Farm_Ranching') {
        if ([string]$content.Load[xTile.Map]("Maps/$layout").Properties['Warp'] -cnotmatch '\bBusStop 11 2[34]\b') {
            throw "Review winter arrival on $layout"
        }
    }
    Assert-TileAction SeedShop 32 3 'Warp_Sunroom_Door'
    Assert-PlayerWarps SeedShop '6 30 Town 43 57'
    Assert-PlayerWarps Sunroom '5 14 SeedShop 32 4'

    Assert-TileAction Mountain 12 25 'LockedDoorWarp 6 24 ScienceHouse 900 2000'
    Assert-PlayerWarps ScienceHouse '6 25 Mountain 12 26','3 9 Mountain 8 21','12 23 SebastianRoom 1 1','13 23 SebastianRoom 1 1'
    Assert-TileAction SebastianRoom 1 3 'Door Sebastian'
    Assert-PlayerWarps SebastianRoom '1 0 ScienceHouse 12 21'

    Assert-TileAction Town 36 55 'LockedDoorWarp 10 19 Hospital 900 1500'
    Assert-TileAction Hospital 9 5 'Door Harvey'
    Assert-TileAction Hospital 10 5 'Door Harvey'
    Assert-PlayerWarps Hospital '10 20 Town 36 56','10 1 HarveyRoom 6 12','9 1 HarveyRoom 6 12'
    Assert-PlayerWarps HarveyRoom '6 13 Hospital 10 2'

    Assert-TileAction Railroad 10 56 'Warp 5 9 BathHouse_Entry'
    Assert-PlayerWarps BathHouse_Entry '5 10 Railroad 10 57'
    Assert-TileAction BathHouse_Entry 2 3 'WarpWomensLocker 13 27 BathHouse_WomensLocker'
    Assert-TileAction BathHouse_Entry 7 3 'WarpMensLocker 3 27 BathHouse_MensLocker'
    Assert-PlayerWarps BathHouse_WomensLocker '13 28 BathHouse_Entry 2 4','2 28 BathHouse_Pool 6 0'
    Assert-PlayerWarps BathHouse_MensLocker '3 28 BathHouse_Entry 7 4','15 28 BathHouse_Pool 21 0'
    Assert-PlayerWarps BathHouse_Pool '6 -1 BathHouse_WomensLocker 2 27','21 -1 BathHouse_MensLocker 15 27'
    Assert-TileAction Town 34 95 'EnterSewer'
    Assert-TileAction Town 35 95 'EnterSewer'
    Assert-PlayerWarps Forest '-1 6 Woods 59 15','-1 7 Woods 59 15'
    Assert-PlayerWarps Woods '60 15 Forest 0 7','60 16 Forest 0 7'
    Assert-PlayerWarps Railroad '54 33 WitchWarpCave 4 9'
    Assert-TileAction Railroad 54 35 'WitchCaveBlock'
    Assert-PlayerWarps Sewer '3 18 BugLand 15 53'
    Assert-PlayerWarps BugLand '15 55 Sewer 3 19'
    Assert-TileAction WitchSwamp 20 20 'Warp 7 15 WitchHut'
    Assert-PlayerWarps WitchHut '7 16 WitchSwamp 20 21'
    Assert-TileAction WitchHut 4 11 MagicInk
    $statue = $content.Load[xTile.Map]('Maps/Railroad').GetLayer('Buildings').Tiles[54,35]
    $floor = $content.Load[xTile.Map]('Maps/BugLand').GetLayer('Back').Tiles[31,5]
    if ($statue.GetType() -ne [xTile.Tiles.StaticTile] -or $statue.TileSheet.Id -cne 'untitled tile sheet' -or
        $statue.TileIndex -ne 287 -or $floor.GetType() -ne [xTile.Tiles.StaticTile] -or
        $floor.TileSheet.Id -cne 'bugTiles' -or $floor.TileIndex -ne 34 -or
        [string]$content.Load[xTile.Map]('Maps/Sewer').GetLayer('Back').Tiles[3,19].Properties['TouchAction'] -cne 'MagicalSeal' -or
        [string]$content.Load[xTile.Map]('Maps/WitchHut').GetLayer('Back').Tiles[11,11].Properties['TouchAction'] -cne 'MagicWarp WizardHouseBasement 2 5' -or
        ([string]$content.Load[xTile.Map]('Maps/WizardHouseBasement').GetLayer('Buildings').Tiles[4,3].Properties['Action']).TrimEnd() -cne 'Warp 4 5 WizardHouse') {
        throw 'Review the lair, railroad and hut return route.'
    }
    Assert-PlayerWarps WitchWarpCave '4 10 Railroad 54 34'
    $cave = $content.Load[xTile.Map]('Maps/WitchWarpCave')
    $swamp = $content.Load[xTile.Map]('Maps/WitchSwamp')
    if ([string]$cave.GetLayer('Back').Tiles[4,5].Properties['TouchAction'] -cne 'MagicWarp WitchSwamp 20 42' -or
        [string]$swamp.GetLayer('Back').Tiles[20,42].Properties['TouchAction'] -cne 'MagicWarp WitchWarpCave 4 5') {
        throw 'Review the two vanilla swamp portals.'
    }
    Write-Output 'Verified vanilla entrances for the sewer, woods, swamp, sunroom, Sebastian, Harvey and both spa routes.'
} finally { $content.Dispose() }
