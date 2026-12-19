# Read installed map definitions and static tile data. No content requests,
# warp execution, event evaluation or player state are involved.
function Assert-EmporiumDoor([string]$root) {
    $manifest = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root 'content.json'))) 'content.json'
    $location = @(foreach ($entry in $manifest['CustomLocations']) {
        if ([string]$entry['Name'] -ceq 'Custom_JojaEmporium') { ,$entry }
    })
    $file = 'assets/Maps/NewLocations/JojaEmporium.tbin'
    Assert-Story ($location.Count -eq 1 -and [string]$location[0]['FromMapFile'] -ceq $file -and
        $null -eq $location[0]['When']) 'Emporium exists independently of Town access'
    $reader = [xTile.Format.FormatManager]::Instance
    $shop = $reader.LoadMap((Join-Path $root $file))
    $warps = ([string]$shop.Properties['Warp']).Trim() -split '\s+'
    Assert-Story ($warps.Length -eq 15) 'three regular Emporium exits'
    foreach ($x in 16..18) {
        $u = if ($x -eq 18) { 100 } else { 99 }
        Assert-Story ((" " + ($warps -join ' ') + " ").Contains(" $x 28 Town $u 65 ")) "Emporium return $x"
    }
    $back = $shop.GetLayer('Back')
    $walls = $shop.GetLayer('Buildings')
    Assert-Story ($null -ne $back.Tiles[17,27] -and $null -eq $walls.Tiles[17,27]) 'Emporium front landing'
    $side = @(foreach ($layer in $walls,$back) {
        foreach ($x in 0..($layer.LayerWidth-1)) {
            foreach ($y in 0..($layer.LayerHeight-1)) {
                $tile = $layer.Tiles[$x,$y]
                if ($null -eq $tile) { continue }
                foreach ($key in 'Action','TouchAction') {
                    if ($tile.Properties.ContainsKey($key) -and [string]$tile.Properties[$key] -ceq 'Warp 104 58 Town') {
                        "$($layer.Id) $x,$y $key"
                    }
                }
            }
        }
    })
    Assert-Story ($side.Count -eq 1 -and $side[0] -ceq 'Buildings 28,12 Action') 'separate Emporium side return'

    $file = 'code/Locations/MapPatches.json'
    $data = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
    $seen = [Collections.Generic.HashSet[string]]::new()
    foreach ($patch in $data['Changes']) {
        if ([string]$patch['Action'] -ine 'Load' -or [string]$patch['Target'] -ine 'Maps/Town') { continue }
        $file = [string]$patch['FromFile']
        $built = $file -ceq 'Assets/Maps/Locations/Town_Joja.tmx'
        Assert-Story (($built -or $file -ceq 'Assets/Maps/Locations/Town.tmx') -and $seen.Add($file) -and
            @($patch['When'].Properties()).Count -eq 1 -and
            [string]$patch['When']['HasSeenEvent: hostPlayer|contains=5553210'] -ieq [string]$built -and
            $null -eq $patch['Update']) "host controls $file"
        [xml]$town = [IO.File]::ReadAllText((Join-Path $root $file))
        $doors = $town.SelectNodes("/map/objectgroup[@name='Buildings']/object/properties/property[@name='Action' and contains(@value,'Custom_JojaEmporium')]")
        if (!$built) {
            Assert-Story ($doors.Count -eq 0) 'original Town has no Emporium entrance'
            continue
        }
        $ground = Read-MazeFloor $town 130 116
        Assert-Story ($doors.Count -eq 3) 'two Emporium front doors and a separate side action'
        foreach ($x in 99,100,104) {
            $y = if ($x -eq 104) { 57 } else { 64 }
            $action = if ($x -eq 104) { 'Warp 28 13 Custom_JojaEmporium' } else { 'LockedDoorWarp 17 27 Custom_JojaEmporium 800 2200' }
            $tile = $town.SelectNodes("/map/objectgroup[@name='Buildings']/object[@x='$($x*16)' and @y='$($y*16)']/properties/property[@name='Action']")
            Assert-Story ($tile.Count -eq 1 -and $tile[0].value -ceq $action) "Emporium action $x,$y"
            if ($x -ne 104) { Assert-Story ($ground[$x+130*65]) "Town front approach $x" }
        }

        # An untimed warp action alone does not establish player access.
        # Only check this layout's unobstructed static floor, never live NPCs.
        $queue = [Collections.Generic.Queue[int]]::new()
        $visited = [Collections.Generic.HashSet[int]]::new()
        $queue.Enqueue(99+130*65)
        while ($queue.Count) {
            $at = $queue.Dequeue()
            if (!$visited.Add($at)) { continue }
            foreach ($d in 130,-130,1,-1) {
                $next = $at+$d
                if ($next -ge 0 -and $next -lt $ground.Length -and $ground[$next] -and
                    [Math]::Abs($next%130-$at%130) -le 1) { $queue.Enqueue($next) }
            }
        }
        Assert-Story ($visited.Contains(96+130*51) -and $visited.Contains(100+130*65)) 'front doors share the JojaMart street'
        Assert-Story (!$visited.Contains(104+130*58)) 'no static street path to the untimed side action'
    }
    Assert-Story ($seen.Count -eq 2) 'both Town layouts'

    $file = 'code/NPCs/asNPCs.json'
    $data = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
    $count = 0
    foreach ($patch in $data['Changes']) {
        if ([string]$patch['Target'] -ine 'Maps/Custom_JojaEmporium') { continue }
        $box = $patch['ToArea']
        Assert-Story ([string]$patch['Action'] -ieq 'EditMap' -and $null -ne $box -and
            [int]$box['Y'] + [int]$box['Height'] -le 27) 'shopper patch stays above main landing and exits'
        $count++
    }
    Assert-Story ($count -eq 13) 'Emporium shop and shopper patches'
    $file = 'code/Festivals/jojaday.json'
    $data = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
    $count = 0
    foreach ($patch in $data['Changes']) {
        if ([string]$patch['FromFile'] -inotlike '*/JojaDayReducedHours.tbin') { continue }
        $box = $patch['ToArea']
        Assert-Story ([string]$patch['Action'] -ieq 'EditMap' -and [string]$patch['Target'] -ieq 'Maps/Town' -and
            [int]$box['X'] -eq 95 -and [int]$box['Y'] -eq 50 -and [int]$box['Width'] -eq 2 -and [int]$box['Height'] -eq 1 -and
            [string]$patch['When']['Day'] -ceq '22' -and [string]$patch['When']['HasSeenEvent'] -ceq '502261') 'shortened Joja Day hours affect JojaMart only'
        $count++
    }
    Assert-Story ($count -eq 1) 'one reduced-hours patch'
    Write-Output 'Emporium front doors, returns and separate side approach verified.'
}
