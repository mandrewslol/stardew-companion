# Check the source fields directly. The compact journal report deliberately
# omits the exact collection tags, so it cannot verify the freshwater filter.
$ridgePotOrders = New-StringSet

function Assert-RidgePotOrder([string]$id, $order) {
    if ($id -ceq 'RSV.SpecialOrder.CleanUp') {
        $tag = 'trash_item'
        $quantity = '120'
    } elseif ($id -ceq 'RSV.SpecialOrder.CrabPot') {
        $tag = 'fish_crab_pot, fish_freshwater'
        $quantity = '25'
    } else { return }
    $lines = $order['Objectives']
    Assert-Story ($ridgePotOrders.Add($id) -and [string]$order['OrderType'] -ceq 'RSVTownSO' -and
        $lines -is [Newtonsoft.Json.Linq.JArray] -and $lines.Count -eq 1) "Ridgeside collection order $id"
    $line = $lines[0]
    $data = $line['Data']
    Assert-Story ([string]$line['Type'] -ceq 'Collect') "Ridgeside collection type $id"
    Assert-Story ([string]$line['RequiredCount'] -ceq $quantity) "Ridgeside collection count $id"
    Assert-Story ([string]$line['FailOnCompletion'] -in '','false') "Ridgeside failure condition $id"
    Assert-Story (@($data.Properties()).Length -eq 1 -and
        [string]$data['AcceptedContextTags'] -ceq $tag) "Ridgeside collection tags $id"
}

function Assert-PotEvidence($baseOrders, $baseObjects, $baseFish, [bool]$hasRidge) {
    if ($hasRidge) {
        Assert-Story ($ridgePotOrders.SetEquals([string[]]@('RSV.SpecialOrder.CleanUp','RSV.SpecialOrder.CrabPot'))) 'Ridgeside pot order IDs'
    }
    $lines = $baseOrders['Linus'].Objectives
    Assert-Story ($lines.Count -eq 2 -and $lines[0].Type -ceq 'Collect' -and $lines[1].Type -ceq 'Donate') 'Linus phases'
    foreach ($line in $lines) {
        Assert-Story ([string]$line.RequiredCount -ceq '20' -and [string]$line.FailOnCompletion -in '','false' -and
            $line.Data['AcceptedContextTags'] -ceq 'trash_item') 'Linus trash terms'
    }
    Assert-Story ($lines[1].Data['DropBox'] -ceq 'Dumpster' -and
        $lines[1].Data['DropBoxGameLocation'] -ceq 'Railroad') 'Linus donation destination'

    foreach ($id in '168','169','170','171','172') {
        $item = $baseObjects[$id]
        Assert-Story ($item.Type -ceq 'Fish' -and $item.Category -eq -20 -and
            $item.ContextTags -ccontains 'trash_item' -and $item.ContextTags -cnotcontains 'fish_crab_pot' -and
            (!$baseFish.ContainsKey($id) -or $baseFish[$id].Split('/')[1] -cne 'trap')) "ordinary trash $id"
    }

    # Cross-check the two independent definitions. A trap tag alone also
    # matches ocean species such as 717 and 718.
    $fresh = [string[]]@('716','721','722')
    $tagged = New-StringSet
    foreach ($pair in $baseObjects.GetEnumerator()) {
        $item = $pair.Value
        if ($item.ContextTags -ccontains 'fish_crab_pot' -and $item.ContextTags -ccontains 'fish_freshwater') {
            Assert-Story ($item.Type -ceq 'Fish' -and $item.Category -eq -4 -and
                $item.ContextTags -cnotcontains 'fish_ocean' -and $item.ContextTags -cnotcontains 'trash_item') 'freshwater pot object'
            [void]$tagged.Add($pair.Key)
        }
    }
    $traps = New-StringSet
    foreach ($pair in $baseFish.GetEnumerator()) {
        $fields = $pair.Value.Split('/')
        if ($fields[1] -ceq 'trap' -and $fields[4] -ceq 'freshwater') { [void]$traps.Add($pair.Key) }
    }
    Assert-Story ($tagged.SetEquals($fresh)) 'freshwater pot context tags'
    Assert-Story ($traps.SetEquals($fresh)) 'freshwater trap fish definitions'
    foreach ($id in '717','718') {
        $item = $baseObjects[$id]
        $fields = $baseFish[$id].Split('/')
        Assert-Story ($item.ContextTags -ccontains 'fish_crab_pot' -and $item.ContextTags -ccontains 'fish_ocean' -and
            $item.ContextTags -cnotcontains 'fish_freshwater' -and $fields[1] -ceq 'trap' -and $fields[4] -ceq 'ocean') "ocean pot exclusion $id"
    }
}
