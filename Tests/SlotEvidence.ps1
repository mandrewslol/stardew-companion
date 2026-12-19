# Installed event and object data only. A token in dialogue does not prove
# that a particular farmer received anything, or how many slots it took.
function Assert-SlotRewards([string]$expanded, [string]$guild) {
    $schedule = "FlashShifter.StardewValleyExpandedCP_Lance's_Schedule"
    $entries = @{
        '6951321' = @('code/NPCs/Lance.json', 'Farm', '6951321/w sunny/c 1/t 600 1000',
            'HasSeenEvent |contains=6951319', 'true',
            'speak Lance "{{i18n:Lance0heart.04}}[FlashShifter.StardewValleyExpandedCP_Lance''s_Schedule]",end dialogue Lance "{{i18n:Lance0Heart.06}}"')
        '7776002' = @('code/NPCs/Apples.json', 'Custom_ForestWest', '7776002/t 600 1700/w sunny/c 1',
            'HasSeenEvent', '7776001',
            'skippable,changeLocation Custom_AuroraVineyard,speak Apples "{{i18n:Apples.2hearts.04}}",speak Apples "{{i18n:Apples.2hearts.05}}",speak Apples "{{i18n:Apples.2hearts.06}}",friendship Apples 50,end dialogue Apples "{{i18n:Apples.2hearts.14}}"')
        '9280017' = @('Data/Events/events.json', 'Town', '9280017/e 9280016/t 600 2000/f Silly 2000/w sunny',
            $null, $null,
            'broadcastEvent,removeQuest 928000112,addConversationTopic sillyRevealed,mailReceived slimeSeeds,addCraftingRecipe supert_SlimeHeartSeeds,skippable,speak Silly "{{i18n:9280017.75}}",end')
    }
    $effects = '^(end|skippable|broadcastEvent|changeLocation|friendship|addConversationTopic|mailReceived|addCraftingRecipe|addQuest|removeQuest|question|fork|switchEvent|addItem\w*|removeItem|triggerAction)( |$)|^speak .*?(\[|Lance0heart\.04|Apples\.2hearts\.0[456]|9280017\.75)'
    foreach ($pack in 'SVE','AGE') {
        if ($pack -ceq 'SVE') {
            $root = $expanded
            $files = @('code/Items/Objects.json','code/NPCs/Apples.json','code/NPCs/Lance.json')
            $objects = @{ $schedule = @('0','0','{{i18n:object.lance-schedule.name}}') }
        } else {
            if ([string]::IsNullOrWhiteSpace($guild)) { continue }
            $root = $guild
            $files = @('Data/Objects/objects.json','Data/Events/events.json')
            $objects = @{
                'supert_SlimeHeart' = @('Fruit','-79','{{i18n:supert_SlimeHeart.name}}')
                'supert_SlimeHeartSeeds' = @('Seeds','-74','{{i18n:supert_SlimeHeartSeeds.name}}')
            }
        }
        $content = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root 'content.json'))) "$pack slot includes"
        $included = New-StringSet
        foreach ($patch in $content['Changes']) {
            if ([string]$patch['Action'] -ine 'Include') { continue }
            foreach ($path in ([string]$patch['FromFile']).Split(',')) {
                $file = $path.Trim()
                if ($file -notin $files) { continue }
                Assert-Story ($included.Add($file.ToLowerInvariant()) -and $null -eq $patch['When'] -and
                    $null -eq $patch['Enabled']) "slot include $file"
            }
        }
        Assert-Story ($included.Count -eq $files.Count) "$pack slot sources"
        $seen = New-StringSet
        foreach ($file in $files) {
            $doc = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
            foreach ($patch in $doc['Changes']) {
                $rows = $patch['Entries']
                if ($rows -isnot [Newtonsoft.Json.Linq.JObject]) { continue }
                $when = $patch['When']
                $target = [string]$patch['Target']
                $edit = [string]$patch['Action'] -ceq 'EditData' -and $null -eq $patch['Enabled'] -and
                    $null -eq $patch['Update'] -and $null -eq $patch['TargetField']
                if ($target -ieq 'Data/Objects') {
                    foreach ($id in $objects.Keys) {
                        $item = $rows[$id]
                        if ($null -eq $item) { continue }
                        Assert-Story ($edit -and $null -eq $when -and $file -ceq $files[0] -and $seen.Add($id) -and
                            [string]$item['Type'] -ceq $objects[$id][0] -and [string]$item['Category'] -ceq $objects[$id][1] -and
                            [string]$item['DisplayName'] -ceq $objects[$id][2]) "slot object $id"
                        if ($id -ceq $schedule) {
                            Assert-Story ([string]$item['CanBeTrashed'] -eq 'false') 'schedule cannot be trashed'
                        }
                    }
                }
                if ($target -notlike 'Data/Events/*') { continue }
                foreach ($row in $rows.Properties()) {
                    $id = $row.Name.Split('/')[0]
                    $expected = $entries[$id]
                    if ($null -eq $expected) { continue }
                    Assert-Story ($edit -and $seen.Add($id) -and $file -ceq $expected[0] -and
                        $target -ieq ('Data/Events/' + $expected[1]) -and $row.Name -ceq $expected[2]) "slot event $id"
                    if ($null -eq $expected[3]) { Assert-Story ($null -eq $when) "slot event unconditional $id" }
                    else {
                        Assert-Story ($null -ne $when -and @($when.Properties()).Count -eq 1 -and
                            [string]$when[$expected[3]] -eq $expected[4]) "slot event personal gate $id"
                    }
                    $commands = ([string]$row.Value).Split('/')
                    Assert-Story ((($commands -imatch $effects) -join ',') -ceq $expected[5]) "slot event effects $id"
                }
            }
        }
        # Each source supplies one event, except the object definitions.
        Assert-Story ($seen.Count -eq ($objects.Count + $files.Count - 1)) "$pack slot entries"
        $lang = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root 'i18n/default.json'))) "$pack slot text"
        if ($pack -ceq 'SVE') {
            # The appended schedule follows two dialogue breaks. Apples
            # speaks three separate lines containing the same item ID.
            $line = [string]$lang['Lance0heart.04']
            Assert-Story (($line -split '#\$b#').Count -eq 3 -and !$line.Contains('[')) 'Lance schedule placement'
            foreach ($key in 'Apples.2hearts.04','Apples.2hearts.05','Apples.2hearts.06') {
                $line = [string]$lang[$key]
                Assert-Story ($line.Contains('[268]') -and [regex]::Matches($line,'\[').Count -eq 1) "single Starfruit $key"
            }
        } else {
            $parts = ([string]$lang['9280017.75']) -split '#\$b#'
            Assert-Story ($parts.Count -eq 2 -and $parts[0].StartsWith('[supert_SlimeHeart]') -and
                $parts[1].StartsWith('[supert_SlimeHeartSeeds]')) 'Silly speaks separate fruit and seed segments'
        }
    }
}
