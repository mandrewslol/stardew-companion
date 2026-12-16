# Called by Verify.ps1. All data is read from local content, never a live game or save.
param(
    [Parameter(Mandatory)][string]$GamePath,
    [Parameter(Mandatory)][System.Reflection.Assembly]$Dll,
    [Parameter(Mandatory)]$Content
)
$ErrorActionPreference = 'Stop'
$catalog = $Dll.GetType('StardewCompanion.CatalogRules', $true)
$ingredients = $catalog.GetMethod('Ingredients')
$fishing = $catalog.GetMethod('Fishing')
$route = $Dll.GetType('StardewCompanion.FishSeasons', $true).GetMethod('Route')
$resolve = $Dll.GetType('StardewCompanion.Orders', $true).GetMethod('Resolve')
$emptyStock = [Activator]::CreateInstance($Dll.GetType('StardewCompanion.Stock', $true))

function Test-RecipeRow([string]$Row) {
    $raw = $Row.Split('/')[0]
    $parts = $raw.Trim() -split '\s+'
    $expected = 0
    for ($i = 0; $i -lt $parts.Count; $i += 2) {
        # The game defaults a missing final quantity to one.
        $expected += if ($i + 1 -lt $parts.Count) { [int]$parts[$i + 1] } else { 1 }
    }
    $needs = $ingredients.Invoke($null, [object[]]@($raw, $emptyStock))
    $total = 0
    foreach ($need in $needs) {
        if (!$need.Item1 -or $need.Item2 -lt 1 -or $need.Item3 -ne $need.Item2) {
            throw 'Invalid ingredient or incorrect deficit for empty stock.'
        }
        $total += $need.Item2
    }
    if (!$needs.Count -or $total -ne $expected) { throw 'Ingredient totals differ from the source row.' }
}

function Test-FishRow([string]$Row, $Spawn) {
    $fields = $Row.Split('/')
    $season = $null
    if ($null -ne $Spawn.Season) { $season = $Spawn.Season.ToString() }
    $argsForFish = [object[]]@($fields, $season, [int]$Spawn.MinFishingLevel, [string]$Spawn.Condition,
        [bool]$Spawn.IgnoreFishDataRequirements, [bool]$Spawn.RequireMagicBait, 'summer', 'summer', 1100, 8, $true, 'Rain')
    $window = $fishing.Invoke($null, $argsForFish)
    $terms = $route.Invoke($null, [object[]]@($season, [string]$Spawn.Condition, $true, $true,
        [bool]$Spawn.RequireMagicBait, $fields, [bool]$Spawn.IgnoreFishDataRequirements, [int]$Spawn.MinFishingLevel, 8))
    if ($terms.Mask -lt 0 -or $terms.Mask -gt 15 -or
        ($season -and ($terms.Mask -band (15 -bxor (1 -shl [int]$Spawn.Season))) -ne 0) -or
        ($terms.Preview -and (!$terms.Mask -or $Spawn.MinFishingLevel -gt 8 -or $Spawn.RequireMagicBait))) {
        throw 'A seasonal route contradicted the spawn requirements.'
    }
    $state = $window.Item1.ToString()
    if ($state -notin 'Now','Today','Check','Blocked') { throw 'Unexpected fishing state.' }
    if (($season -and $season -ne 'Summer' -or $Spawn.MinFishingLevel -gt 8) -and $state -ne 'Blocked') {
        throw 'A fishing route ignored a mandatory season or skill.'
    }
    if (!$Spawn.IgnoreFishDataRequirements -and !$Spawn.RequireMagicBait -and
        ($fields[7] -eq 'sunny' -or [int]$fields[12] -gt 8) -and $state -ne 'Blocked') {
        throw 'A fishing route ignored generic weather or skill requirements.'
    }
    # A second synthetic case deliberately satisfies every generic requirement.
    # Only exercise this assertion for rows with no destination-specific gates.
    if (!$Spawn.Condition -and !$Spawn.RequireMagicBait -and !$Spawn.IgnoreFishDataRequirements) {
        if ($season) { $argsForFish[6] = $argsForFish[7] = $season }
        $argsForFish[8] = [int]($fields[5].Trim() -split '\s+')[0]
        $argsForFish[9] = [Math]::Max([int]$Spawn.MinFishingLevel, [int]$fields[12])
        $argsForFish[10] = $fields[7] -eq 'rainy'
        $argsForFish[11] = if ($argsForFish[10]) { 'Rain' } else { 'Sun' }
        if ($fishing.Invoke($null, $argsForFish).Item1.ToString() -ne 'Now') {
            throw 'A standard fish window was closed at its opening boundary.'
        }
    }
}

