# Local map evidence for accepted journal objectives. No maps are exported.
$ridgeErrands = New-StringSet
function Assert-RidgeErrand([string]$id, [string]$kind, [string]$goal) {
    $expected = switch -CaseSensitive ($id) {
        '72860500' { 'Location Custom_Ridgeside_MysticFalls1' }
        '72860501' { 'Location Custom_Ridgeside_MysticFalls2' }
        '72860502' { 'Location Custom_Ridgeside_MysticFalls3' }
        '72861023' { 'LostItem Richard Rafseazz.RSVCP_Richard_s_Glasses Custom_Ridgeside_LogCabinHotel2ndFloor 1 22' }
    }
    if ($expected) {
        Assert-Story ($ridgeErrands.Add($id) -and "$kind $goal" -ceq $expected) "Ridgeside destination $id"
    }
}

# Lower bound on steps over static floor tiles. Restrict the search to
# unoccupied Buildings tiles and one plain, unowned hotel room door.
# Game-time collisions, monsters and overrides are outside this test.
function Measure-RidgeWalk([string]$file, [int]$width, [int]$height, [int]$x, [int]$y, [switch]$Hotel, [switch]$Shrine) {
    [xml]$source = [IO.File]::ReadAllText($file)
    Assert-Story ([int]$source.map.width -eq $width -and [int]$source.map.height -eq $height) 'Ridgeside map bounds'
    $layers = @{}
    foreach ($layer in $source.map.layer) {
        if ($layer.name -cnotin 'Back','Buildings') { continue }
        Assert-Story ($layer.data.encoding -ceq 'csv') 'Ridgeside layer encoding'
        $layers[$layer.name] = [long[]]($layer.data.'#text'.Trim() -split ',')
        Assert-Story ($layers[$layer.name].Length -eq $width*$height) 'Ridgeside layer dimensions'
    }
    Assert-Story ($layers.Count -eq 2) 'Ridgeside collision layers'
    if ($Shrine) {
        # Only the three marked footbridges are passable through Buildings.
        $sheet = $source.SelectSingleNode('/map/tileset[@name="outdoors" and @firstgid="37"]')
        foreach ($index in 779..782) {
            Assert-Story ($null -ne $sheet.SelectSingleNode("tile[@id='$index']/properties/property[@name='Passable' and @value='T']")) "bridge tile $index"
        }
        foreach ($span in @(@(51,35,4),@(38,34,6),@(29,36,5))) {
            $left,$row,$length = $span
            for ($k=0; $k -lt $length; $k++) {
                $where = $row*$width+$left+$k
                Assert-Story ($layers.Buildings[$where] -in 816..819) "walking bridge $left,$row"
                $layers.Buildings[$where] = 0
            }
        }
        foreach ($slot in $dll.GetType('StardewCompanion.RidgeShrine').GetField('Ring', 'NonPublic,Static').GetValue($null)) {
            $layers.Buildings[$width*$slot.Row+$slot.Column] = 1
        }
    }
    $door = -1
    if ($Hotel) {
        $action = $source.SelectNodes('/map/objectgroup[@name="Buildings"]/object[@x="112" and @y="304"]/properties/property[@name="Action"]')
        Assert-Story ($action.Count -eq 1 -and $action[0].value -ceq 'Door') 'unowned door at 7,19'
        $door = 19*$width + 7
    }
    $queue = [Collections.Generic.Queue[int]]::new()
    $seen = [int[]]::new($width*$height)
    $start = $width*$y + $x
    Assert-Story ($layers.Back[$start] -and !$layers.Buildings[$start]) 'Ridgeside entry floor'
    $queue.Enqueue($start)
    $seen[$start] = 1
    $directions = 1,-1,$width,(-$width)
    while ($queue.Count) {
        $index = $queue.Dequeue()
        foreach ($diff in $directions) {
            $n = $index + $diff
            if ($n -lt 0 -or $n -ge $seen.Length -or $seen[$n] -or
                [Math]::Abs($index%$width - $n%$width) -gt 1 -or !$layers.Back[$n] -or
                ($layers.Buildings[$n] -and $n -ne $door)) { continue }
            $seen[$n] = 1 + $seen[$index]
            $queue.Enqueue($n)
        }
    }
    return ,$seen
}

