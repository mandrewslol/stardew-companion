# Inspect the installed patch selectors and data, without evaluating a patch
# or using the presence of a town map as evidence of a player's event history.
function Assert-ExpandedFish([string]$root) {
    $kitty = 'FlashShifter.StardewValleyExpandedCP_Kittyfish'
    $razor = 'FlashShifter.StardewValleyExpandedCP_Razor_Trout'
    $objects = New-StringSet
    $fish = New-StringSet
    foreach ($file in 'code/Items/Objects.json', 'code/Other/Fish.json') {
        $data = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
        foreach ($patch in $data['Changes']) {
            if ([string]$patch['Target'] -notin 'Data/Objects', 'Data/Fish' -or $null -eq $patch['Entries']) { continue }
            foreach ($id in $kitty, $razor) {
                $entry = $patch['Entries'][$id]
                if ($null -eq $entry) { continue }
                Assert-Story ([string]$patch['Action'] -eq 'EditData' -and $null -eq $patch['TargetField']) "Expanded fish entry $id"
                if ([string]$patch['Target'] -eq 'Data/Objects') {
                    $excluded = $id -ceq $razor
                    Assert-Story ($objects.Add($id) -and $null -eq $patch['When'] -and
                        [string]$entry['Type'] -ceq 'Fish' -and [int]$entry['Category'] -eq -4 -and
                        [string]$entry['ExcludeFromFishingCollection'] -eq [string]$excluded -and
                        [string]$entry['ExcludeFromShippingCollection'] -eq [string]$excluded) "Expanded collection inclusion $id"
                    continue
                }
                $fields = ([string]$entry).Split('/')
                $level = if ($id -ceq $kitty) { 8 } else { 10 }
                Assert-Story ($fish.Add($id) -and $fields[5] -ceq '600 2600' -and
                    $fields[7] -ceq 'both' -and [int]$fields[12] -eq $level) "Expanded catch requirements $id"
                $when = $patch['When']
                if ($id -ceq $kitty) {
                    Assert-Story ($null -eq $when) 'Kittyfish definition available before the spawn unlock'
                } else {
                    Assert-Story ($null -ne $when -and @($when.Properties()).Count -eq 1 -and
                        [string]$when['HasSeenevent'] -ceq '5553210') 'Razor Trout personal definition gate'
                }
            }
        }
    }
    Assert-Story ($objects.Count -eq 2 -and $fish.Count -eq 2) 'Expanded objects and catch definitions'

    $sites = @{
        'Town' = @($razor, '', 'PLAYER_HAS_SEEN_EVENT Current 1056732')
        'Custom_BlueMoonVineyard' = @($razor, 'River', 'PLAYER_HAS_SEEN_EVENT Current 1056732')
        'Custom_ShearwaterBridge' = @($kitty, '', 'LOCATION_Season Here Fall Winter, PLAYER_HAS_SEEN_EVENT Current 69069247')
    }
    $seen = New-StringSet
    $file = 'code/Locations/LocationsData.json'
    $data = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
    foreach ($patch in $data['Changes']) {
        $path = $patch['TargetField']
        if ([string]$patch['Target'] -ne 'Data/Locations' -or $null -eq $path -or
            [string]$path[1] -ne 'Fish' -or $null -eq $patch['Entries']) { continue }
        $map = [string]$path[0]
        foreach ($row in $patch['Entries'].Properties()) {
            $spawn = $row.Value
            $item = [string]$spawn['ItemId']
            if ($row.Name -cnotin $kitty, $razor -and $item -cnotin "(O)$kitty", "(O)$razor") { continue }
            Assert-Story ($sites.Keys -ccontains $map -and $seen.Add($map) -and
                [string]$patch['Action'] -eq 'EditData' -and $null -eq $patch['When']) "Expanded fish site $map"
            $id, $area, $condition = $sites[$map]
            Assert-Story ($row.Name -ceq $id -and [string]$spawn['Id'] -ceq $id -and $item -ceq "(O)$id" -and
                [string]$spawn['Condition'] -ceq $condition -and [string]$spawn['FishAreaID'] -ceq $area -and
                @($spawn.Properties()).Count -eq (3 + [int]($area -ne ''))) "Expanded personal spawn and fishing area $map"
        }
    }
    Assert-Story ($seen.Count -eq $sites.Count) 'Expanded personal fishing sites'

    # Two independent contains selectors require Willy AND either story branch.
    # The host-only Town marker is separate from the personal Emporium visit.
    $events = @{
        '1054932' = @('Farm', '1054932/z winter/t 1000 1800', @{ 'Query: {{SkillLevel:Fishing}} >= 5' = 'true' })
        '69069247' = @('Town', '69069247/z spring/z summer/z winter', @{
            'HasSeenEvent |contains=1054932' = 'true'
            'HasSeenEvent |contains=908079, 7775926' = 'true'
        })
        '5553210' = @('Town', '5553210/H', @{ 'HasSeenEvent' = '6665297' })
        '5553214' = @('Custom_JojaEmporium', '5553214', @{})
        '1056732' = @('Town', '1056732/t 900 1400/w sunny', @{ 'HasSeenEvent' = '5553214' })
        '1056733' = @('Beach', "1056733/e 1056732/i $razor", @{})
    }
    $seen = New-StringSet
    foreach ($file in 'code/NPCs/Willy.json', 'code/NPCs/Camilla.json', 'code/NPCs/Morris.json') {
        $data = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
        foreach ($patch in $data['Changes']) {
            if ([string]$patch['Target'] -notlike 'Data/Events/*' -or $null -eq $patch['Entries']) { continue }
            foreach ($row in $patch['Entries'].Properties()) {
                $id = $row.Name.Split('/')[0]
                if (!$events.ContainsKey($id)) { continue }
                $map, $key, $selectors = $events[$id]
                Assert-Story ($seen.Add($id) -and [string]$patch['Action'] -eq 'EditData' -and
                    [string]$patch['Target'] -eq "Data/Events/$map" -and $row.Name -ceq $key) "Expanded fishing event $id"
                $when = $patch['When']
                if (!$selectors.Count) {
                    Assert-Story ($null -eq $when) "Expanded fishing event $id has no patch condition"
                    continue
                }
                Assert-Story ($null -ne $when -and @($when.Properties()).Count -eq $selectors.Count) "Expanded event selector count $id"
                foreach ($selector in $selectors.Keys) {
                    Assert-Story ([string]$when[$selector] -eq $selectors[$selector]) "Expanded event $id selector $selector"
                }
            }
        }
    }
    Assert-Story ($seen.Count -eq $events.Count) 'Expanded fishing story gates'

    $seen = New-StringSet
    $file = 'code/Locations/MapPatches.json'
    $data = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
    foreach ($patch in $data['Changes']) {
        if ([string]$patch['Target'] -ne 'Maps/Town' -or [string]$patch['Action'] -ne 'Load') { continue }
        $town = [string]$patch['FromFile']
        $joja = $town -ceq 'Assets/Maps/Locations/Town_Joja.tmx'
        $when = $patch['When']
        Assert-Story (($joja -or $town -ceq 'Assets/Maps/Locations/Town.tmx') -and $seen.Add($town) -and
            $null -ne $when -and @($when.Properties()).Count -eq 1 -and
            [string]$when['HasSeenEvent: hostPlayer|contains=5553210'] -eq [string]$joja) 'Expanded host town variant'
    }
    Assert-Story ($seen.Count -eq 2) 'Expanded town variants'
}
