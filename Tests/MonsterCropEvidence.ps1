function Assert-MonsterCrops($job, [string]$root) {
    $prefix='FlashShifter.StardewValleyExpandedCP_'
    $file='code/Items/Crops.json'
    $crop=Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
    $plants=$crop['Changes'][0]['Entries']
    $file='code/Items/Objects.json'
    $objects=Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
    $tags='item_monster_mushroom','item_slime_berry','item_monster_fruit','item_void_root'
    $names='Monster Mushroom','Slime Berry','Monster Fruit','Void Root'
    $seeds='Fungus Seed','Slime Seed','Stalk Seed','Void Seed'
    $lengths=13,13,25,8
    $seasons='Fall','Spring','Summer','Winter'
    Assert-Story ([string]$job['Requester'] -ceq 'Lance' -and [string]$job['OrderType'] -ceq 'StardewValleyExpanded' -and
        [string]$job['RequiredTags'] -ceq 'event_65360182' -and [string]$job['Duration'] -ceq 'Month' -and
        [string]$job['Rewards'][0]['Data']['MailReceived'] -ceq 'lanceMonsterCrops' -and
        [string]$job['Rewards'][0]['Data']['NoLetter'] -eq 'true' -and $job['Objectives'].Count -eq 4) 'Lance order and mail'
    for ($i=0;$i -lt 4;$i++) {
        $line=$job['Objectives'][$i]
        $seed=$prefix+$seeds[$i].Replace(' ','_')
        $item=$prefix+$names[$i].Replace(' ','_')
        $p=$plants[$seed]
        $days=0
        foreach ($phase in $p['DaysInPhase']) { $days+=[int]$phase }
        Assert-Story ([string]$line['Type'] -ceq 'Deliver' -and [string]$line['RequiredCount'] -ceq '1' -and
            [string]$line['Data']['AcceptedContextTags'] -ceq $tags[$i] -and [string]$line['Data']['TargetName'] -ceq 'Lance' -and
            $p['Seasons'].Count -eq 1 -and [string]$p['Seasons'][0] -ceq $seasons[$i] -and
            [string]$p['IsRaised'] -eq 'false' -and $null -eq $p['PlantableLocationRules'] -and
            [string]$p['NeedsWatering'] -ne 'false' -and
            $days -eq $lengths[$i] -and [string]$p['HarvestMethod'] -ceq 'Grab' -and
            [string]$p['HarvestItemId'] -ceq $item) "Lance delivery and crop $i"
        $source=@($objects['Changes'] | Where-Object { $null -ne $_['Entries'] -and $null -ne $_['Entries'][$seed] })
        $target=@($objects['Changes'] | Where-Object { $null -ne $_['Entries'] -and $null -ne $_['Entries'][$item] })
        Assert-Story ($source.Count -eq 1 -and $target.Count -eq 1 -and
            [string]$source[0]['Entries'][$seed]['Name'] -ceq $seeds[$i] -and
            [string]$source[0]['Entries'][$seed]['Type'] -ceq 'Seeds' -and
            [string]$source[0]['Entries'][$seed]['Category'] -ceq '-74' -and
            [string]$target[0]['Entries'][$item]['Name'] -ceq $names[$i]) "Lance seed and item $i"
    }
}