function Assert-RidgeVisitMaps([string]$root, [string]$maps, $warps) {
    $file = Join-Path $root 'Data/DynamicChanges/MapChanges.json'
    $edits = Read-CompanionPackJson ([IO.File]::ReadAllText($file)) 'MapChanges.json'
    $list = @{}
    foreach ($edit in $edits['Changes']) {
        if ([string]$edit['Action'] -cne 'EditMap') { continue }
        $list[[string]$edit['LogName']] = $edit
    }
    $message = $list['RSV: Undreya initial message']
    $window = $message['MapTiles'][0]
    Assert-Story ([int]$window['Position']['X'] -eq 57 -and [int]$window['Position']['Y'] -eq 42 -and
        [string]$window['SetProperties']['Action'] -clike 'MessageOnce 75160181 *' -and
        [string]$message['When']['HasSeenEvent: hostPlayer |contains=75160384'] -eq 'true' -and
        [string]$message['When']['Weather'] -ceq 'Sun, Wind') 'host window interaction'
    $house = $list['RSV: Undreya temp house unlock']
    $green = $list['RSV: Unlock community greenhouse']
    $hotel = $list['RSV: Hotel expansion']
    Assert-Story ([string]$house['When']['Time'] -ceq '{{Range: 2300, 2550}}' -and
        [string]$house['When']['HasSeenEvent: hostPlayer |contains=75160181'] -eq 'true' -and
        [string]$house['When']['HasSeenEvent: hostPlayer |contains=75160182, 75160385'] -eq 'false' -and
        [string]$green['When']['HasFlag: hostPlayer |contains=GH1letter'] -eq 'true' -and
        [string]$hotel['When']['HasFlag: hostPlayer |contains=RSV.UnlockHotelExpansion'] -eq 'true') 'three host door patches'
    foreach ($entry in @(
        @($house,'RSVTheHike',60,42,'Warp 6 10 Custom_Ridgeside_RSVAbandonedHouse','RSVAbandonedHouse 6 12 Custom_Ridgeside_RSVTheHike 60 43'),
        @($green,'RidgesideVillage',96,73,'Warp 24 31 Custom_Ridgeside_RSVGreenhouse1','RSVGreenhouse1 24 33 Custom_Ridgeside_RidgesideVillage 96 74'),
        @($hotel,'LogCabinHotelLobby',33,3,'Warp 14 30 Custom_Ridgeside_LogCabinEventHall','LogCabinEventHall 14 32 Custom_Ridgeside_LogCabinHotelLobby 33 4')
    )) {
        $patch,$parent,$x,$y,$action,$exit = $entry
        $asset = [string]$patch['FromFile']
        Assert-Story ($asset -cmatch '^Assets/Maps/EventMaps/(UndreyaUnlock|UnlockGH1|LogCabinHotelLobbyExpanded)\.tmx$' -and
            [string]$patch['Target'] -ceq "Maps/Custom_Ridgeside_$parent" -and
            $warps.Contains("Maps/Custom_Ridgeside_$exit")) "verified visit patch and return $parent"
        $px = ($x - [int]$patch['ToArea']['X'])*16
        $py = ($y - [int]$patch['ToArea']['Y'])*16
        [xml]$map = [IO.File]::ReadAllText((Join-Path $root $asset))
        $door = $map.SelectNodes("/map/objectgroup[@name='Buildings']/object[@x='$px' and @y='$py']/properties/property[@name='Action']")
        Assert-Story ($door.Count -eq 1 -and $door[0].value -ceq $action) "verified live door coordinates $parent"
    }
    $walk = Measure-RidgeWalk (Join-Path $maps 'EventMaps/LogCabinHotelLobbyExpanded.tmx') 46 18 7 16
    Assert-Story ($walk[4*46+33] -gt 0 -and $warps.Contains('Maps/Custom_Ridgeside_LogCabinHotelLobby 7 18 Custom_Ridgeside_RidgesideVillage 114 22')) 'hotel lobby crossing'
}

