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
    Assert-MethodEvidence ($module.GetType('StardewValley.Quests.SlayMonsterQuest')) OnMonsterSlain @(
        'ldfld StardewValley.Quests.SlayMonsterQuest::monsterName','callvirt System.String::Contains',
        'ldstr 15','call StardewValley.Quests.SlayMonsterQuest::isSlimeName')
    Assert-MethodEvidence ($module.GetType('StardewValley.SpecialOrders.Objectives.SlayObjective')) OnMonsterSlain @(
        'ldfld StardewValley.SpecialOrders.Objectives.SlayObjective::targetNames','callvirt System.String::Contains',
        'ldstr Farm','callvirt StardewValley.SpecialOrders.Objectives.OrderObjective::IncrementCount')
    $shaft = $module.GetType('StardewValley.Locations.MineShaft')
    $constructors = foreach ($kind in 'Bat','GreenSlime','Grub','Skeleton','DustSpirit','ShadowBrute','DinoMonster','Mummy','Serpent') {
        "newobj StardewValley.Monsters.${kind}::.ctor"
    }
    Assert-MethodEvidence $shaft getMonsterForThisLevel ($constructors + 'call StardewValley.Locations.MineShaft::get_isDinoArea')
    Assert-MethodEvidence $shaft resetLocalState @('ldstr VisitedQuarryMine')
    Assert-MethodEvidence ($module.GetType('StardewValley.Monsters.Bat')) '.ctor' @('ldstr Haunted Skull')
    Assert-MethodEvidence ($module.GetType('StardewValley.Monsters.GreenSlime')) '.ctor' @(
        'ldstr Green Slime','ldstr Frost Jelly','ldstr Sludge')
    Assert-MethodEvidence ($module.GetType('StardewValley.Monsters.Mummy')) takeDamage @(
        'ldfld StardewValley.Monsters.Mummy::reviveTimer','call StardewValley.Monsters.Monster::set_Health')
}
