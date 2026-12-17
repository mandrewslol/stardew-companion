# Read only the installed map files and patch metadata. Run the ordinary
# release method against their geometry without applying any patches.
function Assert-ForestVisits([string]$root, $mod) {
    $maps = Join-Path $root 'assets/Maps'
    $file = 'code/OtherEvents/EnchantedGrove.json'
    $doc = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
    $unlock = @($doc['Changes'] | Where-Object { [string]$_['FromFile'] -eq 'Assets/Maps/MapPatches/JunimoWoodsUnlocked.tbin' })
    Assert-Story ($unlock.Count -eq 1 -and [string]$unlock[0]['Target'] -ceq 'Maps/Forest' -and
        [int]$unlock[0]['ToArea']['X'] -eq 16 -and [int]$unlock[0]['ToArea']['Y'] -eq 109 -and
        [string]$unlock[0]['When']['HasSeenEvent:anyPlayer |contains=191393'] -eq 'true') 'forest touch warp unlock'
    $file = 'code/Locations/MapPatches.json'
    $doc = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
    $patches = @($doc['Changes'] | Where-Object { [string]$_['FromFile'] -eq 'assets/Maps/MapPatches/SpriteSpringUnlocked.tbin' })
    $gate = 'HasSeenEvent: anyPlayer|contains=418172, 3073012, 3073013, Parrot.RomRas_MagicInkStandardPart2, Parrot.RomRas_MagicInkMarriedPart2'
    Assert-Story ($patches.Count -eq 3 -and [string]$patches[0]['When'][$gate] -eq 'true') 'spring unlock choices'
    foreach ($patch in $patches) {
        $rect = $patch['ToArea']
        Assert-Story ([string]$patch['Target'] -ceq 'Maps/Custom_ForestWest' -and [int]$rect['X'] -eq 111 -and
            [int]$rect['Y'] -eq 117 -and [int]$rect['Width'] -eq 45 -and [int]$rect['Height'] -eq 39) 'spring unlock footprint'
    }
    $reader = [xTile.Format.FormatManager]::Instance
    $warp = $reader.LoadMap((Join-Path $maps 'MapPatches/JunimoWoodsUnlocked.tbin'))
    $woods = $reader.LoadMap((Join-Path $maps 'NewLocations/JunimoWoods.tbin'))
    $closed = $reader.LoadMap((Join-Path $maps 'NewLocations/ForestWest.tbin'))
    $open = $reader.LoadMap((Join-Path $maps 'MapPatches/SpriteSpringUnlocked.tbin'))
    [xml]$spring = [IO.File]::ReadAllText((Join-Path $maps 'NewLocations/SpriteSpring2.tmx'))
    $back = $spring.SelectSingleNode('/map/properties/property[@name="Warp"]').value
    $outbound = [string]$closed.Properties['Warp']
    $walk = $mod.GetType('StardewCompanion.ForestVisits').GetMethod('Enter', [Reflection.BindingFlags]'NonPublic,Static')
    $known = [Func[string,bool]]{ param($name) $name -cin 'Custom_ForestWest','Forest' }
    $seen = [Func[string,bool]]{ param($key) $key -cin '418172','191393' }
    $touch = [Func[string,int,int,bool,string]]{
        param($map,$x,$y,$isTouch)
        if (!$isTouch) { return '' }
        if ($map -ceq 'Forest') { return [string]$warp.GetLayer('Back').Tiles[($x-16),($y-109)].Properties['TouchAction'] }
        if ($map -ceq 'Custom_JunimoWoods') { return [string]$woods.GetLayer('Back').Tiles[$x,$y].Properties['TouchAction'] }
        return ''
    }
    $edge = [Func[string,int,int,string,int,int,bool]]{
        param($map,$x,$y,$target,$u,$v)
        $exit = if ($map -ceq 'Custom_ForestWest') { $outbound } elseif ($map -ceq 'Custom_SpriteSpring2') { $back } else { '' }
        return " $exit ".Contains(" $x $y $target $u $v ")
    }
    $tiles = [Collections.Generic.HashSet[int]]::new()
    $clear = [Func[int,int,bool]]{
        param($x,$y)
        if ($unlocked) { $col = $x-111; $row = $y-117 } else { $col = $x; $row = $y }
        $ground = $area.GetLayer('Back').Tiles[$col,$row]
        $null = $tiles.Add(156*$y+$x)
        return $null -ne $ground -and !$ground.TileIndexProperties.ContainsKey('Water') -and
            $null -eq $area.GetLayer('Buildings').Tiles[$col,$row]
    }
    Assert-Story ($walk.Invoke($null,@('Custom_JunimoWoods',$known,$seen,$touch,$edge,$clear))) 'forest warp round trip'
    foreach ($unlocked in $false,$true) {
        $area = if ($unlocked) { $open } else { $closed }
        $tiles.Clear()
        $available = $walk.Invoke($null,@('Custom_SpriteSpring2',$known,$seen,$touch,$edge,$clear))
        Assert-Story ($available -eq $unlocked -and (!$unlocked -or $tiles.Count -eq 65)) "spring walk unlocked=$unlocked"
    }
}