$recipes = $routes = $packRecipes = $packFish = $files = 0
foreach ($asset in 'CookingRecipes','CraftingRecipes') {
    $data = $Content.Load[System.Collections.Generic.Dictionary[string,string]]("Data/$asset")
    foreach ($row in $data.Values) {
        Test-RecipeRow $row
        $recipes++
    }
}
$fish = $Content.Load[System.Collections.Generic.Dictionary[string,string]]('Data/Fish')
$locations = $Content.Load[System.Collections.Generic.Dictionary[string,StardewValley.GameData.Locations.LocationData]]('Data/Locations')
foreach ($spawn in $locations.Values.Fish) {
    if (!$spawn.ItemId) { continue }
    $id = $spawn.ItemId -creplace '^\(O\)', ''
    if (!$fish.ContainsKey($id) -or $fish[$id].Split('/')[1] -eq 'trap') { continue }
    Test-FishRow $fish[$id] $spawn
    $routes++
}
if (!$recipes -or !$routes) { throw 'Expected vanilla recipe and fish fixtures.' }
# Use the installed warm-season fish and six-day crop as end-to-end calendar examples.
$fromMask = $Dll.GetType('StardewCompanion.SeasonWindow', $true).GetMethod('FromMask')
foreach ($map in 'Town','Forest') {
    $sunfish = @($locations[$map].Fish | Where-Object ItemId -eq '(O)145')
    if (!$sunfish.Count) { throw "No ordinary sunfish route in $map." }
    foreach ($spawn in $sunfish) {
        $terms = $route.Invoke($null, [object[]]@($null, [string]$spawn.Condition, $true, $true,
            [bool]$spawn.RequireMagicBait, $fish['145'].Split('/'), [bool]$spawn.IgnoreFishDataRequirements, [int]$spawn.MinFishingLevel, 8))
        $fall = $fromMask.Invoke($null, @($terms.Mask, 2, 28, 0, $terms.Preview))
        $winter = $fromMask.Invoke($null, @($terms.Mask, 3, 26, 0, $terms.Preview))
        if ($terms.Mask -ne 3 -or $fall.CanPreview(28,7) -or !$winter.CanPreview(26,7) -or $winter.Label -ne 'Spring') {
            throw "Incorrect sunfish season or preview for $map."
        }
    }
}
$crops = $Content.Load[System.Collections.Generic.Dictionary[string,StardewValley.GameData.Crops.CropData]]('Data/Crops')
$beets = $crops['494']
$duration = [int]($beets.DaysInPhase | Measure-Object -Sum).Sum
$seasons = 0
foreach ($season in $beets.Seasons) { $seasons = $seasons -bor (1 -shl [int]$season) }
$early = $fromMask.Invoke($null, @($seasons,1,27,$duration,$true))
$last = $fromMask.Invoke($null, @($seasons,1,28,$duration,$true))
if ($early.CanPreview(27,7) -or !$last.CanPreview(28,7) -or $last.Finish -ne 7 -or $last.Label -ne 'Fall') {
    throw 'Beet forecast did not account for growth time.'
}
Write-Output 'Seasonal examples passed for Town and Forest sunfish and outdoor beets.'
$cooking = $Content.Load[System.Collections.Generic.Dictionary[string,string]]('Data/CookingRecipes')
$tv = $Content.Load[System.Collections.Generic.Dictionary[string,string]]('Data/TV/CookingChannel')
foreach ($episode in $tv.GetEnumerator()) {
    if (!$cooking.ContainsKey($episode.Value.Split('/')[0]) -or
        !$catalog.GetMethod('Broadcast').Invoke($null, [object[]]@([int]$episode.Key))) {
        throw 'Missing cooking recipe or broadcast date.'
    }
}

# Inspect raw data shapes, including alternate patch branches. These are not effective save-specific counts.
$optional = @(
    'Stardew Valley Expanded\[CP] Stardew Valley Expanded\code\Items\CookingRecipes.json'
    'Stardew Valley Expanded\[CP] Stardew Valley Expanded\code\Items\CraftingRecipes.json'
    'Stardew Valley Expanded\[CP] Stardew Valley Expanded\code\Other\Fish.json'
    'Ridgeside Village\[CP] Ridgeside Village\Data\Objects\Recipes.json'
    'Ridgeside Village\[CP] Ridgeside Village\Data\Fish\FishData.json'
    "[CP] Adventurer's Guild Expanded for 1.6\Data\recipes.json"
)
foreach ($path in $optional) {
    $file = Join-Path $GamePath "Mods\$path"
    if (!(Test-Path -LiteralPath $file -PathType Leaf)) { continue }
    $pack = Get-Content -LiteralPath $file -Raw | ConvertFrom-Json -AsHashtable
    $files++
    foreach ($patch in $pack.Changes) {
        if ($patch.Action -ne 'EditData' -or !$patch.Entries) { continue }
        foreach ($row in $patch.Entries.Values) {
            if ($row -isnot [string]) { continue }
            if ($patch.Target -in 'Data/CookingRecipes','Data/CraftingRecipes') {
                Test-RecipeRow $row
                $packRecipes++
            } elseif ($patch.Target -eq 'Data/Fish' -and $row.Split('/')[1] -ne 'trap') {
                # Generic fish requirements with an invented unrestricted spawn.
                Test-FishRow $row $null
                $packFish++
            }
        }
    }
}
Write-Output "Checked $recipes vanilla recipes, $($tv.Count) cooking broadcasts, $routes fishing spawns, $packRecipes pack recipes and $packFish pack fish rows from $files of $($optional.Count) optional files."

