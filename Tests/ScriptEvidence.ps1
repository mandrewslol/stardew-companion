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
    $data=@{ Letters=@{}; Rows=@{}; Mail=(New-StringSet); Seen=(New-StringSet); Repeat=(New-StringSet)
        Roles=@{}; Variants=@{}; Sources=@{}; VariantCount=0 }
    $role=$dll.GetType('StardewCompanion.ScriptEvents').GetMethod('Role')
    $index=$dll.GetType('StardewCompanion.StorySources').GetField('Events',[Reflection.BindingFlags]'Static,NonPublic').GetValue($null)
    foreach ($pair in $index.GetEnumerator()) {
        if (!$pair.Value.Script) { continue }
        $name=$role.Invoke($null,[object[]]@($pair.Key))
        Assert-Story (![string]::IsNullOrEmpty($name)) "script role $($pair.Key)"
        $data.Roles.Add($pair.Key,$name)
        $data.Variants.Add($pair.Key,(New-StringSet))
        $data.Sources.Add($pair.Key,$pair.Value)
    }
    Assert-Story ($data.Roles.Count -eq 51) 'classified script count'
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

# Check all placements, including variants sharing both the event ID and map.
# Only counts and labels leave the audit. No command or patch is evaluated.
function Register-ScriptVariant($data,$pack,$target,$id,$key,$when) {
    $source=$data.Sources[$id]
    $map=$target.Substring('Data/Events/'.Length).ToLowerInvariant()
    $placed=if ($id -ceq '55134261') {
        $map -cin 'farmhouse','custom_highlands','custom_highlandscavern'
    } else { $map -ieq $source.Map }
    Assert-Story ($source.Pack -ceq $pack -and $placed) "script placement $id on $map"
    $gates=@{}
    if ($null -ne $when) {
        foreach ($condition in $when.Properties()) { $gates.Add($condition.Name,$condition.Value.ToString()) }
    }
    $upgrade='FarmHouseUpgrade |contains=1'
    $variant=$map
    switch ($data.Roles[$id]) {
        'Repeat' {
            if ($id -ceq '75160460') {
                Assert-Story ($gates.Count -eq 2 -and $gates['Relationship:Bryle'] -ceq 'Married' -and
                    $gates[$upgrade] -in 'true','false' -and $key.EndsWith('/O Bryle/F/t 600 610/d Mon Tue Thu Sat Sun')) "workday $id"
                $variant+='-'+$gates[$upgrade]
            } elseif ($id -cin '75160445','75160446','75160447','75160448') {
                $married=$id -cin '75160447','75160448'
                $arrive=$id -cin '75160445','75160447'
                $spring=if ($arrive) { 22 } else { 15 }
                $fall=if ($arrive) { 8 } else { 2 }
                $times=if ($married) { '/t 600 610' } else { '' }
                $relationship=if ($married) { 'O' } else { 'D' }
                $prefix="$id/$relationship Irene/u "
                if ($key -ceq ($prefix+$spring+'/z summer/z fall/z winter'+$times)) { $variant+='-spring' }
                else {
                    Assert-Story ($key -ceq ($prefix+$fall+'/z spring/z summer/z winter'+$times)) "travel day $id"
                    $variant+='-fall'
                }
                if ($married) {
                    Assert-Story ($gates.Count -eq 1 -and $gates[$upgrade] -in 'true','false') "house level $id"
                    $variant+='-'+$gates[$upgrade]
                } else {
                    Assert-Story ($gates.Count -eq 2 -and $gates['Relationship:Irene |contains=Dating, Engaged'] -ieq 'true' -and
                        $gates['Relationship:Irene |contains=Married'] -ieq 'false') "relationship gate $id"
                }
            } else {
                $horse=$id -cin '75160403','75160404'
                $tile=@{'75160193'='20 9';'75160403'='20 8';'75160404'='39 18'}[$id]
                if (!$tile) { $tile='39 19' }
                $clauses=$key.Split('/')
                $until=if ($id -ceq '75160175') { 1800 } elseif ($id -ceq '75160176') { 0 } else { 2350 }
                $window=@($clauses -clike 't *')
                Assert-Story (($until -eq 0 -and !$window.Count) -or
                    ($until -gt 0 -and $window.Count -eq 1 -and $window[0] -ceq "t 600 $until")) "cable hours $id"
                Assert-Story ($gates.Count -eq 1 -and $gates['Rafseazz.RidgesideVillage/RepeatCableCarCutscene'] -ieq 'true' -and
                    $clauses -ccontains ('a '+$tile) -and ($clauses -ccontains 'rsvRidingHorse') -eq $horse) "cable transition $id"
            }
        }
        'QuestCleanup' {
            Assert-Story ($key -ceq $id -and $gates.Count -eq 2 -and
                $gates['HasSeenEvent: currentPlayer |contains=9280013'] -ieq 'true') 'AGE cleanup conversation gate'
        }
        'PrisonKey' {
            Assert-Story ($gates.Count -eq 0 -and $key -ceq ($id+'/i FlashShifter.StardewValleyExpandedCP_Golden_Key')) "key gate $map"
        }
        'HighlandsChest' { Assert-Story ($gates.Count -eq 0 -and $key -ceq ($id+'/e 65360187')) 'Highlands reward gate' }
        'OutpostChest' {
            Assert-Story ($key -ceq $id -and $gates.Count -eq 1 -and
                $gates['HasFlag|contains=LegendaryTrioSlayed'] -ieq 'true') 'outpost victory gate'
        }
        'Railway' { Assert-Story ($key -ceq $id -and $gates.Count -eq 0) 'railway marker gate' }
        'LegacyGate' { Assert-Story ($gates.Count -eq 0 -and $key.StartsWith($id+'/H/e 75160181/n ')) 'obsolete gate' }
        'Shrine' { Assert-Story ($gates.Count -eq 0 -and $key.StartsWith($id+'/H/n ')) 'host shrine gate' }
        'Realm' { Assert-Story ($gates.Count -eq 0 -and $key.StartsWith($id+'/H/n ')) 'host realm gate' }
    }
    Assert-Story ($data.Variants[$id].Add($variant)) "duplicate script placement $id $variant"
    $data.VariantCount++
}

