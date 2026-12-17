# StoryAudit.ps1 supplies raw SVE entries and the base data reader. Inspect
# definitions only. Never invoke a machine's triggers or its output method.
$machineOrders = New-StringSet

# Require the evidence within a single method body. Match opcodes, declaring
# types and member names without resolving references or calling game code.
function Assert-MethodEvidence($type, [string]$name, [string[]]$expected) {
    $found = 0
    foreach ($method in $type.Methods) {
        if ($method.Name -cne $name -or !$method.HasBody) { continue }
        $symbols = New-StringSet
        foreach ($op in $method.Body.Instructions) {
            $code = $op.OpCode.Name
            $value = $op.Operand
            if ($code -ceq 'ldstr') {
                [void]$symbols.Add("ldstr $value")
            } elseif ($value -is [Mono.Cecil.FieldReference] -or $value -is [Mono.Cecil.MethodReference]) {
                [void]$symbols.Add("$code $($value.DeclaringType.FullName)::$($value.Name)")
            }
        }
        if ($symbols.IsSupersetOf($expected)) { $found++ }
    }
    Assert-Story ($found -eq 1) "method evidence $($type.FullName) $name"
}

function Assert-MachineMethods($game) {
    $machine = $game.MainModule.GetType('StardewValley.Object')
    $objectData = $game.MainModule.GetType('StardewValley.ItemTypeDefinitions.ObjectDataDefinition')
    Assert-MethodEvidence $machine 'OutputStatueOfEndlessFortune' @('ldstr 749')
    Assert-MethodEvidence $machine 'OutputDeconstructor' @(
        'ldsfld StardewValley.CraftingRecipe::craftingRecipes',
        'call StardewValley.ArgUtility::GetInt'
    )
    Assert-MethodEvidence $machine 'CheckForActionOnMachine' @(
        'ldfld StardewValley.GameData.Machines.MachineOutputRule::RecalculateOnCollect',
        'callvirt StardewValley.Farmer::addItemToInventoryBool'
    )
    Assert-MethodEvidence $objectData 'CreateFlavoredJuice' @(
        'ldstr 350',
        'ldfld StardewValley.Object::preservedParentSheetIndex'
    )
}

function Assert-SusanMachineOrder($order) {
    $lines = $order['Objectives']
    Assert-Story ($machineOrders.Add('Susan') -and $lines.Count -eq 2 -and
        [string]$order['Requester'] -ceq 'Susan' -and [string]$order['Duration'] -ceq 'TwoWeeks' -and
        [string]$order['RequiredTags'] -ceq '!season_winter, !event_5407917' -and [string]$order['Repeatable'] -eq 'false' -and
        ![string]$order['OrderType'] -and ![string]$order['Condition'] -and
        ![string]$order['SpecialRule'] -and ![string]$order['RandomizedElements'] -and
        [string]$lines[0]['Type'] -ceq 'Collect' -and [string]$lines[1]['Type'] -ceq 'Donate') 'Susan machine order phases'
    foreach ($line in $lines) {
        Assert-Story ([string]$line['RequiredCount'] -ceq '50' -and [string]$line['FailOnCompletion'] -in '','false' -and
            [string]$line['Data']['AcceptedContextTags'] -ceq 'item_quality_fertilizer') 'Susan fertilizer terms'
    }
    $data = $lines[1]['Data']
    Assert-Story ([string]$data['DropBox'] -ceq 'SusanChest' -and
        [string]$data['DropBoxGameLocation'] -ceq 'Custom_SusanHouse') 'Susan donation destination'
}

function Assert-MachineOutput($machines, [string]$machine, [string]$item, [string]$ruleId = '', [string]$method = '') {
    $found = $false
    foreach ($rule in $machines[$machine].OutputRules) {
        Assert-Story ($null -ne $rule -and $rule.RecalculateOnCollect -eq $false) "machine changes on collection $machine"
        if ($ruleId -and $rule.Id -cne $ruleId) { continue }
        foreach ($result in $rule.OutputItem) {
            if ($item -and $result.ItemId -cne $item) { continue }
            if ([string]$result.OutputMethod -cne $method) { continue }
            if ($machine -ceq '(BC)21') {
                # Ruby belongs to the gem category. The separate minerals
                # trigger does not establish that a gem can be copied.
                $acceptsGem = $false
                foreach ($trigger in $rule.Triggers) {
                    if ($trigger.RequiredTags.Count -eq 2 -and $trigger.RequiredTags -ccontains 'category_gem' -and
                        $trigger.RequiredTags -ccontains '!crystalarium_banned' -and !$trigger.RequiredItemId -and
                        !$trigger.Condition) { $acceptsGem = $true }
                }
                Assert-Story $acceptsGem 'Crystalarium gem input'
            }
            $found = $true
        }
    }
    Assert-Story $found "machine output $machine/$item/$method"
}

