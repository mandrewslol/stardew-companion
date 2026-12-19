# Expanded 1.15.11. Check the active includes, personal conditions and
# ordered effects. A schedule entry alone cannot establish NPC presence.
function Assert-Claire([string]$root) {
    $content = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root 'content.json'))) 'Claire includes'
    $files = @('Assets/CharacterFiles/Schedules/Claire/JojaMart.json',
        'Assets/CharacterFiles/Schedules/Claire/JojaMartRuins.json',
        'Assets/CharacterFiles/Schedules/Claire/MovieTheater.json',
        'code/Festivals/CommunityDay.json','code/NPCs/Claire.json','code/NPCs/Gus.json')
    $included = [Collections.Generic.List[string]]::new()
    foreach ($patch in $content['Changes']) {
        if ([string]$patch['Action'] -ine 'Include') { continue }
        foreach ($path in ([string]$patch['FromFile']).Split(',')) {
            $file = $path.Trim()
            if ($file -notin $files) { continue }
            Assert-Story ($null -eq $patch['When'] -and $null -eq $patch['Enabled'] -and
                $null -eq $patch['Priority']) "Claire include $file"
            $included.Add($file)
        }
    }
    Assert-Story (($included -join ',') -ieq ($files -join ',')) 'Claire include order'

    # Each patch is a separate alternative, including identical entry keys.
    # The sound on the first Saloon answer is not a payment command.
    $saloon = 'skippable,question fork0 "{{i18n:Claire.2hearts.06}}",fork 3219871_HelpPay,addConversationTopic claireSaloon,end dialogue Claire "{{i18n:Claire.2hearts.08}}"'
    $offer = 'addConversationTopic claireSaloonPaid,friendship Claire 50,playSound money,end dialogue Claire "{{i18n:Claire.2hearts.12}}"'
    $four = 'skippable,friendship Claire 50,end dialogue Claire "{{i18n:Claire.4hearts.'
    $six = 'skippable,addConversationTopic claireAerobics,friendship Claire 50,end dialogue Claire "{{i18n:Claire.6hearts.'
    $joja = 'skippable,end dialogue Claire "{{i18n:Claire.10hearts1.Joja.07}}"'
    $theater = 'skippable,end dialogue Claire "{{i18n:Claire.10hearts1.Theater.08}}"'
    $before = 'HasSeenEvent |contains=191393:false'
    $ruins = 'HasSeenEvent:191393,HasFlag |contains=ccMovieTheater:false'
    $movie = 'HasFlag:ccMovieTheater'
    $night = "$before,HasFlag |contains=ccMovieTheater:false"
    $visits = @(
        @('Saloon','3219871/f Claire 500/t 1200 1700','',$saloon),
        @('Saloon','3219871_HelpPay','',$offer),
        @('Saloon','3219871/f Claire 500/t 1710 2200','',$saloon),
        @('Saloon','3219871_HelpPay','',$offer),
        @('Town','3219872/e 3219871/f Claire 1000/w sunny/t 1100 1500',
            "$before,HasSeenEvent |contains=5553210:false",($four + 'JojaA.07}}"')),
        @('Town','3219872/e 3219871/f Claire 1000/w sunny/t 1100 1500',
            'HasSeenEvent:5553210',($four + 'JojaB.07}}"')),
        @('Town','3219872/e 191393/e 3219871/f Claire 1000/w sunny/t 1100 1500',
            "$movie,HasSeenEvent |contains=5553210:false",($four + 'Theater.07}}"')),
        @('Town','3219890/f Claire 250/w sunny/t 800 1500/k 3219875',$ruins,
            'end dialogue Claire "{{i18n:Claire.JojaClose.04}}"'),
        @('Town','3219873/e 3219871/f Claire 1500/w sunny/t 1100 1500',
            "HasSeenEvent |contains=3219872:true,$before",($six + 'Joja.14}}"')),
        @('Town','3219873/e 3219871/f Claire 1500/w sunny/t 1100 1500',
            'HasSeenEvent |contains=502261:true',($six + 'Joja.14}}"')),
        @('Town','3219873/e 3219871/e 191393/f Claire 1500/w sunny/t 1100 1500',
            "HasSeenEvent:3219872,$movie",($six + 'Theater.14}}"')),
        @('SeedShop','3219874/f Claire 2000/t 1100 1700','HasSeenEvent:3219873',
            'skippable,changeLocation Saloon,message "{{i18n:Claire.8hearts.14}}",end dialogue Claire "{{i18n:Claire.8hearts.18}}"'),
        @('Town','3219875/e 3219874/f Claire 2500/w sunny/t 2000 2600',$night,$joja),
        @('Town','3219875/e 3219874/f Claire 2500/w rainy/t 2000 2600',$night,$joja),
        @('Town','3219875/e 3219874/f Claire 2500/w sunny/t 2000 2600',$movie,$theater),
        @('Town','3219875/e 3219874/f Claire 2500/w rainy/t 2000 2600',$movie,$theater)
    )
    $effects = '^(skippable|question|fork|switchEvent|message|changeLocation|end|broadcastEvent|friendship|addConversationTopic|playSound money|money|addMoney|changeMoney|removeMoney|addItem\w*|removeItem|addQuest|removeQuest|mail|mailReceived|addMail\w*|triggerAction)( |$)'
    $count = 0
    $seen = New-StringSet
    foreach ($file in $files) {
        $doc = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
        foreach ($patch in $doc['Changes']) {
            $rows = $patch['Entries']
            if ($rows -isnot [Newtonsoft.Json.Linq.JObject]) { continue }
            $target = [string]$patch['Target']
            $edit = [string]$patch['Action'] -ceq 'EditData' -and $null -eq $patch['Enabled'] -and
                $null -eq $patch['Priority'] -and $null -eq $patch['TargetField'] -and $null -eq $patch['Update']
            $when = $patch.GetValue('When',[StringComparison]::OrdinalIgnoreCase)
            $conditions = [Collections.Generic.List[string]]::new()
            if ($null -ne $when) {
                foreach ($gate in $when.Properties()) { $conditions.Add($gate.Name + ':' + [string]$gate.Value) }
            }
            $gates = $conditions -join ','
            if ($target -like 'Data/Events/*') {
                foreach ($row in $rows.Properties()) {
                    if ($row.Name -notmatch '^(3219890|321987[1-5])(/|_|$)') { continue }
                    $visit = $visits[$count]
                    Assert-Story ($edit -and $file -ceq $files[4] -and $count -lt $visits.Count -and
                        $target -ieq ('Data/Events/' + $visit[0]) -and $row.Name -ceq $visit[1] -and
                        $gates -ieq $visit[2]) "Claire variant $count $($row.Name)"
                    $commands = ([string]$row.Value).Split('/')
                    Assert-Story ((($commands -imatch $effects) -join ',') -ceq $visit[3]) "Claire effects $count"
                    $count++
                }
            }
            if ($target -ieq 'Data/Characters' -and $null -ne $rows['Claire']) {
                Assert-Story ($edit -and $seen.Add('social') -and !$gates -and
                    [string]$rows['Claire']['CanSocialize'] -eq 'true' -and
                    [string]$rows['Claire']['PerfectionScore'] -eq 'true' -and
                    [string]$rows['Claire']['WinterStarParticipant'] -ceq 'PLAYER_HAS_SEEN_EVENT ANY 3219873') 'Claire social and shared festival eligibility'
            }
            if ($target -ieq 'Characters/Dialogue/Gus' -and $null -ne $rows['claireSaloon']) {
                Assert-Story ($edit -and $seen.Add('Gus') -and !$gates -and
                    [string]$rows['claireSaloon'] -ceq '{{i18n:Gus.Dialogue.03}}' -and
                    [string]$rows['claireSaloonPaid'] -ceq '{{i18n:Gus.Dialogue.04}}') 'Gus Saloon answers'
            }
            if ($target -ieq 'Characters/Dialogue/Emily' -and $null -ne $rows['claireAerobics']) {
                Assert-Story ($edit -and $seen.Add('Emily') -and !$gates -and
                    [string]$rows['claireAerobics'] -ceq '{{i18n:Claire.6hearts.Emily}}') 'Emily aerobics topic'
            }
            if ($target -ine 'Characters/Schedules/Claire') { continue }
            if ($file -ceq $files[0] -or $file -ceq $files[2]) {
                $cashier = $file -ceq $files[0]
                $window = if ($cashier) { $before } else { "$movie,HasSeenEvent:191393" }
                $shift = if ($cashier) { '800 JojaMart 9 25' } else { '850 MovieTheater 7 5' }
                Assert-Story ($edit -and $seen.Add($file) -and $gates -ieq $window -and
                    $null -eq $rows['Tue']) "Claire shift $file"
                foreach ($day in 'Mon','Wed','Thu','Fri','Sun') {
                    Assert-Story (([string]$rows[$day]).Contains($shift)) "Claire shift $day $file"
                }
            } elseif ($file -ceq $files[1]) {
                Assert-Story ($edit -and $seen.Add('ruins') -and $gates -ieq $ruins) 'Claire between employers'
                foreach ($day in 'Mon','Tue','Wed','Thu','Fri','Sat','Sun','spring') {
                    Assert-Story ([string]$rows[$day] -ceq '0 Custom_Claire_WarpRoom 1 3 3') "Claire absent baseline $day"
                }
            } elseif ($file -ceq $files[3]) {
                $key = 'FlashShifter.StardewValleyExpandedCP_CommunityDay'
                if ($null -eq $rows[$key]) { continue }
                Assert-Story ($edit -and $seen.Add('CommunityDay') -and
                    $gates -ieq 'HasSeenEvent |contains=191393:true,HasSeenEvent |contains=3219873:true' -and
                    ([string]$rows[$key]).Contains('1130 CommunityCenter 25 11')) 'Claire Community Day visit'
            } elseif ($null -ne $rows['Tue']) {
                $tue = [string]$rows['Tue']
                if ($gates -ieq 'HasSeenEvent:3219873') {
                    Assert-Story ($edit -and $seen.Add('class') -and
                        $tue -like '1030 SeedShop */1300 SeedShop *Claire_Dance */1600 BusStop *') 'Claire aerobics'
                } else {
                    Assert-Story ($edit -and $seen.Contains('class') -and $seen.Add('rain') -and
                        $gates -ieq 'HasSeenEvent:3219873,Weather:Rain' -and
                        $tue -like '1200 SeedShop *Claire_Dance */1600 BusStop *') 'Claire rain override'
                }
            }
        }
    }
    Assert-Story ($count -eq $visits.Count -and $seen.Count -eq 9) 'Claire variants and consequences'
    $lang = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root 'i18n/default.json'))) 'Claire answers'
    $options = ([string]$lang['Claire.2hearts.06']).Split('#')
    Assert-Story ($options.Count -eq 3 -and $options[1] -like '*pay*' -and
        $options[2] -like '*nothing*') 'Claire answer order'
}