# Exercise actual placeholders with synthetic choices. No item is created and no selection is rolled.
$orders = $Content.Load[System.Collections.Generic.Dictionary[string,StardewValley.GameData.SpecialOrders.SpecialOrderData]]('Data/SpecialOrders')
$strings = $Content.Load[System.Collections.Generic.Dictionary[string,string]]('Strings/SpecialOrderStrings')
$noChoice = [Func[string,string]]{ param($key) return [System.Management.Automation.Language.NullString]::Value }
$itemName = [Func[string,string]]{
    param($key)
    if ($items.ContainsKey($key)) { return $items[$key] }
    return [System.Management.Automation.Language.NullString]::Value
}
$selected = [Func[string,string]]{
    param($key)
    if ($choices.ContainsKey($key)) { return $choices[$key] }
    return [System.Management.Automation.Language.NullString]::Value
}
$tested = $unresolved = $nested = 0
foreach ($order in $orders.Values) {
    $choices = @{}
    $items = @{}
    $replacements = @{}
    $nestedChoices = @{}
    foreach ($element in $order.RandomizedElements) {
        if (!$element.Values.Count) { continue }
        $shape = $element.Values[0].Value
        if ($shape.StartsWith('PICK_ITEM ')) {
            $items[$element.Name] = 'Example item'
            foreach ($field in 'Text','TextPlural','TextPluralCapitalized') {
                $replacements['{' + $element.Name + ':' + $field + '}'] = 'Example item'
            }
        }
        elseif ($shape.Contains('|')) {
            $parts = $shape.Split('|')
            for ($i = 1; $i -lt $parts.Length; $i += 2) {
                $parts[$i] = "Example$i"
                $replacements['{' + $element.Name + ':' + $parts[$i - 1] + '}'] = $parts[$i]
            }
            $choices[$element.Name] = $parts -join '|'
        }
        else {
            $choices[$element.Name] = 'Example choice'
            $replacements['{' + $element.Name + '}'] = 'Example choice'
            foreach ($option in $element.Values) {
                $translation = $strings[$option.Value.Trim('[',']')]
                if ($translation -like '*{*') { $nestedChoices[$translation] = $element.Name }
            }
        }
    }
    foreach ($raw in @($order.Name, $order.Text) + $order.Objectives.Text + $order.Objectives.RequiredCount) {
        if (!$raw) { continue }
        $text = [string]$raw
        if ($text -match '^\[(.+)\]$') { $text = $strings[$Matches[1]] }
        if (!$text -or !$text.Contains('{')) { continue }
        $expected = $text
        foreach ($pair in $replacements.GetEnumerator()) { $expected = $expected.Replace($pair.Key, $pair.Value) }
        $withChoice = $resolve.Invoke($null, [object[]]@($text, $itemName, $selected))
        if ($withChoice -cne $expected -or $withChoice -match '[{}|]') { throw 'Special order substitution failed.' }
        $tested++
        if ($null -ne $resolve.Invoke($null, [object[]]@($text, $noChoice, $noChoice))) {
            throw 'Missing special order choice was treated as known.'
        }
        $unresolved++
        foreach ($pair in $nestedChoices.GetEnumerator()) {
            $token = '{' + $pair.Value + '}'
            if (!$text.Contains($token)) { continue }
            $choices[$pair.Value] = $pair.Key
            $expanded = $text.Replace($token, $pair.Key)
            foreach ($sub in $replacements.GetEnumerator()) { $expanded = $expanded.Replace($sub.Key, $sub.Value) }
            $result = $resolve.Invoke($null, [object[]]@($text, $itemName, $selected))
            # A single-pass resolver must decline nested tokens rather than leaking raw syntax.
            if ($null -ne $result -and $result -cne $expanded) { throw 'Unsafe nested order choice.' }
            $choices[$pair.Value] = 'Example choice'
            $nested++
        }
    }
}
if (!$tested) { throw 'No vanilla special order placeholders were exercised.' }
Write-Output "Checked $tested special order templates, $unresolved missing-choice cases and $nested nested choices across $($orders.Count) orders."
