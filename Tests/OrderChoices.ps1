# Called by StoryAudit.ps1. Resolve only the observed, single-variable
# objective formats. Never instantiate an order, item or random selection.
$choiceObjects = [Collections.Generic.Dictionary[string,string]]::new([StringComparer]::OrdinalIgnoreCase)
$choiceOrders = New-StringSet
$choiceRows = [Collections.Generic.List[string]]::new()
$choiceSizes = @{
    Demetrius='5,5,4,3'; Demetrius2='1,1,1'; Caroline='3'; Robin2='2'; Lewis='4,6,8'
    DesertFestivalMarlon3='1,1'; QiChallenge4='1'
    'RSV.SpecialOrder.TownFish'='5,5,5,5'; 'RSV.SpecialOrder.AguarGeodes'='4'; 'RSV.SpecialOrder.EzekielArtifact'='7'
}

function Add-ChoiceObject([string]$id, [string]$name, [string]$type) {
    # Stone also names several Litter rocks. Require one non-litter
    # definition. The audit does not assume a live roll chose that object.
    if (!$name -or $type -ceq 'Litter') { return }
    if (!$choiceObjects.TryAdd($name,$id)) { $choiceObjects[$name] = '' }
}
function Read-RidgeChoiceObjects([string]$root) {
    $file = Join-Path $root 'Data/Objects/Objects.json'
    $doc = Read-CompanionPackJson ([IO.File]::ReadAllText($file)) 'Objects.json'
    foreach ($patch in $doc['Changes']) {
        if ([string]$patch['Target'] -cne 'Data/Objects' -or [string]$patch['Action'] -cne 'EditData') { continue }
        foreach ($row in $patch['Entries'].Properties()) {
            if ([string]$row.Value['Type'] -cne 'Fish') { continue }
            Add-ChoiceObject $row.Name ([string]$row.Value['Name']) Fish
        }
    }
}

function Add-OrderChoiceSet([string]$id, [int]$variant, [string]$tag, [string]$quantity, $elements) {
    Assert-Story ($id -cin $choiceSizes.Keys -and $variant -eq 0 -and $choiceOrders.Add($id)) "unexpected variable order or variant $id"
    $pattern = [regex]::Match($tag,'\A\{([A-Za-z][A-Za-z0-9_]*):(Tags|Target)\}\z')
    Assert-Story $pattern.Success "variable target $id"
    $variable = $pattern.Groups[1].Value
    $direct = $pattern.Groups[2].Value -ceq 'Target'
    Assert-Story (($direct -and $quantity -ceq "{${variable}:Count}") -or
        (!$direct -and $quantity -cmatch '\A[1-9][0-9]{0,6}\z')) "variable count $id"
    $pools = $null
    foreach ($element in $elements) {
        if ($element -is [Newtonsoft.Json.Linq.JObject]) {
            $name = [string]$element['Name']
            $values = $element['Values']
        } else {
            $name = $element.Name
            $values = $element.Values
        }
        if ($name -cne $variable) { continue } # e.g. an independent text-only choice
        Assert-Story ($null -eq $pools -and $null -ne $values) "duplicate or missing variable data $id"
        $pools = $values
    }
    $sizes = $choiceSizes[$id].Split(',')
    Assert-Story ($pools.Count -eq $sizes.Length) "target pool count $id"
    for ($pool = 0; $pool -lt $pools.Count; $pool++) {
        $entry = $pools[$pool]
        if ($entry -is [Newtonsoft.Json.Linq.JObject]) {
            $gate = [string]$entry['RequiredTags']
            $value = [string]$entry['Value']
        } else {
            $gate = $entry.RequiredTags
            $value = $entry.Value
        }
        if (!$gate) { $gate = 'Any' }
        $expectedGate = if ($id -cin 'Demetrius','Lewis','RSV.SpecialOrder.TownFish') {
            'season_' + @('spring','summer','fall','winter')[$pool]
        } else { 'Any' }
        Assert-Story ($gate -ceq $expectedGate) "selection gate $id/$pool"
        $count = $quantity
        if ($direct) {
            $fields = $value.Split('|')
            Assert-Story ($fields.Length -eq 6 -and $fields[0] -ceq 'Target' -and
                $fields[1] -cmatch '\Aitem_[a-z_]+\z' -and $fields[2] -ceq 'LocalizedName' -and
                $fields[4] -ceq 'Count' -and $fields[5] -cmatch '\A[1-9][0-9]{0,6}\z') "target and count $id/$pool"
            $count = $fields[5]
            $form = 'Exact'
            $options = @($fields[1].Substring(5).Replace('_',' '))
        } elseif ($id -ceq 'Demetrius2') {
            $fields = $value.Split('|')
            Assert-Story ($fields.Length -eq 4 -and $fields[0] -ceq 'Text' -and $fields[2] -ceq 'Tags' -and
                $fields[3] -cin 'fish_river','fish_lake','fish_ocean') "habitat $id/$pool"
            $form = 'Tag'
            $options = @($fields[3])
        } else {
            Assert-Story ($value -cmatch '\APICK_ITEM [A-Za-z][A-Za-z ,]+\z') "item list $id/$pool"
            $form = 'Item'
            $options = $value.Substring(10).Split(',')
        }
        Assert-Story ($options.Length -eq [int]$sizes[$pool]) "option count $id/$pool"
        $seen = New-StringSet
        for ($slot = 0; $slot -lt $options.Length; $slot++) {
            $name = $options[$slot].Trim()
            $target = if ($form -ceq 'Tag') { $name } else { $choiceObjects[$name] }
            Assert-Story ($target -cmatch '\A[A-Za-z0-9_][A-Za-z0-9_.]*\z' -and $seen.Add($target)) "ambiguous or duplicate target $id/$pool/$slot"
            if ($id -ceq 'QiChallenge4') {
                # Its one fixed choice already has a separate donation test.
                Assert-Story ($form -ceq 'Exact' -and $target -ceq '74' -and $count -ceq '4') 'fixed shard collection'
                continue
            }
            $choiceRows.Add(($id,$variant,$variable,$pool,$slot,$gate,$form,$target,$count -join [char]9))
        }
    }
}
