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
    $visit = $check.Invoke($null,@('Custom_HighlandsCavernPrison',$seen,$visited,$tile,$warp,$armed,$clear))
    Assert-Story ($landing -and $visit -and $points.Count -eq 456) "Highlands landing $landing, prison $visit, $($points.Count) floor tiles"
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
}