function Assert-RidgeWalks([string]$root) {
    Assert-Story ($ridgeErrands.Count -eq 4) 'Ridgeside search and location definitions'
    $edits = Get-Content -LiteralPath (Join-Path $root 'Data/MapData/MapWarps.json') -Raw | ConvertFrom-Json -AsHashtable
    $warps = New-StringSet
    foreach ($change in $edits['Changes']) {
        if ($change['When'] -or [string]$change['Action'] -cne 'EditMap') { continue }
        foreach ($warp in $change['AddWarps']) { [void]$warps.Add("$($change['Target']) $warp") }
    }
    $maps = Join-Path $root 'Assets/Maps'
    Assert-RidgeVisitMaps $root $maps $warps
    $crossing=$dll.GetType('StardewCompanion.RidgeCalendar').GetMethod('Connected',[Reflection.BindingFlags]'Static,NonPublic')
    $canWarp=[Func[string,int,int,string,int,int,bool]]{
        param($from,$x,$y,$to,$tx,$ty)
        return $warps.Contains("Maps/$from $x $y $to $tx $ty")
    }
    foreach ($site in 'Custom_Ridgeside_RidgesideVillage','Custom_Ridgeside_RSVTheHike') {
        Assert-Story ($crossing.Invoke($null,[object[]]@($site,$canWarp))) "cable car and cliff crossings for $site"
    }
    [xml]$villageMap=[IO.File]::ReadAllText((Join-Path $maps 'OutdoorMaps/Custom_Ridgeside_RidgesideVillage.tmx'))
    foreach ($person in 'Bert','Ezekiel','Faye','Sean') {
        $path=$dll.GetType('StardewCompanion.RidgeLanding').GetField($person,'NonPublic,Static').GetValue($null)
        if ($person -eq 'Sean') {
            foreach ($dx in -1..1) {
                Assert-Story ($warps.Contains("Maps/BusStop $($path.ExitX+$dx) -1 Custom_Ridgeside_RSVCableCar 20 28") -and
                    $warps.Contains("Maps/Custom_Ridgeside_RSVCableCar $($path.X+$dx) 30 BusStop 38 1")) "cable station crossing $dx"
            }
            continue
        }
        $px=$path.X*16
        $py=($path.Y-1)*16
        $actions=$villageMap.SelectNodes("/map/objectgroup[@name='Buildings']/object[@x='$px' and @y='$py']/properties/property[@name='Action']")
        Assert-Story ($actions.Count -eq 1 -and $actions[0].GetAttribute('value') -ceq $path.Door -and
            $warps.Contains("Maps/$($path.Via) $($path.ExitX) $($path.ExitY) Custom_Ridgeside_RidgesideVillage $($path.X) $($path.Y)")) "house arrival for $person"
    }
    [xml]$ridge = [IO.File]::ReadAllText((Join-Path $maps 'OutdoorMaps/Custom_Ridgeside_Ridge.tmx'))
    $door = $ridge.SelectNodes('/map/objectgroup[@name="Buildings"]/object[@x="1424" and @y="304"]/properties/property[@name="Action"]')
    Assert-Story ($door.Count -eq 1 -and $door[0].value -ceq 'LockedDoorWarp 8 12 Custom_Ridgeside_RSVNinjaHouse 800 2000' -and
        $warps.Contains('Maps/Custom_Ridgeside_RSVNinjaHouse 8 14 Custom_Ridgeside_Ridge 89 20') -and
        $warps.Contains('Maps/Custom_Ridgeside_Ridge 32 -1 Custom_Ridgeside_RidgeForest 80 143') -and
        $warps.Contains('Maps/Custom_Ridgeside_RidgeForest 80 146 Custom_Ridgeside_Ridge 32 1')) 'forest and house entrances and exits'
    $file = Join-Path $maps 'IndoorMaps/Custom_Ridgeside_RSVNinjaHouse.tmx'
    [xml]$house = [IO.File]::ReadAllText($file)
    $box = $house.SelectNodes('/map/objectgroup[@name="Buildings"]/object[@x="208" and @y="64"]/properties/property[@name="Action"]')
    $path = Measure-RidgeWalk $file 17 14 8 12
    Assert-Story ($box.Count -eq 1 -and $box[0].value -ceq 'DropBox RSVNinja' -and
        ($path[5*17+13] -or $path[4*17+12] -or $path[3*17+13])) 'forest order box and walk'
    Assert-LolaMaps $maps $warps $baseObjects $cm
    Assert-LabMaps $maps $warps
    Assert-Story ($warps.Contains("Maps/Custom_Ridgeside_Ridge -1 22 Custom_Ridgeside_RidgeFalls 78 33") -and
        $warps.Contains("Maps/Custom_Ridgeside_RidgeFalls 80 33 Custom_Ridgeside_Ridge 1 22")) 'shrine bridge pair'
    [xml]$bridge = [IO.File]::ReadAllText((Join-Path $maps 'EventMaps/RidgeOpenBridge.tmx'))
    $back = [long[]](($bridge.map.layer | Where-Object name -CEQ 'Back').data.'#text'.Trim().Split(','))
    $walls = [long[]](($bridge.map.layer | Where-Object name -CEQ 'Buildings').data.'#text'.Trim().Split(','))
    $town = ($bridge.map.tileset | Where-Object name -CEQ 'spring_town').firstgid
    Assert-Story ($back[4] - $town -eq 909 -and $back[5] - $town -eq 1008 -and !$walls[4] -and !$walls[5]) 'open bridge center'
    $crossing = Measure-RidgeWalk (Join-Path $maps 'OutdoorMaps/Custom_Ridgeside_RidgeFalls.tmx') 80 61 78 33 -Shrine
    Assert-Story ($crossing[43*80+15] -gt 0) 'walk to the shrine from the east bridge'
    Assert-Story ($crossing[44*80+15] -gt 0) 'walk through the center of the ring to the portal'
    foreach ($site in $dll.GetType('StardewCompanion.RidgeShrine').GetField('Ring', 'NonPublic,Static').GetValue($null)) {
        $at = $site.Row*80+$site.Column
        Assert-Story ($crossing[$at-1] -or $crossing[$at+1] -or $crossing[$at-80] -or $crossing[$at+80]) "walk to pedestal $($site.Flag)"
    }
    $forest = 'Custom_Ridgeside_RidgeForest'
    $floor = 'Custom_Ridgeside_LogCabinHotel2ndFloor'
    $lobby = 'Custom_Ridgeside_LogCabinHotelLobby'
    Assert-Story ($warps.Contains("Maps/$lobby 20 0 $floor 21 27") -and
        $warps.Contains("Maps/$floor 21 28 $lobby 20 1")) 'hotel stair pair'
    $room = Measure-RidgeWalk (Join-Path $maps "IndoorMaps/$floor.tmx") 75 28 21 27 -Hotel
    Assert-Story ($room[22*75+1] -eq 38) '37 steps from stairs to search spot'
    Assert-Story ($warps.Contains("Maps/Custom_Ridgeside_Ridge 32 -1 $forest 80 143") -and
        $warps.Contains("Maps/$forest 80 146 Custom_Ridgeside_Ridge 32 1")) 'forest south gate'
    $dist = Measure-RidgeWalk (Join-Path $maps "OutdoorMaps/$forest.tmx") 170 150 80 143
    foreach ($target in @(@(1,41,83,199),@(2,136,54,175),@(3,38,26,277))) {
        $n,$x,$y,$steps = $target
        $falls = "Custom_Ridgeside_MysticFalls$n"
        Assert-Story ($warps.Contains("Maps/$forest $x $y $falls 15 19") -and
            $warps.Contains("Maps/$falls 15 20 $forest $x $($y+1)")) "forest opening and return $n"
        Assert-Story ($dist[170*$y+$x] -eq $steps+1 -and $dist[170*($y+1)+$x] -eq $steps) "forest walk $n"
        $inside = Measure-RidgeWalk (Join-Path $maps "QuestMaps/$falls.tmx") 29 20 15 19
        Assert-Story ($inside[19*29+15] -eq 1) "return point $n"
    }
    Write-Output 'Ridgeside verified 4 journal destinations, approaches, return warps and static search paths.'
}
