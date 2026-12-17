function Assert-TrioPath($mod,[string]$label,[int]$width,[int]$height,[int]$sx,[int]$sy,
    [int]$tx,[int]$ty,[int]$length,[Func[int,int,bool]]$clear) {
    # Use the file-built planner on the same dry floor as the independently checked walk.
    $pathType=$mod.GetType('StardewCompanion.FieldPath')
    $cell=$mod.GetType('StardewCompanion.FieldPath+Cell').GetConstructors()[0]
    $from=$cell.Invoke([object[]]@($sx,$sy))
    $to=$cell.Invoke([object[]]@($tx,$ty))
    $planner=$pathType.GetConstructors()[0].Invoke([object[]]@())
    $find=$pathType.GetMethod('Find',[Reflection.BindingFlags]'NonPublic,Instance')
    $result=$pathType.GetProperty('Path',[Reflection.BindingFlags]'NonPublic,Instance')
    foreach ($near in $false,$true) {
        $work=$find.Invoke($planner,[object[]]@($width,$height,$from,$to,$near,$clear))
        $frames=0
        foreach ($part in $work) { $frames++ }
        $route=$result.GetValue($planner)
        Assert-Story ($route.Length -eq $length+1-[int]$near -and $route[0].Equals($from) -and
            [Math]::Abs($route[-1].X-$tx)+[Math]::Abs($route[-1].Y-$ty) -eq [int]$near) "hunt approach $label ($near, $($route.Length) tiles)"
        for ($i=1;$i -lt $route.Length;$i++) {
            $a=$route[$i-1]
            $b=$route[$i]
            Assert-Story ($clear.Invoke($b.X,$b.Y) -and [Math]::Abs($a.X-$b.X)+[Math]::Abs($a.Y-$b.Y) -eq 1) "hunt step $i $label"
        }
        Write-Output "Hunt walk $label $($route.Length-1) tiles, $frames yields."
    }
}

function Assert-TrioEvidence([string]$root) {
    $file='code/NPCs/MarlonFay.json'
    $doc=Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
    $orders=@($doc['Changes'] | Where-Object { [string]$_['Target'] -ieq 'Data/SpecialOrders' -and $_['Entries']['LegendaryTrio'] })
    $job=$orders[0]['Entries']['LegendaryTrio']
    Assert-Story ($orders.Count -eq 1 -and [string]$job['Requester'] -ceq 'MarlonFay' -and
        [string]$job['OrderType'] -ceq 'StardewValleyExpanded' -and [string]$job['Duration'] -ceq 'Month' -and
        [string]$job['RequiredTags'] -ceq 'event_1337930, !event_1337931' -and
        [string]$job['Rewards'][0]['Data']['MailReceived'] -ceq 'LegendaryTrioSlayed' -and
        $job['Objectives'].Count -eq 3) 'Legendary Trio order and completion'
    $file='code/Items/Objects.json'
    $objects=Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
    $names='Mega Purple Mushroom','Gold Slime Egg','Magic Lamp'
    for ($i=0;$i -lt 3;$i++) {
        $line=$job['Objectives'][$i]
        $item='FlashShifter.StardewValleyExpandedCP_'+$names[$i].Replace(' ','_')
        $source=@($objects['Changes'] | Where-Object { $null -ne $_['Entries'] -and $null -ne $_['Entries'][$item] })
        Assert-Story ([string]$line['Type'] -ceq 'Deliver' -and [string]$line['RequiredCount'] -ceq '1' -and
            [string]$line['Data']['AcceptedContextTags'] -ceq ('item_'+$names[$i].Replace(' ','_').ToLowerInvariant()) -and
            [string]$line['Data']['TargetName'] -ceq 'MarlonFay' -and $source.Count -eq 1 -and
            [string]$source[0]['Entries'][$item]['Name'] -ceq $names[$i]) "Marlon delivery $i"
    }
    [xml]$map=[IO.File]::ReadAllText((Join-Path $root 'assets/Maps/NewLocations/AdventurerSummit.tmx'))
    $node=$map.SelectSingleNode("/map/objectgroup[@name='Buildings']/object[@x='512' and @y='336']/properties/property[@name='Action']")
    Assert-Story ($node.value -ceq 'LockedDoorWarp 6 19 AdventureGuild 1200 2600') 'summit to Guild door'
    $guild=[xTile.Format.FormatManager]::Instance.LoadMap((Join-Path $root 'assets/Maps/Locations/AdventureGuild.tbin'))
    $walls=$guild.GetLayer('Buildings')
    $floor=$guild.GetLayer('Back')
    Assert-Story ([string]$walls.Tiles[4,12].Properties['Action'] -ceq 'AdventureShop') 'Guild counter'
    foreach ($p in '6,19','6,18','6,17','6,16','6,15','6,14','6,13','5,13','4,13','3,13','2,13','1,13','1,12','1,11','2,11','3,11') {
        $x,$y=[int[]]$p.Split(',')
        Assert-Story ($floor.Tiles[$x,$y] -and !$walls.Tiles[$x,$y]) "west end of Guild counter $p"
    }
    $file='assets/CharacterFiles/Schedules/Marlon/Schedule.json'
    $schedule=Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
    $stops=@([regex]::Matches($schedule.ToString(),'\b(?:Town|Mine|Railroad|AdventureGuild|Custom_AdventurerSummit) \d+ \d+\b').Value | Sort-Object -Unique)
    $expected='AdventureGuild 4 11','Custom_AdventurerSummit 20 16','Custom_AdventurerSummit 27 18',
        'Custom_AdventurerSummit 27 19','Custom_AdventurerSummit 33 22','Custom_AdventurerSummit 38 19',
        'Custom_AdventurerSummit 41 28','Custom_AdventurerSummit 51 30','Custom_AdventurerSummit 62 5',
        'Mine 23 7','Railroad 14 19','Railroad 14 20','Town 35 99'
    Assert-Story (!(Compare-Object $expected $stops -CaseSensitive)) 'Marlon schedule stops'
}
