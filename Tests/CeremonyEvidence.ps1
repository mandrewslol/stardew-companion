# Use the assets and Cecil reader already opened by StoryAudit. Inspect
# ceremony commands as text only. A broadcast alone proves no player credit.
function Assert-CeremonyEntries($town, $mod, [string]$root, $patches) {
    $type = $mod.GetType('StardewCompanion.TownCeremony')
    $keys = @{
        '191393' = $type.GetField('CenterKey',[Reflection.BindingFlags]'NonPublic,Static').GetRawConstantValue()
        '502261' = $type.GetField('JojaKey',[Reflection.BindingFlags]'NonPublic,Static').GetRawConstantValue()
    }
    Assert-Story (@($town.Keys -cmatch '^(191393|502261)(/|$)').Count -eq 2 -and
        $keys['191393'] -ceq '191393/Hn ccFishTank/Hn ccBulletin/Hn ccPantry/Hn ccVault/Hn ccBoilerRoom/Hn ccCraftsRoom/Hl jojaFishTank/Hl jojaPantry/Hl jojaVault/Hl jojaBoilerRoom/Hl jojaCraftsRoom/Hl JojaMember/w sunny/H' -and
        $keys['502261'] -ceq '502261/J/w sunny/H') 'Town ceremony key constants'
    if ($root) {
        $pack = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root 'content.json'))) 'Expanded'
        Assert-Story ($patches.Count -eq 2) 'both Expanded ceremony replacements'
    }
    foreach ($id in $keys.Keys) {
        $key = $keys[$id]
        Assert-Story ($town.Keys -ccontains $key) "base Town ceremony $id"
        $variants = @{ Base = $town[$key] }
        if ($root) {
            $source = $patches[$id]
            $file = $source.File
            $includes = @($pack['Changes'] | Where-Object { [string]$_['Action'] -ieq 'Include' -and
                ([string]$_['FromFile'] -split '\s*,\s*') -icontains $file })
            Assert-Story ($includes.Count -eq 1 -and $null -eq $includes[0]['When'] -and
                $null -eq $includes[0]['Enabled']) "active ceremony file $file"
            $patch = $source.Patch
            $when = $patch['When']
            Assert-Story ([string]$patch['Action'] -ieq 'EditData' -and [string]$patch['Target'] -ieq 'Data/Events/Town' -and
                $null -eq $patch['TargetField'] -and $null -eq $patch['Update'] -and $null -eq $patch['Priority'] -and
                $null -eq $patch['Enabled'] -and @($patch['Entries'].Properties()).Count -eq 1 -and
                $null -ne $patch['Entries'][$key]) "Expanded Town ceremony $id"
            if ($id -ceq '502261') {
                Assert-Story ($null -ne $when -and @($when.Properties()).Count -eq 1 -and
                    [string]$when['HasSeenEvent |contains=191393'] -ieq 'false') 'personal Expanded ceremony selector'
            } else { Assert-Story ($null -eq $when) 'unconditional Expanded center replacement' }
            $variants['Expanded'] = [string]$patch['Entries'][$key]
        }
        $effects = if ($id -ceq '191393') { 'broadcastEvent,awardFestivalPrize hero,end position 52 20' }
            else { 'broadcastEvent,awardFestivalPrize joja,end Position 52 27,end' }
        foreach ($version in $variants.Keys) {
            $commands = $variants[$version].Split('/')
            $changes = $commands -match '^(broadcastEvent|award|addMail|mail|end|setEvent|addEvent|markEvent|getAchievement)'
            Assert-Story (($changes -join ',') -ceq $effects) "$version ceremony broadcast and prize $id"
        }
    }
}

