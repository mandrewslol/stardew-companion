# Expanded 1.15.11. Assert-Vineyard checks the later keys, both portal
# alternatives, the restoration decision and doors. These are the earlier
# branches and the effects that a predecessor key alone cannot establish.
function Assert-Apples([string]$root) {
    $content = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root 'content.json'))) 'Apples includes'
    $tokens = 0
    foreach ($token in $content['DynamicTokens']) {
        if ([string]$token['Name'] -ine 'ApplesHere') { continue }
        Assert-Story ($null -eq $token['When'] -and
            [string]$token['Value'] -ceq '{{HasSeenEvent: currentPlayer, hostPlayer |contains=7775927}}') 'current or host Apples unlock'
        $tokens++
    }
    Assert-Story ($tokens -eq 1) 'one Apples unlock token'

    $schedules = 'Assets/CharacterFiles/Schedules/Apples/'
    $objects = 'code/Items/Objects.json'
    $powers = 'code/Items/Powers.json'
    $vendor = 'code/Shops/SVE/PurpleJunimoVendor.json'
    $files = @($objects, $powers, $vendor, 'code/Locations/MapPatches.json',
        ($schedules + 'Schedule.json'), ($schedules + 'SchedulePeaches.json'), ($schedules + 'ScheduleJunimoWoods.json'))
    $includes = @{}
    foreach ($patch in $content['Changes']) {
        if ([string]$patch['Action'] -ine 'Include') { continue }
        foreach ($path in ([string]$patch['FromFile']).Split(',')) {
            $file = $path.Trim()
            if ($file -notin $files) { continue }
            Assert-Story ($null -eq $patch['When'] -and $null -eq $patch['Enabled']) "Apples include $file"
            $includes[$file] = $true
        }
    }
    Assert-Story ($includes.Count -eq $files.Count) 'Apples schedule, room, object, power and shop files included'

    # A cutscene can move the actors to another room. Only its opening map
    # is a visit. A friendship answer is a fork of one scene, not a new trip.
    $visits = @{
        '7776001/f Apples 500' = 'Custom_ForestWest'
        '7776002/t 600 1700/w sunny/c 1' = 'Custom_ForestWest'
        '7776003/e 7776002/f Apples 1000/t 600 1700/w sunny' = 'Custom_ForestWest'
        '7776003_PlayWithApples' = 'Custom_ForestWest'
        '7776004/f Apples 1500/w sunny' = 'Farm'
        '7776005/e 7776004' = 'Custom_AuroraVineyard'
    }
    $effects = @{
        '7776001' = ''
        '7776002' = 'changeLocation Custom_AuroraVineyard,friendship Apples 50'
        '7776003' = 'fork 7776003_PlayWithApples,friendship Apples -125'
        '7776003_PlayWithApples' = 'friendship Apples 30'
        '7776004' = ''
        '7776005' = 'changeLocation Custom_ForestWest'
        '7776006' = ''
        '7776007' = 'changeLocation Custom_ApplesRoom'
        '77760017' = ''
        '7776008' = ''
        '7776009' = 'changeLocation Custom_ApplesRoom'
        '7776010' = ''
        '908075' = 'changeLocation Custom_ApplesRoom'
    }
    $seen = New-StringSet
    $portal = 0
    $flags = New-StringSet
    $overlays = @{
        'ApplesRoomStarfruitTree.tbin' = @('Custom_ApplesRoom','HasSeenEvent: anyPlayer|contains=7776006','true')
        'EnchantedGrove_ApplesRoomPatch.tbin' = @('Custom_ApplesRoom','HasSeenEvent: anyPlayer| contains=908075','true')
        'JunimoWoods_ApplesHome.tbin' = @('Custom_JunimoWoods','HasSeenEvent','7776012')
        'JunimoWoods_MotherStarfruitTree.tbin' = @('Custom_JunimoWoods','HasSeenEvent: anyPlayer| contains=7776012','true')
    }
    $fruit = 'FlashShifter.StardewValleyExpandedCP_Super_Starfruit'
    $shop = 'FlashShifter.StardewValleyExpandedCP_PurpleJunimoVendor'
    $power = 'FlashShifter.StardewValleyExpanded_StarfruitMastery'
    $shared = 'PLAYER_HAS_SEEN_EVENT Any 7776009'
    foreach ($file in @('code/NPCs/Apples.json','code/OtherEvents/EnchantedGrove.json') + $files) {
        $doc = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
        foreach ($patch in $doc['Changes']) {
            $target = [string]$patch['Target']
            $when = $patch['When']
            $rows = $patch['Entries']
            $edit = [string]$patch['Action'] -ceq 'EditData' -and $null -eq $patch['Enabled'] -and
                $null -eq $patch['TargetField'] -and $null -eq $patch['Update']
            if ($target -like 'Data/Events/*' -and $null -ne $rows) {
                foreach ($row in $rows.Properties()) {
                    $id = $row.Name.Split('/')[0]
                    if (!$effects.ContainsKey($id)) { continue }
                    $body = [string]$row.Value
                    if ($id -ceq '908075') { $portal++ }
                    else { Assert-Story ($seen.Add($id)) "unique Apples event or fork $id" }
                    if ($id -cmatch '^777600[1-5]($|_)') {
                        Assert-Story ($edit -and $visits.Keys -ccontains $row.Name -and
                            $target -ieq ('Data/Events/' + $visits[$row.Name])) "Apples entry $id"
                        if ($id -ceq '7776002') {
                            Assert-Story ($null -ne $when -and @($when.Properties()).Count -eq 1 -and
                                [string]$when['HasSeenEvent'] -ceq '7776001') 'personal two-heart marker'
                        } else { Assert-Story ($null -eq $when) "no additional Apples patch gate $id" }
                    }
                    $commands = $body.Split('/')
                    $changes = $commands -cmatch '^(friendship|fork|changeLocation|broadcastEvent|addItem\w*|removeItem|money|addMailReceived|addMailToTomorrow|addQuest|triggerAction)( |$)'
                    Assert-Story (($changes -join ',') -ceq $effects[$id]) "Apples locations, rewards and ownership $id"
                    if ($id -ceq '7776001') {
                        Assert-Story ($commands.Count -eq 5 -and $commands[0] -ceq 'none' -and
                            $commands[3] -ceq 'pause 50' -and $commands[4] -ceq 'end') 'silent two-heart visit'
                    } elseif ($id -ceq '7776003') {
                        Assert-Story ($body.Contains('/question fork0 "{{i18n:Apples.4hearts.04}}"/fork 7776003_PlayWithApples/')) 'play choice leads to separate answer'
                    }
                }
                continue
            }
            if ($target -ieq 'Data/Characters' -and $null -ne $rows -and $null -ne $rows['Apples']) {
                $npc = $rows['Apples']
                Assert-Story ($flags.Add('actor') -and $edit -and @($when.Properties()).Count -eq 1 -and
                    [string]$when['ApplesHere'] -eq 'true' -and [string]$npc['CanSocialize'] -eq 'true' -and
                    [string]$npc['CanBeRomanced'] -eq 'false' -and [string]$npc['PerfectionScore'] -eq 'true' -and
                    [string]$npc['SocialTab'] -ceq 'HiddenUntilMet') 'Apples friendship and Perfection eligibility'
            }
            if ($target -ieq 'Characters/schedules/Apples' -and $file.StartsWith($schedules)) {
                $moved = $file.EndsWith('ScheduleJunimoWoods.json')
                $peaches = $moved -or $file.EndsWith('SchedulePeaches.json')
                Assert-Story ($flags.Add($file) -and $edit -and @($when.Properties()).Count -eq 3 -and
                    [string]$when['ApplesHere'] -eq 'true' -and [string]$when['HasSeenEvent |contains=7776006'] -eq [string]$peaches -and
                    [string]$when['HasSeenEvent |contains=7776012'] -eq [string]$moved -and
                    ([string]$rows['spring']).Contains('Custom_JunimoWoods') -eq $moved) "personal schedule gate $file"
            }
            $source = [IO.Path]::GetFileName([string]$patch['FromFile'])
            if ($overlays.ContainsKey($source)) {
                $room, $selector, $value = $overlays[$source]
                Assert-Story ($flags.Add($source) -and $target -ceq "Maps/$room" -and
                    [string]$patch['Action'] -ceq 'EditMap' -and [string]$patch['Update'] -ceq 'OnLocationChange' -and
                    $null -eq $patch['Enabled'] -and @($when.Properties()).Count -eq 1 -and
                    [string]$when[$selector] -eq $value) "Apples room edit scope $source"
            }
            if ($target -ieq 'Data/Objects' -and $null -ne $patch['TargetField'] -and [string]$patch['TargetField'][0] -ceq '268') {
                Assert-Story ($flags.Add('price') -and [string]$patch['Action'] -ceq 'EditData' -and
                    $null -eq $patch['Enabled'] -and @($when.Properties()).Count -eq 1 -and
                    [string]$when['HasSeenEvent: anyPlayer| contains=7776009'] -eq 'true' -and [int]$rows['Price'] -eq 825) 'shared Starfruit base price'
            }
            if ($null -eq $rows) { continue }
            if ($target -ieq 'Data/Powers' -and $null -ne $rows[$power]) {
                Assert-Story ($flags.Add('power') -and $edit -and @($when.Properties()).Count -eq 1 -and
                    [string]$when['ApplesHere'] -eq 'true' -and [string]$rows[$power]['UnlockedCondition'] -ceq $shared) 'shared mastery after the vineyard visit'
            }
            if ($target -ieq 'Data/Objects' -and $null -ne $rows[$fruit]) {
                Assert-Story ($flags.Add('object') -and $edit -and $null -eq $when -and
                    [string]$rows[$fruit]['ExcludeFromShippingCollection'] -eq 'true' -and
                    [string]$rows[$fruit]['ContextTags'][0] -ceq 'propose_roommate_apples') 'optional roommate item outside shipping'
            }
            if ($target -ieq 'Data/Shops' -and $null -ne $rows[$shop]) {
                foreach ($item in $rows[$shop]['Items']) {
                    if ([string]$item['ItemId'] -cne $fruit) { continue }
                    Assert-Story ($flags.Add('stock') -and $edit -and $null -eq $when -and
                        [string]$item['Condition'] -ceq $shared -and [int]$item['Price'] -eq 80000 -and
                        [int]$item['AvailableStock'] -eq 1) 'shared shop unlock before the personal farmhouse notice'
                }
            }
        }
    }
    Assert-Story ($seen.Count -eq $effects.Count - 1 -and $portal -eq 2 -and
        $flags.Count -eq 8 + $overlays.Count) 'Apples visits, forks, schedules, rooms and rewards'
    Write-Output 'Apples friendship branches, portal alternatives, personal schedules and shared rewards verified.'
}
