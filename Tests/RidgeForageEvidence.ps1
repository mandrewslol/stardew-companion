# Called by StoryAudit.ps1. Check raw objectives before the compact phase
# report drops the tag and destination fields.
$ridgeForageOrders = New-StringSet

function Assert-RidgeForageOrder([string]$id, $order) {
    if ($id -ceq 'RSV.UntimedSpecialOrder.DaiaQuest') {
        $orderType = 'QF:RSVDaiaBook'
        $gate = 'event_75160187'
        $tags = 'mountain_mistbloom','silver_fish_bones','hollowed_bear','entombed_ring','shell_bracelet',
            'lovers_sorrow','yellow_wood_sculpture','inked_fossil','nightblack_diamond','golden_skull_coral'
        $counts = 25,1,1,1,1,1,1,1,1,1
        Assert-Story ([string]$order['Requester'] -ceq 'Daia' -and [string]$order['Duration'] -ceq 'Month' -and
            [string]$order['Repeatable'] -eq 'false' -and [string]$order['Rewards'][0]['Type'] -ceq 'Mail' -and
            [string]$order['Rewards'][0]['Data']['MailReceived'] -ceq 'RSV.CompleteDaiaQuest') 'forest request and end mail'
    } elseif ($id -ceq 'RSV.UntimedSpecialOrder.HauntedGH') {
        $orderType = 'RSVNonexistent'
        $gate = 'event_75160269'
        $tags = 'mountain_mistbloom','sweet_gem_berry','ruby'
        $counts = 25,10,5
    } else { return }

    $lines = $order['Objectives']
    Assert-Story ($ridgeForageOrders.Add($id) -and [string]$order['OrderType'] -ceq $orderType -and
        [string]$order['RequiredTags'] -ceq $gate -and [string]$order['SpecialRule'] -ceq '' -and
        $lines -is [Newtonsoft.Json.Linq.JArray] -and $lines.Count -eq $tags.Length) "Ridgeside order $id"
    for ($i = 0; $i -lt $tags.Length; $i++) {
        $line = $lines[$i]
        $data = $line['Data']
        Assert-Story ([string]$line['FailOnCompletion'] -in '','false' -and
            [string]$line['RequiredCount'] -ceq [string]$counts[$i] -and
            [string]$data['AcceptedContextTags'] -ceq ('item_' + $tags[$i])) "Ridgeside terms $id/$i"
        if ($id -ceq 'RSV.UntimedSpecialOrder.DaiaQuest' -and $i -gt 0) {
            Assert-Story ([string]$line['Type'] -ceq 'Donate' -and @($data.Properties()).Length -eq 4 -and
                [string]$data['DropBox'] -ceq 'RSVNinja' -and
                [string]$data['DropBoxGameLocation'] -ceq 'Custom_Ridgeside_RSVNinjaHouse' -and
                [string]$data['DropBoxIndicatorLocation'] -ceq '13.5 3.4') "Ridgeside donation $id/$i"
        } else {
            Assert-Story ([string]$line['Type'] -ceq 'Collect' -and @($data.Properties()).Length -eq 1) "Ridgeside fresh counter $id/$i"
        }
    }
}

