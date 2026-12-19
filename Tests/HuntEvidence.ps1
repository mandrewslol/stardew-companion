# Local static inputs for HuntChecks. Do not instantiate monsters, create
# quests, execute random selectors or invoke any combat callback.
$huntTerms = @{
    'Base/15'='Green_Slime 10 null false'
    'RSV/72861006'='Pepper_Rex 1 Freddie'
    'RSV/72861007'='Shadow_Brute 10 Freddie'
    'RSV/72861014'='Haunted_Skull 20 Lola'
    'RSV/72861015'='Green_Slime 10 Lola'
    'RSV/72861021'='Bat 20 Richard'
    'AGE/9280004'='Green_Slime 20'
    'AGE/928000121'='Green_Slime 30'
    'AGE/928000131'='Frost_Jelly 30'
    'AGE/928000141'='Sludge 30'
}
$huntIds = New-StringSet
function Assert-HuntQuest([string]$pack, [string]$id, [string]$term) {
    $key = "$pack/$id"
    Assert-Story ($huntTerms.ContainsKey($key) -and $huntTerms[$key] -ceq $term -and $huntIds.Add($key)) "hunt terms $key"
}
function Assert-RidgeHunt($order) {
    $steps = $order['Objectives']
    $data = $steps[0]['Data']
    Assert-Story ($huntIds.Add('RSV/SlayViperial') -and [string]$order['OrderType'] -ceq 'RSVNinjaSO' -and
        [string]$order['Duration'] -ceq 'Month' -and ![string]$order['SpecialRule'] -and ![string]$order['RequiredTags'] -and
        $steps.Count -eq 1 -and [string]$steps[0]['Type'] -ceq 'Slay' -and [string]$steps[0]['RequiredCount'] -ceq '50' -and
        [string]$steps[0]['FailOnCompletion'] -in '','false' -and @($data.Properties()).Count -eq 1 -and
        [string]$data['TargetName'] -ceq 'Pepper Rex') 'Ridgeside hunt counter'
}
function Assert-HuntInventory($packs) {
    $expected = 1
    if ($packs.ContainsKey('RSV')) { $expected += 6 }
    if ($packs.ContainsKey('AGE')) { $expected += 4 }
    Assert-Story ($expected -eq $huntIds.Count) 'hunt definition count'
}
function Assert-HuntOrders($orders) {
    # Compare the six normal Mines opportunities with the shipped Guild board.
    # Extra targets can contribute to the player's total from other places.
    $goals = $cm.Load[Collections.Generic.Dictionary[string,StardewValley.GameData.MonsterSlayerQuestData]]('Data/MonsterSlayerQuests')
    $groups = @{
        Slimes = 'Green Slime','Frost Jelly','Sludge'
        Bats = 'Bat','Frost Bat','Lava Bat'
        Insects = 'Grub'
        DustSpirits = 'Dust Spirit'
        Skeletons = 'Skeleton'
        Shadows = 'Shadow Brute'
    }
    foreach ($key in $groups.Keys) {
        Assert-Story ($goals.ContainsKey($key) -and $goals[$key].Count -gt 0) "Guild group $key with a positive target in $($goals.Keys -join ', ')"
        foreach ($monster in $groups[$key]) {
            Assert-Story ($goals[$key].Targets -ccontains $monster) "Guild group $key includes $monster in $($goals[$key].Targets -join ', ')"
        }
    }
    $targets = @{ Clint='Bat,Dust Spirit,Skeleton,Grub'; DesertFestivalMarlon1='Serpent,Sludge,Mummy' }
    foreach ($key in $targets.Keys) {
        $order = $orders[$key]
        $objective = $order.Objectives[0]
        $fields = $objective.Data
        Assert-Story ($order.Objectives.Count -eq 1 -and $objective.Type -ceq 'Slay' -and
            [string]$objective.FailOnCompletion -in '','false' -and !$order.SpecialRule -and !$order.RequiredTags -and
            $fields['TargetName'] -ceq '{Monster:Target}' -and $order.RandomizedElements.Count -eq 1 -and
            $order.RandomizedElements[0].Name -ceq 'Monster') "hunt counter $key"
        if ($key -ceq 'Clint') {
            Assert-Story (!$order.OrderType -and [string]$order.Duration -ceq 'Week' -and $fields.Count -eq 2 -and
                $fields['IgnoreFarmMonsters'] -eq 'true' -and $objective.RequiredCount -ceq '50') 'town hunt terms'
        } else {
            Assert-Story ($order.OrderType -ceq 'DesertFestivalMarlon' -and [string]$order.Duration -ceq 'OneDay' -and
                $fields.Count -eq 1 -and $objective.RequiredCount -ceq '10') 'festival hunt terms'
        }
        $observed = foreach ($entry in $order.RandomizedElements[0].Values) {
            $parts = $entry.Value.Split('|')
            Assert-Story ($parts.Length -eq 4 -and $parts[0] -ceq 'Target' -and $parts[2] -ceq 'LocalizedName' -and
                !$entry.Condition) "hunt choice $key"
            $parts[1]
        }
        Assert-Story (($observed -join ',') -ceq $targets[$key]) "hunt variants $key"
    }
}
function Assert-HuntMethods($game) {
    $module = $game.MainModule
    Assert-MethodEvidence ($module.GetType('StardewValley.Monsters.DinoMonster')) '.ctor' @(
        'ldstr Pepper Rex','call StardewValley.Monsters.Monster::.ctor')
    $manager = Join-Path $GamePath 'Mods/FarmTypeManager/FarmTypeManager.dll'
    if (Test-Path -LiteralPath $manager -PathType Leaf) {
        $ftm = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($manager)
        try {
            $utility = $ftm.MainModule.GetType('FarmTypeManager.ModEntry/Utility')
            Assert-MethodEvidence $utility 'ApplyMonsterSettings' @('ldstr Loot',
                'call FarmTypeManager.ModEntry/Utility/MonsterTracker::SetLoot',
                'ldfld StardewValley.Monsters.Monster::objectsToDrop')
            Assert-MethodEvidence $utility 'SpawnMonster' @('ldstr pepper rex',
                'newobj StardewValley.Monsters.DinoMonster::.ctor')
            $spawn = $utility.Methods | Where-Object Name -CEQ 'SpawnMonster'
            $branch = @($spawn.Body.Instructions | Where-Object { $_.OpCode.Name -ceq 'ldstr' -and $_.Operand -ceq 'pepper rex' })
            Assert-Story ($branch.Length -eq 1 -and $branch[0].Next.Operand.Name -ceq 'op_Equality' -and
                $branch[0].Next.Next.OpCode.Name -ceq 'brtrue' -and
                $branch[0].Next.Next.Operand.Next.Operand.DeclaringType.FullName -ceq 'StardewValley.Monsters.DinoMonster') 'forest monster constructor branch'
        } finally { $ftm.Dispose() }
    }
    Assert-MethodEvidence ($module.GetType('StardewValley.Quests.SlayMonsterQuest')) OnMonsterSlain @(
        'ldfld StardewValley.Quests.SlayMonsterQuest::monsterName','callvirt StardewValley.Character::get_Name','callvirt System.String::Contains',
        'ldstr 15','call StardewValley.Quests.SlayMonsterQuest::isSlimeName')
    Assert-MethodEvidence ($module.GetType('StardewValley.SpecialOrders.Objectives.SlayObjective')) OnMonsterSlain @(
        'ldfld StardewValley.SpecialOrders.Objectives.SlayObjective::targetNames','callvirt StardewValley.Character::get_Name','callvirt System.String::Contains',
        'ldstr Farm','callvirt StardewValley.SpecialOrders.Objectives.OrderObjective::IncrementCount')
    $shaft = $module.GetType('StardewValley.Locations.MineShaft')
    Assert-MethodEvidence ($module.GetType('StardewValley.Monsters.Monster')) parseMonsterInfo @(
        'call StardewValley.DataLoader::Monsters','callvirt System.Random::NextDouble',
        'ldfld StardewValley.Monsters.Monster::objectsToDrop')
    $spawn = $shaft.Methods | Where-Object Name -CEQ 'getMonsterForThisLevel'
    $limits = @{ 386=15; 456=30; 782=70 }
    foreach ($op in $spawn.Body.Instructions) {
        if ($limits.ContainsKey($op.Offset) -and $op.OpCode.Name -ceq 'ldc.i4.s') {
            Assert-Story ([int]$op.Operand -eq $limits[$op.Offset]) "monster floor limit $($op.Offset)"
            $limits.Remove($op.Offset)
        }
    }
    Assert-Story (!$limits.Count) 'grub and skeleton floor limits'
    $constructors = foreach ($kind in 'Bat','GreenSlime','Grub','Fly','Skeleton','DustSpirit','ShadowBrute','DinoMonster','Mummy','Serpent','Ghost') {
        "newobj StardewValley.Monsters.${kind}::.ctor"
    }
    Assert-MethodEvidence $shaft getMonsterForThisLevel ($constructors + 'call StardewValley.Locations.MineShaft::get_isDinoArea')
    Assert-MethodEvidence $shaft resetLocalState @('ldstr VisitedQuarryMine')
    Assert-MethodEvidence $shaft populateLevel @('ldstr Wizard2','callvirt StardewValley.FarmerTeam::SpecialOrderActive',
        'callvirt StardewValley.Monsters.GreenSlime::makePrismatic')
    $ghost = $module.GetType('StardewValley.Monsters.Ghost')
    Assert-MethodEvidence $ghost getExtraDropItems @('ldstr Wizard','ldstr (O)875','ldstr ectoplasmDrop',
        'callvirt StardewValley.FarmerTeam::SpecialOrderActive','callvirt StardewValley.Farmer::hasOrWillReceiveMail',
        'ldfld StardewValley.Object::questItem')
    $slime = $module.GetType('StardewValley.Monsters.GreenSlime')
    Assert-MethodEvidence $slime makePrismatic @('ldstr Prismatic Slime','call StardewValley.Character::set_Name')
    Assert-MethodEvidence $slime getExtraDropItems @('ldstr (O)876','ldfld StardewValley.Monsters.GreenSlime::prismatic',
        'ldfld StardewValley.Object::questItem','ldftn StardewValley.Monsters.GreenSlime/<>c::<getExtraDropItems>b__47_0')
    Assert-MethodEvidence ($module.GetType('StardewValley.Monsters.GreenSlime/<>c')) '<getExtraDropItems>b__47_0' @(
        'ldstr Wizard2','ldfld StardewValley.SpecialOrders.SpecialOrder::questKey')
    Assert-MethodEvidence ($module.GetType('StardewValley.Farmer')) OnItemReceived @(
        'ldstr (O)875','ldstr (O)876','ldstr Wizard','ldstr Wizard2','ldstr ectoplasmDrop','ldstr prismaticJellyDrop')
    Assert-MethodEvidence ($module.GetType('StardewValley.SpecialOrders.Objectives.DeliverObjective')) OnItemDelivered @(
        'ldfld StardewValley.SpecialOrders.Objectives.DeliverObjective::targetName','callvirt StardewValley.Item::GetContextTags',
        'callvirt StardewValley.SpecialOrders.Objectives.OrderObjective::IncrementCount')
    $floors = ($shaft.Methods | Where-Object Name -CEQ 'getMonsterForThisLevel').Body.Instructions
    $ghostGate = $floors | Where-Object { $_.OpCode.Name -ceq 'ldfld' -and $_.Operand.Name -ceq 'ghostAdded' }
    Assert-Story ($ghostGate.Next.Next.Next.Operand.Name -ceq 'get_mineLevel' -and
        $ghostGate.Next.Next.Next.Next.Operand -eq 50 -and $ghostGate.Next.Next.Next.Next.Next.OpCode.Name -clike 'ble*') 'ghost floor bound'
    Assert-MethodEvidence ($module.GetType('StardewValley.Monsters.Bat')) '.ctor' @(
        'ldstr Haunted Skull','ldstr Frost Bat','ldstr Lava Bat')
    Assert-MethodEvidence ($module.GetType('StardewValley.Monsters.GreenSlime')) '.ctor' @(
        'ldstr Green Slime','ldstr Frost Jelly','ldstr Sludge')
    Assert-MethodEvidence ($module.GetType('StardewValley.Monsters.Mummy')) takeDamage @(
        'ldfld StardewValley.Monsters.Mummy::reviveTimer','call StardewValley.Monsters.Monster::set_Health')
}

