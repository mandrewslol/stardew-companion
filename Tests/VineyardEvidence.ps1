# SVE 1.15.11. Read the actual choice rows separately from their affirmative
# forks. Seeing the prompt is not proof of consent or a recorded refusal.
function Assert-Vineyard([string]$root) {
    $manifest = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root 'manifest.json'))) 'vineyard manifest'
    Assert-Story ([string]$manifest['UniqueID'] -ceq 'FlashShifter.StardewValleyExpandedCP' -and
        [string]$manifest['Version'] -ceq '1.15.11') 'Expanded vineyard version'
    $files = 'code/NPCs/Apples.json','code/OtherEvents/Aurora.json','code/OtherEvents/EnchantedGrove.json','code/OtherEvents/SpecialOrder.json'
    $content = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root 'content.json'))) 'vineyard includes'
    $forest = 'Assets/Maps/NewLocations/ForestWest.tbin'
    $interiors = @{
        Custom_AuroraVineyard = 'Assets/Maps/NewLocations/AuroraVineyard.tbin'
        Custom_AuroraVineyardRefurbished = 'assets/Maps/NewLocations/AuroraVineyardRefurbished.tbin'
    }
    $registered = New-StringSet
    foreach ($row in $content['CustomLocations']) {
        $name = [string]$row['Name']
        if (!$interiors.ContainsKey($name)) { continue }
        Assert-Story ($registered.Add($name) -and [string]$row['FromMapFile'] -ceq $interiors[$name] -and
            $null -eq $row['When']) "vineyard interior registration $name"
    }
    $index = 0
    foreach ($include in $content['Changes']) {
        if ([string]$include['Action'] -eq 'Load' -and [string]$include['Target'] -eq 'Maps/Custom_ForestWest') {
            Assert-Story ($registered.Add('Custom_ForestWest') -and [string]$include['FromFile'] -ceq $forest -and
                $null -eq $include['When']) 'vineyard exterior registration'
        }
        if ([string]$include['Action'] -ne 'Include') { continue }
        foreach ($path in ([string]$include['FromFile']).Split(',')) {
            if ($path.Trim() -notin $files) { continue }
            Assert-Story ($path.Trim() -eq $files[$index] -and $null -eq $include['When'] -and
                $null -eq $include['Enabled']) 'Expanded vineyard include order'
            $index++
        }
    }
    Assert-Story ($index -eq $files.Length) 'Apples, Aurora, Grove and order patches included'
    Assert-Story ($registered.Count -eq 3) 'both vineyard interiors and Forest West registered'
    $farmable = 'assets/Maps/MapPatches/ForestWest_Farmable.tbin'
    $overgrown = 'assets/Maps/MapPatches/ForestWest_OvergrownVineyard.tbin'
    $farmGates = 'HasSeenEvent: anyPlayer| contains=746153084','HasFlag: anyPlayer| contains=PlayerWantsAuroraVineyard'
    $doors = 0
    $repair = @{ 'HasSeenEvent |contains=908075' = 'true'; 'HasSeenEvent |contains=7776010' = 'true' }
    $purchase = @{ 'HasSeenEvent |contains=5553214' = 'true'; 'HasSeenEvent |contains=8050109' = 'true'
        'HasFlag |contains=Island_Resort' = 'true' }
    $member = @{ 'HasFlag |contains=jojaMember' = 'true' }
    $late = @{ MatureEvents = 'true'; 'HasSeenEvent|contains=746153086' = 'true' }
    $events = [ordered]@{
        '7776006/f Apples 2000' = @('Custom_ForestWest', @{})
        '7776007/e 7776006' = @('Custom_AuroraVineyard', @{})
        '77760017/f Apples 2500/e 7776007/k 7776008' = @('Forest', @{})
        '7776008/f Apples 2500/e 77760017' = @('Custom_JunimoWoods', @{})
        '7776009/e 7776008' = @('Custom_AuroraVineyard', @{})
        '7776010' = @('FarmHouse', @{ 'HasSeenEvent |contains=7776009' = 'true' })
        '7776011/w sunny' = @('Farm', $repair)
        '7776011_RepairAuroraVineyard' = @('Farm', $repair)
        '7776012/' = @('Custom_ForestWest', @{ HasFlag = 'PlayerWantsAuroraVineyard' })
        '746153081/e 6663408/u 2 9 16 23/t 600 1100/w sunny/H' = @('Farm', $purchase)
        '746153081_PurchasedAuroraVineyard' = @('Farm', $purchase)
        '746153082' = @('Town', @{ HasFlag = 'PlayerWillBuyAuroraVineyard' })
        '746153083/e 746153082/H' = @('JojaMart', @{})
        '746153084/t 600 1000/H' = @('Farm', @{ HasFlag = 'AuroraVineyardDeedOfLand' })
        '746153085/w sunny/t 2200 2600/n VineyardIsBeingFixedTomorrow/e 746153084/k 746153086/H' = @('FarmHouse', @{})
        '746153085/w rainy/t 2200 2600/n VineyardIsBeingFixedTomorrow/e 746153084/k 746153086/H' = @('FarmHouse', @{})
        '746153086/H' = @('Custom_AuroraVineyardRefurbished', $member)
        '746153087/w sunny/t 2000 2600' = @('Custom_ForestWest', $late)
        '746153087/w rainy/t 2000 2600' = @('Custom_ForestWest', $late)
        '908075/e 908072' = @('Custom_AuroraVineyard', @{ 'Relationship:Apples' = 'Friendly' })
        '908075/e 908072/f Apples 10' = @('Custom_AuroraVineyard', @{})
        '908090/e 908072' = @('Custom_AuroraVineyardRefurbished', $member)
        '77759254/e 191393/e 1000037/j 138/t 600 2400/H' = @('FarmHouse', @{})
        '77759294/e 77759254/k 7775927/H' = @('Custom_AuroraVineyard', @{})
        '7775926/e 77759294/k 908078/H' = @('Forest', @{})
        '7775926/e 77759294/e 908078/H' = @('Forest', @{})
        '7775925/e 7775926/H' = @('FarmHouse', @{ HasFlag = 'ApplesNowHappy' })
        '7775927/e 7775925/H' = @('Custom_AuroraVineyard', @{})
    }
    $keys = @($events.Keys)
    $ids = New-StringSet
    foreach ($key in $keys) { [void]$ids.Add($key.Split('/')[0]) }
    $index = 0
    $orders = New-StringSet
    foreach ($file in $files) {
        $doc = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
        foreach ($patch in $doc['Changes']) {
            $target = [string]$patch['Target']
            $source = [string]$patch['FromFile']
            if ($source -in $farmable,$overgrown) {
                $area = $patch['ToArea']
                $when = $patch['When']
                Assert-Story ($target -eq 'Maps/Custom_ForestWest' -and [string]$patch['Action'] -ceq 'EditMap' -and
                    [string]$patch['Update'] -ceq 'OnLocationChange' -and $null -eq $patch['FromArea'] -and
                    $null -eq $patch['Enabled']) "vineyard entrance patch $source"
                if ($source -eq $farmable) {
                    Assert-Story ($doors -lt 2 -and @($when.Properties()).Count -eq 1 -and
                        [string]$when[$farmGates[$doors]] -eq 'true' -and [int]$area['X'] -eq 40 -and
                        [int]$area['Y'] -eq 9 -and [int]$area['Width'] -eq 37 -and [int]$area['Height'] -eq 29) "shared vineyard repair $doors"
                } else {
                    Assert-Story ($doors -eq 2 -and @($when.Properties()).Count -eq 2 -and
                        [string]$when['HasSeenEvent |contains=7775925'] -eq 'true' -and
                        [string]$when['HasFlag |contains=PlayerWantsAuroraVineyard'] -eq 'false' -and
                        [int]$area['X'] -eq 50 -and [int]$area['Y'] -eq 8 -and [int]$area['Width'] -eq 18 -and
                        [int]$area['Height'] -eq 14) 'later personal overgrown entrance patch'
                }
                $doors++
            }
            if ($target -eq 'Data/SpecialOrders' -and $null -ne $patch['Entries']) {
                foreach ($name in 'Apples','MorrisTod3') {
                    $order = $patch['Entries'][$name]
                    if ($null -eq $order) { continue }
                    Assert-Story ($orders.Add($name) -and [string]$patch['Action'] -ceq 'EditData' -and
                        [string]$patch['Update'] -ceq 'OnLocationChange' -and $null -eq $patch['When'] -and
                        $null -eq $patch['Enabled'] -and $null -eq $patch['TargetField'] -and
                        [string]$order['OrderType'] -ceq 'StardewValleyExpanded' -and [string]$order['Duration'] -ceq 'Month' -and
                        [string]$order['Repeatable'] -eq 'false' -and !$order['Condition'] -and !$order['SpecialRule'].ToString() -and
                        $order['Objectives'].Count -eq 1) "vineyard team order $name"
                    # StoryAudit also checks these rule pairs against the installed code module's handler table.
                    $objective = $order['Objectives'][0]
                    $reward = $order['Rewards'][0]
                    Assert-Story ([string]$reward['Type'] -ceq 'Mail') "vineyard order mail $name"
                    if ($name -ceq 'Apples') {
                        Assert-Story ((Read-Rule OrderStart $name) -ceq '7775926' -and (Read-Rule OrderEnd $name) -ceq '7775927' -and
                            [string]$order['RequiredTags'] -ceq 'event_77759294, !event_7775927' -and
                            [string]$order['Requester'] -ceq 'Apples' -and [string]$objective['Type'] -ceq 'Donate' -and
                            [string]$objective['RequiredCount'] -ceq '200' -and [string]$objective['Data']['AcceptedContextTags'] -ceq 'item_starfruit' -and
                            [string]$objective['Data']['DropBox'] -ceq 'ApplesJunimoTile' -and
                            [string]$objective['Data']['DropBoxGameLocation'] -ceq 'Custom_AuroraVineyard' -and
                            $order['Rewards'].Count -eq 2 -and [string]$order['Rewards'][1]['Type'] -ceq 'Friendship' -and
                            [string]$reward['Data']['MailReceived'] -ceq 'ApplesNowHappy' -and
                            [string]$reward['Data']['Host'] -eq 'true') 'Apples donation, team hook and host mail'
                    } else {
                        Assert-Story ((Read-Rule OrderStart $name) -ceq '746153083' -and (Read-Rule OrderEnd $name) -ceq '746153084' -and
                            [string]$order['RequiredTags'] -ceq 'event_746153081' -and [string]$order['Requester'] -ceq 'MorrisTod' -and
                            [string]$objective['Type'] -ceq 'Deliver' -and [string]$objective['RequiredCount'] -ceq '1' -and
                            [string]$objective['Data']['TargetName'] -ceq 'MorrisTod' -and
                            [string]$objective['Data']['AcceptedContextTags'] -ceq 'item_aurora_vineyard_property_deed' -and
                            $order['Rewards'].Count -eq 1 -and @($reward['Data'].Properties()).Count -eq 1 -and
                            [string]$reward['Data']['MailReceived'] -ceq 'AuroraVineyardDeedOfLand') 'deed handoff, team hook and reward'
                    }
                }
            }
            if ($target -notlike 'Data/Events/*' -or $null -eq $patch['Entries']) { continue }
            foreach ($row in $patch['Entries'].Properties()) {
                $key = $row.Name
                $id = $key.Split('/')[0]
                if (!$ids.Contains($id) -and !$ids.Contains($id.Split('_')[0])) { continue }
                Assert-Story ($key -ceq $keys[$index] -and [string]$patch['Action'] -ceq 'EditData' -and
                    $target -eq "Data/Events/$($events[$key][0])" -and $null -eq $patch['Enabled'] -and
                    $null -eq $patch['TargetField']) "vineyard event key, order and location $key"
                $index++
                $when = $patch['When']
                $expected = $events[$key][1]
                if (!$expected.Count) { Assert-Story ($null -eq $when) "no additional vineyard gate $key" }
                else {
                    Assert-Story ($null -ne $when -and @($when.Properties()).Count -eq $expected.Count) "vineyard gate count $key"
                    foreach ($name in $expected.Keys) {
                        $value = [string]$when[$name]
                        if ($expected[$name] -eq 'true') { $value = $value.ToLowerInvariant() }
                        Assert-Story ($value -ceq $expected[$name]) "vineyard gate $key $name"
                    }
                }
                $update = if ($id -in '7776012','746153082') { 'OnLocationChange' } else { '' }
                $body = [string]$row.Value
                Assert-Story ([string]$patch['Update'] -ceq $update -and
                    $body.Contains('/broadcastEvent/') -eq $id.StartsWith('777592')) "vineyard patch timing and scope $key"
                if ($id -eq '7776011') {
                    Assert-Story ($body.Contains('/question fork0 "{{i18n:Apples.AuroraRestore.05}}"/fork 7776011_RepairAuroraVineyard/')) 'Apples choice'
                } elseif ($id -eq '746153081') {
                    Assert-Story ($body.Contains('/question fork0 "{{i18n:Joja.Aurora1.03}}"/fork 746153081_PurchasedAuroraVineyard/')) 'Morris choice'
                } elseif ($id -eq '746153082') {
                    $parts = $body.Split('/')
                    Assert-Story ($parts.Length -eq 4 -and $parts[0] -ceq 'none' -and $parts[1] -cmatch '^-\d+ -\d+$' -and
                        $parts[2] -cmatch '^MorrisTod -\d+ -\d+ \d$' -and $parts[3] -ceq 'end') 'silent Town visit'
                } elseif ($id -eq '746153084') {
                    Assert-Story ($body.Contains('/addMailReceived VineyardIsBeingFixedTomorrow/skippable/')) 'repair flag before skip'
                }
                $grant = switch ($id) {
                    '7776011_RepairAuroraVineyard' { 'addMailReceived PlayerWantsAuroraVineyard' }
                    '746153081_PurchasedAuroraVineyard' { 'addMailReceived PlayerWillBuyAuroraVineyard' }
                    '746153084' { 'addMailReceived VineyardIsBeingFixedTomorrow' }
                    default { '' }
                }
                $effects = $body.Split('/') -match '^(addMailReceived|mailReceived|addMailToTomorrow|removeMailReceived|addSpecialOrder|addQuest|triggerAction) '
                Assert-Story (($effects -join ',') -ceq $grant) "vineyard consent and progress effects $key"
            }
        }
    }
    Assert-Story ($index -eq $keys.Count -and $orders.Count -eq 2) 'vineyard choices, follow-ups, hooks and outcomes'

    # All three door actions land on [14,22]. Read each source separately.
    # Only the live map can settle overlapping personal and shared edits.
    Assert-Story ($doors -eq 3) 'two shared repair gates and one personal overgrown patch'
    $reader = [xTile.Format.FormatManager]::Instance
    $original = $reader.LoadMap((Join-Path $root $forest))
    $restored = $reader.LoadMap((Join-Path $root $farmable))
    $grown = $reader.LoadMap((Join-Path $root $overgrown))
    Assert-Story ([string]$original.GetLayer('Buildings').Tiles[58,17].Properties['Action'] -ceq
        'Warp 14 22 Custom_AuroraVineyard') 'original Forest West vineyard door'
    Assert-Story ([string]$restored.GetLayer('Buildings').Tiles[18,8].Properties['Action'] -ceq
        'Warp 14 22 Custom_AuroraVineyardRefurbished') 'restored door at offset 40,9'
    Assert-Story ([string]$grown.GetLayer('Buildings').Tiles[8,9].Properties['Action'] -ceq
        'LockedDoorWarp 14 22 Custom_AuroraVineyard 600 2600') 'overgrown door at offset 50,8'
    foreach ($name in $interiors.Keys) {
        $room = $reader.LoadMap((Join-Path $root $interiors[$name]))
        Assert-Story ([string]$room.Properties['Warp'] -cmatch '^14 23 Custom_ForestWest 58 18( |$)') "vineyard return $name"
    }
}