function Assert-RidgeForageEvidence([string]$root, $baseObjects) {
    if (!$root) { return }
    Assert-Story ($ridgeForageOrders.SetEquals([string[]]@(
        'RSV.UntimedSpecialOrder.DaiaQuest','RSV.UntimedSpecialOrder.HauntedGH'))) 'Ridgeside forage order IDs'
    Assert-Story ($baseObjects['417'].Name -ceq 'Sweet Gem Berry' -and $baseObjects['64'].Name -ceq 'Ruby') 'greenhouse collection objects'
    $file = Join-Path $root 'Data/Objects/Objects.json'
    $doc = Read-CompanionPackJson ([IO.File]::ReadAllText($file)) 'Objects.json'
    $relics = 'Silver Fish Bones','Hollowed Bear','Entombed Ring','Shell Bracelet',"Lover's Sorrow",
        'Yellow Wood Sculpture','Inked Fossil','Nightblack Diamond','Golden Skull Coral'
    $seen = New-StringSet
    $matchesFound = 0
    foreach ($patch in $doc['Changes']) {
        if ([string]$patch['Target'] -cne 'Data/Objects' -or [string]$patch['Action'] -cne 'EditData') { continue }
        foreach ($row in $patch['Entries'].Properties()) {
            $label = [string]$row.Value['Name']
            if ($label -cin $relics) {
                $id = 'Rafseazz.RSVCP_' + $label.Replace(' ','_').Replace("'","_")
                Assert-Story ($seen.Add($label) -and $row.Name -ceq $id -and
                    [string]$row.Value['Type'] -ceq 'Basic' -and [int]$row.Value['Category'] -eq 0) "donation identity $id"
            }
            if ([string]$row.Value['Name'] -cne 'Mountain Mistbloom') { continue }
            Assert-Story ($row.Name -ceq 'Rafseazz.RSVCP_Mountain_Mistbloom' -and
                [string]$row.Value['Type'] -ceq 'Basic' -and [int]$row.Value['Category'] -eq -80) 'Ridgeside flower identity'
            $matchesFound++
        }
    }
    Assert-Story ($matchesFound -eq 1) 'unique Ridgeside flower name'
    Assert-Story ($seen.Count -eq 9) 'all nine forest objects'
    foreach ($person in 'TreehouseGirl','RelicSpirit') {
        $file = Join-Path $root "Assets/Schedules/$person.json"
        $schedule = (Read-CompanionPackJson ([IO.File]::ReadAllText($file)) "$person.json")['Changes'][0]['Entries']
        if ($person -ceq 'TreehouseGirl') {
            $gift = '[Rafseazz.RSVCP_Hollowed_Bear]'
            Assert-Story ([string]$schedule['rain'] -clike '0 Custom_Ridgeside_RidgeForest 162 40 1/*') 'rain meeting'
        } else {
            $gift = '[Rafseazz.RSVCP_Lover_s_Sorrow]'
            Assert-Story ([string]$schedule['3'] -clike '0 Custom_Ridgeside_RidgeForest 60 69 1/*') 'third day meeting'
            for ($d = 6; $d -le 27; $d += 3) { Assert-Story ([string]$schedule["$d"] -ceq 'GOTO 3') "day $d" }
        }
        $file = Join-Path $root "Assets/Dialogue/$person.json"
        $talk = (Read-CompanionPackJson ([IO.File]::ReadAllText($file)) "$person.json")['Changes'][0]['Entries']
        foreach ($day in 'Mon','Tue','Wed','Thu','Fri','Sat','Sun') {
            Assert-Story (([string]$talk[$day]).Contains($gift)) "dialogue item $person $day"
        }
    }

    # FTM is a separate optional content pack. Scanning only forage pools
    # keeps monster loot, shop currency and crafted syrup out of ground routes.
    $file = Join-Path ([IO.Path]::GetDirectoryName($root)) '[FTM] Ridgeside Village/content.json'
    if (!(Test-Path -LiteralPath $file -PathType Leaf)) {
        Write-Warning 'Skipping unavailable Ridgeside FTM forage data'
        return
    }
    $ftm = Read-CompanionPackJson ([IO.File]::ReadAllText($file)) 'content.json'
    $areas = New-StringSet
    foreach ($area in $ftm['Monster_Spawn_Settings']['Areas']) {
        if ([string]$area['UniqueAreaID'] -cne 'RSV Ridge Forest Viperial') { continue }
        $actor = $area['MonsterTypes'][0]
        $settings = $actor['Settings']
        Assert-Story ($areas.Add('Viperial') -and [string]$ftm['MonsterSpawnEnabled'] -eq 'true' -and
            [string]$area['MapName'] -ceq 'Custom_Ridgeside_RidgeForest' -and [string]$actor['MonsterName'] -ceq 'pepper rex' -and
            [string]$settings['Sprite'] -ceq 'Characters/Monsters/RSVViperial' -and
            [string]$settings['Loot'][1] -ceq 'Golden Skull Coral' -and [string]$settings['Loot'][2] -ceq 'Entombed Ring' -and
            [string]$area['ExtraConditions']['GameStateQueries'][0] -ceq '!PLAYER_HAS_ITEM Any Rafseazz.RSVCP_Ancient_Music_Box') 'forest drops'
    }
    $points = @{
        'Silver Fish Bones' = '72,98/72,98','77,78/77,78','70,68/70,68'
        'Inked Fossil' = '72,98/72,98','77,78/77,78','70,68/70,68','128,36/128,36','146,53/146,53','148,82/148,82'
        'Nightblack Diamond' = '21,113/27,116','49,15/51,17','100,15/102,18','93,40/99,43','83,42/86,44','101,77/103,78'
        'Yellow Wood Sculpture' = '10,117/10,117'
        'Shell Bracelet' = '42,12/42,12'
    }
    Assert-Story ([string]$ftm['ForageSpawnEnabled'] -eq 'true') 'Ridgeside FTM forage enabled'
    $maps = New-StringSet
    foreach ($area in $ftm['Forage_Spawn_Settings']['Areas']) {
        $item = ([string]$area['UniqueAreaID']) -creplace '^RSV Ridge Forest ',''
        if ($points.ContainsKey($item)) {
            $time = if ($item -ceq 'Nightblack Diamond') { 1800 } else { 600 }
            $weather = if ($item -cin 'Yellow Wood Sculpture','Shell Bracelet') { 'Rain,Storm,Snow' } else { '' }
            $coordinates = New-StringSet
            foreach ($p in $area['IncludeCoordinates']) { [void]$coordinates.Add([string]$p) }
            $today = [Collections.Generic.List[string]]::new()
            foreach ($w in $area['ExtraConditions']['WeatherToday']) { $today.Add([string]$w) }
            Assert-Story ($areas.Add($item) -and [string]$area['MapName'] -ceq 'Custom_Ridgeside_RidgeForest' -and
                [int]$area['SpawnTiming']['StartTime'] -eq $time -and
                ($today -join ',') -ceq $weather -and
                $coordinates.IsSupersetOf([string[]]@($points[$item]))) "forest spawn $item"
            foreach ($season in 'Spring','Summer','Fall','Winter') {
                Assert-Story ([string]$area[$season + 'ItemIndex'][0] -ceq $item) "forest pool $item $season"
            }
        }
        $seasons = 0
        foreach ($season in 'Spring','Summer','Fall','Winter') {
            $pool = $area[$season + 'ItemIndex']
            foreach ($name in $pool) {
                if ([string]$name -ceq 'Mountain Mistbloom') { $seasons++; break }
            }
        }
        if ($seasons -eq 0) { continue }
        $map = [string]$area['MapName']
        $timing = $area['SpawnTiming']
        $gate = $area['ExtraConditions']
        $cp = $gate['CPConditions']
        Assert-Story ($maps.Add($map) -and $seasons -eq 4 -and [int]$timing['StartTime'] -eq 600 -and
            [int]$timing['EndTime'] -eq 600 -and [string]$timing['OnlySpawnIfAPlayerIsPresent'] -eq 'false') 'Ridgeside flower spawn time'
        foreach ($key in 'Years','Seasons','Days','WeatherYesterday','WeatherTomorrow','GameStateQueries','EPUPreconditions') {
            Assert-Story ($gate[$key] -is [Newtonsoft.Json.Linq.JArray] -and $gate[$key].Count -eq 0) "Ridgeside flower restriction $key"
        }
        if ($map -ceq 'Custom_Ridgeside_RidgeForest') {
            Assert-Story ([string]$area['UniqueAreaID'] -ceq 'RSV Ridge Forest Mistbloom' -and
                [int]$area['DaysUntilSpawnsExpire'] -eq 1 -and [int]$area['MinimumSpawnsPerDay'] -eq 10 -and
                [int]$area['MaximumSpawnsPerDay'] -eq 20 -and [string]$area['IncludeTerrainTypes'][0] -ceq 'Grass' -and
                @($cp.Properties()).Length -eq 0 -and $gate['WeatherToday'].Count -eq 2 -and
                [string]$gate['WeatherToday'][0] -ceq 'Rain' -and [string]$gate['WeatherToday'][1] -ceq 'Storm') 'forest flower conditions'
        } elseif ($map -ceq 'Custom_Ridgeside_AguarCave') {
            Assert-Story ([string]$area['UniqueAreaID'] -ceq 'RSV Aguar Flower Cave' -and
                [int]$area['DaysUntilSpawnsExpire'] -eq 14 -and [int]$area['MaximumSpawnsPerDay'] -eq 1 -and
                $gate['WeatherToday'].Count -eq 0 -and @($cp.Properties()).Length -eq 2 -and
                [string]$cp['HasDialogueAnswer'] -ceq '751600641' -and
                [string]$cp['HasDialogueAnswer|contains=751600642'] -ceq 'false') 'cave flower conditions'
        }
    }
    Assert-Story ($areas.Count -eq 6) 'forest ground and combat sources'
    Assert-Story ($maps.SetEquals([string[]]@('Custom_Ridgeside_RidgeForest','Custom_Ridgeside_AguarCave'))) 'Ridgeside flower ground sources'
}
