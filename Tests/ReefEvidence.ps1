# Installed maps only. Check passable cells, player doors and the actual
# placement of the two runes independently of NPC schedules.
function Measure-ReefWalk($area,[int]$x,[int]$y,[int]$tx,[int]$ty) {
    if ($area -is [xml]) {
        $w=[int]$area.map.width
        $h=[int]$area.map.height
        $floor=[bool[]]::new($w*$h)
        $back=([string]$area.SelectSingleNode("/map/layer[@name='Back']/data").InnerText).Trim().Split(',')
        $wall=([string]$area.SelectSingleNode("/map/layer[@name='Buildings']/data").InnerText).Trim().Split(',')
        Assert-Story ($back.Count -eq $floor.Length -and $wall.Count -eq $floor.Length) 'reef layer size'
        for ($i=0;$i -lt $floor.Length;$i++) { $floor[$i]=[long]$back[$i] -ne 0 -and [long]$wall[$i] -eq 0 }
    } else {
        $back=$area.GetLayer('Back')
        $wall=$area.GetLayer('Buildings')
        $w=$back.LayerWidth
        $h=$back.LayerHeight
        $floor=[bool[]]::new($w*$h)
        for ($iy=0;$iy -lt $h;$iy++) {
            for ($ix=0;$ix -lt $w;$ix++) {
                $floor[$ix+$iy*$w]=$back.Tiles[$ix,$iy] -and !$wall.Tiles[$ix,$iy]
            }
        }
    }
    $queue=[Collections.Generic.Queue[int]]::new()
    $steps=[int[]]::new($floor.Length)
    $queue.Enqueue($x+$y*$w)
    $steps[$x+$y*$w]=1
    while ($queue.Count -gt 0) {
        $u=$queue.Dequeue()
        if (!$floor[$u]) { continue }
        if ($u -eq $tx+$ty*$w) { return $steps[$u]-1 }
        foreach ($v in ($u-1),($u+1),($u-$w),($u+$w)) {
            if ($v -ge 0 -and $v -lt $floor.Length -and !$steps[$v] -and
                [Math]::Abs(($v%$w)-($u%$w)) -le 1 -and $floor[$v]) {
                $steps[$v]=$steps[$u]+1
                $queue.Enqueue($v)
            }
        }
    }
    throw "No reef passage $x,$y to $tx,$ty"
}

