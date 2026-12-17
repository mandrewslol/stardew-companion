function Assert-ShadowConditions($asm) {
    $type=$asm.MainModule.GetType('StardewValleyExpanded.DisableShadowAttacks')
    $init=($type.Methods | Where-Object Name -ceq '.cctor').Body.Instructions.Operand
    $test=($type.Methods | Where-Object Name -ceq 'ShouldDisableShadowsHere').Body.Instructions.Operand -join ' '
    $predicate=($type.NestedTypes.Methods | Where-Object Name -clike '<ShouldDisableShadowsHere>b*').Body.Instructions.Operand -join ' '
    $hostile=($type.Methods | Where-Object Name -ceq 'DisableShadowsHere').Body.Instructions.Operand -join ' '
    Assert-Story ($init -contains 1090508 -and $init -ccontains 'Custom_HighlandsCavern' -and
        $test -clike '*Game1::getAllFarmers*Enumerable::Any*UndergroundMine*get_LocationWhitelist*' -and
        $predicate -clike '*Farmer::eventsSeen*get_DisableShadowsEventID*::Contains*' -and
        $hostile -clike '*SVE_BetrayalShrineActivated*NetWorldState::hasWorldStateID*ShouldDisableShadowsHere*') 'SVE farm-wide shadow rules'
}

function Assert-Highlands([string]$root, $mod) {
    $file = 'code/OtherEvents/SpecialOrder.json'
    $doc = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
    $boat = @($doc['Changes'] | Where-Object { [string]$_['FromFile'] -eq 'assets/Maps/MapPatches/AdventurerSummitHighlandsPatch.tbin' })
    Assert-Story ($boat.Count -eq 1 -and [int]$boat[0]['ToArea']['X'] -eq 53 -and [int]$boat[0]['ToArea']['Y'] -eq 27 -and
        [string]$boat[0]['When']['HasSeenEvent'] -ceq '65360184' -and
        [string]$boat[0]['Target'] -ceq 'Maps/Custom_AdventurerSummit') 'personal Highlands boat'
    $reader = [xTile.Format.FormatManager]::Instance
    $patch = $reader.LoadMap((Join-Path $root ([string]$boat[0]['FromFile'])))
    [xml]$surface = [IO.File]::ReadAllText((Join-Path $root 'assets/Maps/NewLocations/Highlands.tmx'))
    $dry = Read-MazeFloor $surface 156
    $areas = @{}
    foreach ($zone in 'HighlandsCavern','HighlandsCavernPrison','HighlandsOutpost') {
        $areas["Custom_$zone"] = $reader.LoadMap((Join-Path $root "assets/Maps/NewLocations/$zone.tbin"))
    }
    $check = $mod.GetType('StardewCompanion.Highlands').GetMethod('Entrance',[Reflection.BindingFlags]'NonPublic,Static')
    $seen = [Func[string,bool]]{ param($id) $id -ceq '65360184' }
    $visited = [Func[string,bool]]{ param($id) $id -ceq 'Custom_AdventurerSummit' }
    $tile = [Func[string,int,int,bool,string]]{
        param($map,$x,$y,$touch)
        if ($touch) { return '' }
        if ($map -ceq 'Custom_AdventurerSummit') {
            return [string]$patch.GetLayer('Buildings').Tiles[($x-53),($y-27)].Properties['Action']
        }
        if ($map -cne 'Custom_Highlands') { return '' }
        $node = $surface.SelectSingleNode("/map/objectgroup[@name='Buildings']/object[@x='$($x*16)' and @y='$($y*16)']/properties/property[@name='Action']")
        return $node.value
    }
    $warp = [Func[string,int,int,string,int,int,bool]]{
        param($map,$x,$y,$to,$u,$v)
        $warps = if ($map -ceq 'Custom_Highlands') { $surface.SelectSingleNode('/map/properties/property[@name="Warp"]').value }
            else { [string]$areas[$map].Properties['Warp'] }
        return " $warps ".Contains(" $x $y $to $u $v ")
    }
    $armed = [Func[bool]]{ $true }
    $points = [Collections.Generic.HashSet[string]]::new()
    $clear = [Func[string,int,int,bool]]{
        param($map,$x,$y)
        $null = $points.Add("$map/$x/$y")
        if ($map -ceq 'Custom_Highlands') { return $dry[$x+156*$y] }
        $ground = $areas[$map].GetLayer('Back').Tiles[$x,$y]
        return $null -ne $ground -and !$ground.TileIndexProperties.ContainsKey('Water') -and
            $null -eq $areas[$map].GetLayer('Buildings').Tiles[$x,$y]
    }
    $landing = $check.Invoke($null,@('Custom_Highlands',$seen,$visited,$tile,$warp,$armed,$clear))
    $cavern = $check.Invoke($null,@('Custom_HighlandsCavern',$seen,$visited,$tile,$warp,$armed,$clear))
    $visit = $check.Invoke($null,@('Custom_HighlandsCavernPrison',$seen,$visited,$tile,$warp,$armed,$clear))
    Assert-Story ($landing -and $cavern -and $visit -and $points.Count -eq 456) "Highlands landing $landing, cavern $cavern, prison $visit, $($points.Count) floor tiles"
    $walk = $mod.GetType('StardewCompanion.HighlandKey').GetMethod('Walk',[Reflection.BindingFlags]'NonPublic,Static')
    $points.Clear()
    $floor = [Func[int,int,bool]]{
        param($x,$y)
        $null = $points.Add("$x,$y")
        return $dry[$x+156*$y] -and !($y -eq 36 -and $x -in 49,50) -and !($x -eq 30 -and $y -eq 26)
    }
    Assert-Story ($walk.Invoke($null,@($floor)) -and $points.Count -eq 451 -and
        $points.Contains('49,13') -and $points.Contains('129,143')) 'Highlands key trail and warp avoidance'
    Assert-TrioPath $mod 'Highlands' 156 156 129 143 49 13 450 $floor
    Assert-SeedLoop $mod $dry
    Assert-CavernLoop $mod $areas['Custom_HighlandsCavern']
}

