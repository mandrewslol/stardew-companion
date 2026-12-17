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
