# SVE 1.15.11. Source order is evidence of the pack's intent. The live
# event queue still decides what can play after each map transition.
function Assert-Emporium([string]$root) {
    $files = 'code/NPCs/Morris.json','code/OtherEvents/Aurora.json','code/OtherEvents/EnchantedGrove.json','code/NPCs/Willy.json'
    $content = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root 'content.json'))) 'Expanded includes'
    $index = 0
    foreach ($include in $content['Changes']) {
        if ([string]$include['Action'] -ne 'Include') { continue }
        foreach ($path in ([string]$include['FromFile']).Split(',')) {
            if ($path.Trim() -notin $files) { continue }
            Assert-Story ($path.Trim() -eq $files[$index] -and $null -eq $include['When'] -and
                $null -eq $include['Enabled'] -and $null -eq $include['Priority']) 'Expanded Emporium include order'
            $index++
        }
    }
    Assert-Story ($index -eq $files.Length) 'Morris, Aurora, Grove and Willy patches included'

    # A null selector delegates that exact patch guard to ExpandedFishEvidence.
    # An empty dictionary verifies that the game key is the only gate.
    $events = [ordered]@{
        '6665290/J/w sunny/t 1000 1800/f MorrisTod 2000' = @('Town', @{ 'HasSeenEvent |contains=191393' = 'false' })
        '502261/J/w sunny/H' = @('Town', @{ 'HasSeenEvent |contains=191393' = 'false' })
        '6666291/w sunny/t 600 800/k 6665291' = @('Farm', @{ HasSeenEvent = '6665290' })
        '6665291/f MorrisTod 2500/e 6665290/e 6663408/y 2/w sunny/H' = @('Farm', @{ HasFlag = 'ccMovieTheaterJoja' })
        '6665292/e 6665291/w sunny/t 900 1700/H' = @('Town', @{})
        '6665293/w sunny/t 800 1700/H' = @('Town', @{ HasSeenEvent = '6665292' })
        '6665294/w sunny/t 1100 1600/H' = @('Farm', @{ HasSeenEvent = '6665293' })
        '6665295/H' = @('Town', @{ HasSeenEvent = '6665294' })
        '6665296/H' = @('Town', @{ HasSeenEvent = '6665295' })
        '6665297/H' = @('Town', @{ HasSeenEvent = '6665296' })
        '5553210/H' = @('Town', $null)
        '5553213/e 6665293/t 600 1830/w sunny/H' = @('Town', @{ HasSeenEvent = '5553210' })
        '5553213/e 6665293/t 600 1830/w rainy/H' = @('Town', @{ HasSeenEvent = '5553210' })
        '5553214' = @('Custom_JojaEmporium', $null)
        '746153081/e 6663408/u 2 9 16 23/t 600 1100/w sunny/H' = @('Farm', @{
            'HasSeenEvent |contains=5553214' = 'true'
            'HasSeenEvent |contains=8050109' = 'true'
            'HasFlag |contains=Island_Resort' = 'true'
        })
        '908091/e 908072/e 5553214' = @('Town', @{ 'HasFlag |contains=jojaMember' = 'true' })
        '1056732/t 900 1400/w sunny' = @('Town', $null)
    }
    $keys = @($events.Keys)
    $ids = New-StringSet
    foreach ($key in $keys) { [void]$ids.Add($key.Split('/')[0]) }
    $index = 0
    $sharedWarp = $false
    $desk = 0
    $stage = '^(addTemporaryActor|emote|faceDirection|globalFade|message|move|pause|playMusic|playSound|shake|showFrame|speak|stopMusic|viewport|warp)\b'
    $early = @{
        '6665290' = 'skippable,question fork0 "{{i18n:Morris.8hearts.05}}",fork 6665290_ThatWasNice,switchEvent 6665290_JojaWarehouse'
        '6666291' = 'end'
        '6665291' = 'broadcastEvent,skippable,end dialogue Lewis "{{i18n:Morris.10Hearts1.05}}"'
    }
    foreach ($file in $files) {
        $data = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
        foreach ($patch in $data['Changes']) {
            # Personal counter replacements are applied on location changes.
            # Neither patch depends on the optional morning announcement.
            $asset = [string]$patch['FromFile']
            if ($file -ceq $files[0] -and $asset -match '/(MorrisDeskSpeak|RemoveJojaDataTile)\.tbin$') {
                $rect = $patch['ToArea']
                $when = $patch['When']
                Assert-Story ([string]$patch['Action'] -ieq 'EditMap' -and [string]$patch['Target'] -ieq 'Maps/JojaMart' -and
                    [string]$patch['Update'] -ceq 'OnLocationChange' -and $null -eq $patch['Enabled'] -and $null -eq $patch['Priority'] -and
                    [int]$rect['X'] -eq 23 -and [int]$rect['Y'] -eq 25 -and [int]$rect['Width'] -eq 1 -and
                    [int]$rect['Height'] -eq 3) "Emporium theater counter $asset"
                if ($desk -eq 0) {
                    Assert-Story ($asset -like '*/MorrisDeskSpeak.tbin' -and @($when.Properties()).Count -eq 2 -and
                        [string]$when['HasSeenEvent'] -ceq '502261' -and [string]$when['HasSeenEvent |contains=6665290'] -ieq 'false') 'personal theater gate'
                } else {
                    Assert-Story ($asset -like '*/RemoveJojaDataTile.tbin' -and @($when.Properties()).Count -eq 1 -and
                        [string]$when['HasFlag'] -ceq 'ccMovieTheaterJoja') 'theater counter removal'
                }
                $desk++
            }
            if ([string]$patch['FromFile'] -ceq 'assets/Maps/MapPatches/EnchantedGrove_Town.tbin') {
                Assert-Story (!$sharedWarp -and [string]$patch['Action'] -eq 'EditMap' -and
                    [string]$patch['Target'] -eq 'Maps/Town' -and [string]$patch['Update'] -ceq 'OnLocationChange' -and
                    @($patch['When'].Properties()).Count -eq 1 -and
                    [string]$patch['When']['HasSeenEvent: anyPlayer| contains=908091'] -eq 'true') 'shared Emporium warp patch'
                $sharedWarp = $true
            }
            if ([string]$patch['Target'] -notlike 'Data/Events/*' -or $null -eq $patch['Entries']) { continue }
            foreach ($row in $patch['Entries'].Properties()) {
                $key = $row.Name
                $id = $key.Split('/')[0]
                if (!$ids.Contains($id)) { continue }
                Assert-Story ($key -ceq $keys[$index] -and [string]$patch['Action'] -eq 'EditData' -and
                    [string]$patch['Target'] -eq "Data/Events/$($events[$key][0])" -and
                    $null -eq $patch['TargetField']) "Emporium entry and order $key"
                $index++
                $selectors = $events[$key][1]
                $when = $patch['When']
                if ($null -ne $selectors) {
                    if (!$selectors.Count) { Assert-Story ($null -eq $when) "no extra gate on $id" }
                    else {
                        Assert-Story ($null -ne $when -and @($when.Properties()).Count -eq $selectors.Count) "Emporium guards $id"
                        foreach ($name in $selectors.Keys) {
                            $actual = [string]$when[$name]
                            if ($selectors[$name] -in 'true','false') { $actual = $actual.ToLowerInvariant() }
                            Assert-Story ($actual -ceq $selectors[$name]) "Emporium $id gate $name"
                        }
                    }
                }
                $body = [string]$row.Value
                $broadcast = $id -in '502261','6665291','6665292','6665293','6665294','5553213'
                Assert-Story ($body.Contains('/broadcastEvent/') -eq $broadcast) "Emporium broadcast scope $key"
                if ($early.ContainsKey($id) -or $id -ceq '502261') {
                    $entries = $patch['Entries']
                    $count = if ($id -ceq '6665290') { 3 } else { 1 }
                    Assert-Story ($file -ceq $files[0] -and $null -eq $patch['Update'] -and $null -eq $patch['Enabled'] -and
                        $null -eq $patch['Priority'] -and @($entries.Properties()).Count -eq $count) "Emporium personal selectors $id"
                    if ($early.ContainsKey($id)) {
                        $parts = $body.Split('/')
                        Assert-Story ((($parts[3..($parts.Length - 1)] -cnotmatch $stage) -join ',') -ceq $early[$id]) "Emporium early effects $id"
                    }
                    if ($id -ceq '6665290') {
                        $answer = ([string]$entries['6665290_ThatWasNice']).Split('/') -cnotmatch $stage
                        $finish = ([string]$entries['6665290_JojaWarehouse']).Split('/') -cnotmatch $stage
                        Assert-Story (($answer -join ',') -ceq 'switchEvent 6665290_JojaWarehouse' -and
                            ($finish -join ',') -ceq 'changeLocation CommunityCenter,end dialogue MorrisTod "{{i18n:Morris.8hearts.JojaWarehouse.11}}"') 'both personal Town answers converge'
                    }
                }
                if ($id -in '6665295','6665296','6665297','5553210','5553214') {
                    $parts = $body.Split('/')
                    $pause = if ($id -ceq '5553210') { 'pause 10' } else { 'pause 50' }
                    Assert-Story ($null -eq $patch['Update'] -and $parts.Length -eq 5 -and
                        $parts[0] -ceq 'continue' -and $parts[1] -cmatch '^-?\d+ -?\d+$' -and
                        $parts[2] -cmatch '^farmer [-\d ]+( Morris [-\d ]+)?$' -and
                        $parts[3] -ceq $pause -and $parts[4] -ceq 'end') "silent local marker $id"
                } elseif ($id -eq '5553213') {
                    Assert-Story ($file -ceq $files[0] -and $null -eq $patch['Update'] -and
                        $null -eq $patch['Enabled'] -and $null -eq $patch['Priority'] -and
                        @($patch['Entries'].Properties()).Count -eq 1) "Emporium host patch $key"
                    # Ignore only staging and speech. Check through the end so
                    # a second change, a fork or an earlier skip fails either variant.
                    $parts = $body.Split('/')
                    $staging = '^(addTemporaryActor|animate|faceDirection|globalFade|pause|playMusic|positionOffset|showFrame|speak|viewport)\b'
                    $effects = $parts[3..($parts.Length - 1)] -cnotmatch $staging
                    $ordered = 'broadcastEvent,specificTemporarySprite jojaCeremony,addConversationTopic jojaEmporium 14,' +
                        'friendship Pierre -1000,friendship Caroline -750,friendship Abigail -250,skippable,' +
                        'end dialogue MorrisTod "{{i18n:Morris.10hearts5.11}}"'
                    Assert-Story ($parts[3] -ceq 'broadcastEvent' -and ($effects -join ',') -ceq $ordered) "Emporium ordered effects $key"
                } elseif ($id -eq '746153081') {
                    $choice = '746153081_PurchasedAuroraVineyard'
                    $grant = '/addMailReceived PlayerWillBuyAuroraVineyard/'
                    Assert-Story ($body.Contains("/fork $choice/") -and !$body.Contains($grant) -and
                        ([string]$patch['Entries'][$choice]).Contains($grant)) 'vineyard purchase is a separate decision'
                }
            }
        }
    }
    Assert-Story ($desk -eq 2 -and $sharedWarp -and $index -eq $keys.Count) 'Emporium transitions and all three downstream gates'
}