function Assert-Reef([string]$root,$dll) {
    $file='code/NPCs/Lance.json'
    $doc=Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
    $patches=$doc['Changes']
    $rules=$dll.GetType('StardewCompanion.Reef')
    $binding=[Reflection.BindingFlags]'NonPublic,Static'
    foreach ($id in '65360193','65360195','65360196') {
        $rows=@($patches | Where-Object { [string]$_['Target'] -like 'data/events/*' -and
            @($_['Entries'].Properties() | Where-Object Name -clike "$id/*").Count -gt 0 })
        Assert-Story ($rows.Count -eq 1) "single reef entry $id"
        $key=($rows[0]['Entries'].Properties() | Where-Object Name -clike "$id/*").Name
        $where=([string]$rows[0]['Target']).Split('/')[-1]
        Assert-Story ($rules.GetMethod('Matches',$binding).Invoke($null,@($where,$id,$key))) "reef trigger $id"
        if ($id -ceq '65360195') {
            $scriptText=[string]$rows[0]['Entries'][$key]
            Assert-Story ($scriptText.Contains('/fork 65360195_CuddleLance/') -and
                !$scriptText.Contains('65360196')) 'daytime branch'
        }
        if ($id -ceq '65360196') {
            Assert-Story (!([string]$rows[0]['Entries'][$key]).Contains('65360195')) 'evening leaves the daytime visit open'
        }
    }
    $rune=@($patches | Where-Object { [string]$_['FromFile'] -like '*/FirstSlashWizardBasementWarp.tbin' })
    $trail=@($patches | Where-Object { [string]$_['FromFile'] -like '*/IslandWestLanceSecretWarpPath.tmx' })
    Assert-Story ($rune.Count -eq 1 -and [string]$rune[0]['When']['HasSeenEvent'] -ceq '65360192' -and
        [string]$rune[0]['Target'] -ceq 'Maps/Custom_WizardBasement' -and [int]$rune[0]['ToArea']['X'] -eq 14 -and
        [int]$rune[0]['ToArea']['Y'] -eq 18 -and $trail.Count -eq 1 -and [string]$trail[0]['When']['HasSeenEvent'] -ceq '65360194' -and
        [string]$trail[0]['Target'] -ceq 'Maps/Island_W' -and [int]$trail[0]['ToArea']['X'] -eq 71 -and
        [int]$trail[0]['ToArea']['Y'] -eq 0) 'reef shortcut patches'
    $reader=[xTile.Format.FormatManager]::Instance
    $maps=@{}
    foreach ($name in 'WizardBasement','LanceSecretWarp','FirstSlashGuild','FirstSlashHallway','FirstSlashGuestRoom') {
        $maps["Custom_$name"]=$reader.LoadMap((Join-Path $root "assets/Maps/NewLocations/$name.tbin"))
    }
    $maps.WizardHouse=$reader.LoadMap((Join-Path $root 'assets/Maps/Locations/WizardHouse.tbin'))
    $patch=$reader.LoadMap((Join-Path $root ([string]$rune[0]['FromFile'])))
    $maps.IslandWest=[xml][IO.File]::ReadAllText((Join-Path $root ([string]$trail[0]['FromFile'])))
    $maps.Custom_FableReef=[xml][IO.File]::ReadAllText((Join-Path $root 'assets/Maps/NewLocations/FableReef.tmx'))
    Assert-Story ($maps.Custom_FableReef.SelectSingleNode("/map/properties/property[@name='LocationContext']").value -ceq 'Island') 'reef weather'
    $tile=[Func[string,int,int,bool,string]]{
        param($areaName,$x,$y,$touch)
        $map=$maps[$areaName]
        $layer=if ($touch) { 'Back' } else { 'Buildings' }
        $key=if ($touch) { 'TouchAction' } else { 'Action' }
        if ($areaName -ceq 'Custom_WizardBasement' -and $x -eq 14 -and $y -eq 18) { $map=$patch; $x=0; $y=0 }
        if ($areaName -ceq 'IslandWest') { $x-=71 }
        if ($map -is [xml]) {
            return $map.SelectSingleNode("/map/objectgroup[@name='$layer']/object[@x='$($x*16)' and @y='$($y*16)']/properties/property[@name='$key']").value
        }
        return [string]$map.GetLayer($layer).Tiles[$x,$y].Properties[$key]
    }
    $warp=[Func[string,int,int,string,int,int,bool]]{
        param($from,$x,$y,$to,$u,$v)
        return " $($maps[$from].Properties['Warp']) ".Contains(" $x $y $to $u $v ")
    }
    $has=[Func[string,bool]]{param($name) $true}
    foreach ($pair in @{Farm='Tower';IslandWest='Island';Custom_FableReef='Local'}.GetEnumerator()) {
        $approach=$rules.GetMethod('Approach',$binding).Invoke($null,@($pair.Key,$has,$has,$tile,$warp))
        Assert-Story ($approach -eq $pair.Value) "reef approach from $($pair.Key)"
    }
    Assert-Story ($rules.GetMethod('Doors',$binding).Invoke($null,@($tile,$warp))) 'guest room round trip'
    $walks=@(
        Measure-ReefWalk $maps.WizardHouse 9 33 2 32
        Measure-ReefWalk $maps.Custom_WizardBasement 4 4 14 18
        Measure-ReefWalk $maps.IslandWest 5 7 5 2
        Measure-ReefWalk $maps.Custom_LanceSecretWarp 20 22 20 12
        Measure-ReefWalk $maps.Custom_FableReef 31 41 43 41
        Measure-ReefWalk $maps.Custom_FirstSlashGuild 14 28 22 9
        Measure-ReefWalk $maps.Custom_FirstSlashHallway 34 10 23 7
    )
    Assert-Story (($walks -join ',') -ceq '12,30,5,10,14,27,14') 'reef floor distances'
    Write-Output "Reef verified both approaches and the guest room, floor distances $($walks -join ', ')."
}