function Assert-WizardOrders($definitions, $objects) {
    foreach ($key in 'Wizard','Wizard2') {
        $o = $definitions[$key]
        $jelly = $key -ceq 'Wizard2'
        $id,$tag,$mail = if ($jelly) { '876','item_prismatic_jelly','prismaticJellyDrop' }
            else { '875','item_ectoplasm','ectoplasmDrop' }
        $last = $o.Objectives[$o.Objectives.Count - 1]
        Assert-Story ($o.Requester -ceq 'Wizard' -and $o.Duration.ToString() -ceq 'Week' -and
            !$o.Repeatable -and !$o.OrderType -and !$o.SpecialRule -and !$o.RequiredTags -and !$o.Condition -and
            $o.ItemToRemoveOnEnd -ceq $id -and $o.MailToRemoveOnEnd -ceq $mail -and $objects[$id].Type -ceq 'Quest' -and
            $o.Objectives.Count -eq (1 + [int]$jelly) -and $last.Type -ceq 'Deliver' -and $last.RequiredCount -ceq '1' -and
            $last.Data.Count -eq 3 -and $last.Data['TargetName'] -ceq 'Wizard' -and $last.Data['AcceptedContextTags'] -ceq $tag) "wizard request $key"
        if ($jelly) {
            $kill = $o.Objectives[0]
            Assert-Story ($kill.Type -ceq 'Slay' -and $kill.RequiredCount -ceq '1' -and
                $kill.Data.Count -eq 1 -and $kill.Data['TargetName'] -ceq 'Prismatic Slime') 'slime kill term'
        }
    }
}