function Register-Script($data,$pack,$target,[string]$key,[string]$body,$when) {
    $id=$key.Split('/')[0]
    if ($data.Roles.ContainsKey($id)) { Register-ScriptVariant $data $pack $target $id $key $when }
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
        $parts=$body.Split('/')
        Assert-Story ($pack -ceq 'AGE' -and $parts.Length -eq 6 -and $parts[3].StartsWith('viewport ') -and
            $body.EndsWith('/removeQuest 92800082/end') -and
            [string]$when['HasActiveQuest: currentPlayer |contains=92800082'] -ieq 'true') 'AGE journal cleanup'
        $data.Rows.Add($id,"AGE`t$id`tQuestCleanup`t92800082")
    } elseif ($id -cin '75160182','75160256','75160263') {
        $flag=@{'75160182'='RSVnonexistentMailFlagUndreya';'75160256'='InexistentMailFlag';'75160263'='RSVnonexistentMailFlag'}[$id]
        Assert-Story ($pack -ceq 'RSV' -and $key.EndsWith('/n '+$flag)) "script-only key $id"
        $role=@{'75160182'='LegacyGate';'75160256'='Shrine';'75160263'='Realm'}[$id]
        $data.Rows.Add($id,"RSV`t$id`t$role`t$flag")
    } elseif ($id -cin '55134261','67363138','67363139','9514263') {
        $parts=$body.Split('/')
        Assert-Story ($pack -ceq 'SVE' -and $parts.Length -eq 5 -and $parts[0] -cin 'continue','none' -and
            $body -cmatch '/pause (10|50)/end$') "silent marker $id"
        $role=@{'55134261'='PrisonKey';'67363138'='HighlandsChest';'67363139'='OutpostChest';'9514263'='Railway'}[$id]
        $data.Rows[$id]="SVE`t$id`t$role`tMarker"
    }
}

