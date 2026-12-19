# Expanded 1.15.11. These checks cover the installed pack, not the final
# event order after other mods, the farmer's answers or receipt of an item.
function Assert-FirstTown([string]$root) {
    $content = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root 'content.json'))) 'first Town includes'
    $included = [Collections.Generic.List[string]]::new()
    foreach ($patch in $content['Changes']) {
        if ([string]$patch['Action'] -ine 'Include') { continue }
        foreach ($path in ([string]$patch['FromFile']).Split(',')) {
            $file = $path.Trim()
            if ($file -notmatch '^code/npcs/(Victor|Sophia|Claire|Morris|Leah)\.json$') { continue }
            Assert-Story ($null -eq $patch['When'] -and $null -eq $patch['Enabled'] -and
                $null -eq $patch['Priority']) "first Town include $file"
            $included.Add([IO.Path]::GetFileNameWithoutExtension($file))
        }
    }
    Assert-Story (($included -join ',') -ieq 'Victor,Sophia,Claire,Morris,Leah') 'first Town pack order'

    # Both Town visits are independent. Only the later JojaMart visit
    # requires 6663501. Its own key has no year, weather or season test.
    $keys = @{
        '6663410' = '6663410/k 191393/w sunny/y 1/z spring/z fall/z winter/u 3 4 5 6 7 8 9 10 11 12 13 14 15 16 17 18 19 20 21 22 23 24 25 26 27 28/t 1000 1700'
        '6663501' = '6663501/k 191393/y 1/w sunny/t 900 1600/f MorrisTod 500'
        '6663411' = '6663411/k 191393/e 6663501/t 1000 1800/f MorrisTod 1000'
        '1000010' = '1000010/f Leah 70/t 700 1600/w sunny/z winter/z fall/z summer/u 21 22 23 24 25 26 27 28/y 1'
    }
    $expected = @{
        '6663410' = 'skippable,end dialogue Lewis "{{i18n:Morris.Year1.10}}"'
        '6663501' = 'skippable,question fork0 "{{i18n:Morris.2hearts.13}}",fork 6663501_WhyHappy,switchEvent 6663501_WhyHappy2'
        '6663501_WhyHappy' = 'question fork0 "{{i18n:Morris.2hearts.WhyHappy.02}}",fork 6663501_MoneyIsNotEverything,end dialogue MorrisTod "{{i18n:Morris.2hearts.WhyHappy.05}}"'
        '6663501_WhyHappy2' = 'question fork1 "{{i18n:Morris.2hearts.WhyHappy2.02}}",fork 6663501_MoneyIsNotEverything2,end dialogue MorrisTod "{{i18n:Morris.2hearts.WhyHappy2.05}}"'
        '6663501_MoneyIsNotEverything' = 'message "{{i18n:Morris.2hearts.MoneyIsNotEverything.04}}",end'
        '6663501_MoneyIsNotEverything2' = 'message "{{i18n:Morris.2hearts.MoneyIsNotEverything2.04}}",end'
        '6663411' = 'skippable,question fork0 "{{i18n:Morris.4hearts.16}}",fork 6663411_SaySomething,end dialogue MorrisTod "{{i18n:Morris.4hearts.18}}"'
        '6663411_SaySomething' = 'question fork1 "{{i18n:Morris.4hearts.SaySomething.02}}",fork 6663411_BeNiceToEmployees,friendship Sam -250,friendship Shane -250,friendship Martin -250,friendship Claire -250,end dialogue MorrisTod "{{i18n:Morris.4hearts.SaySomething.08}}"'
        '6663411_BeNiceToEmployees' = 'friendship Shane 30,friendship Sam 30,friendship Claire 30,friendship Martin 30,end dialogue MorrisTod "{{i18n:Morris.4hearts.BeNiceToEmployees.09}}"'
        '1000010' = 'skippable,question fork0 "{{i18n:Leah.Event.02A}}",fork 1000010_GardenAmazing,friendship Leah -250,speak Leah "{{i18n:Leah.Event.06}}",end dialogue Leah "{{i18n:Leah.Event.07}}"'
        '1000010_GardenAmazing' = 'speak Leah "{{i18n:Leah.Event.1000010_GardenAmazing.03}}",friendship Leah 50,end dialogue Leah "{{i18n:Leah.Event.1000010_GardenAmazing.04}}"'
    }
    $effects = '^(skippable|end|message|question|friendship|fork|switchEvent|changeLocation|broadcastEvent|mail|addMailReceived|addMailToTomorrow|addConversationTopic|addItem\w*|removeItem|money|addQuest|triggerAction)( |$)|^speak .*Leah\.Event\.(06|1000010_GardenAmazing\.03)'
    $seen = New-StringSet
    $visits = [Collections.Generic.List[string]]::new()
    foreach ($npc in 'Morris','Leah') {
        $file = "code/NPCs/$npc.json"
        $doc = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
        foreach ($patch in $doc['Changes']) {
            $rows = $patch['Entries']
            if ($rows -isnot [Newtonsoft.Json.Linq.JObject]) { continue }
            $when = $patch['When']
            $target = [string]$patch['Target']
            $edit = [string]$patch['Action'] -ceq 'EditData' -and $null -eq $patch['Enabled'] -and
                $null -eq $patch['TargetField'] -and $null -eq $patch['Update'] -and $null -eq $patch['Priority']
            # Social availability uses any farmer. The event exclusions are personal.
            if ($target -ieq 'Data/Characters' -and $null -ne $rows['MorrisTod']) {
                Assert-Story ($seen.Add('social') -and $edit -and $null -eq $when -and
                    [string]$rows['MorrisTod']['CanSocialize'] -ceq '!PLAYER_HAS_SEEN_EVENT Any 191393') 'Morris social gate'
            }
            if ($target -notlike 'Data/Events/*') { continue }
            foreach ($row in $rows.Properties()) {
                $id = $row.Name.Split('/')[0]
                if ($id -notmatch '^(1000010|6663410|6663501|6663411)($|_)') { continue }
                $key = if ($keys.ContainsKey($id)) { $visits.Add($id); $keys[$id] } else { $id }
                $map = if ($id -like '6663411*') { 'JojaMart' } else { 'Town' }
                Assert-Story ($edit -and $expected.Keys -ccontains $id -and $seen.Add($id) -and
                    $row.Name -ceq $key -and $target -ieq "Data/Events/$map" -and
                    (($npc -ceq 'Leah') -eq ($id -like '1000010*'))) "first Town entry $id"
                if ($npc -ceq 'Morris') {
                    Assert-Story ($null -ne $when -and @($when.Properties()).Count -eq 1 -and
                        [string]$when['HasSeenEvent |contains=191393'] -eq 'false') "personal exclusion $id"
                } else { Assert-Story ($null -eq $when) "garden patch $id" }
                $commands = ([string]$row.Value).Split('/')
                Assert-Story ((($commands -imatch $effects) -join ',') -ceq $expected[$id]) "first Town effects $id"
            }
        }
    }
    Assert-Story ($seen.Count -eq ($expected.Count + 1) -and
        ($visits -join ',') -ceq '6663410,6663501,6663411,1000010') 'first Town entries and branches'

    $lang = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root 'i18n/default.json'))) 'first Town text'
    $answers = @{
        'Leah.event.02A' = @('garden','farm')
        'Morris.2hearts.13' = @('happy','weather')
        'Morris.2hearts.WhyHappy.02' = @('promotion','money')
        'Morris.2hearts.WhyHappy2.02' = @('promotion','money')
        'Morris.4hearts.16' = @('say','stay')
        'Morris.4hearts.SaySomething.02' = @('nicer','listen')
    }
    foreach ($key in $answers.Keys) {
        $options = ([string]$lang[$key]).Split('#')
        Assert-Story ($options.Count -eq 3 -and $options[1] -match $answers[$key][0] -and
            $options[2] -match $answers[$key][1]) "first Town answer order $key"
    }
    # Both garden lines are spoken during the scene. Both bar references
    # are for later dialogue, with no such token on either disagreement.
    $items = @{
        'Leah.event.06' = '[188]'
        'Leah.event.1000010_GardenAmazing.03' = '[188]'
        'Morris.2hearts.WhyHappy.05' = '[336]'
        'Morris.2hearts.WhyHappy2.05' = '[336]'
    }
    $found = New-StringSet
    foreach ($row in $lang.Properties()) {
        if ($row.Name -notmatch '^(Leah\.event|Morris\.(Year1|2hearts|4hearts))\.') { continue }
        foreach ($token in [regex]::Matches([string]$row.Value, '\[\d+\]')) {
            Assert-Story ($found.Add($row.Name) -and $token.Value -ceq $items[$row.Name]) "first Town item $($row.Name)"
        }
    }
    Assert-Story ($found.Count -eq $items.Count) 'first Town dialogue item references'
}
