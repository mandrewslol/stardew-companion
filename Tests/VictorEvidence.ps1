# Expanded 1.15.11, personal friendship scenes. Read only keys, gates,
# answer order and effects. No event or question is executed here.
function Assert-Victor([string]$root) {
    $content = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root 'content.json'))) 'Victor includes'
    $files = @('code/Other/Mail.json','code/NPCs/Victor.json','code/NPCs/Olivia.json')
    $included = [Collections.Generic.List[string]]::new()
    foreach ($patch in $content['Changes']) {
        if ([string]$patch['Action'] -ine 'Include') { continue }
        foreach ($path in ([string]$patch['FromFile']).Split(',')) {
            $file = $path.Trim()
            if ($file -notin $files) { continue }
            Assert-Story ($null -eq $patch['When'] -and $null -eq $patch['Enabled']) "Victor include $file"
            $included.Add($file)
        }
    }
    Assert-Story (($included -join ',') -ieq ($files -join ',')) 'Victor before Olivia in pack include order'

    # Key, opening location and ordered effects. The separate answer rows
    # continue the same visit. Both Town layouts must send the same answers
    # to the same outcomes even though one token capitalizes Victor.
    $visits = @{
        '2000000/f Victor 500' = @('Custom_JenkinsHouse','question fork0 "{{i18n:victor2hearts.farmer1}}",fork 2000000_JoinGuild,friendship Victor 50')
        '2000000_JoinGuild' = @('Custom_JenkinsHouse','friendship Victor 50')
        '2000050/z winter/w sunny/t 800 1700/f Victor 750/k 2000004' = @('Custom_ShearwaterBridge','friendship Victor 50')
        '2000001/f Victor 1000/t 1030 1700/d Mon Wed Thu Sat Fri Sun/z winter/w sunny' = @('Town','question fork0 "{{i18n:victor4hearts.02}}",fork 2000001_Graveyard,switchEvent 2000001_Graveyard')
        '2000001_Graveyard' = @('Town','mail VictorDewey,friendship Victor 40')
        '2000002/f Victor 1500/t 1000 1700/w sunny' = @('Town','question fork0 "{{i18n:victor6hearts.farmer1}}",fork 2000002_FindYourPassion,friendship Victor -125')
        '2000002_FindYourPassion' = @('Town','friendship Victor 75')
        '2000003/f Victor 2000/e 2000002' = @('Custom_JenkinsHouse','question fork0 "{{i18n:victor8hearts.farmer1}}",fork 2000003_Eavesdropping')
        '2000003_Eavesdropping' = @('Custom_JenkinsHouse','question fork1 "{{i18n:victor8hearts.farmer2}}",fork 2000003_VictorTalk,friendship Victor -1250')
        '2000003_VictorTalk' = @('Custom_JenkinsHouse','friendship Victor 50')
        '2000004/e 2000003/t 600 1150/f Victor 2500/w sunny' = @('Town','changeLocation Custom_VictorSummit')
        '4000001/f Olivia 500/k 2000003' = @('Custom_JenkinsHouse','friendship Olivia 25')
    }
    $seen = New-StringSet
    $facts = New-StringSet
    $house = [Collections.Generic.List[string]]::new()
    foreach ($file in $files) {
        $doc = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
        foreach ($patch in $doc['Changes']) {
            $target = [string]$patch['Target']
            $when = $patch['When']
            $rows = $patch['Entries']
            if ($null -eq $rows) { continue }
            $edit = [string]$patch['Action'] -ceq 'EditData' -and $null -eq $patch['Enabled'] -and
                $null -eq $patch['TargetField'] -and $null -eq $patch['Update']
            if ($target -ieq 'Data/Characters' -and $null -ne $rows['Victor']) {
                $actor = $rows['Victor']
                Assert-Story ($facts.Add('actor') -and $edit -and $null -eq $when -and
                    [string]$actor['CanSocialize'] -eq 'true' -and [string]$actor['CanBeRomanced'] -eq 'true' -and
                    [string]$actor['PerfectionScore'] -eq 'true') 'Victor personal friendship and Perfection'
            } elseif ($target -ieq 'Data/Mail' -and $null -ne $rows['VictorDewey']) {
                Assert-Story ($facts.Add('mail') -and $edit -and $null -eq $when -and
                    [string]$rows['VictorDewey'] -ceq '{{i18n:Mail.VictorDewey}}') 'Victor graveyard letter'
            } elseif ($target -ieq 'Characters/schedules/Victor' -and $null -ne $when -and
                [string]$when['HasSeenEvent'] -ceq '2000003') {
                Assert-Story ($facts.Add('schedule') -and $edit -and @($when.Properties()).Count -eq 1 -and
                    ([string]$rows['Tue']).Contains('/1020 Town ')) 'Victor Tuesday schedule after personal home argument'
            }
            if ($target -notlike 'Data/Events/*') { continue }
            foreach ($row in $rows.Properties()) {
                $id = $row.Name.Split('/')[0]
                if ($id -notmatch '^(200000[0-4]|2000050|4000001)($|_)') { continue }
                $expected = $visits[$row.Name]
                $source = if ($id -ceq '4000001') { $files[2] } else { $files[1] }
                Assert-Story ($edit -and $visits.Keys -ccontains $row.Name -and
                    $target -ieq ('Data/Events/' + $expected[0]) -and $file -ceq $source) "Victor and Olivia entry $id"
                if ($expected[0] -ceq 'Custom_JenkinsHouse' -and $id -cmatch '^\d+$') { $house.Add($id) }
                $variant = $id
                if ($id -clike '2000002*') {
                    Assert-Story ($null -ne $when -and @($when.Properties()).Count -eq 1) "Victor layout selector $id"
                    if ([string]$when['HasSeenEvent'] -ceq '5553210') { $variant += '-after' }
                    else {
                        Assert-Story ([string]$when['HasSeenEvent |contains=5553210'] -eq 'false') "Victor layout before personal change $id"
                    }
                } else { Assert-Story ($null -eq $when) "no extra Victor or Olivia gate $id" }
                Assert-Story ($seen.Add($variant)) "unique Victor or Olivia row $variant"
                $commands = ([string]$row.Value).Split('/')
                $effects = $commands -imatch '^(question|friendship|fork|switchEvent|changeLocation|broadcastEvent|mail|addMailReceived|addMailToTomorrow|addConversationTopic|addItem\w*|removeItem|money|addQuest|triggerAction)( |$)'
                $actual = ($effects -join ',').Replace('Victor6hearts.farmer1','victor6hearts.farmer1')
                Assert-Story ($actual -ceq $expected[1]) "Victor and Olivia questions, branches and rewards $variant"
            }
        }
    }
    Assert-Story ($seen.Count -eq ($visits.Count + 2) -and $facts.Count -eq 3) 'Victor and Olivia visits, choices and both Town layouts'
    Assert-Story (($house -join ',') -ceq '2000000,2000003,4000001') 'Jenkins house scene order in the pack'

    # Pin the meaning of the default choices with short anchors only.
    $lang = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root 'i18n/default.json'))) 'Victor choices'
    $six = ([string]$lang['victor6hearts.farmer1']).Split('#')
    $intro = ([string]$lang['victor8hearts.farmer1']).Split('#')
    $eight = ([string]$lang['victor8hearts.farmer2']).Split('#')
    Assert-Story ($six.Count -eq 3 -and $six[1] -like '*Joja*worst*' -and $six[2] -like '*city*') 'Victor six-heart answer order'
    Assert-Story ($intro.Count -eq 2 -and $intro[1] -like '*arguing*' -and $eight.Count -eq 3 -and
        $eight[1] -like '*anything*' -and $eight[2] -like '*mom*city*') 'Victor eight-heart introduction then silence or relocation'
    $letter = [string]$lang['Mail.VictorDewey']
    Assert-Story ($letter.Length -gt 0 -and !$letter.Contains('%')) 'Victor graveyard letter has no attached reward'
}
