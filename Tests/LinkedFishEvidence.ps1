# RSV 2.5.17. Join the donation tags to internal object names, then check
# the ordinary fishing windows independently of the pond reward.
function Assert-LinkedFish([string]$root) {
    # Missing season, ordinary maps, hours, difficulty. Map names omit the CP prefix.
    $expected = [ordered]@{
        Bladetail_Sturgeon      = 'spring', 'Ridge RidgeFalls',          '1200 1600', 69
        Caped_Tree_Frog         = 'winter', 'Ridge',                     '700 1200',  30
        Cardia_Septal_Jellyfish = 'summer', 'RidgeForest',               '2000 2600', 69
        Crimson_Spiked_Clam     = 'fall',   'RidgeForest',               '1000 1600', 69
        Fairytale_Lionfish      = 'winter', 'RidgeFalls',                '1100 2000', 69
        Fixer_Eel               = 'spring', 'RidgesideVillage SummitFarm','1400 1900', 69
        Golden_Rose_Fin         = 'summer', 'RidgeFalls',                '700 1900',  69
        Harvester_Trout         = 'summer', 'RidgesideVillage SummitFarm','800 1600',  40
        Lullaby_Carp            = 'fall',   'RidgeFalls',                '1500 2600', 69
        Pebble_Back_Crab        = 'fall',   'RidgeForest',               '1500 2200', 30
    }
    $orders = Read-RidgePondData $root 'Data/SpecialOrders/SpecialOrders.json'
    $order = $null
    foreach ($patch in $orders['Changes']) {
        if ([string]$patch['Target'] -ceq 'Data/SpecialOrders' -and
            $null -ne $patch['Entries']['RSV.UntimedSpecialOrder.LinkedFishes']) {
            $order = $patch['Entries']['RSV.UntimedSpecialOrder.LinkedFishes']
        }
    }
    $tags = New-StringSet
    foreach ($goal in $order['Objectives']) {
        $tag = [string]$goal['Data']['AcceptedContextTags']
        Assert-Story ([string]$goal['Type'] -ceq 'Donate' -and [string]$goal['RequiredCount'] -ceq '1' -and
            $tag -cmatch '^item_[a-z_]+$' -and $tags.Add($tag)) "Linked Fishes single donation $tag"
    }
    Assert-Story ($tags.Count -eq $expected.Count) 'ten separate donations without a fresh catch counter'

    # OrderId uses the internal name, not the localized label or fish_* tags.
    $objects = Read-RidgePondData $root 'Data/Objects/Objects.json'
    $seen = New-StringSet
    $ids = @{}
    $sites = New-StringSet
    foreach ($patch in $objects['Changes']) {
        if ([string]$patch['Target'] -cne 'Data/Objects') { continue }
        foreach ($row in $patch['Entries'].Properties()) {
            $name = [string]$row.Value['Name']
            $suffix = $name.Replace(' ', '_')
            $tag = 'item_' + $suffix.ToLowerInvariant()
            if (!$tags.Contains($tag)) { continue }
            $id = 'Rafseazz.RSVCP_' + $suffix
            Assert-Story ($seen.Add($tag) -and $expected.Keys -ccontains $suffix -and $row.Name -ceq $id -and
                $null -eq $patch['When'] -and [string]$row.Value['Type'] -ceq 'Fish' -and
                [int]$row.Value['Category'] -eq -4) "Linked Fishes unique object $tag"
            $ids[$id] = $expected[$suffix]
            foreach ($map in $expected[$suffix][1].Split(' ')) {
                Assert-Story ($sites.Add("$id Custom_Ridgeside_$map")) "Linked Fishes distinct site $map"
            }
        }
    }
    Assert-Story ($ids.Count -eq 10 -and $sites.Count -eq 13) 'ten objects across thirteen non-pond spawns'

    # The personal event changes size ranges. Both sets of fishing data
    # keep the same hours, rod difficulty, weather and base level.
    $data = Read-RidgePondData $root 'Data/Fish/FishData.json'
    $windows = New-StringSet
    $pond = New-StringSet
    $missing = @{ spring = 0; summer = 0; fall = 0; winter = 0 }
    $counted = New-StringSet
    foreach ($patch in $data['Changes']) {
        if ([string]$patch['Target'] -ceq 'Data/Fish') {
            $when = $patch['When']
            if ($null -ne $when) {
                Assert-Story (@($when.Properties()).Count -eq 1 -and [string]$when['HasSeenEvent'] -ceq '75160380') 'personal size variant'
            }
            foreach ($id in $ids.Keys) {
                $fields = ([string]$patch['Entries'][$id]).Split('/')
                Assert-Story ($windows.Add("$id $($null -ne $when)") -and $fields.Length -ge 13 -and
                    [int]$fields[1] -eq $ids[$id][3] -and $fields[5] -ceq $ids[$id][2] -and
                    $fields[7] -ceq 'both' -and $fields[12] -ceq '0') "Linked Fishes catch requirements $id"
            }
        }
        if ([string]$patch['Target'] -cne 'Data/Locations') { continue }
        foreach ($map in $patch['Fields'].Properties()) {
            foreach ($spawn in $map.Value['Fish']) {
                $id = [string]$spawn['ItemId']
                if (!$ids.ContainsKey($id)) { continue }
                Assert-Story ($null -eq $patch['When'] -and $null -eq $patch['TargetField']) "Linked Fishes location edit $id"
                if ($map.Name -ceq 'Custom_Ridgeside_RidgePond') {
                    Assert-Story ($pond.Add($id) -and @($spawn.Properties()).Count -eq 1) "separate reward source $id"
                    continue
                }
                $absent = $ids[$id][0]
                $calendar = (@('spring','summer','fall','winter') -cne $absent) -join ' '
                Assert-Story ($sites.Remove("$id $($map.Name)") -and @($spawn.Properties()).Count -eq 2 -and
                    [string]$spawn['Condition'] -ceq "SEASON $calendar") "ordinary fishing season and map $id $($map.Name)"
                if ($counted.Add($id)) { $missing[$absent]++ }
            }
        }
    }
    Assert-Story ($windows.Count -eq 20 -and $pond.Count -eq 10 -and $sites.Count -eq 0 -and
        $missing.spring -eq 2 -and $missing.summer -eq 3 -and $missing.fall -eq 3 -and $missing.winter -eq 2) 'season gaps by species outside Ridge Pond'

    # The request to avoid the pond is narrative. The Donate counters above
    # establish no engine-side restriction on where the fish came from.
    $greeting = $order['RandomizedElements'][0]
    $repeat = $greeting['Values'][1]
    $key = 'RSV.SpecialOrder.LinkedFishes_Greeting1'
    $text = 'RSV.SpecialOrder.LinkedFishes_Text'
    Assert-Story ([string]$order['Text'] -ceq "[$text]" -and [string]$greeting['Name'] -ceq 'Greeting' -and
        $greeting['Values'].Count -eq 2 -and [string]$greeting['Values'][0]['RequiredTags'] -ceq '!LinkedFishesLetter' -and
        [string]$repeat['RequiredTags'] -ceq 'LinkedFishesLetter' -and [string]$repeat['Value'] -ceq "[$key]") 'repeat request selected by reward letter'
    $strings = Read-RidgePondData $root 'Data/SpecialOrders/SOStrings.json'
    $entries = $null
    foreach ($patch in $strings['Changes']) {
        if ([string]$patch['Target'] -ceq 'Strings/SpecialOrderStrings') { $entries = $patch['Entries'] }
    }
    $lang = Read-RidgePondData $root 'i18n/default.json'
    Assert-Story ([string]$entries[$text] -ceq "{{i18n:$text}}" -and [string]$entries[$key] -ceq "{{i18n:$key}}" -and
        ([string]$lang[$text]).Contains('{Greeting}') -and [string]$lang[$key] -match 'pond\s+without fishing from it') 'repeat greeting asks for sources outside the pond'
}
