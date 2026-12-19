# Installed RSV map metadata only. Verify both village layouts without invoking a door action.
function Assert-KiarraDoors([string]$root) {
    $maps = Join-Path $root 'Assets/Maps'
    $office = 'LockedDoorWarp 14 12 Custom_Ridgeside_LennyHouse 800 2000'
    $store = 'LockedDoorWarp 11 17 Custom_Ridgeside_3Bros 900 2000'
    function Assert-KiarraDoor([xml]$map, [int]$x, [int]$y, [string]$action) {
        $px = $x * 16
        $py = $y * 16
        $doors = $map.SelectNodes("/map/objectgroup[@name='Buildings']/object[@x='$px' and @y='$py']/properties/property[@name='Action']")
        Assert-Story ($map.map.tilewidth -eq 16 -and $map.map.tileheight -eq 16 -and
            $doors.Count -eq 1 -and $doors[0].GetAttribute('value') -ceq $action) "Kiarra door ($x,$y) $action"
    }
    [xml]$village = [IO.File]::ReadAllText((Join-Path $maps 'OutdoorMaps/Custom_Ridgeside_RidgesideVillage.tmx'))
    Assert-KiarraDoor $village 114 37 $office
    Assert-KiarraDoor $village 76 18 $store
    Assert-KiarraDoor $village 77 18 $store

    # The plaza upgrade replaces the area containing the administration door.
    $file = Join-Path $root 'Data/DynamicChanges/MapChanges.json'
    $patches = Read-CompanionPackJson ([IO.File]::ReadAllText($file)) 'MapChanges.json'
    $count = 0
    foreach ($patch in $patches['Changes']) {
        if ([string]$patch['FromFile'] -cne 'Assets/Maps/DynamicMaps/RSVBetterSquare.tmx') { continue }
        $count++
        $source = $patch['FromArea']
        $target = $patch['ToArea']
        Assert-Story ([string]$patch['Action'] -ceq 'EditMap' -and [string]$patch['PatchMode'] -ceq 'Replace' -and
            [string]$patch['Target'] -ceq 'Maps/Custom_Ridgeside_RidgesideVillage' -and
            [string]$patch['When']['HasFlag: hostPlayer'] -ceq 'RSV.LennyHelped' -and
            [int]$source['X'] -eq 0 -and [int]$source['Y'] -eq 0 -and
            [int]$target['X'] -eq 103 -and [int]$target['Y'] -eq 35 -and
            [int]$source['Width'] -eq 22 -and [int]$source['Height'] -eq 22 -and
            [int]$target['Width'] -eq 22 -and [int]$target['Height'] -eq 22) 'Ridgeside administration plaza replacement'
        [xml]$square = [IO.File]::ReadAllText((Join-Path $maps 'DynamicMaps/RSVBetterSquare.tmx'))
        Assert-KiarraDoor $square (114 - [int]$target['X']) (37 - [int]$target['Y']) $office
    }
    Assert-Story ($count -eq 1) 'one RSV administration plaza replacement'

    $file = Join-Path $root 'Data/MapData/MapWarps.json'
    $warps = Read-CompanionPackJson ([IO.File]::ReadAllText($file)) 'MapWarps.json'
    $expected = New-StringSet
    foreach ($path in @(
        'LennyHouse 14 14 Custom_Ridgeside_RidgesideVillage 114 38',
        '3Bros 11 19 Custom_Ridgeside_RidgesideVillage 76 19',
        '3Bros 12 19 Custom_Ridgeside_RidgesideVillage 76 19',
        '3Bros 3 3 Custom_Ridgeside_3Bros2ndFloor 7 19',
        '3Bros 4 3 Custom_Ridgeside_3Bros2ndFloor 7 19',
        '3Bros2ndFloor 7 20 Custom_Ridgeside_3Bros 4 4',
        '3Bros2ndFloor 8 20 Custom_Ridgeside_3Bros 4 4'
    )) { [void]$expected.Add("Maps/Custom_Ridgeside_$path") }
    foreach ($edit in $warps['Changes']) {
        $mapName = [string]$edit['Target']
        if ($mapName -cnotmatch '^Maps/Custom_Ridgeside_(LennyHouse|3Bros|3Bros2ndFloor)$') { continue }
        Assert-Story ([string]$edit['Action'] -ceq 'EditMap' -and !$edit['When']) "unconditional warps in $mapName"
        foreach ($warp in $edit['AddWarps']) {
            $path = $mapName + ' ' + [string]$warp
            Assert-Story ($expected.Remove($path)) "unexpected or duplicate Kiarra warp in $path"
        }
    }
    Assert-Story ($expected.Count -eq 0) "Kiarra returns and stairs missing $($expected -join ', ')"
}