function Assert-MachineEvidence($cm, $baseOrders, $baseObjects, [bool]$hasSve) {
    Assert-Story ($machineOrders.Contains('Susan') -eq $hasSve) 'SVE machine order coverage'
    $terms = @{
        Pam     = @('12', 'juice_item, preserve_sheet_index_192','Trailer')
        Robin   = @('80', 'item_hardwood',                      'ScienceHouse')
        Gunther = @('100','bone_item',                          'ArchaeologyHouse')
        Willy   = @('100','item_bug_meat',                      'Beach')
    }
    foreach ($id in $terms.Keys) {
        $count,$tag,$map = $terms[$id]
        $lines = $baseOrders[$id].Objectives
        Assert-Story ($lines.Count -eq 2 -and $lines[0].Type -ceq 'Collect' -and $lines[1].Type -ceq 'Donate') "machine phases $id"
        foreach ($line in $lines) {
            Assert-Story ([string]$line.RequiredCount -ceq $count -and [string]$line.FailOnCompletion -in '','false' -and
                $line.Data['AcceptedContextTags'] -ceq $tag) "machine order terms $id"
        }
        Assert-Story ($lines[1].Data['DropBox'] -and $lines[1].Data['DropBoxGameLocation'] -ceq $map) "machine donation destination $id"
    }

    # Verify the actual product identities independently of the routing fixtures.
    $objects = @{
        '64'=@('Ruby',-2); '192'=@('Potato',-75); '350'=@('Juice',-26); '369'=@('Quality Fertilizer',-19)
        '386'=@('Iridium Ore',-15); '388'=@('Wood',-16); '390'=@('Stone',-16); '684'=@('Bug Meat',-28)
        '709'=@('Hardwood',-16); '749'=@('Omni Geode',0); '881'=@('Bone Fragment',-15)
    }
    foreach ($id in $objects.Keys) {
        $name,$category = $objects[$id]
        Assert-Story ($baseObjects.ContainsKey($id) -and $baseObjects[$id].Name -ceq $name -and
            $baseObjects[$id].Category -eq $category) "machine object $id"
    }
    Assert-Story ($baseObjects['350'].ContextTags -ccontains 'juice_item' -and
        $baseObjects['881'].ContextTags -ccontains 'bone_item' -and
        $baseObjects['64'].ContextTags -cnotcontains 'crystalarium_banned') 'machine product tags'

    $machines = $cm.Load[System.Collections.Generic.Dictionary[string,StardewValley.GameData.Machines.MachineData]]('Data/Machines')
    Assert-MachineOutput $machines '(BC)20'  '(O)390'
    Assert-MachineOutput $machines '(BC)20'  '(O)388'
    Assert-MachineOutput $machines '(BC)211' '(O)388'
    Assert-MachineOutput $machines '(BC)12'  'FLAVORED_ITEM Juice DROP_IN_ID' 'Default_Juice'
    Assert-MachineOutput $machines '(BC)12'  'FLAVORED_ITEM Wine DROP_IN_ID' 'Default_Wine'
    $wine = $machines['(BC)12'].OutputRules | Where-Object Id -ceq 'Default_Wine'
    Assert-Story ($wine.MinutesUntilReady -eq 10000 -and $wine.Triggers[0].RequiredCount -eq 1 -and
        $wine.Triggers[0].RequiredTags -ccontains 'category_fruits') 'keg duration and fruit input'
    $press = @{ Default_Milk = 184; Default_LargeMilk = 186; Default_GoatMilk = 436; Default_LargeGoatMilk = 438 }
    foreach ($ruleId in $press.Keys) {
        $inputId = '(O)' + $press[$ruleId]
        $outputId = if ($ruleId.Contains('Goat')) { '(O)426' } else { '(O)424' }
        Assert-MachineOutput $machines '(BC)16' $outputId $ruleId
        $rule = $machines['(BC)16'].OutputRules | Where-Object Id -ceq $ruleId
        Assert-Story ($rule.Triggers[0].RequiredItemId -ceq $inputId -and $rule.Triggers[0].RequiredCount -eq 1) "cheese input $ruleId"
    }
    Assert-MachineOutput $machines '(BC)21'  'DROP_IN' 'Default'
    Assert-MachineOutput $machines '(BC)90'  '(O)369'
    Assert-MachineOutput $machines '(BC)160' '(O)386'
    Assert-MachineOutput $machines '(BC)127' -method 'StardewValley.Object, Stardew Valley: OutputStatueOfEndlessFortune'
    Assert-MachineOutput $machines '(BC)265' -method 'StardewValley.Object, Stardew Valley: OutputDeconstructor'

    $recipes = $cm.Load[System.Collections.Generic.Dictionary[string,string]]('Data/CraftingRecipes')
    $inputs = @{ 'Hardwood Fence'='709'; 'Bug Steak'='684'; 'Skull Brazier'='881' }
    foreach ($name in $inputs.Keys) {
        Assert-Story ($recipes.ContainsKey($name) -and $recipes[$name].Split(' ')[0] -ceq $inputs[$name]) "deconstructor first input $name"
    }
}