function Assert-CavernLoop($mod,$area) {
    $dry=[bool[]]::new(156*156)
    $floor=$area.GetLayer('Back')
    $walls=$area.GetLayer('Buildings')
    foreach ($layer in $floor,$walls) {
        Assert-Story ($layer.LayerWidth -eq 156 -and $layer.LayerHeight -eq 156) 'cavern dimensions'
    }
    for ($y=0;$y -lt 156;$y++) {
        for ($x=0;$x -lt 156;$x++) {
            $t=$floor.Tiles[$x,$y]
            $dry[$x+156*$y]=$null -ne $t -and $null -eq $walls.Tiles[$x,$y] -and
                !$t.TileIndexProperties.ContainsKey('Water') -and !$t.Properties.ContainsKey('TouchAction')
        }
    }
    $dry[120+156*149]=$false
    $dry[135]=$false
    $gate=120+147*156
    $kind=$mod.GetType('StardewCompanion.SeedPath+Sighting')
    $cell=$mod.GetType('StardewCompanion.FieldPath+Cell').GetConstructors()[0]
    $dock=$cell.Invoke([object[]]@(120,147))
    $routeType=$mod.GetType('StardewCompanion.SeedPath')
    $solver=$routeType.GetConstructors()[0].Invoke([object[]]@())
    $find=$routeType.GetMethod('Find',[Reflection.BindingFlags]'NonPublic,Instance')
    $clear=[Func[int,int,bool]]{ param($x,$y) $dry[$x+156*$y] }
    # Invent two occupied pickup tiles. Compare against independent
    # distances from the entrance to each cardinal neighbor.
    $targets=[Array]::CreateInstance($kind,2)
    $places=(119+156*43),(120+156*124)
    for ($i=0;$i -lt 2;$i++) {
        $pos=$places[$i]
        Assert-Story $dry[$pos] 'cavern trial surface'
        $dry[$pos]=$false
        $target=$cell.Invoke([object[]]@([int]($pos%156),[int][Math]::Floor($pos/156)))
        $targets[$i]=$kind.GetConstructors()[0].Invoke([object[]]@(0,$target))
    }
    $cost=Measure-MazePaths $dry $gate
    $minimum=9999
    foreach ($pos in $places) {
        foreach ($offset in -156,156,-1,1) {
            if ($cost.ContainsKey($pos+$offset)) { $minimum=[Math]::Min($minimum,[int]$cost[$pos+$offset]) }
        }
    }
    $budget=[int](30+10*[Math]::Ceiling(2*$minimum/15.0))
    foreach ($time in ($budget-10),$budget) {
        $work=$find.Invoke($solver,[object[]]@(156,156,$dock,$dock,$targets,1,$time,$clear))
        foreach ($part in $work) { }
        $loop=$routeType.GetProperty('Best',[Reflection.BindingFlags]'NonPublic,Instance').GetValue($solver)
        if ($time -lt $budget) { Assert-Story ($null -eq $loop) 'too late for cavern return' }
        else {
            Assert-Story ($loop.Path.Length -eq 1+2*$minimum -and $loop.Stops.Length -eq 1 -and
                $loop.Stops[0].Tile.Equals($targets[1].Tile) -and $loop.Path[-1].Equals($dock)) 'shortest cavern pickup and return'
        }
    }
    Write-Output "Highlands cavern test pickups: $($minimum*2) steps, $($budget-20) pickup minutes or $budget combat minutes."
}

