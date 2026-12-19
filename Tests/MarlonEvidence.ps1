function Assert-QueryMethods($game) {
    $m=$game.MainModule
    $p=$m.GetType('StardewValley.Preconditions')
    Assert-MethodEvidence $p 'Gender' @('ldstr male','callvirt StardewValley.Farmer::get_IsMale')
    Assert-MethodEvidence ($m.GetType('StardewValley.Farmer')) 'get_IsMale' @('ldfld StardewValley.Farmer::netGender')
    Assert-MethodEvidence $p 'GameStateQuery' @('call StardewValley.GameStateQuery::CheckConditions')
    $r=$m.GetType('StardewValley.GameStateQuery/DefaultResolvers')
    Assert-MethodEvidence $r 'PLAYER_STAT' @('ldstr int minValue','ldstr int maxValue','call StardewValley.GameStateQuery/Helpers::WithPlayer')
    Assert-MethodEvidence ($m.GetType('StardewValley.GameStateQuery/Helpers')) 'WithPlayer' @('ldstr Any','call StardewValley.Game1::getAllFarmers')
    $stat=$m.GetType('StardewValley.GameStateQuery/DefaultResolvers/<>c__DisplayClass87_0')
    Assert-MethodEvidence $stat '<PLAYER_STAT>b__0' @('ldfld StardewValley.Farmer::stats','callvirt StardewValley.Stats::Get')
    $ops=($stat.Methods | Where-Object Name -ceq '<PLAYER_STAT>b__0').Body.Instructions -join ' '
    Assert-Story ($ops -match '::minValue.{0,90}blt.s .{0,300}::maxValue.{0,90}cgt .{0,60}ldc.i4.0 .{0,30}ceq') 'inclusive individual count'
    Assert-MethodEvidence ($m.GetType('StardewValley.Stats')) 'get_MonstersKilled' @('ldstr monstersKilled','call StardewValley.Stats::Get')
    Assert-MethodEvidence $r 'IS_PASSIVE_FESTIVAL_TODAY' @('call StardewValley.Utility::IsPassiveFestivalDay')
    Assert-MethodEvidence $r 'SEASON_DAY' @('ldsfld StardewValley.Game1::season','ldsfld StardewValley.Game1::dayOfMonth')
}

function Assert-MarlonEvidence($root,$dll) {
    # The two internal names share a translated label. Only the original
    # friendship record occurs in the five Farm letter prerequisites.
    $file='code/NPCs/MarlonFay.json'
    $doc=Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
    $characters=@{}
    foreach ($patch in $doc['Changes']) {
        if ([string]$patch['Target'] -ine 'Data/Characters' -or $null -eq $patch['Entries']) { continue }
        foreach ($name in 'Marlon','MarlonFay') {
            if ($null -eq $patch['Entries'][$name]) { continue }
            Assert-Story ($null -eq $patch['When'] -and !$characters.ContainsKey($name)) "unique character patch $name"
            $characters[$name]=$patch['Entries'][$name]
        }
    }
    Assert-Story ($characters.Count -eq 2 -and
        [string]$characters['Marlon']['DisplayName'] -ceq [string]$characters['MarlonFay']['DisplayName'] -and
        [string]$characters['Marlon']['SocialTab'] -ceq 'HiddenAlways' -and
        [string]$characters['Marlon']['CanSocialize'] -ieq 'false' -and
        [string]$characters['Marlon']['CanReceiveGifts'] -ieq 'false' -and
        [string]$characters['MarlonFay']['SocialTab'] -ceq 'UnknownUntilMet' -and
        [string]$characters['MarlonFay']['CanSocialize'] -ieq 'true') 'distinct original and Expanded Marlon records'
    $file='code/Other/Mail.json'
    $doc=Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
    $supplies=@('CherryBomb','CherryBombX','Bomb','MegaBomb','Potions')
    $matchesFound=New-StringSet
    foreach ($patch in $doc['Changes']) {
        if ([string]$patch['Target'] -ine 'Data/Events/Farm' -or $null -eq $patch['Entries']) { continue }
        for ($i=0;$i -lt $supplies.Count;$i++) {
            $key='{0}/f Marlon {1}/x MarlonLetter{2}' -f (1337001+$i),(500*($i+1)),$supplies[$i]
            if ($null -eq $patch['Entries'][$key]) { continue }
            Assert-Story ($null -eq $patch['When'] -and [string]$patch['Entries'][$key] -ceq 'null' -and
                $matchesFound.Add($key)) "Farm letter $key"
        }
    }
    Assert-Story ($matchesFound.Count -eq 5) 'five original Marlon friendship gates'
    $file='code/OtherEvents/SpecialOrder.json'
    $doc=Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
    $binding=[Reflection.BindingFlags]'Static,NonPublic'
    $gate=$dll.GetType('StardewCompanion.MarlonSupplies').GetField('Gate',$binding).GetRawConstantValue()
    $starts=@($doc['Changes'] | Where-Object { [string]$_['Target'] -ieq 'Data/Events/Town' -and
        $null -ne $_['Entries']['5555295/'+$gate] -and $null -eq $_['When'] })
    $ends=@($doc['Changes'] | Where-Object { [string]$_['Target'] -ieq 'Data/Events/Custom_AdventurerSummit' -and
        $null -ne $_['Entries']['5407921/t 600 1800'] -and [string]$_['When']['HasFlag'] -ceq 'CompletedCamillaTask' })
    Assert-Story ($starts.Count -eq 1 -and $ends.Count -eq 1) 'Marlon board start and follow-up'
    $orders=@($doc['Changes'] | Where-Object { [string]$_['Target'] -ieq 'Data/SpecialOrders' -and $null -ne $_['Entries']['MarlonFay'] })
    $job=$orders[0]['Entries']['MarlonFay']
    Assert-Story ($orders.Count -eq 1 -and [string]$job['Requester'] -ceq 'MarlonFay' -and [string]$job['OrderType'] -ceq '' -and
        [string]$job['RequiredTags'] -ceq '!event_5407921, event_5555295' -and [string]$job['Duration'] -ceq 'Month' -and
        [string]$job['Repeatable'] -ceq 'False' -and $job['Objectives'].Count -eq 3 -and
        [string]$job['Rewards'][1]['Data']['MailReceived'] -ceq 'CompletedCamillaTask') 'Marlon rotating board request'
    for ($i=0;$i -lt 3;$i++) {
        $line=$job['Objectives'][$i]
        Assert-Story ([string]$line['Type'] -ceq 'Donate' -and [string]$line['RequiredCount'] -ceq @('30','20','10')[$i] -and
            [string]$line['Data']['DropBox'] -ceq 'MarlonChest' -and [string]$line['Data']['DropBoxGameLocation'] -ceq 'AdventureGuild' -and
            [string]$line['Data']['AcceptedContextTags'] -ceq @('item_cherry_bomb','item_bomb','item_mega_bomb')[$i]) "Guild donation $i"
    }
    Write-Output 'Verified distinct Marlon records, five supply letter gates, individual kill gate, three Guild donation counters and post-order summit visit.'
}