function Assert-CeremonyMethods($game) {
    $pre = $game.MainModule.GetType('StardewValley.Preconditions')
    foreach ($name in 'HostMail','NotHostMail') {
        $ops = ($pre.Methods | Where-Object Name -CEQ $name).Body.Instructions
        $read = $ops | Where-Object Offset -EQ 0x1d
        $answer = $read.Next.Next.Next.Next
        Assert-Story ($read.Operand.Name -ceq 'get_MasterPlayer' -and $read.Next.Operand.Name -ceq 'mailReceived' -and
            $read.Next.Next.OpCode.Name -ceq 'ldloc.0' -and $read.Next.Next.Next.Operand.Name -ceq 'Contains' -and
            (($name -ceq 'HostMail' -and $answer.OpCode.Name -ceq 'ret') -or
             ($name -ceq 'NotHostMail' -and $answer.OpCode.Name -ceq 'ldc.i4.0' -and
                $answer.Next.OpCode.Name -ceq 'ceq' -and $answer.Next.Next.OpCode.Name -ceq 'ret'))) "host received mail $name"
    }
    $dry = ($pre.Methods | Where-Object Name -CEQ 'Weather').Body.Instructions | Where-Object Offset -EQ 0x2b
    $rain = $dry.Next.Next.Operand.Next
    Assert-Story ($dry.Operand -ceq 'sunny' -and $dry.Next.Operand.Name -ceq 'op_Equality' -and
        $dry.Next.Next.OpCode.Name -ceq 'brtrue.s' -and $rain.Operand.Name -ceq 'IsRainingHere' -and
        $rain.Next.OpCode.Name -ceq 'ldc.i4.0' -and $rain.Next.Next.OpCode.Name -ceq 'ceq' -and
        $rain.Next.Next.Next.OpCode.Name -ceq 'ret') 'sunny means no local rain'

    $joja = ($pre.Methods | Where-Object Name -CEQ 'JojaBundlesDone').Body.Instructions
    Assert-Story ($joja.Count -eq 2 -and $joja[0].Operand.DeclaringType.FullName -ceq 'StardewValley.Utility' -and
        $joja[0].Operand.Name -ceq 'hasFinishedJojaRoute' -and $joja[1].OpCode.Name -ceq 'ret') 'Joja event gate'
    $utility = $game.MainModule.GetType('StardewValley.Utility')
    $ops = ($utility.Methods | Where-Object Name -CEQ 'hasFinishedJojaRoute').Body.Instructions
    # Each Joja purchase records a positive vote and skips its room check.
    # A room alone passes that pair but leaves the membership check intact.
    Assert-Story ($ops[0].OpCode.Name -ceq 'ldc.i4.0' -and $ops[1].OpCode.Name -ceq 'stloc.0') 'no initial Joja purchases'
    $i = 2
    foreach ($room in 'Vault','Pantry','BoilerRoom','CraftsRoom','FishTank') {
        $pair = $ops[$i..($i + 14)]
        Assert-Story (($pair.OpCode.Name -join ',') -ceq
            'call,ldfld,ldstr,callvirt,brfalse.s,ldc.i4.1,stloc.0,br.s,call,ldfld,ldstr,callvirt,brtrue.s,ldc.i4.0,ret' -and
            $pair[2].Operand -ceq "joja$room" -and $pair[10].Operand -ceq "cc$room" -and
            $pair[4].Operand.Offset -eq $pair[8].Offset -and $pair[7].Operand.Offset -eq $ops[$i+15].Offset -and
            $pair[12].Operand.Offset -eq $ops[$i+15].Offset) "purchase or repair $room"
        $i += 15
    }
    $end = $ops[$i..($ops.Count-1)]
    Assert-Story (($end.OpCode.Name -join ',') -ceq
        'ldloc.0,brtrue.s,call,ldfld,ldstr,callvirt,brfalse.s,ldc.i4.1,ret,ldc.i4.0,ret' -and
        $end[4].Operand -ceq 'JojaMember' -and $end[1].Operand.Offset -eq $end[7].Offset -and
        $end[6].Operand.Offset -eq $end[9].Offset) 'membership needed only without a Joja purchase'
    foreach ($op in $ops) {
        if ($op.OpCode.Name -cne 'ldstr') { continue }
        Assert-Story ($op.Previous.Previous.Operand.Name -ceq 'get_MasterPlayer' -and
            $op.Previous.Operand.Name -ceq 'mailReceived' -and $op.Next.Operand.Name -ceq 'Contains') "host project $($op.Operand)"
    }

    $stats = $game.MainModule.GetType('StardewValley.Stats')
    $award = ($stats.Methods | Where-Object Name -CEQ 'checkForCommunityCenterOrJojaAchievements').Body.Instructions
    Assert-Story ($award[2].Operand.Name -ceq 'CanUnlockPlatformAchievements' -and
        $award[3].OpCode.Name -ceq 'brfalse.s' -and $award[3].Operand.OpCode.Name -ceq 'ret') 'platform achievement eligibility'
    $i = 4
    foreach ($id in '191393','502261') {
        $test = $award[$i..($i + 6)]
        $label = if ($id -ceq '191393') { 'Achievement_LocalLegend' } else { 'Achievement_Joja' }
        Assert-Story ($test[0].Operand.Name -ceq 'get_player' -and $test[1].Operand.Name -ceq 'eventsSeen' -and
            $test[2].Operand -ceq $id -and $test[3].Operand.Name -ceq 'Contains' -and
            $test[4].OpCode.Name -ceq 'brfalse.s' -and $test[4].Operand.Offset -eq $award[$i+7].Offset -and
            $test[5].Operand -ceq $label -and $test[6].Operand.Name -ceq 'getSteamAchievement') "personal ceremony award $id"
        $i += 7
    }
}
