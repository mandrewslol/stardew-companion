# Inspect static maps only. Read-MazeFloor excludes walls and water. Also
# exclude barriers and other exits while tracing each approach to the edge.
function Get-VineyardFloor([xml]$map, [int]$width, [int]$height) {
    $walk = Read-MazeFloor $map $width $height
    foreach ($obj in $map.SelectNodes("/map/objectgroup[@name='Back']/object[properties/property[@name='TemporaryBarrier' or @name='TouchAction']]")) {
        $x = [int]$obj.x / 16
        $y = [int]$obj.y / 16
        $walk[$x+$width*$y] = $false
    }
    return ,$walk
}

function Assert-VineyardPath([bool[]]$walk, [int]$width, [int]$start, [int]$end, [string]$label) {
    $seen = [bool[]]::new($walk.Length)
    $queue = [Collections.Generic.Queue[int]]::new()
    Assert-Story ($walk[$start] -and $walk[$end]) "open landing and approach $label"
    $queue.Enqueue($start)
    $seen[$start] = $true
    while ($queue.Count -and !$seen[$end]) {
        $at = $queue.Dequeue()
        foreach ($step in $width,(-$width),1,-1) {
            $next = $at+$step
            if ($next -lt 0 -or $next -ge $walk.Length -or $seen[$next] -or !$walk[$next] -or
                [Math]::Abs($next%$width-$at%$width) -gt 1) { continue }
            $seen[$next] = $true
            $queue.Enqueue($next)
        }
    }
    Assert-Story ($seen[$end]) "static path without crossing another exit $label"
}

function Assert-VineyardTouch([xml]$map, [int]$x, [int]$y, [string]$action) {
    $px = $x*16
    $py = $y*16
    $tile = $map.SelectNodes("/map/objectgroup[@name='Back']/object[@x='$px' and @y='$py']/properties/property[@name='TouchAction' or @name='TemporaryBarrier']")
    $walk = Read-MazeFloor $map ([int]$map.map.width) ([int]$map.map.height)
    Assert-Story ($tile.Count -eq 1 -and $tile[0].name -ceq 'TouchAction' -and
        $tile[0].value -ceq $action -and $walk[$x+$y*[int]$map.map.width]) "open vineyard edge at $x,$y $action"
}

