# Check the separate script inventory without running an event, sending a
# letter, or invoking an expansion handler. The output contains IDs only.
function Assert-SendMail($game) {
    $type=$game.MainModule.GetType('StardewValley.Preconditions')
    Assert-MethodEvidence $type 'SendMail' @('ldstr bool inMailboxToday','call StardewValley.Game1::addMailForTomorrow',
        'ldfld StardewValley.Farmer::mailbox','ldfld StardewValley.Farmer::eventsSeen')
    $ops=($type.Methods | Where-Object Name -ceq 'SendMail').Body.Instructions
    Assert-Story (($ops -join ' ') -match '::addMailForTomorrow.{0,180}::eventsSeen.{0,190}::Add.{0,80}ldc.i4.0 IL_....: ret$') 'letter records event before returning false'
}

function New-ScriptEvidence($dll,$cm) {
    $rules=$dll.GetType('StardewCompanion.StoryLetter')
    $letters=$rules.GetField('All',[Reflection.BindingFlags]'Static,NonPublic').GetValue($null)
    $instance=[Reflection.BindingFlags]'Instance,NonPublic'
    $base=$cm.Load[Collections.Generic.Dictionary[string,string]]('Data/Mail')
    $data=@{ Letters=@{}; Rows=@{}; Mail=(New-StringSet); Seen=(New-StringSet); Repeat=(New-StringSet) }
    Assert-Story ($base.ContainsKey('willyBackRoomInvitation')) 'vanilla invitation letter'
    [void]$data.Mail.Add('SVE/willyBackRoomInvitation')
    foreach ($l in $letters) {
        $data.Letters.Add($l.Id,@{Key=$rules.GetProperty('Key',$instance).GetValue($l)
            Map=$rules.GetProperty('Place',$instance).GetValue($l)
            Pack=$rules.GetProperty('Pack',$instance).GetValue($l); Mail=$l.Mail})
    }
    Assert-Story ($data.Letters.Count -eq 32) 'letter rule count'
    return $data
}

function Register-Script($data,$pack,$target,[string]$key,[string]$body,$when) {
    $id=$key.Split('/')[0]
    if ($data.Letters.ContainsKey($id)) {
        $rule=$data.Letters[$id]
        Assert-Story ($data.Seen.Add($id) -and $rule.Key -ceq $key -and $rule.Pack -ceq $pack -and
            $target -ieq ('Data/Events/'+$rule.Map)) "letter placement $id"
        $condition=switch ($id) {
            '1105729' { 'HasMod|contains=Aimon111.WitchSwampOverhaulCP=False' }
            '3872126' { 'HasSeenEvent=502261' }
            '4164189' { 'Relationship:Olivia=Dating' }
            '4164253' { 'Relationship:Olivia=Dating' }
            '1337309' { 'Relationship:Wizard=Dating, Engaged, Married' }
            '82800031' { 'ccOrjoja=true' }
            default { '' }
        }
        $actual=if ($null -eq $when) { '' } else {
            @($when.Properties() | ForEach-Object { $_.Name+'='+$_.Value.ToString() }) -join '|'
        }
        Assert-Story ($actual -ceq $condition) "letter patch $id $actual"
        $data.Rows.Add($id,"$pack`t$id`tLetter`t"+$rule.Mail)
    } elseif ($id -ceq '1028000') {
        Assert-Story ($pack -ceq 'AGE' -and $body.EndsWith('/removeQuest 92800082/end') -and
            [string]$when['HasActiveQuest: currentPlayer |contains=92800082'] -ieq 'true') 'AGE journal cleanup'
        $data.Rows.Add($id,"AGE`t$id`tQuestCleanup`t92800082")
    } elseif ($id -cin '75160182','75160256','75160263') {
        $flag=@{'75160182'='RSVnonexistentMailFlagUndreya';'75160256'='InexistentMailFlag';'75160263'='RSVnonexistentMailFlag'}[$id]
        Assert-Story ($pack -ceq 'RSV' -and $key.EndsWith('/n '+$flag)) "script-only key $id"
        $role=@{'75160182'='LegacyGate';'75160256'='Shrine';'75160263'='Realm'}[$id]
        $data.Rows.Add($id,"RSV`t$id`t$role`t$flag")
    } elseif ($id -cin '55134261','67363138','67363139','9514263') {
        Assert-Story ($pack -ceq 'SVE' -and $body -cmatch '/pause (10|50)/end$') "silent marker $id"
        $role=@{'55134261'='PrisonKey';'67363138'='HighlandsChest';'67363139'='OutpostChest';'9514263'='Railway'}[$id]
        $data.Rows[$id]="SVE`t$id`t$role`tMarker"
    }
}

