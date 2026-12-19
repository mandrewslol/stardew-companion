# Read only included CP definitions. A schedule change for the whole farm
# doesn't prove the entering farmer saw either introduction.
function Assert-KiwiIncludes([string]$root, [string]$file, [string[]]$expected) {
    $doc = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
    $seen = New-StringSet
    foreach ($patch in $doc['Changes']) {
        if ([string]$patch['Action'] -ine 'Include') { continue }
        foreach ($part in ([string]$patch['FromFile']).Split(',')) {
            $path = $part.Trim()
            if ($path -notin $expected) { continue }
            Assert-Story ($seen.Add($path) -and $null -eq $patch['When'] -and
                $null -eq $patch['Enabled'] -and $null -eq $patch['Priority']) "Kiwi include $path"
        }
    }
    Assert-Story ($seen.Count -eq $expected.Count) "Kiwi includes in $file"
}

function Assert-Kiwi([string]$root, [string]$expanded) {
    $files = @('Data/Events/Events.json', 'Data/NPCData/Dispositions.json',
        'Data/DynamicChanges/MapChanges.json', 'Data/Shops.json')
    $schedule = 'Assets/Schedules/Kiwi.json'
    Assert-KiwiIncludes $root 'content.json' ($files + 'Data/NPCData/Schedules.json')
    Assert-KiwiIncludes $root 'Data/NPCData/Schedules.json' $schedule
    $visits = @{
        '75160188/e 112' = @('Custom_Ridgeside_RSVCliff','skippable,end')
        '75160177/f Kiwi 500/t 800 1100' = @('Custom_Ridgeside_RSVNinjaHouse','skippable,end dialogue Kiwi')
        '75160178/f Kiwi 1000/e 75160177/w sunny' = @('BusStop','skippable,end dialogue Kiwi')
        '75160179/f Kiwi 1500/t 2000 2400/e 75160178/w sunny' = @('Town','skippable,fork KiwiLeave,end')
        'KiwiLeave' = @('Town','end')
        '75160180/f Kiwi 2000/e 75160179' = @('WizardHouse','skippable,end warpOut')
        '75160255/H/t 2000 2600/w sunny/n RSV.CompleteDaiaQuest' = @('Custom_Ridgeside_Ridge','broadcastEvent,skippable,end')
    }
    $found = New-StringSet
    $lock = 'Assets/Maps/DynamicMaps/LockedNinjaHouse.tmx'
    foreach ($file in ($files + $schedule)) {
        $doc = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
        foreach ($patch in $doc['Changes']) {
            $target = [string]$patch['Target']
            $rows = $patch['Entries']
            $when = $patch['When']
            $plain = $null -eq $patch['Enabled'] -and $null -eq $patch['Priority'] -and
                $null -eq $patch['TargetField'] -and $null -eq $patch['Update']
            $edit = $plain -and [string]$patch['Action'] -ieq 'EditData'
            if ($target -like 'Data/Events/*' -and $rows -is [Newtonsoft.Json.Linq.JObject]) {
                foreach ($row in $rows.Properties()) {
                    $id = $row.Name.Split('/')[0]
                    if ($id -notmatch '^(751601(77|78|79|80|88)|75160255|KiwiLeave)$') { continue }
                    $visit = $visits[$row.Name]
                    Assert-Story ($edit -and $null -eq $when -and $visits.Keys -ccontains $row.Name -and
                        $found.Add($id) -and $target -ieq ('Data/Events/' + $visit[0])) "Kiwi entrance $id"
                    $commands = ([string]$row.Value).Split('/') -imatch '^(broadcastEvent|skippable|fork|end|changeLocation|switchEvent|triggerAction|friendship)\b'
                    $ends = $commands -creplace '^end dialogue Kiwi ".+"$','end dialogue Kiwi'
                    Assert-Story (($ends -join ',') -ceq $visit[1]) "Kiwi scope and exit $id"
                }
            } elseif ($target -ieq 'Data/Characters' -and $null -ne $rows -and $null -ne $rows['Kiwi']) {
                $kiwi = $rows['Kiwi']
                Assert-Story ($edit -and $null -eq $when -and $found.Add('social') -and
                    [string]$kiwi['CanSocialize'] -ceq 'PLAYER_HAS_SEEN_EVENT Current 75160188' -and
                    [string]$kiwi['CanBeRomanced'] -ieq 'false' -and $null -eq $kiwi['PerfectionScore']) 'Kiwi personal social access'
            } elseif ($target -ieq 'Characters/Schedules/Kiwi') {
                if ($null -eq $when) {
                    Assert-Story ($edit -and $found.Add('hidden') -and
                        [string]$rows['spring'] -ceq '2400 Custom_Ridgeside_RSVHiddenWarp 1 1 2') 'Kiwi initial schedule'
                } else {
                    Assert-Story ($edit -and $found.Contains('hidden') -and $found.Add('schedule') -and
                        @($when.Properties()).Count -eq 1 -and [string]$when['HasSeenEvent: anyPlayer |contains=75160188'] -ieq 'true' -and
                        [string]$rows['spring'] -clike '610 Custom_Ridgeside_RSVNinjaHouse *') 'Kiwi schedule shared across farmers'
                }
            } elseif ([string]$patch['FromFile'] -ieq $lock) {
                # RidgeErrandEvidence pins the normal warp at (89,19). This
                # replacement has no explicit update or guaranteed refresh time.
                $from = $patch['FromArea']
                $to = $patch['ToArea']
                Assert-Story ($plain -and $found.Add('lock') -and [string]$patch['Action'] -ieq 'EditMap' -and
                    $target -ieq 'Maps/Custom_Ridgeside_Ridge' -and [string]$patch['PatchMode'] -ceq 'Replace' -and
                    [int]$from['X'] -eq 0 -and [int]$from['Y'] -eq 0 -and [int]$from['Width'] -eq 1 -and [int]$from['Height'] -eq 2 -and
                    [int]$to['X'] -eq 89 -and [int]$to['Y'] -eq 18 -and [int]$to['Width'] -eq 1 -and [int]$to['Height'] -eq 2 -and
                    @($when.Properties()).Count -eq 2 -and [string]$when['HasFlag: hostPlayer'] -ceq 'RSV.CompleteDaiaQuest' -and
                    [string]$when['HasSeenEvent: hostPlayer |contains=75160255'] -ieq 'false') 'Ninja House host lock and release'
            } elseif ($target -ieq 'Data/Shops' -and $null -ne $rows -and $null -ne $rows['RSVMysticFalls3']) {
                foreach ($item in $rows['RSVMysticFalls3']['Items']) {
                    if ([string]$item['ItemId'] -cne '(W)Rafseazz.RSVCP_Cute_but_Deadly_Knife') { continue }
                    Assert-Story ($edit -and $null -eq $when -and $found.Add('trade') -and
                        [string]$item['Condition'] -ceq 'PLAYER_HAS_SEEN_EVENT Current 75160180, PLAYER_FRIENDSHIP_POINTS Current Kiwi 2500' -and
                        [string]$item['TradeItemId'] -ceq '(O)Rafseazz.RSVCP_Spiritual_Essence' -and
                        [int]$item['TradeItemAmount'] -eq 50) 'Kiwi trade requires more than the last scene'
                }
            }
        }
    }
    Assert-Story ($found.Count -eq $visits.Count + 5) 'Kiwi visits, social access, two schedules, door and trade'
    [xml]$map = [IO.File]::ReadAllText((Join-Path $root $lock))
    $action = $map.SelectNodes('/map/objectgroup[@name="Buildings"]/object[@x="0" and @y="16"]/properties/property[@name="Action"]')
    Assert-Story ($action.Count -eq 1 -and $action[0].value -ceq 'Message "rsv.lockedninja"') 'Ninja House warp becomes a message'

    # StoryAudit checks the vanilla key. Expanded replaces the script, retaining the same gate.
    if (!$expanded) { return }
    $file = 'code/NPCs/Magnus.json'
    Assert-KiwiIncludes $expanded 'content.json' $file
    $doc = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $expanded $file))) $file
    foreach ($patch in $doc['Changes']) {
        if ([string]$patch['Target'] -ine 'Data/Events/WizardHouse' -or $null -eq $patch['Entries']) { continue }
        foreach ($row in $patch['Entries'].Properties()) {
            if ($row.Name.Split('/')[0] -cne '112') { continue }
            Assert-Story ($found.Add('wizard') -and [string]$patch['Action'] -ieq 'EditData' -and
                $null -eq $patch['When'] -and $null -eq $patch['Enabled'] -and
                $row.Name -ceq '112/n seenJunimoNote' -and [string]$row.Value -clike '*/end warpOut') 'Expanded Wizard visit for Kiwi'
        }
    }
    Assert-Story ($found.Contains('wizard')) 'Expanded Wizard replacement'
}