function Assert-FirstVineyard([string]$root,[string]$gamePath) {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $gamePath 'xTile.dll'))
    $name = 'Custom_BlueMoonVineyard'
    $maps = Join-Path $root 'assets/Maps'
    $pack = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root 'content.json'))) 'vineyard registration'
    $files = 'code/Locations/LocationsData.json','code/Locations/MapPatches.json'
    $found = New-StringSet
    foreach ($row in $pack['Changes']) {
        if ([string]$row['Action'] -ieq 'Load' -and [string]$row['Target'] -ieq "Maps/$name") {
            Assert-Story ($found.Add($name) -and [string]$row['FromFile'] -ieq 'Assets/Maps/NewLocations/BlueMoonVineyard.tmx' -and
                $null -eq $row['When'] -and $null -eq $row['Enabled']) 'unconditional vineyard map'
        }
        if ([string]$row['Action'] -ine 'Include') { continue }
        foreach ($path in ([string]$row['FromFile']).Split(',')) {
            $index = [array]::IndexOf([string[]]$files, $path.Trim())
            if ($index -lt 0) { continue }
            Assert-Story ($found.Add($files[$index]) -and $null -eq $row['When'] -and $null -eq $row['Enabled']) "vineyard registration $path"
        }
    }
    Assert-Story ($found.Count -eq 3) 'vineyard and both location files'
    $data = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $files[0]))) $files[0]
    $registration = $data['Changes'][0]
    Assert-Story ([string]$registration['Target'] -ieq 'Data/Locations' -and $null -eq $registration['When'] -and
        $null -eq $registration['Enabled'] -and [string]$registration['Entries'][$name]['CreateOnLoad']['MapPath'] -ceq "Maps\$name") 'vineyard created on load'

    $data = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $files[1]))) $files[1]
    $patches = New-StringSet
    foreach ($row in $data['Changes']) {
        $target = [string]$row['Target']
        if ([string]$row['Action'] -ieq 'Load' -and $target -in 'Maps/Beach','Maps/Forest') {
            $map = $target.Split('/')[1]
            Assert-Story ($patches.Add($map) -and [string]$row['FromFile'] -ieq "Assets/Maps/Locations/$map.tmx" -and
                $null -eq $row['When'] -and $null -eq $row['Enabled']) "vineyard approach $map"
        }
        if ([string]$row['Action'] -ine 'EditMap') { continue }
        if ($target -ieq 'Maps/Town') {
            foreach ($op in $row['TextOperations']) {
                if (![string]$op['Value'] -or !([string]$op['Value']).Contains($name)) { continue }
                Assert-Story ($patches.Add('Town') -and $null -eq $row['When'] -and $null -eq $row['Enabled'] -and
                    [string]$op['Operation'] -ceq 'Append' -and [string]$op['Target'][0] -ceq 'MapProperties' -and
                    [string]$op['Target'][1] -ceq 'Warp' -and [string]$op['Value'] -ceq "50 116 $name 56 49") 'extra Town warp into the vineyard'
            }
        }
        $file = [IO.Path]::GetFileName([string]$row['FromFile'])
        if ($file -notin 'Forest_ShorterPath.tmx','BlueMoonVineyard_ShorterPath.tbin') { continue }
        $forestPatch = $file -ieq 'Forest_ShorterPath.tmx'
        $expected = if ($forestPatch) { '95,53,25,35' } else { '0,49,1,8' }
        $map = if ($forestPatch) { 'Forest' } else { $name }
        $area = $row['ToArea']
        $actual = [int]$area['X'],[int]$area['Y'],[int]$area['Width'],[int]$area['Height']
        Assert-Story ($patches.Add($file) -and $target -ieq "Maps/$map" -and [string]$row['FromFile'] -ieq "Assets/Maps/MapPatches/$file" -and
            $null -eq $row['Enabled'] -and $null -eq $row['FromArea'] -and ($actual -join ',') -ceq $expected -and
            @($row['When'].Properties()).Count -eq 1 -and [string]$row['When']['ShorterPathToBlueMoonVineyard'] -ieq 'true') "paired shortcut $file"
    }
    Assert-Story ($patches.Count -eq 5) 'three public approaches and both shortcut patches'

    foreach ($layout in 'Town','Town_Joja') {
        [xml]$town = [IO.File]::ReadAllText((Join-Path $maps "Locations/$layout.tmx"))
        Assert-VineyardTouch $town 50 115 "LoadMap $name 55 48 3"
        $walk = Get-VineyardFloor $town 130 116
        Assert-VineyardPath $walk 130 (96+51*130) (50+114*130) "$layout street to south exit"
    }
    [xml]$beach = [IO.File]::ReadAllText((Join-Path $maps 'Locations/Beach.tmx'))
    Assert-VineyardTouch $beach 0 5 "Warp $name 55 62"
    $walk = Get-VineyardFloor $beach 104 50
    Assert-VineyardPath $walk 104 38 (1+5*104) 'Town arrival on Beach to west exit'

    [xml]$forest = [IO.File]::ReadAllText((Join-Path $maps 'Locations/Forest.tmx'))
    Assert-VineyardTouch $forest 119 72 "LoadMap $name 1 51 1"
    $walk = Get-VineyardFloor $forest 120 120
    Assert-VineyardPath $walk 120 (118+25*120) (118+72*120) 'Forest from Town to ordinary entrance'
    [xml]$short = [IO.File]::ReadAllText((Join-Path $maps 'MapPatches/Forest_ShorterPath.tmx'))
    Assert-VineyardTouch $short 6 14 "LoadMap $name 1 51 1"
    $part = Get-VineyardFloor $short 25 35
    for ($y=0; $y -lt 35; $y++) {
        [array]::Copy($part, $y*25, $walk, 95+($y+53)*120, 25)
    }
    Assert-VineyardPath $walk 120 (118+25*120) (101+69*120) 'Forest from Town to shorter return'
    Assert-Story ($walk[101+68*120]) 'one step from return to shorter entry'

    [xml]$vineyard = [IO.File]::ReadAllText((Join-Path $maps 'NewLocations/BlueMoonVineyard.tmx'))
    Assert-Story ($vineyard.SelectSingleNode('/map/properties/property[@name="Warp"]').value -ceq '57 49 Town 50 115') 'extra vineyard return to Town'
    Assert-VineyardTouch $vineyard 56 48 'LoadMap Town 50 114 0'
    Assert-VineyardTouch $vineyard 56 62 'LoadMap Beach 1 5 1'
    Assert-VineyardTouch $vineyard 0 51 'LoadMap Forest 118 72 3'
    $walk = Get-VineyardFloor $vineyard 57 80
    Assert-VineyardPath $walk 57 (55+48*57) (55+62*57) 'Town and beach landings'
    Assert-VineyardPath $walk 57 (55+48*57) (1+51*57) 'Town and forest landings'
    $house = @(foreach ($row in $pack['CustomLocations']) {
        if ([string]$row['Name'] -ceq 'Custom_SophiaHouse') { ,$row }
    })
    Assert-Story ($house.Count -eq 1 -and $null -eq $house[0]['When'] -and
        [string]$house[0]['FromMapFile'] -ieq 'Assets/Maps/NewLocations/SophiaHouse.tbin') 'vineyard house registration'
    $interior = [xTile.Format.FormatManager]::Instance.LoadMap((Join-Path $maps 'NewLocations/SophiaHouse.tbin'))
    Assert-Story ([string]$interior.Properties['Warp'] -ceq "17 30 $name 28 32" -and
        $walk[28+32*57]) 'return from the house into the vineyard'
    $shortcut = [xTile.Format.FormatManager]::Instance.LoadMap((Join-Path $maps 'MapPatches/BlueMoonVineyard_ShorterPath.tbin'))
    $back = $shortcut.GetLayer('Back')
    Assert-Story ($back.LayerWidth -eq 1 -and $back.LayerHeight -eq 8 -and
        [string]$back.Tiles[0,2].Properties['TouchAction'] -ceq 'LoadMap Forest 101 69 2' -and
        !$back.Tiles[0,2].Properties.ContainsKey('TemporaryBarrier')) 'shorter Forest return from vineyard at 0,51'
    Write-Output 'Blue Moon Vineyard approaches verified for both Town layouts, the Beach and both Forest paths.'
}
