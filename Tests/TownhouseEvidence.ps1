function Assert-Townhouse([string]$root,$mod) {
    $file='code/NPCs/Morris.json'
    $doc=Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
    $changes=$doc['Changes']
    $row=@($changes | Where-Object { [string]$_['Target'] -ieq 'Data/SpecialOrders' -and $null -ne $_['Entries']['MorrisTod2'] })
    Assert-Story ($row.Count -eq 1 -and [string]$row[0]['Action'] -ieq 'EditData' -and
        [string]$row[0]['Update'] -ceq 'OnLocationChange' -and $null -eq $row[0]['When'] -and
        $null -eq $row[0]['Enabled'] -and $null -eq $row[0]['Priority'] -and
        $null -eq $row[0]['TargetField']) 'one unconditional townhouse order'
    $job=$row[0]['Entries']['MorrisTod2']
    $part=$job['Objectives'][0]
    Assert-Story ([string]$job['Requester'] -ceq 'MorrisTod' -and [string]$job['OrderType'] -ceq 'StardewValleyExpanded' -and
        [string]$job['RequiredTags'] -ceq 'event_6663406' -and [string]$job['Repeatable'] -ieq 'false' -and
        [string]$job['Duration'] -ceq 'Month' -and ![string]$job['Condition'] -and ![string]$job['SpecialRule'] -and
        ![string]$job['RandomizedElements'] -and ![string]$job['MailToRemoveOnEnd'] -and
        $job['Objectives'].Count -eq 1 -and [string]$part['Type'] -ceq 'Deliver' -and [int]$part['RequiredCount'] -eq 60 -and
        [string]$part['FailOnCompletion'] -in '','false' -and @($part['Data'].Properties()).Count -eq 2 -and
        [string]$part['Data']['TargetName'] -ceq 'MorrisTod' -and [string]$part['Data']['AcceptedContextTags'] -ceq 'item_iron_bar') 'townhouse order terms'
    $rewards=$job['Rewards']
    Assert-Story ($rewards.Count -eq 2 -and [string]$rewards[0]['Type'] -ceq 'Money' -and
        [int]$rewards[0]['Data']['Amount'] -eq 60000 -and [string]$rewards[1]['Type'] -ceq 'Mail' -and
        @($rewards[1]['Data'].Properties()).Count -eq 2 -and [string]$rewards[1]['Data']['MailReceived'] -ceq 'morrisTownhouse' -and
        [string]$rewards[1]['Data']['NoLetter'] -ieq 'true') 'townhouse silent reward'
    # StoryAudit checks the start and end against the installed hook table.
    # The eligibility tag alone does not establish an accepted order.
    Assert-Story ((Read-Rule OrderTags MorrisTod2) -ceq 'event_6663406' -and
        (Read-Rule OrderStart MorrisTod2) -ceq '6663407' -and (Read-Rule OrderEnd MorrisTod2) -ceq '6663408') 'townhouse order hook IDs'
    $rules=$mod.GetType('StardewCompanion.Townhouse')
    $visits=@{
        '6663406'=@('6663406/H/f MorrisTod 1250/t 600 1100','ccMovieTheaterJoja','skippable,end')
        '6663407'=@('6663407/e 6663406','','skippable,doAction 21 24,end dialogue MorrisTod "{{i18n:Morris.Townhouse2.07}}"')
        '6663408'=@('6663408/','morrisTownhouse','skippable,end')
    }
    foreach ($id in '6663406','6663407','6663408','6663409') {
        $source=@($changes | Where-Object { [string]$_['Target'] -like 'data/events/*' -and
            @($_['Entries'].Properties() | Where-Object Name -clike "$id/*").Count -gt 0 })
        Assert-Story ($source.Count -eq 1) "townhouse entry $id"
        $map=$rules.GetMethod('Place',[Reflection.BindingFlags]'NonPublic,Static').Invoke($null,@($id))
        $key=($source[0]['Entries'].Properties() | Where-Object Name -clike "$id/*").Name
        Assert-Story ([string]$source[0]['Target'] -ieq "data/events/$map" -and
            $rules.GetMethod('Matches',[Reflection.BindingFlags]'NonPublic,Static').Invoke($null,@($map,$key))) "townhouse key $id"
        if (!$visits.ContainsKey($id)) { continue }
        $visit=$visits[$id]
        $patch=$source[0]
        $when=$patch['When']
        Assert-Story ($key -ceq $visit[0] -and [string]$patch['Action'] -ieq 'EditData' -and
            @($patch['Entries'].Properties()).Count -eq 1 -and $null -eq $patch['Enabled'] -and
            $null -eq $patch['Priority'] -and $null -eq $patch['Update'] -and $null -eq $patch['TargetField'] -and
            ((!$visit[1] -and $null -eq $when) -or ($visit[1] -and $null -ne $when -and
                @($when.Properties()).Count -eq 1 -and [string]$when['HasFlag'] -ceq $visit[1]))) "townhouse personal gate $id"
        $commands=([string]$patch['Entries'][$key]).Split('/')
        $stage='^(advancedMove|animate|emote|faceDirection|globalFade|jump|move|pause|playMusic|playSound|showFrame|speak|startJittering|stopJittering|stopMusic|viewport|warp)\b'
        Assert-Story ((($commands[3..($commands.Length-1)] -cnotmatch $stage) -join ',') -ceq $visit[2]) "townhouse local effects $id"
    }
    $path=@($changes | Where-Object { [string]$_['FromFile'] -like '*/Town_Morris_Townhouse.tmx' })
    $doors=@($changes | Where-Object { [string]$_['Target'] -ceq 'Maps/Town' -and
        $null -ne $_['TextOperations'] -and [string]$_['TextOperations'][0]['Target'][1] -ceq 'Warp' })
    Assert-Story ($path.Count -eq 1 -and [int]$path[0]['ToArea']['X'] -eq 106 -and [int]$path[0]['ToArea']['Y'] -eq 45 -and
        [string]$path[0]['When']['HasSeenEvent: anyPlayer |contains=5553210'] -ieq 'false' -and
        [string]$path[0]['When']['HasSeenEvent: anyPlayer |contains=6663408'] -ieq 'true' -and
        $doors.Count -eq 1 -and @($doors[0]['When'].Properties()).Count -eq 1 -and [string]$doors[0]['When']['HasSeenEvent: anyPlayer |contains=6663408'] -ieq 'true' -and
        [string]$doors[0]['TextOperations'][0]['Operation'] -ceq 'Append') 'townhouse map patches'
    $reader=[xTile.Format.FormatManager]::Instance
    $property=$reader.LoadMap((Join-Path $root 'assets/Maps/NewLocations/MorrisProperty.tbin'))
    $mart=$reader.LoadMap((Join-Path $root 'assets/Maps/Locations/JojaMart.tbin'))
    $warps=@{Town=[string]$doors[0]['TextOperations'][0]['Value'];Custom_MorrisProperty=[string]$property.Properties['Warp'];JojaMart=[string]$mart.Properties['Warp']}
    $warp=[Func[string,int,int,string,int,int,bool]]{
        param($from,$x,$y,$to,$u,$v)
        return " $($warps[$from]) ".Contains(" $x $y $to $u $v ")
    }
    [xml]$patch=[IO.File]::ReadAllText((Join-Path $root ([string]$path[0]['FromFile'])))
    $garden=Read-MazeFloor $patch 24 15
    foreach ($file in 'Town','Town_Joja') {
        [xml]$townMap=[IO.File]::ReadAllText((Join-Path $root "assets/Maps/Locations/$file.tmx"))
        $ground=Read-MazeFloor $townMap 130 116
        $tile=[Func[int,int,string]]{
            param($x,$y)
            return $townMap.SelectSingleNode("/map/objectgroup[@name='Buildings']/object[@x='$($x*16)' and @y='$($y*16)']/properties/property[@name='Action']").value
        }
        $clear=[Func[string,int,int,bool]]{
            param($where,$x,$y)
            if ($where -ceq 'Town') {
                if ($file -ceq 'Town' -and $x -ge 106) { return $garden[($x-106)+($y-45)*24] }
                return $ground[$x+130*$y]
            }
            return $null -ne $property.GetLayer('Back').Tiles[$x,$y] -and $null -eq $property.GetLayer('Buildings').Tiles[$x,$y]
        }
        Assert-Story ($rules.GetMethod('StoreClose',[Reflection.BindingFlags]'NonPublic,Static').Invoke($null,@($tile,$warp)) -eq 2200 -and
            $rules.GetMethod('Entrance',[Reflection.BindingFlags]'NonPublic,Static').Invoke($null,@($true,$true,$warp,$clear))) "$file store and property"
    }
    Write-Output 'Townhouse verified four entries, one delivery and two Town layouts.'
}