# SVE 1.15.11. The shop visit is personal. The hook searches all farmers
# for each condition, then checks the team before adding the order.
function Assert-MorrisOrderHook($type) {
    $table=($type.Methods | Where-Object Name -ceq '.cctor').Body.Instructions
    $key=$table | Where-Object Offset -eq 0x017e
    $start=$key.Next.Next.Next
    $end=$start.Next.Next.Next
    Assert-Story ($key.OpCode.Name -ceq 'ldstr' -and $key.Operand -ceq 'MorrisTod2' -and
        $key.Next.Operand.Name -ceq 'set_OrderKey' -and $start.Operand -ceq '6663407' -and
        $start.Next.Operand.Name -ceq 'set_HasSeenEvents' -and $end.Operand -ceq '6663408' -and
        $end.Next.Operand.Name -ceq 'set_HasNotSeenEvents' -and $end.Next.Next.Operand.Name -ceq 'Add') 'townhouse hook conditions'

    $ops=@{}
    foreach ($op in ($type.Methods | Where-Object Name -ceq 'UpdateSpecialOrders').Body.Instructions) {
        $ops[$op.Offset]=$op
    }
    # Each successful test branches over the instruction that clears V_4.
    foreach ($test in @(@(0x0019,'get_HasSeenEvents','stloc.2',0x0071,'ldloc.2',0x0090,'seenEvent','brtrue.s'),
                        @(0x0025,'get_HasNotSeenEvents','stloc.3',0x00da,'ldloc.3',0x00f9,'notSeenEvent','brfalse.s'))) {
        $getter=$ops[$test[0]]
        $farmers=$ops[$test[5]]
        $fn=$farmers.Next.Next
        $any=$fn.Next.Next
        $skip=$any.Next
        $field=$test[6]
        Assert-Story ($getter.Operand.Name -ceq $test[1] -and $getter.Next.Operand.Name -ceq 'ParseEventsString' -and
            $getter.Next.Next.OpCode.Name -ceq $test[2] -and $ops[$test[3]].OpCode.Name -ceq $test[4] -and
            $farmers.Previous.Operand.Name -ceq $field -and $farmers.Operand.DeclaringType.Name -ceq 'Game1' -and
            $farmers.Operand.Name -ceq 'getAllFarmers' -and $fn.OpCode.Name -ceq 'ldftn' -and
            $any.Operand.DeclaringType.FullName -ceq 'System.Linq.Enumerable' -and $any.Operand.Name -ceq 'Any' -and
            $skip.OpCode.Name -ceq $test[7] -and $skip.Operand.Previous.OpCode.Name -ceq 'stloc.s' -and
            $skip.Operand.Previous.Operand.Index -eq 4 -and $skip.Operand.Previous.Previous.OpCode.Name -ceq 'ldc.i4.0') "townhouse any farmer $field"
        $holder=$type.NestedTypes | Where-Object FullName -ceq $fn.Operand.DeclaringType.FullName
        $predicate=($holder.Methods | Where-Object Name -ceq $fn.Operand.Name).Body.Instructions
        Assert-Story ($predicate.Count -eq 6 -and $predicate[0].OpCode.Name -ceq 'ldarg.1' -and
            $predicate[1].Operand.DeclaringType.Name -ceq 'Farmer' -and $predicate[1].Operand.Name -ceq 'eventsSeen' -and
            $predicate[2].OpCode.Name -ceq 'ldarg.0' -and $predicate[3].Operand.Name -ceq $field -and
            $predicate[4].Operand.Name -ceq 'Contains' -and $predicate[5].OpCode.Name -ceq 'ret') "townhouse personal event test $field"
    }
    Assert-Story ($ops[0x60].OpCode.Name -ceq 'ldc.i4.1' -and $ops[0x61].Operand.Index -eq 4 -and
        $ops[0x143].Operand.Index -eq 4 -and $ops[0x145].OpCode.Name -ceq 'brfalse' -and $ops[0x145].Operand.Offset -eq 0x1d2 -and
        $ops[0x154].Operand.DeclaringType.Name -ceq 'FarmerTeam' -and $ops[0x154].Operand.Name -ceq 'completedSpecialOrders' -and
        $ops[0x15a].Operand.Name -ceq 'get_OrderKey' -and $ops[0x15f].Operand.Name -ceq 'Contains' -and
        $ops[0x164].OpCode.Name -ceq 'brtrue.s' -and $ops[0x164].Operand.Offset -eq 0x1d2) 'townhouse eligibility and completion guards'
    Assert-Story ($ops[0x171].Operand.Name -ceq 'get_OrderKey' -and $ops[0x176].Operand.DeclaringType.Name -ceq 'FarmerTeam' -and
        $ops[0x176].Operand.Name -ceq 'SpecialOrderActive' -and $ops[0x17b].OpCode.Name -ceq 'brtrue' -and
        $ops[0x17b].Operand.Offset -eq 0x2d7 -and $ops[0x1a1].Operand.Name -ceq 'get_OrderKey' -and
        $ops[0x1b0].Operand.Name -ceq 'GetSpecialOrder' -and $ops[0x1c1].Operand.Name -ceq 'specialOrders' -and
        $ops[0x1c8].Operand.Name -ceq 'Add') 'townhouse active order guard and team destination'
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
        Assert-WandModule $asm
        Assert-MethodEvidence ($asm.MainModule.GetType('StardewValleyExpanded.HarmonyPatch_UntimedSpecialOrders')) '.cctor' @(
            'ldstr Apples','ldstr MorrisTod2','ldstr MorrisTod3','stsfld StardewValleyExpanded.HarmonyPatch_UntimedSpecialOrders::SpecialOrderKeys')
        Assert-MorrisOrderHook ($asm.MainModule.GetType('StardewValleyExpanded.AddSpecialOrdersAfterEvents'))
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
    foreach ($id in $data.Roles.Keys) {
        if (!$known.ContainsKey($index[$id].Pack)) { continue }
        $expected=switch ($id) {
            '55134261' { 3 }
            '75160445' { 2 }
            '75160446' { 2 }
            '75160447' { 4 }
            '75160448' { 4 }
            '75160460' { 2 }
            default { 1 }
        }
        Assert-Story ($data.Variants[$id].Count -eq $expected) "script variant count $id"
    }
    foreach ($id in $data.Rows.Keys) {
        $role=$data.Rows[$id].Split([char]9)[2]
        Assert-Story ($index[$id].Script -and $entries.Contains($id) -and
            $role -ceq $data.Roles[$id]) "script role mismatch $id"
    }
    if ($modules.Contains('SVE')) {
        $unmatched=@{CamillaBridge='1337426,1337427';Clint3='2551994,2554911';DwarfCaveShortcut='1337438,1337439'
            GilMinecarts='1337430,1337431';Lewis2='8033859,8033861';Morris='9033859,8033861';Robin4='2554928,2554909'}
        $absent=New-StringSet
        foreach ($id in $unmatched.Keys) {
            $row=$records["UnmatchedHook/$id"]
            $owner=if ($id -cin 'Robin4','Clint3','Lewis2','Morris') { 'GrandpasFarm' } else { 'FrontierFarm' }
            Assert-Story ($row.Pack -ceq 'SVE' -and !$records.ContainsKey("Order/$id") -and
                (Read-Rule FarmHook $id) -ceq ($owner+'/'+$unmatched[$id]) -and
                !(Read-Rule OrderStart $id) -and !(Read-Rule OrderEnd $id) -and
                $missing.Contains($id) -and (($row.Starts -join ',')+','+($row.Ends -join ',')) -ceq $unmatched[$id]) "standalone hook $id"
            foreach ($scene in $unmatched[$id].Split(',')) {
                Assert-Story (!$entries.Contains($scene) -and !$index.ContainsKey($scene)) "review newly supplied hook scene $scene"
                [void]$absent.Add($scene)
            }
            $data.Rows.Add($id,"SVE`t$id`t$owner`t"+$unmatched[$id])
        }
        Assert-Story ($absent.Count -eq 13) 'absent hook scene IDs'
    }
    if ($modules.Count -eq 2 -and $known.Count -eq 3) {
        Assert-Story ($data.Rows.Count -eq 58 -and $data.VariantCount -eq 62) 'script, variant and hook inventory'
    }
}

function Write-ScriptEvidence($data,$file,$encoding) {
    $rows=@("Pack`tId`tRole`tEvidence")+@($data.Rows.Values | Sort-Object)
    [IO.File]::WriteAllLines($file,[string[]]$rows,$encoding)
    Assert-Story (([IO.File]::ReadAllLines($file,$encoding) -join '|') -ceq ($rows -join '|')) 'script evidence round trip'
    Write-Output "Script audit verified $($data.Rows.Count) script and hook records across $($data.VariantCount) event variants including $($data.Seen.Count) mail keys."
}
