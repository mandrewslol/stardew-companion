# Sourced by StoryAudit.ps1. Retain installed IDs and methods only. A crop
# definition identifies a source, never a claim that a live plot is ripe.
$harvestQuests = New-StringSet
$harvestTargets = [Collections.Generic.Dictionary[string,string]]::new([StringComparer]::Ordinal)

function Add-HarvestTarget([string]$kind, [string]$id, [string]$quantity, [string]$target) {
    Assert-Story ($kind -cin 'Quest','Order' -and $id -cmatch '\A[A-Za-z0-9_.]+\z' -and
        $quantity -cmatch '\A[1-9][0-9]{0,6}\z' -and ($target -cmatch '\A[0-9]+\z' -or
            ($id -ceq 'Pierre' -and $target -cin 'Carrot','SummerSquash','Broccoli')) -and
        $baseObjects.ContainsKey($target)) "harvest target $id"
    $key = "$kind/$id/$target"
    Assert-Story ($harvestTargets.TryAdd($key,$quantity)) "duplicate harvest target $key"
}

function Add-HarvestQuest([string]$id, [string]$request) {
    Assert-Story ($harvestQuests.Add($id)) "duplicate harvest quest $id"
    $match = [regex]::Match($request.Trim(), '\A(\(O\)[0-9]+|-5)(?:\s+([1-9][0-9]{0,6}))?\z')
    Assert-Story $match.Success "harvest quest fields $id"
    $item = $match.Groups[1].Value
    $quantity = if ($match.Groups[2].Success) { $match.Groups[2].Value } else { '1' }
    if ($item -ceq '-5') {
        Assert-Story ($id -ceq '132') 'egg category quest'
        foreach ($entry in $baseObjects.GetEnumerator()) {
            if ($entry.Value.Category -eq -5) { Add-HarvestTarget Quest $id $quantity $entry.Key }
        }
    } else {
        Assert-Story ($id -cin '6','12') "individual harvest quest $id"
        Add-HarvestTarget Quest $id $quantity $item.Substring(3)
    }
}

function Write-HarvestEvidence([string]$file, [Text.Encoding]$encoding) {
    Assert-Story ($harvestQuests.SetEquals([string[]]@('6','12','132'))) 'base ItemHarvest IDs'
    Assert-Story ($harvestTargets.ContainsKey('Quest/6/24') -and $harvestTargets.ContainsKey('Quest/12/334') -and
        $harvestTargets.ContainsKey('Quest/132/176')) 'base harvest targets'
    if ($known.ContainsKey('RSV')) {
        Assert-Story ($harvestTargets.ContainsKey('Order/RSV.UntimedSpecialOrder.HauntedGH/417')) 'greenhouse berry target'
    }
    $cropData = $cm.Load[System.Collections.Generic.Dictionary[string,StardewValley.GameData.Crops.CropData]]('Data/Crops')
    $vegetables = 0
    foreach ($crop in $cropData.Values) {
        $target = $crop.HarvestItemId
        $product = $baseObjects[$target]
        if ($product.Category -ne -75) { continue }
        Assert-Story ($product.Type -ceq 'Basic' -and $null -ne $product.ContextTags -and
            $product.ContextTags -notcontains 'forage_item' -and $crop.HarvestMinQuality -eq 0 -and
            $null -eq $crop.HarvestMaxQuality) "gold vegetable candidate $target"
        Add-HarvestTarget Order 'Pierre' '25' $target
        $vegetables++
    }
    Assert-Story ($vegetables -eq 24) 'ordinary vegetable harvest sources'
    $maps = $cm.Load[System.Collections.Generic.Dictionary[string,StardewValley.GameData.Locations.LocationData]]('Data/Locations')
    $leeks = @($maps['Mountain'].Forage | Where-Object {
        $_.ItemId -ceq '(O)20' -and [string]$_.Season -ceq 'Spring' -and !$_.Condition -and !$_.PerItemCondition
    })
    Assert-Story ($leeks.Count -gt 0 -and $harvestTargets.ContainsKey('Order/Evelyn/20') -and
        $harvestTargets.ContainsKey('Order/Gus/176') -and $harvestTargets.ContainsKey('Order/Gus/107') -and
        !$harvestTargets.ContainsKey('Quest/132/107')) 'forage and egg tag sources'
    $rows = [Collections.Generic.List[string]]::new()
    foreach ($pair in $harvestTargets.GetEnumerator()) {
        $kind,$id,$target = $pair.Key.Split('/')
        $prefix = $kind,$id,$pair.Value,$target -join [char]9
        $matchesBefore = $rows.Count
        foreach ($crop in $cropData.GetEnumerator()) {
            if ($crop.Value.HarvestItemId -cne $target) { continue }
            $method = [string]$crop.Value.HarvestMethod
            Assert-Story ($method -cin 'Grab','Scythe' -and $crop.Key -cmatch '\A[A-Za-z0-9_][A-Za-z0-9_.]*\z') "crop for $target"
            $rows.Add(($prefix,$crop.Key,$method -join [char]9))
        }
        # Preserve targets with no matching seed (e.g. eggs). Other sources
        # require independent checks by the compiled route fixtures.
        if ($rows.Count -eq $matchesBefore) { $rows.Add(($prefix,'None','None' -join [char]9)) }
    }
    foreach ($row in $rows) {
        $cells = $row.Split([char]9)
        Assert-Story ($cells.Length -eq 6) 'harvest evidence columns'
        foreach ($cell in $cells) { Assert-Story ($cell -and (Test-StoryCell $cell)) 'harvest evidence field' }
    }
    $rows.Sort([StringComparer]::Ordinal)
    $rows.Insert(0,('Kind','Id','Count','Target','Seed','Method' -join [char]9))
    $text = ($rows -join [char]10) + [char]10
    [IO.File]::WriteAllText($file,$text,$encoding)
    Assert-Story ([StringComparer]::Ordinal.Equals($text,[IO.File]::ReadAllText($file,$encoding))) 'harvest TSV round trip'
    $fingerprint = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($encoding.GetBytes($text)))
    Write-Output "Local harvest-evidence.tsv verified $($rows.Count - 1) rows for $($harvestTargets.Count) targets"
    Write-Output "Harvest evidence fingerprint $fingerprint"
    if ($known.ContainsKey('RSV')) {
        Assert-Story ($fingerprint -ceq '367571FB3F7078EDE90FF34932D59F3D4852EDCA2B6033BE9EEFCFC7489DE6BB') "changed harvest targets or methods in $file"
    }
}
