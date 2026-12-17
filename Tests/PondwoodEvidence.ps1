# Confirm the two train networks and static paths without calling a sign.
function Assert-Pondwood([string]$root) {
    $file = 'code/Locations/Edits.json'
    $doc = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
    $edits = @($doc['Changes'] | Where-Object { [string]$_['Target'] -ceq 'Data/Minecarts' })
    Assert-Story ($edits.Length -eq 1 -and !$edits[0]['When']) 'Expanded train network patch'
    foreach ($name in 'GrampletonSuburbs','Railroad') {
        $network = $edits[0]['Entries'][$name]
        $stop = $network['Destinations'][0]
        $tile = $stop['TargetTile']
        Assert-Story (!$network['UnlockCondition'] -and $network['Destinations'].Count -eq 1 -and !$stop['Condition']) "train gates $name"
        if ($name -ceq 'GrampletonSuburbs') {
            Assert-Story ([string]$stop['ID'] -ceq 'FlashShifter.Pondwood' -and [int]$stop['Price'] -eq 1000 -and
                [string]$stop['TargetLocation'] -ceq 'Custom_GrampletonSuburbsTrainStation' -and
                [int]$tile['X'] -eq 35 -and [int]$tile['Y'] -eq 15) 'Pondwood fare and landing'
        } else {
            Assert-Story ([string]$stop['ID'] -ceq 'FlashShifter.Railroad' -and !$stop['Price'] -and
                [string]$stop['TargetLocation'] -ceq 'Railroad' -and [int]$tile['X'] -eq 37 -and [int]$tile['Y'] -eq 40) 'Pondwood return'
        }
    }
    $file = 'code/NPCs/Scarlett.json'
    $doc = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
    $patch = @($doc['Changes'] | Where-Object { [string]$_['FromFile'] -eq 'Assets/Maps/MapPatches/GrampletonSuburbsRailroadPatch.tbin' })
    Assert-Story ($patch.Count -eq 1 -and [string]$patch[0]['Target'] -ceq 'Maps/Railroad' -and
        [string]$patch[0]['When']['HasSeenEvent: Anyplayer|contains=3691371'] -eq 'true' -and
        [int]$patch[0]['ToArea']['X'] -eq 38 -and [int]$patch[0]['ToArea']['Y'] -eq 39) 'train opens for team'
    $maps = Join-Path $root 'assets/Maps'
    $reader = [xTile.Format.FormatManager]::Instance
    $sign = $reader.LoadMap((Join-Path $maps 'MapPatches/GrampletonSuburbsRailroadPatch.tbin'))
    $station = $reader.LoadMap((Join-Path $maps 'NewLocations/GrampletonSuburbsTrainStation.tbin'))
    $village = $reader.LoadMap((Join-Path $maps 'NewLocations/GrampletonSuburbs.tbin'))
    [xml]$house = [IO.File]::ReadAllText((Join-Path $maps 'NewLocations/ScarlettHouse.tmx'))
    Assert-Story ([string]$sign.GetLayer('Buildings').Tiles[0,1].Properties['Action'] -ceq 'MinecartTransport GrampletonSuburbs' -and
        [string]$station.GetLayer('Buildings').Tiles[35,14].Properties['Action'] -ceq 'MinecartTransport Railroad') 'both signs'
    Assert-Story ([string]$station.GetLayer('Back').Tiles[28,0].Properties['TouchAction'] -ceq 'Warp Custom_GrampletonSuburbs 37 36' -and
        [string]$village.GetLayer('Back').Tiles[37,37].Properties['TouchAction'] -ceq 'Warp Custom_GrampletonSuburbsTrainStation 28 1' -and
        [string]$village.GetLayer('Buildings').Tiles[36,16].Properties['Action'] -ceq 'Warp 20 28 Custom_ScarlettHouse' -and
        $house.SelectSingleNode('/map/properties/property[@name="Warp"]').value -ceq '20 29 Custom_GrampletonSuburbs 36 17') 'Pondwood walk'
}
