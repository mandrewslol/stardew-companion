# Exercise the compiled gate on read-only map data. No warp, trigger or
# character action is run. The route ends next to the last map crossing.
function Assert-Badlands([string]$root, $mod) {
    $file = 'code/OtherEvents/EnchantedGrove.json'
    $doc = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
    $entry = @($doc['Changes'] | Where-Object { [string]$_['FromFile'] -eq 'assets/Maps/MapPatches/EnchantedGrove_Backwoods.tbin' })
    $closed = @($doc['Changes'] | Where-Object { [string]$_['FromFile'] -eq 'assets/Maps/MapPatches/EnchantedGrove_CrimsonBadlandsWarp.tbin' })
    Assert-Story ($entry.Count -eq 1 -and [int]$entry[0]['ToArea']['X'] -eq 17 -and [int]$entry[0]['ToArea']['Y'] -eq 0 -and
        [string]$entry[0]['When']['HasSeenEvent: anyPlayer| contains=908071'] -eq 'true' -and $closed.Count -eq 1 -and
        [string]$closed[0]['When']['HasSeenEvent: anyPlayer| contains=908078'] -eq 'false') 'grove portal patches'
    $reader = [xTile.Format.FormatManager]::Instance
    $areas = @{}
    $areas['Backwoods'] = $reader.LoadMap((Join-Path $root ([string]$entry[0]['FromFile'])))
    foreach ($zone in 'EnchantedGrove','CastleVillageOutpost','DesertRailway','CrimsonBadlands','TreasureCave') {
        $areas["Custom_$zone"] = $reader.LoadMap((Join-Path $root "assets/Maps/NewLocations/$zone.tbin"))
    }
    $check = $mod.GetType('StardewCompanion.Badlands').GetMethod('Entrance',[Reflection.BindingFlags]'NonPublic,Static')
    $seen = [Func[string,bool]]{ param($id) $id -cin '908071','908078' }
    $visited = [Func[string,bool]]{ param($id) $id -ceq 'Backwoods' }
    $tile = [Func[string,int,int,bool,string]]{
        param($map,$x,$y,$touch)
        if ($map -eq 'Backwoods') { $x-=17 }
        if ($touch) { return [string]$areas[$map].GetLayer('Back').Tiles[$x,$y].Properties['TouchAction'] }
        return [string]$areas[$map].GetLayer('Buildings').Tiles[$x,$y].Properties['Action']
    }
    $warp = [Func[string,int,int,string,int,int,bool]]{
        param($map,$x,$y,$to,$u,$v)
        $warps = [string]$areas[$map].Properties['Warp']
        return " $warps ".Contains(" $x $y $to $u $v ")
    }
    $armed = [Func[bool]]{ $true }
    $points = [Collections.Generic.HashSet[int]]::new()
    $field = $areas['Custom_CrimsonBadlands']
    $floor = $field.GetLayer('Back')
    $walls = $field.GetLayer('Buildings')
    $clear = [Func[int,int,bool]]{
        param($x,$y)
        $ground = $floor.Tiles[$x,$y]
        $null = $points.Add($x+$y*$floor.LayerWidth)
        return $null -ne $ground -and !$ground.TileIndexProperties.ContainsKey('Water') -and $null -eq $walls.Tiles[$x,$y]
    }
    $valid = $check.Invoke($null,@('Custom_TreasureCave',$seen,$visited,$tile,$warp,$armed,$clear))
    Assert-Story ($valid -and $points.Count -eq 296) 'portal, both railway doors and 295-step path'
    Assert-TrioPath $mod 'Badlands' $floor.LayerWidth $floor.LayerHeight 228 83 7 135 295 $clear
}