function Assert-ScriptModule($data,$pack,$asm,$dir) {
    if ($pack -ceq 'RSV') {
        $tokens=$asm.MainModule.GetType('RidgesideVillage.CustomCPTokens')
        Assert-MethodEvidence $tokens 'RegisterTokens' @('ldstr RSVInstallDay','ldftn RidgesideVillage.CustomCPTokens::<RegisterTokens>b__7_5')
        Assert-MethodEvidence $tokens '<RegisterTokens>b__7_5' @('ldfld RidgesideVillage.ModConfig::ProgressiveStory',
            'ldstr RSVInstallDay','ldstr 0','ldstr 75160186','call StardewValley.Game1::get_MasterPlayer',
            'callvirt StardewValley.Character::get_modData','callvirt StardewValley.Stats::get_DaysPlayed')
        $tokenOps=($tokens.Methods | Where-Object Name -ceq '<RegisterTokens>b__7_5').Body.Instructions
        Assert-Story (($tokenOps -join ' ') -match '::set_Item') 'installation token can write to the host'
        $type=$asm.MainModule.GetType('RidgesideVillage.ModEntry')
        Assert-MethodEvidence $type 'OnDayStarted' @('call RidgesideVillage.ModEntry::forgetRepeatableEvents')
        Assert-MethodEvidence $type 'forgetRepeatableEvents' @('ldstr assets/RepeatableEvents.json','ldfld StardewValley.Farmer::eventsSeen')
        $ops=($type.Methods | Where-Object Name -ceq 'forgetRepeatableEvents').Body.Instructions
        Assert-Story (($ops -join ' ') -match '::eventsSeen.{0,160}::Remove') 'repeatable marker removal'
        $json=Get-Content -LiteralPath (Join-Path $dir 'assets/RepeatableEvents.json') -Raw | ConvertFrom-Json
        foreach ($n in $json.RepeatEvents) {
            $id=[string]$n
            Assert-Story ($id -cmatch '^7516[0-9]{4}$' -and $data.Repeat.Add($id)) "repeatable ID $id"
            $data.Rows.Add($id,"RSV`t$id`tRepeat`tDayStart")
        }
        Assert-Story ($data.Repeat.Count -eq 11) 'repeat event count'
    }
    if ($pack -ceq 'SVE') {
        Assert-MethodEvidence ($asm.MainModule.GetType('StardewValleyExpanded.AddSpecialOrdersAfterEvents')) 'UpdateSpecialOrders' @(
            'callvirt StardewValleyExpanded.AddSpecialOrdersAfterEvents/SpecialOrderConditions::get_HasSeenEvents',
            'callvirt StardewValleyExpanded.AddSpecialOrdersAfterEvents/SpecialOrderConditions::get_HasNotSeenEvents',
            'call StardewValley.SpecialOrders.SpecialOrder::GetSpecialOrder')
    }
}

function Assert-ScriptInventory($data,$index,$known,$modules,$entries,$records,$missing) {
    foreach ($id in $data.Letters.Keys) {
        $letter=$data.Letters[$id]
        if (!$known.ContainsKey($letter.Pack)) { continue }
        Assert-Story ($data.Seen.Contains($id) -and $data.Mail.Contains($letter.Pack+'/'+$letter.Mail)) "present letter $id"
    }
    foreach ($id in $entries) {
        if (!$index[$id].Script -or ($index[$id].Pack -ceq 'RSV' -and !$modules.Contains('RSV'))) { continue }
        Assert-Story ($data.Rows.ContainsKey($id)) "unclassified script $id"
    }
    foreach ($id in $data.Rows.Keys) { Assert-Story ($index[$id].Script -and $entries.Contains($id)) "unexpected script $id" }
    if ($modules.Contains('SVE')) {
        $unmatched=@{CamillaBridge='1337426,1337427';Clint3='2551994,2554911';DwarfCaveShortcut='1337438,1337439'
            GilMinecarts='1337430,1337431';Lewis2='8033859,8033861';Morris='9033859,8033861';Robin4='2554928,2554909'}
        $absent=New-StringSet
        foreach ($id in $unmatched.Keys) {
            $row=$records["UnmatchedHook/$id"]
            Assert-Story ($missing.Contains($id) -and (($row.Starts -join ',')+','+($row.Ends -join ',')) -ceq $unmatched[$id]) "standalone hook $id"
            foreach ($scene in $unmatched[$id].Split(',')) {
                Assert-Story (!$entries.Contains($scene)) "review newly supplied hook scene $scene"
                [void]$absent.Add($scene)
            }
            $data.Rows.Add($id,"SVE`t$id`tUnmatchedHook`t"+$unmatched[$id])
        }
        Assert-Story ($absent.Count -eq 13) 'absent hook scene IDs'
    }
    if ($modules.Count -eq 2 -and $known.Count -eq 3) { Assert-Story ($data.Rows.Count -eq 58) 'script and hook inventory' }
}

function Write-ScriptEvidence($data,$file,$encoding) {
    $rows=@("Pack`tId`tRole`tEvidence")+@($data.Rows.Values | Sort-Object)
    [IO.File]::WriteAllLines($file,[string[]]$rows,$encoding)
    Assert-Story (([IO.File]::ReadAllLines($file,$encoding) -join '|') -ceq ($rows -join '|')) 'script evidence round trip'
    Write-Output "Script audit verified $($data.Rows.Count) script and hook records including $($data.Seen.Count) mail keys."
}
