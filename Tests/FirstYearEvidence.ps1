# Expanded 1.15.11. Inspect the pack's own order and default language.
# A live event queue or an item received by this farmer needs separate proof.
function Assert-FirstYear([string]$root) {
    $manifest = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root 'manifest.json'))) 'first-year pack'
    Assert-Story ([string]$manifest['UniqueID'] -ceq 'FlashShifter.StardewValleyExpandedCP' -and
        [string]$manifest['Version'] -ceq '1.15.11') 'first-year Expanded version'
    $content = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root 'content.json'))) 'first-year includes'
    $files = @('code/Festivals/spring13.json','code/Other/Mail.json','code/NPCs/Andy.json',
        'code/NPCs/Sophia.json','code/NPCs/Claire.json','code/NPCs/Lewis.json')
    $included = [Collections.Generic.List[string]]::new()
    foreach ($patch in $content['Changes']) {
        if ([string]$patch['Action'] -ine 'Include') { continue }
        foreach ($path in ([string]$patch['FromFile']).Split(',')) {
            $file = $path.Trim()
            if ($file -notin $files) { continue }
            Assert-Story ($null -eq $patch['When'] -and $null -eq $patch['Enabled']) "first-year include $file"
            $included.Add($file)
        }
    }
    Assert-Story (($included -join ',') -ieq ($files -join ',')) 'first-year pack include order'

    # Exact entry keys, source NPC, target map and ordered effects. In
    # particular the letter precedes the skip point and the points follow it.
    $visits = @{
        '5000000/f Andy 125/w sunny/z winter/z summer/z fall/y 1/t 700 1700/j 3' =
            @('Andy','Forest','mail AndyStrawberrySeeds,skippable,friendship Andy 30,end dialogue Andy "{{i18n:Andy.Intro.05}}"')
        '1111101/w sunny/j 10/z winter/z summer/z fall/y 1/e 5000000/t 600 700' =
            @('Andy','Farm','skippable,end')
        '1001234/y 1/z winter/z summer/z fall/t 800 1600/j 11/f Lewis 75/w sunny' =
            @('Lewis','Mountain','skippable,end dialogue Lewis "{{i18n:Lewis.Event2.05}}"')
        '1000036/t 600 700/w sunny/y 1/z winter/z fall/z summer/u 25 26 27 28' =
            @('Lewis','Farm','skippable,end')
        '3219870/y 1/z fall/z winter/f Claire 50' =
            @('Claire','JojaMart','skippable,end dialogue Claire "{{i18n:Claire.event-3219870.03}}"')
        '8185290/w sunny/c 1/t 600 1500/z winter/z fall/y 1/f Sophia 50' =
            @('Sophia','Custom_BlueMoonVineyard','skippable,speak Sophia "{{i18n:Sophia.IntroEvent.06}}",message "{{i18n:Sophia.IntroEvent.07}}",end dialogue Sophia "{{i18n:Sophia.IntroEvent.09}}"')
    }
    $lang = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root 'i18n/default.json'))) 'first-year rewards'
    $seen = New-StringSet
    $farm = [Collections.Generic.List[string]]::new()
    $festival = [Collections.Generic.List[string]]::new()
    $effects = '^(skippable|end|message|question|friendship|fork|switchEvent|changeLocation|broadcastEvent|mail|addMailReceived|addMailToTomorrow|addConversationTopic|addItem\w*|removeItem|money|addQuest|triggerAction)( |$)|^speak .*Sophia\.IntroEvent\.06'
    foreach ($file in $files) {
        $doc = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
        foreach ($patch in $doc['Changes']) {
            $rows = $patch['Entries']
            if ($rows -isnot [Newtonsoft.Json.Linq.JObject]) { continue }
            $when = $patch['When']
            $target = [string]$patch['Target']
            $edit = [string]$patch['Action'] -ceq 'EditData' -and $null -eq $patch['Enabled'] -and
                $null -eq $patch['TargetField'] -and $null -eq $patch['Update'] -and $null -eq $patch['Priority']
            if ($target -ieq 'Data/Mail' -and $null -ne $rows['AndyStrawberrySeeds']) {
                Assert-Story ($seen.Add('seeds') -and $file -ceq $files[1] -and $edit -and $null -eq $when -and
                    [string]$rows['AndyStrawberrySeeds'] -ceq '{{i18n:Mail.AndyStrawberrySeeds}}') 'Andy seed letter'
                $letter = [string]$lang['Mail.AndyStrawberrySeeds']
                Assert-Story ($letter.Contains('%item object 745 3 %%') -and
                    [regex]::Matches($letter,'%item').Count -eq 1) 'three Strawberry Seeds by mail'
            }
            # The first-year festival has a default NPC result followed by
            # the seen-event replacement. The player can still win the hunt.
            if ($file -ceq $files[0] -and ($null -ne $rows['AbbyWin'] -or $null -ne $rows['Event.cs.1862'])) {
                if ($null -eq $when -or $null -ne $when['IsOddYear']) {
                    Assert-Story ($edit -and $target -ieq 'Data/Festivals/spring13' -and
                        ([string]$rows['AbbyWin']).Contains('/jump Abigail/') -and ($null -eq $when -or
                        (@($when.Properties()).Count -eq 1 -and [string]$when['IsOddYear'] -eq 'false'))) 'baseline egg hunt'
                    if ($null -eq $when) { $festival.Add('base') } else { $festival.Add('even') }
                    continue
                }
                $sophia = $null -ne $when -and [string]$when['HasSeenEvent'] -ceq '8185290'
                $winner = if ($sophia) { 'Sophia' } else { 'Kids' }
                Assert-Story ($edit -and $null -ne $when -and [string]$when['Year'] -ceq '1' -and
                    @($when.Properties()).Count -eq (1 + [int]$sophia)) "first-year festival gates $winner"
                if ($null -ne $rows['afterEggHunt']) {
                    Assert-Story ($target -ieq 'Data/Festivals/spring13' -and
                        [string]$rows['afterEggHunt'] -clike '*/fork AbbyWin/*/awardFestivalPrize/*' -and
                        ([string]$rows['AbbyWin']).Contains('/jump Sophia/') -eq $sophia -and
                        ([string]$rows['AbbyWin'] -clike '*/jump Jas/*/jump Vincent/*') -ne $sophia) "NPC result $winner"
                    $festival.Add("hunt-$winner")
                } else {
                    Assert-Story ($target -ieq 'Strings/StringsFromCSFiles' -and
                        [string]$rows['Event.cs.1862'] -ceq "{{i18n:EggFestival.Winner.$winner}}") "NPC announcement $winner"
                    $festival.Add("text-$winner")
                }
            }
            if ($target -notlike 'Data/Events/*') { continue }
            foreach ($row in $rows.Properties()) {
                $id = $row.Name.Split('/')[0]
                if ($id -notmatch '^(5000000|1111101|1001234|1000036|3219870|8185290)$') { continue }
                $expected = $visits[$row.Name]
                Assert-Story ($edit -and $visits.Keys -ccontains $row.Name -and $seen.Add($id) -and
                    $file -ceq ('code/NPCs/' + $expected[0] + '.json') -and
                    $target -ieq ('Data/Events/' + $expected[1])) "first-year personal entry $id"
                if ($id -ceq '3219870') {
                    Assert-Story ($null -ne $when -and @($when.Properties()).Count -eq 1 -and
                        [string]$when['DayOfWeek'] -ceq 'Monday, Wednesday, Thursday, Friday, Sunday') 'Claire shop days'
                } else { Assert-Story ($null -eq $when) "no extra first-year gate $id" }
                if ($expected[1] -ceq 'Farm') { $farm.Add($id) }
                $commands = ([string]$row.Value).Split('/')
                Assert-Story ((($commands -imatch $effects) -join ',') -ceq $expected[2]) "first-year effects $id"
            }
        }
    }
    Assert-Story ($seen.Count -eq $visits.Count + 1) 'all six first-year entries and seed letter'
    Assert-Story (($farm -join ',') -ceq '1111101,1000036') 'Andy precedes Lewis on the Farm in Expanded'
    Assert-Story (($festival -join ',') -ceq 'base,even,hunt-Kids,text-Kids,hunt-Sophia,text-Sophia') 'first-year egg hunt override order'
    Assert-Story (([string]$lang['Sophia.IntroEvent.06']).Contains('[621]') -and
        ([string]$lang['Sophia.IntroEvent.07']).Contains('Quality Sprinkler')) 'Sophia dialogue item code and notice'
}
