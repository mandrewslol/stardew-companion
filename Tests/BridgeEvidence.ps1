# Expanded 1.15.11. Check static map definitions, never invoke a warp or
# tile action. Live map checks must still account for later patches.
function Assert-Bridge([string]$root, [string]$gamePath) {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $gamePath 'xTile.dll'))
    $maps = Join-Path $root 'assets/Maps'
    $content = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root 'content.json'))) 'bridge includes'
    $files = 'code/Locations/MapPatches.json','code/Locations/Edits.json','code/NPCs/Victor.json','code/NPCs/Morris.json'
    $included = @{}
    $registered = New-StringSet
    foreach ($row in $content['CustomLocations']) {
        if ([string]$row['Name'] -cne 'Custom_JenkinsHouse') { continue }
        Assert-Story ($registered.Add('house') -and $null -eq $row['When'] -and
            [string]$row['FromMapFile'] -ieq 'Assets/Maps/NewLocations/JenkinsHouse.tbin') 'Jenkins map registration'
    }
    foreach ($row in $content['Changes']) {
        if ([string]$row['Action'] -ieq 'Load' -and [string]$row['Target'] -ieq 'Maps/Custom_ShearwaterBridge') {
            Assert-Story ($registered.Add('bridge') -and $null -eq $row['When'] -and $null -eq $row['Enabled'] -and
                [string]$row['FromFile'] -ieq 'Assets/Maps/NewLocations/ShearwaterBridge.tbin') 'bridge map registration'
        }
        if ([string]$row['Action'] -ine 'Include') { continue }
        foreach ($path in ([string]$row['FromFile']).Split(',')) {
            if ($path.Trim() -notin $files) { continue }
            Assert-Story ($null -eq $row['When'] -and $null -eq $row['Enabled']) "bridge include $path"
            $included[$path.Trim()] = $true
        }
    }
    Assert-Story ($included.Count -eq $files.Count -and $registered.Count -eq 2) 'bridge maps and definitions included'

    foreach ($layout in 'Town','Town_Joja') {
        [xml]$town = [IO.File]::ReadAllText((Join-Path $maps "Locations/$layout.tmx"))
        # Read-MazeFloor checks Back, Buildings and water on the TMX layers.
        # Check tile overrides separately, since the construction patch can
        # close the edge without moving the warp.
        $walk = Read-MazeFloor $town 130 116
        foreach ($x in 118,119) {
            $pixelX = $x * 16
            $flag = $town.SelectNodes("/map/objectgroup[@name='Back']/object[@x='$pixelX' and @y='1152']/properties/property[@name='TemporaryBarrier']")
            Assert-Story ($walk[($x + 72 * 130)] -and $flag.Count -eq 0) "$layout dry open approach at $x,72"
        }
        $door = $town.SelectNodes('/map/objectgroup[@name="Buildings"]/object[@x="944" and @y="816"]/properties/property[@name="Action"]')
        Assert-Story ($door.Count -eq 1 -and $door[0].value -ceq 'LockedDoorWarp 20 41 Custom_JenkinsHouse 900 2200') "$layout Jenkins entrance"
        $warp = $town.SelectSingleNode('/map/properties/property[@name="Warp"]').value
        Assert-Story ([regex]::Matches($warp, '\bCustom_ShearwaterBridge\b').Count -eq 5) "$layout bridge warp count"
        foreach ($y in 72..76) {
            $pixels = $y * 16
            $barrier = $town.SelectNodes("/map/objectgroup[@name='Back']/object[@x='1904' and @y='$pixels']/properties/property[@name='TemporaryBarrier']")
            Assert-Story ($barrier.Count -eq 0 -and " $warp ".Contains(" 119 $y Custom_ShearwaterBridge 0 20 ")) "$layout east exit at 119,$y"
        }
    }
    [xml]$mountain = [IO.File]::ReadAllText((Join-Path $maps 'Locations/Mountain.tmx'))
    $south = $mountain.SelectSingleNode('/map/properties/property[@name="Warp"]').value
    Assert-Story ([regex]::Matches($south, '\bTown\b').Count -eq 5 -and
        $mountain.OuterXml -notmatch 'Custom_ShearwaterBridge') 'no direct bridge exit on the Mountain map'
    foreach ($exit in '14 41 Town 81 0','15 41 Town 81 0','16 41 Town 81 0','85 41 Town 98 1','57 41 Town 90 1') {
        Assert-Story (" $south ".Contains(" $exit ")) "Mountain path through Town $exit"
    }

    $reader = [xTile.Format.FormatManager]::Instance
    $bridge = $reader.LoadMap((Join-Path $maps 'NewLocations/ShearwaterBridge.tbin'))
    $house = $reader.LoadMap((Join-Path $maps 'NewLocations/JenkinsHouse.tbin'))
    Assert-Story ([string]$bridge.Properties['Warp'] -ceq '-1 19 Town 117 72 -1 20 Town 117 72 -1 21 Town 117 72 -1 22 Town 117 72' -and
        $null -ne $bridge.GetLayer('Back').Tiles[0,20]) 'bridge arrival and return to east Town'
    Assert-Story ([string]$house.Properties['Warp'] -ceq '32 31 Custom_OliviaCellar 12 5 33 31 Custom_OliviaCellar 13 5 20 43 Town 59 52') 'Jenkins return to Town'

    # Victor's cones overlay a valid Warp property. The obstruction is a
    # Back tile flag at local column 1, corresponding to Town column 119.
    $cones = $reader.LoadMap((Join-Path $maps 'MapPatches/Town-ConeBarricade.tbin'))
    $back = $cones.GetLayer('Back')
    foreach ($y in 0..6) {
        Assert-Story ([string]$back.Tiles[1,$y].Properties['TemporaryBarrier'] -ceq 'T') "east Town cone barrier row $y"
    }
    # These are conditional TouchActions. They cannot establish a direct
    # Mountain connection or an always-open alternative to the Town gate.
    $north = $reader.LoadMap((Join-Path $maps 'MapPatches/ShearwaterBridgeMorrisHouse.tbin')).GetLayer('Back')
    $property = $reader.LoadMap((Join-Path $maps 'NewLocations/MorrisProperty.tbin')).GetLayer('Back')
    foreach ($x in 0..5) {
        Assert-Story ([string]$north.Tiles[$x,0].Properties['TouchAction'] -ceq 'Warp Custom_MorrisProperty 45 38') "Morris link column $x"
    }
    $returns = 0
    foreach ($x in 44..48) {
        foreach ($y in 39..40) {
            $tile = $property.Tiles[$x,$y]
            if ($null -ne $tile -and [string]$tile.Properties['TouchAction'] -ceq 'Warp Custom_ShearwaterBridge 15 3') { $returns++ }
        }
    }
    Assert-Story ($returns -eq 5) 'Morris return tiles lie inside the construction patch'
    $east = $reader.LoadMap((Join-Path $maps 'MapPatches/ShearwaterBridge_Warps.tbin')).GetLayer('Back')
    foreach ($y in 0..12) {
        Assert-Story ([string]$east.Tiles[0,$y].Properties['TouchAction'] -ceq 'LoadMap Custom_GrampletonFields 2 111') "conditional east exit row $y"
    }
    $construction = @{ 'HasSeenEvent |contains=2000008' = 'true'; 'HasSeenEvent |contains=2000009' = 'false'
        'Spouse |contains=Victor' = 'true' }
    $noScarpe = @{ 'HasMod |contains=LemurKat.EastScarpe.CP' = 'false' }
    $fields = @{ 'HasMod |contains=flashshifter.GrampletonFields' = 'true' }
    $renovated = @{ HasSeenEvent = '2000009' }
    $changes = @{
        'Town-ConeBarricade.tbin' = @('Town','118,70,2,7',($construction + $noScarpe))
        'Garden-ConeBarricade.tbin' = @('Custom_Garden','36,25,3,2',($construction + $noScarpe))
        'GrampletonFields-ConeBarricade.tbin' = @('Custom_GrampletonFields','0,110,2,4',($construction + $noScarpe + $fields))
        'MorrisProperty-ConeBarricade.tbin' = @('Custom_MorrisProperty','44,39,5,2',$construction)
        'ShearwaterBridgeRenovated.tbin' = @('Custom_ShearwaterBridge','14,17,33,12',$renovated)
        'ShearwaterBridgeMorrisHouse.tbin' = @('Custom_ShearwaterBridge','11,0,6,9',@{ 'HasSeenEvent: anyPlayer| contains=6663408' = 'true' })
        'ShearwaterBridge_Warps.tbin' = @('Custom_ShearwaterBridge','59,14,1,13',($fields + $noScarpe))
        'ShearwaterBridge_EastScarpe_Warps.tbin' = @('Custom_ShearwaterBridge','59,14,1,13',($fields + @{ 'HasMod |contains=LemurKat.EastScarpe.CP' = 'true' }))
        'Beach_Shortcut1.tbin' = @('Town','101,105,3,11',@{ HasFlag = 'communityUpgradeShortcuts' })
    }
    $matched = New-StringSet
    foreach ($file in $files) {
        $doc = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
        foreach ($patch in $doc['Changes']) {
            $source = [string]$patch['FromFile']
            $target = [string]$patch['Target']
            $when = $patch['When']
            $name = [IO.Path]::GetFileName($source)
            if ([string]$patch['Action'] -ieq 'Load' -and $target -in 'Maps/Town','Maps/Mountain') {
                Assert-Story ($matched.Add($name) -and $null -eq $patch['Enabled'] -and
                    $source -ieq "Assets/Maps/Locations/$name") "bridge approach map $name"
                if ($target -ieq 'Maps/Mountain') {
                    Assert-Story ($name -ceq 'Mountain.tmx' -and $null -eq $when) 'Mountain layout'
                } else {
                    Assert-Story ($name -cin 'Town.tmx','Town_Joja.tmx' -and @($when.Properties()).Count -eq 1 -and
                        [string]$when['HasSeenEvent: hostPlayer|contains=5553210'] -eq [string]($name -ceq 'Town_Joja.tmx')) "host Town layout $name"
                }
            }
            if ([string]$patch['Action'] -ine 'EditMap') { continue }
            Assert-Story ($name -ine 'Garden_ShearwaterBridge.tbin') 'no active old garden bridge patch'
            if (!$changes.ContainsKey($name)) { continue }
            $map, $rectangle, $gates = $changes[$name]
            $area = $patch['ToArea']
            $actual = [int]$area['X'], [int]$area['Y'], [int]$area['Width'], [int]$area['Height']
            $update = if ($name -ieq 'ShearwaterBridgeMorrisHouse.tbin') { 'OnLocationChange' } else { '' }
            Assert-Story ($matched.Add($name) -and $target -ieq "Maps/$map" -and
                $source -ieq "Assets/Maps/MapPatches/$name" -and ($actual -join ',') -ceq $rectangle -and
                $null -eq $patch['FromArea'] -and $null -eq $patch['Enabled'] -and [string]$patch['Update'] -ceq $update -and
                @($when.Properties()).Count -eq $gates.Count) "bridge map edit $name"
            foreach ($key in $gates.Keys) {
                Assert-Story ([string]$when[$key] -eq $gates[$key]) "bridge gate $name $key"
            }
        }
    }
    Assert-Story ($matched.Count -eq $changes.Count + 3) 'both Town layouts, Mountain and relevant bridge edits'
    Write-Output 'SVE bridge verified both Town layouts, Mountain approaches, Jenkins doors, return warps and conditional barriers.'
}
