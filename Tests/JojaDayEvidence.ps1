# The passive festival and the door edit have different selectors. Read
# the installed definitions without running either action or a schedule.
function Assert-JojaDay([string]$root) {
    $file = 'code/Festivals/JojaDay.json'
    $manifest = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root 'content.json'))) 'content.json'
    $loads = 0
    foreach ($patch in $manifest['Changes']) {
        if ([string]$patch['Action'] -ine 'Include') { continue }
        foreach ($part in ([string]$patch['FromFile']).Split(',')) {
            if ($part.Trim() -ine $file) { continue }
            Assert-Story ($null -eq $patch['When']) 'Joja Day included without another gate'
            $loads++
        }
    }
    Assert-Story ($loads -eq 1) 'one Joja Day source'
    $data = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
    $reader = [xTile.Format.FormatManager]::Instance
    $festival = 0
    $doors = 0
    $schedules = [Collections.Generic.HashSet[string]]::new()
    foreach ($patch in $data['Changes']) {
        $target = [string]$patch['Target']
        $when = $patch['When']
        if ($target -ieq 'Data/PassiveFestivals') {
            $day = $patch['Entries']['FlashShifter.StardewValleyExpandedCP_JojaDay']
            Assert-Story ([string]$patch['Action'] -ceq 'EditData' -and @($when.Properties()).Count -eq 1 -and
                [string]$when['HasSeenEvent'] -ceq '502261' -and [string]$day['Condition'] -ceq 'PLAYER_HAS_SEEN_EVENT ANY 502261' -and
                [string]$day['Season'] -ceq '{{Season}}' -and [int]$day['StartDay'] -eq 22 -and [int]$day['EndDay'] -eq 22 -and
                [int]$day['StartTime'] -eq 1000 -and [string]$day['MapReplacements']['JojaMart'] -ceq 'JojaMart') 'Joja Day on day 22'
            $festival++
        }
        if ($target -ieq 'Maps/Town') {
            $area = $patch['ToArea']
            $path = [string]$patch['FromFile']
            Assert-Story ([string]$patch['Action'] -ceq 'EditMap' -and $path -ceq 'Assets/Maps/MapPatches/JojaDayReducedHours.tbin' -and
                @($when.Properties()).Count -eq 2 -and [string]$when['HasSeenEvent'] -ceq '502261' -and [string]$when['Day'] -ceq '22' -and
                $null -eq $patch['FromArea'] -and [int]$area['X'] -eq 95 -and [int]$area['Y'] -eq 50 -and
                [int]$area['Width'] -eq 2 -and [int]$area['Height'] -eq 1) 'exact Town front door patch'
            $overlay = $reader.LoadMap((Join-Path $root $path)).GetLayer('Buildings')
            foreach ($offset in 0,1) {
                $x = 13+$offset
                Assert-Story ([string]$overlay.Tiles[$offset,0].Properties['Action'] -ceq
                    "LockedDoorWarp $x 29 JojaMart 1000 2000") "Joja Day short hours at Town $($offset+95),50"
            }
            $doors++
        }
        if ($target -ieq 'Characters/Schedules/MorrisTod') {
            $married = ([string]$when['Spouse |contains=Olivia']).ToLowerInvariant()
            Assert-Story ([string]$patch['Action'] -ceq 'EditData' -and @($when.Properties()).Count -eq 3 -and
                [string]$when['HasSeenEvent'] -ceq '502261' -and [string]$when['Day'] -ceq '22' -and
                $married -cin 'true','false' -and $schedules.Add($married)) 'distinct Joja Day schedules'
            $route = [string]$patch['Entries']['22']
            foreach ($stop in '620 JojaMart 15 23','1410 JojaMart 24 26','1950 JojaMart 15 24','2110 JojaMart 27 26') {
                Assert-Story ($route.Contains("/$stop ")) 'Morris can remain inside after closing'
            }
        }
    }
    Assert-Story ($festival -eq 1 -and $doors -eq 1 -and $schedules.Count -eq 2) 'Joja Day sources'

    $file = 'code/Locations/MapPatches.json'
    $data = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
    $shopFile = 'Assets/maps/locations/JojaMart.tbin'
    $loads = 0
    foreach ($patch in $data['Changes']) {
        if ([string]$patch['Target'] -ine 'Maps/JojaMart') { continue }
        Assert-Story ([string]$patch['Action'] -ceq 'Load' -and $null -eq $patch['When'] -and
            [string]$patch['FromFile'] -ceq $shopFile) 'Expanded store interior'
        $loads++
    }
    Assert-Story ($loads -eq 1) 'one Expanded store layout'
    $mart = $reader.LoadMap((Join-Path $root $shopFile))
    $walls = $mart.GetLayer('Buildings')
    $back = $mart.GetLayer('Back')
    Assert-Story ([string]$mart.Properties['Warp'] -ceq '13 30 Town 95 51 14 30 Town 96 51' -and
        [string]$mart.Properties['Doors'] -ceq '21 24 1 120' -and
        [string]$walls.Tiles[21,24].Properties['Action'] -ceq 'Door') 'store exits and ordinary office door'

    # Do not rely on a particular checkout, theater or desk overlay.
    # Reserve the entire patch footprint even when it is inactive.
    $blocked = [Collections.Generic.HashSet[int]]::new()
    $size = $walls.LayerWidth
    foreach ($file in 'code/NPCs/Morris.json','code/NPCs/Claire.json','code/NPCs/Martin.json','code/Other/CompatPatches.json') {
        $data = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
        foreach ($patch in $data['Changes']) {
            if ([string]$patch['Target'] -ine 'Maps/JojaMart') { continue }
            $area = $patch['ToArea']
            Assert-Story ([string]$patch['Action'] -ceq 'EditMap' -and $null -ne $area) 'bounded shop patch'
            $x = [int]$area['X']
            $y = [int]$area['Y']
            $h = [int]$area['Height']
            Assert-Story ([int]$area['Width'] -eq 1 -and "$x,$y,$h" -cin '10,24,3','23,25,3','28,25,2') 'known shop patch footprint'
            foreach ($dy in 0..($h-1)) { [void]$blocked.Add($x + $size*($y+$dy)) }
        }
    }
    Assert-Story ($blocked.Count -eq 8) 'checkout and desk overlays'
    $floor = [bool[]]::new($size*$walls.LayerHeight)
    foreach ($y in 0..($walls.LayerHeight-1)) {
        foreach ($x in 0..($size-1)) {
            $i = $x+$size*$y
            $tile = $back.Tiles[$x,$y]
            $floor[$i] = !$blocked.Contains($i) -and $null -ne $tile -and !$tile.Properties.ContainsKey('TouchAction') -and
                !$tile.TileIndexProperties.ContainsKey('Water') -and ($null -eq $walls.Tiles[$x,$y] -or ($x -eq 21 -and $y -eq 24))
        }
    }
    # For each scheduled position, leave the NPC tile out of the walk.
    # Reach an adjacent tile without interacting across a desk. This
    # proves a static approach only. Live occupancy still needs checking.
    foreach ($spot in (15,23,16),(24,26,25),(15,24,16),(27,26,26)) {
        $x,$y,$beside = $spot
        $target = $x+$size*$y
        $start = 13+$size*29
        $queue = [Collections.Generic.Queue[int]]::new()
        $previous = @{ $start = -1 }
        $queue.Enqueue($start)
        while ($queue.Count) {
            $at = $queue.Dequeue()
            foreach ($delta in 1,-1,$size,(-$size)) {
                $next = $at+$delta
                if ($next -lt 0 -or $next -ge $floor.Length -or $next -eq $target -or !$floor[$next] -or
                    [Math]::Abs($next%$size-$at%$size) -gt 1 -or $previous.ContainsKey($next)) { continue }
                $previous[$next] = $at
                $queue.Enqueue($next)
            }
        }
        Assert-Story ($floor[$start] -and $floor[$start+1] -and $previous.ContainsKey($start+1)) 'both JojaMart landings'
        $finish = $beside+$size*$y
        Assert-Story ($floor[$target] -and [Math]::Abs($beside-$x) -eq 1 -and
            $previous.ContainsKey($finish)) "adjacent approach for Morris at $x,$y"
        $office = $false
        for ($at = $finish; $previous.ContainsKey($at); $at = $previous[$at]) {
            if ($at -eq 21+$size*24) { $office = $true }
        }
        Assert-Story ($office -eq ($x -ge 24)) "Morris office door on the walk to $beside,$y"
    }
    Write-Output 'Joja Day hours, store entrances and four adjacent handoff positions verified.'
}