function Assert-SeedLoop($mod,[bool[]]$dry) {
    # Invent sightings on the installed map. Compare every order and
    # every clear interaction square against independent BFS distances.
    foreach ($blocked in (49+36*156),(50+36*156),(30+26*156)) { $dry[$blocked]=$false }
    $gate=129+143*156
    $dockDistances=Measure-MazePaths $dry $gate
    $ruins=0
    for ($y=75;$y -le 85 -and !$ruins;$y++) {
        for ($x=106;$x -le 129;$x++) {
            if ($dockDistances.ContainsKey($x+156*$y)) { $ruins=$x+156*$y; break }
        }
    }
    Assert-Story ($ruins -gt 0) 'reachable ruins'
    $squares=$ruins,(81+67*156),(34+67*156)
    $options=@{}
    $legs=@{}
    $kind=$mod.GetType('StardewCompanion.SeedPath+Sighting')
    $targets=[Array]::CreateInstance($kind,3)
    $cell=$mod.GetType('StardewCompanion.FieldPath+Cell').GetConstructors()[0]
    for ($i=0;$i -lt 3;$i++) {
        $pos=$squares[$i]
        $tile=$cell.Invoke([object[]]@([int]($pos%156),[int][Math]::Floor($pos/156)))
        $targets[$i]=$kind.GetConstructors()[0].Invoke([object[]]@($i,$tile))
        $options[$i]=@(foreach ($offset in 0,-156,156,-1,1) {
            $pt=$pos+$offset
            if ($dockDistances.ContainsKey($pt)) {
                $legs[$pt]=Measure-MazePaths $dry $pt
                $pt
            }
        })
    }
    $best=[int]::MaxValue
    $separate=0
    foreach ($i in 0,1,2) {
        $shortest=[int]::MaxValue
        foreach ($pt in $options[$i]) { $shortest=[Math]::Min($shortest,[int]$dockDistances[$pt]) }
        $separate+=2*$shortest
        foreach ($j in 0,1,2) {
            if ($j -eq $i) { continue }
            foreach ($a in $options[$i]) {
                foreach ($b in $options[$j]) {
                    foreach ($c in $options[3-$i-$j]) {
                        $best=[Math]::Min($best,[int]($dockDistances[$a]+$legs[$a][$b]+$legs[$b][$c]+$dockDistances[$c]))
                    }
                }
            }
        }
    }
    $dock=$cell.Invoke([object[]]@(129,143))
    $routeType=$mod.GetType('StardewCompanion.SeedPath')
    $solver=$routeType.GetConstructors()[0].Invoke([object[]]@())
    $find=$routeType.GetMethod('Find',[Reflection.BindingFlags]'NonPublic,Instance')
    $clear=[Func[int,int,bool]]{ param($x,$y) $dry[$x+156*$y] }
    $work=$find.Invoke($solver,[object[]]@(156,156,$dock,$dock,$targets,3,960,$clear))
    $frames=0
    foreach ($part in $work) { $frames++ }
    $loop=$routeType.GetProperty('Best',[Reflection.BindingFlags]'NonPublic,Instance').GetValue($solver)
    Assert-Story ($loop.Stops.Length -eq 3 -and $loop.Path.Length -eq 1+$best -and $best -lt $separate -and
        $loop.Path[0].Equals($dock) -and $loop.Path[-1].Equals($dock)) "three seed loop ($best versus $separate)"
    Write-Output "Highlands test sightings: $best steps together, $separate separately, $frames yields."
}
