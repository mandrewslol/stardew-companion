# Run under PowerShell 7 against a built release. No game startup, save, log,
# event action or Content Patcher evaluation. Only report counts and fixture IDs.
param(
    [Parameter(Mandatory)][string] $GamePath,
    [Parameter(Mandatory)][string] $Output,
    [switch] $TraceConditions
)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\ReadPack.ps1"
foreach ($file in @('MonoGame.Framework','StardewValley.GameData','xTile','smapi-internal\SMAPI.Toolkit.CoreInterfaces','StardewModdingAPI','Stardew Valley')) {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $GamePath "$file.dll"))
}
$dll = [Reflection.Assembly]::LoadFrom((Join-Path $Output 'StardewCompanion.dll'))
$factType = $dll.GetType('StardewCompanion.EventFacts')
$rules = $dll.GetType('StardewCompanion.EventRules')
$read = $rules.GetMethod('Read')
$suggest = $rules.GetMethod('Suggest')
$apply = $dll.GetType('StardewCompanion.EventEntry').GetMethod('Apply')
$landing = $dll.GetType('StardewCompanion.RidgeLanding').GetMethod('Read')
$calendar = $dll.GetType('StardewCompanion.RidgeCalendar').GetMethod('Read')
$scheduled = $dll.GetType('StardewCompanion.RidgeCalendar').GetField('Visits','NonPublic,Static').GetValue($null)
$admission = $factType.GetProperty('Admission',[Reflection.BindingFlags]'NonPublic,Instance')
$cinema = $dll.GetType('StardewCompanion.Cinema')
$office = $cinema.GetField('Buy','NonPublic,Static').GetValue($null)
$buy = $cinema.GetConstructors()[0].Invoke([object[]]@($office,$null,'',$false))
$isEntry = $rules.GetMethod('IsEntryKey')
$roots = [ordered]@{
    AGE = "[CP] Adventurer's Guild Expanded for 1.6"
    RSV = 'Ridgeside Village\[CP] Ridgeside Village'
    SVE = 'Stardew Valley Expanded\[CP] Stardew Valley Expanded'
}
$installed = @{}
$definitions = [Collections.Generic.List[object]]::new()
$rows = foreach ($pack in $roots.Keys) {
    $folder = Join-Path $GamePath ('Mods\' + $roots[$pack])
    $installed[$pack] = [bool](Test-Path -LiteralPath $folder -PathType Container)
    if (!$installed[$pack]) { Write-Warning "$pack unavailable. Skipping its event checks."; continue }
    foreach ($file in Get-ChildItem -LiteralPath $folder -Recurse -File -Filter '*.json') {
        if ($file.FullName -match '[\\/]i18n[\\/]' -or $file.Name -eq 'CutContent.json') { continue }
        $raw = [IO.File]::ReadAllText($file.FullName)
        if ($raw -notmatch 'data/(events/|quests|specialorders|secretnotes|bundles)' -or $raw -notmatch '"Entries"') { continue }
        $doc = Read-CompanionPackJson $raw $file.Name
        if ($null -eq $doc) { continue }
        foreach ($target in $doc.SelectTokens('$..Target')) {
            if ($target.ToString() -match '^data/(quests|specialorders|secretnotes|bundles)$') {
                $kind = $Matches[1]
                $entries = $target.Parent.Parent['Entries']
                if ($entries -is [Newtonsoft.Json.Linq.JObject]) {
                    foreach ($prop in $entries.Properties()) {
                        if ($prop.Value.Type -eq 'Null') { continue }
                        $definitions.Add([pscustomobject]@{ Pack=$pack; Kind=$kind; Id=$prop.Name; Data=$prop.Value })
                    }
                }
            }
            if ($target.ToString() -notmatch '^data/events/(.+)$') { continue }
            $map = $Matches[1]
            if ($map -eq 'Farm') { $map = 'Farm' }
            if ($map -eq 'Mine') { $map = 'Mine' }
            if ($map -eq 'Town') { $map = 'Town' }
            if ($map -eq 'Beach') { $map = 'Beach' }
            if ($map -eq 'FarmHouse') { $map = 'FarmHouse' }
            if ($map -eq 'AdventureGuild') { $map = 'AdventureGuild' }
            if ($map -eq 'Saloon') { $map = 'Saloon' }
            if ($map -eq 'Caldera') { $map = 'Caldera' }
            if ($map -eq 'WizardHouse') { $map = 'WizardHouse' }
            if ($map -eq 'BusStop') { $map = 'BusStop' }
            if ($map -eq 'ArchaeologyHouse') { $map = 'ArchaeologyHouse' }
            if ($map -eq 'JojaMart') { $map = 'JojaMart' }
            if ($map -eq 'Custom_MorrisProperty') { $map = 'Custom_MorrisProperty' }
            if ($map -eq 'SeedShop') { $map = 'SeedShop' }
            if ($map -eq 'Hospital') { $map = 'Hospital' }
            if ($map -eq 'Blacksmith') { $map = 'Blacksmith' }
            if ($map -eq 'ScienceHouse') { $map = 'ScienceHouse' }
            if ($map -eq 'SamHouse') { $map = 'SamHouse' }
            $patch = $target.Parent.Parent
            if ($patch['Entries'] -isnot [Newtonsoft.Json.Linq.JObject]) { continue }
            foreach ($property in $patch['Entries'].Properties()) {
                $key = $property.Name
                if (!$isEntry.Invoke($null, @($key)) -or $property.Value.Type -eq 'Null') { continue }
                $when = if ($null -ne $patch['When']) { $patch['When'].ToString([Newtonsoft.Json.Formatting]::None) } else { '' }
                [pscustomobject]@{ Pack=$pack; Map=$map; Key=$key; Id=$key.Split('/')[0]; When=$when }
            }
        }
    }
}

# Resolve the installed templates with invented numbers only. Never ask CP
# or the expansion to initialize its clock or to evaluate an expression.
if ($installed.RSV) {
    $contentPath=Join-Path $GamePath ('Mods\'+$roots.RSV+'\content.json')
    $packDoc=Read-CompanionPackJson ([IO.File]::ReadAllText($contentPath)) 'content.json'
    $seasonKeys=@{}
    foreach ($token in $packDoc['DynamicTokens']) {
        if ([string]$token['Name'] -ceq 'IreneFreeDaysForEvent') {
            $seasonKeys.Add([string]$token['When']['Season'],[string]$token['Value'])
        }
    }
    if ($seasonKeys.Count -ne 4) { throw 'Check the four Irene calendar options' }
}
function Resolve-RidgeFixture($row,[int]$anchor,[string]$season) {
    if ($row.When -or $row.Pack -cne 'RSV' -or !$scheduled.ContainsKey($row.Id)) { throw "Unknown dynamic visit $($row.Id)" }
    $key=$row.Key
    if ($row.Id -eq '75160324') { $key=$key.Replace('{{IreneFreeDaysForEvent}}',$seasonKeys[$season]) }
    else {
        $offset=$scheduled[$row.Id].Offset
        $pattern='{{Query: {{Rafseazz.RidgesideVillage/RSVInstallDay}} + '+$offset+'}}'
        $key=$key.Replace($pattern,[string]($anchor+$offset))
    }
    if ($key.Contains('{{')) { throw "Check dynamic event $($row.Id)" }
    return [pscustomobject]@{Map=$row.Map;Id=$row.Id;Key=$key}
}
function Reset-EventFixture {
    $script:rain=$false
    $script:arrival = $true
    $script:seen = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $script:flags = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $script:quests = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $script:dating = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $script:answers = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $script:topics = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $script:notes = [Collections.Generic.HashSet[int]]::new()
    $script:bag = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $script:points = @{}
    $script:green = $false
    $saw = [Func[string,bool]]{param($id) $script:seen.Contains($id)}
    $mail = [Func[string,bool]]{param($id) $script:flags.Contains($id)}
    $friends = [Func[string,Nullable[int]]]{param($who) $script:points[$who]}
    $carry = [Func[string,int]]{param($item) [int]$script:bag.Contains($item)}
    $label = [Func[string,string]]{param($item) $item}
    $zero = [Func[string,int]]{param($item) 0}
    $script:facts = $factType.GetConstructors()[0].Invoke([object[]]@(
        2, 'summer', 14, 1300, [uint32]155, [uint32]10000, 1200, $true, $null,
        $saw, $mail, $friends, $carry, $label, $zero, $mail, $false))
    $facts.ActiveQuest = [Func[string,bool]]{param($id) $script:quests.Contains($id)}
    $facts.AnyMail = $mail
    $facts.Festival = $false
    $facts.FestivalOn = [Func[string,int,bool]]{param($s,$d) $false}
    $facts.Dating = [Func[string,bool]]{param($name) $script:dating.Contains($name)}
    $facts.Present = [Func[string,string,Nullable[bool]]]{param($map,$name) $false}
    $facts.FreeSlots = 5
    $facts.MineTrips = 0
    $facts.HouseLevel = 2
    $facts.Walnuts = 10
    $facts.Joja = $false
    $facts.Male = $false
    $facts.TroutDerby = $false
    $facts.MostKills = 0
    $facts.Answered = [Func[string,bool]]{param($id) $script:answers.Contains($id)}
    $facts.Dialogue = [Func[string,bool]]{param($id) $script:topics.Contains($id)}
    $facts.Note = [Func[int,bool]]{param($id) $script:notes.Contains($id)}
    $facts.WednesdayShopping = $false
    $admission.SetValue($facts,$buy)
}
function Read-EventFixture($row) {
    $conditions = [string[]]@([StardewValley.Event]::SplitPreconditions($row.Key) | Select-Object -Skip 1)
    $route = if ($row.Id -cin '75160065','75160070','75160353','75160319') {
        $landing.Invoke($null,[object[]]@($facts,$row.Map,$row.Key,$green,$script:arrival))
    } elseif ($scheduled.ContainsKey($row.Id)) {
        $calendar.Invoke($null,[object[]]@($facts,$row.Map,$row.Key,$rain,$true))
    } else { $read.Invoke($null, [object[]]@($facts, $row.Map, $conditions, ($green -or $rain))) }
    if ($null -ne $route) {
        $apply.Invoke($null, [object[]]@($facts, $row.Id, $route, $green, $installed.SVE, $installed.RSV, $installed.AGE))
    }
}
function Test-EventSuggestion($row, $route) {
    $suggest.Invoke($null,[object[]]@($facts,$row.Id,$route,$true,$installed.SVE,$installed.RSV,$installed.AGE))
}

# These are raw pack alternatives. A matching key is not proof its outer patch
# is active. Classify one synthetic snapshot, including intended exclusions.
Reset-EventFixture
$points.Yuuma = 500
$flags.Add('guildMember') | Out-Null
$seen.UnionWith([string[]]@('1000034','75160263','15389722','9280004'))
foreach ($pack in $roots.Keys) {
    if (!$installed[$pack]) { continue }
    $items = @($rows | Where-Object Pack -eq $pack)
    if (!$items.Count) { throw "Missing $pack event keys" }
    $external = 0
    $counts = [ordered]@{ Excluded=0; Unverified=0; Blocked=0; Guide=0; Eligible=0 }
    $resolved=0
    foreach ($item in $items) {
        if ($item.When) { $external++ }
        if ($item.Key.Contains('{{')) {
            if ($TraceConditions) { Write-Output "Dynamic $($item.Key)" }
            $item=Resolve-RidgeFixture $item 100 $facts.Season
            $resolved++
        }
        if ($item.Key -match 'InexistentMailFlag|RSVnonexistentMailFlag' -or
            $item.Id -in '75160193','75160403','75160060','75160404','75160175','75160176') { $counts.Excluded++; continue }
        $route = Read-EventFixture $item
        if (!$route) { $counts.Excluded++ }
        elseif ($route.Description -match 'Check   ') {
            if ($TraceConditions) { Write-Output "Review $($item.Key)" }
            $counts.Unverified++
        }
        elseif (Test-EventSuggestion $item $route) { $counts.Eligible++ }
        elseif ($route.State -eq 'Blocked') { $counts.Blocked++ }
        else { $counts.Guide++ }
    }
    $summary = ($counts.Keys | ForEach-Object { "$_=$($counts[$_])" }) -join ', '
    Write-Output "$pack raw event alternatives $($items.Count) ($external with outer conditions, $resolved substituted). Synthetic snapshot with example doors and ticket purchase $summary."
}

# Assert exact transitions separately, including known When gates. An all-off
# implementation must fail the positive cases even if parsing never throws.
$assertions = 0
function Confirm-Event([string] $id, [bool] $expected, [string] $state, [string] $when = '') {
    $row = $rows | Where-Object Id -eq $id | Select-Object -First 1
    if (!$row -or ($when -and $row.When -notmatch $when)) { throw "Recheck installed patch for event $id" }
    Confirm-EventRow $row $expected $state
}
function Confirm-EventRow($row, [bool] $expected, [string] $state) {
    $route = Read-EventFixture $row
    if (!$route -or $route.State -ne $state -or (Test-EventSuggestion $row $route) -ne $expected) {
        throw "Event $($row.Id) in $($row.Map) expected state $state and eligibility $expected. Observed $($route.State), $($route.Locked) $($route.Uncertain)"
    }
    $script:assertions++
}
# Check the installed base-game keys through the same parser as the packs.
$homeVisits=$dll.GetType('StardewCompanion.HomeVisit').GetField('Visits','Static,NonPublic').GetValue($null)
$openings=$dll.GetType('StardewCompanion.StoryEntrance').GetField('Visits','Static,NonPublic').GetValue($null)
$cm=[Microsoft.Xna.Framework.Content.ContentManager]::new([Microsoft.Xna.Framework.GameServiceContainer]::new(),(Join-Path $GamePath 'Content'))
try {
    foreach ($id in $openings.Keys) {
        $opening=$openings[$id]
        $scene=$cm.Load[Collections.Generic.Dictionary[string,string]]("Data/Events/"+$opening.Map)
        if (!$scene.ContainsKey($opening.Key)) { throw "Recheck opening visit $id" }
        $visits=@([pscustomobject]@{Id=$id;Key=$opening.Key;Map=$opening.Map})
        if ($id -eq '100162') {
            if ($scene[$opening.Key] -cnotmatch '/addQuest 14/.*awardFestivalPrize sword') { throw 'Check mine introduction' }
            if ($installed.SVE) {
                $mine=@($rows | Where-Object Id -ceq $id)
                if ($mine.Count -ne 1 -or $mine[0].Key -cne $opening.Key -or $mine[0].Map -ine $opening.Map) { throw 'Check SVE mine' }
                $visits+=$mine
            }
        }
        foreach ($visit in $visits) {
            Reset-EventFixture
            $facts.Year=if ($id -eq '102') {1} else {3}
            $facts.Season='winter'
            $facts.Walnuts=101
            $flags.UnionWith([string[]]@('willyBackRoomInvitation','landslideDone'))
            Confirm-EventRow $visit $true Now
            switch ($id) {
                '100162' { $facts.FreeSlots=0 }
                '9348571' { [void]$flags.Remove('willyBackRoomInvitation') }
                '10040609' { $facts.Walnuts=100 }
                default { $facts.Host=$false }
            }
            Confirm-EventRow $visit $false Blocked
        }
    }
    foreach ($id in $homeVisits.Keys) {
        $area=$homeVisits[$id].Map
        $scene=$cm.Load[Collections.Generic.Dictionary[string,string]]("Data/Events/$area")
        $keys=@($scene.Keys | Where-Object { $_.StartsWith("$id/") })
        if ($keys.Count -ne 1) { throw "Recheck base scene $id" }
        Reset-EventFixture
        $facts.Day=3
        $facts.Time=700
        $facts.SquidFest=$false
        $facts.BaseFishing=0
        $facts.PetChoice=if ($id -eq '1590166') {'Cat'} else {'Dog'}
        $facts.HasPet=[Func[Nullable[bool]]]{ $false }
        $facts.DoubleBed=[Func[Nullable[bool]]]{ $true }
        $facts.Visible=[Func[string,Nullable[bool]]]{param($npc) $true}
        $facts.Present=[Func[string,string,Nullable[bool]]]{param($place,$npc) $true}
        $facts.Spouse=if ($id -eq '4324303') {'Penny'} else {'Elliott'}
        $points.Alex=2000
        $points.Elliott=3500
        $seen.UnionWith([string[]]@('3','3912126','739330','4325434'))
        $visit=[pscustomobject]@{Id=$id;Key=$keys[0];Map=$area}
        Confirm-EventRow $visit $true Now
        switch ($id) {
            '288847' { $facts.SquidFest=$true }
            '43' { $facts.SquidFest=$true }
            '5' { $facts.Visible=[Func[string,Nullable[bool]]]{param($npc) $false} }
            '1590166' { $facts.HasPet=[Func[Nullable[bool]]]{ $true } }
            '897405' { $facts.PetChoice='cat' }
            '3912125' { $facts.FestivalOn=[Func[string,int,bool]]{param($s,$d) $d -eq 10} }
            '980559' { $facts.BaseFishing=1 }
            '3912132' { [void]$topics.Add('elliottGone') }
            '4324303' { $facts.DoubleBed=[Func[Nullable[bool]]]{ $false } }
            default { throw "Supply a negative case for $id" }
        }
        Confirm-EventRow $visit $false Blocked
    }
} finally { $cm.Dispose() }
if ($installed.AGE) {
    Reset-EventFixture
    $null = $seen.Add('9280019')
    $bag.UnionWith([string[]]@('supert_TrueSlimeEnergy','421','269','557'))
    Confirm-Event 9280020 $true Now 'sewerChanges'
    foreach ($item in 'supert_TrueSlimeEnergy','421','269','557') {
        $null = $bag.Remove($item)
        Confirm-Event 9280020 $false Blocked
        $null = $bag.Add($item)
    }
    $null = $seen.Add('9280020')
    Confirm-Event 9280020 $false Now
    Reset-EventFixture
    $null = $bag.Add('supert_SlimeGem')
    Confirm-Event 9280006 $false Blocked 'HasActiveQuest.*9280005'
    $null = $quests.Add('9280005')
    Confirm-Event 9280006 $true Now
    $null = $seen.Add('9280006')
    Confirm-Event 9280006 $false Now
    Confirm-Event 9280008 $false Blocked
    $null = $bag.Add('supert_SlimeSoul')
    # The raw wing key permits an early handoff. Route to the farm first.
    Confirm-Event 9280008 $false Now
    Confirm-Event 9280007 $true Now
    $null = $seen.Add('9280007')
    Confirm-Event 9280008 $true Now
    $null = $quests.Add('9280006')
    Confirm-Event 9280008 $false Now
}
if ($installed.RSV) {
    $dynamic=@($rows | Where-Object Key -Like '*{{*')
    if ($dynamic.Count -ne 9) { throw 'Recheck dynamic event coverage' }
    Reset-EventFixture
    Confirm-Event 75160086 $true Now
    $rain=$true
    Confirm-Event 75160086 $false Blocked
    foreach ($raw in $dynamic) {
        if ($raw.Id -eq '75160324') {
            foreach ($season in 'spring','summer','fall','winter') {
                Reset-EventFixture
                $facts.Season=$season
                $seen.UnionWith([string[]]@('75160323','75160338'))
                $points.Irene=2000
                $visit=Resolve-RidgeFixture $raw 0 $season
                for ($day=1;$day -le 28;$day++) {
                    $facts.Day=$day
                    $eligible=($season -eq 'spring' -and $day -in 14..18) -or ($season -eq 'fall' -and $day -in 1..4)
                    $result=if ($eligible) {'Now'} else {'Blocked'}
                    Confirm-EventRow $visit $eligible $result
                }
            }
            continue
        }
        foreach ($anchor in 0,125,1456) {
            Reset-EventFixture
            $visit=Resolve-RidgeFixture $raw $anchor 'summer'
            $rain=$visit.Key.Contains('/w rainy')
            $points.Yuuma=1
            foreach ($prior in [regex]::Matches($visit.Key,'/e (\d+)')) { [void]$seen.Add($prior.Groups[1].Value) }
            $facts.Played=$anchor+$scheduled[$raw.Id].Offset
            $preview=$visit.Id -in '75160252','75160253'
            Confirm-EventRow $visit $preview Blocked
            $facts.Played++
            Confirm-EventRow $visit $true Now
            if ($visit.Key.Contains('/H/')) {
                $facts.Host=$false
                Confirm-EventRow $visit $false Blocked
                $facts.Host=$true
            }
            if ($visit.Key.Contains('/w ')) {
                $rain=!$rain
                Confirm-EventRow $visit $false Blocked
                $rain=!$rain
            }
            if ($visit.Key -match '/k (\d+)') {
                [void]$seen.Add($Matches[1])
                Confirm-EventRow $visit $false Blocked
            }
            if ($visit.Key.Contains('/e ')) {
                $seen.Clear()
                Confirm-EventRow $visit $false Blocked
            }
        }
    }
    $arrivals=@($rows | Where-Object Id -in '75160065','75160070','75160353','75160319')
    if ($arrivals.Count -ne 5) { throw 'Recheck Ridgeside arrival alternatives' }
    foreach ($visit in $arrivals) {
        Reset-EventFixture
        $facts.Time=if ($visit.Id -eq '75160070') {900} else {1100}
        $seen.UnionWith([string[]]@('75160416','75160375'))
        if ($visit.Key.EndsWith('/e 75160453')) { [void]$seen.Add('75160453') }
        $friend=[regex]::Match($visit.Key,'/f (\w+) (\d+)')
        $name=$friend.Groups[1].Value
        $points[$name]=[int]$friend.Groups[2].Value
        Confirm-EventRow $visit $true Now
        $arrival=$false
        Confirm-EventRow $visit $false Check
        $arrival=$true
        $points[$name]--
        Confirm-EventRow $visit $false Blocked
        $points[$name]++
        $green=$true
        Confirm-EventRow $visit $false Blocked
        $green=$false
        if ($visit.Id -eq '75160319') {
            [void]$topics.Add('RSV_BryleIntro')
            Confirm-EventRow $visit $false Blocked
            $topics.Clear()
            if (!$seen.Remove('75160453')) { [void]$seen.Add('75160453') }
            Confirm-EventRow $visit $false Blocked
        }
    }
    Reset-EventFixture
    $points.Bert=2000
    [void]$seen.Add('75160067')
    foreach ($choice in '75160671','75160672') {
        $answers.Clear()
        [void]$answers.Add($choice)
        if ($choice -eq '75160671') {
            Confirm-Event 75160068 $true Now
            Confirm-Event 75160069 $false Blocked
        } else {
            Confirm-Event 75160068 $false Blocked
            Confirm-Event 75160069 $true Now
        }
    }
    Reset-EventFixture
    $facts.Day=28
    $points.Torts=2500
    $seen.UnionWith([string[]]@('75160286','75160284','191393'))
    $notes.UnionWith([int[]]@(-75160,-75161,-75162))
    $answers.UnionWith([string[]]@('751602801','751602811','751602821','751602832','751602841','751602856'))
    Confirm-Event 75160287 $true Now
    foreach ($choice in @($answers)) {
        [void]$answers.Remove($choice)
        Confirm-Event 75160287 $false Blocked
        [void]$answers.Add($choice)
    }
    foreach ($note in @($notes)) {
        [void]$notes.Remove($note)
        Confirm-Event 75160287 $false Blocked
        [void]$notes.Add($note)
    }
    Reset-EventFixture
    [void]$seen.Add('75160398')
    $facts.Time=2000
    [void]$answers.Add('751603982')
    Confirm-Event 75160399 $true Now
    Confirm-Event 75160400 $false Blocked
    $answers.Clear()
    [void]$answers.Add('751603981')
    Confirm-Event 75160399 $false Blocked
    Confirm-Event 75160400 $true Now
    Reset-EventFixture
    [void]$answers.Add('75163044')
    Confirm-Event 75160405 $false Blocked
    [void]$answers.Add('75163522')
    Confirm-Event 75160405 $true Now
    Reset-EventFixture
    $facts.Time=900
    [void]$seen.Add('75160324')
    foreach ($farewell in @($rows | Where-Object Id -ceq '75160431')) {
        $answers.Clear()
        if ($farewell.When -match 'true') { [void]$answers.Add('7516439') }
        Confirm-EventRow $farewell $false Blocked
        [void]$answers.Add([regex]::Match($farewell.Key,'/q (\d+)').Groups[1].Value)
        Confirm-EventRow $farewell $true Now
        if ($farewell.Key.Contains('/q 7516324/')) {
            [void]$answers.Add('7516439')
            Confirm-EventRow $farewell $false Blocked
        }
    }
    foreach ($visit in @($rows | Where-Object Id -in '75160449','75160452','75160453')) {
        Reset-EventFixture
        $facts.Time=if ($visit.Id -eq '75160453') {2000} else {1300}
        $points.Bryle=2000
        $seen.UnionWith([string[]]@('75160320','75160451','75160452'))
        [void]$seen.Remove($visit.Id)
        if ($visit.Key.Contains('/n FayeBryleLoveStory')) { [void]$flags.Add('FayeBryleLoveStory') }
        $topic=[regex]::Match($visit.Key,'/A (\w+)').Groups[1].Value
        Confirm-EventRow $visit $true Now
        [void]$topics.Add($topic)
        Confirm-EventRow $visit $false Blocked
    }
    Reset-EventFixture
    Confirm-Event 75160385 $false Blocked
    [void]$seen.Add('75160181')
    Confirm-Event 75160385 $false Blocked
    $facts.Time = 2300
    Confirm-Event 75160385 $true Now
    $facts.Host = $false
    Confirm-Event 75160385 $false Blocked
    $facts.Host = $true
    [void]$seen.Add('75160182')
    Confirm-Event 75160385 $false Blocked
    Reset-EventFixture
    [void]$seen.Add('75160441')
    $points.Zayne = 2500
    [void]$dating.Add('Zayne')
    Confirm-Event 75160442 $false Blocked
    [void]$flags.Add('GH1letter')
    Confirm-Event 75160442 $true Now
    [void]$flags.Remove('GH1letter')
    [void]$flags.Add('GH1Letter')
    Confirm-Event 75160442 $true Now
    $points.Zayne = 2499
    Confirm-Event 75160442 $false Blocked
    $points.Zayne = 2500
    $dating.Clear()
    Confirm-Event 75160442 $false Blocked
    Reset-EventFixture
    Confirm-Event 75160247 $false Blocked 'Celebrant'
    [void]$flags.Add('RSV.UnlockHotelExpansion')
    [void]$flags.Add('RSV.BirthdayBooked')
    Confirm-Event 75160247 $false Blocked 'Celebrant'
    $facts.HotelGuest = 'Test'
    $parties = @($rows | Where-Object Id -CEQ '75160247')
    if ($parties.Length -ne 3) { throw 'Review Ridgeside birthday variants' }
    foreach ($party in $parties) {
        if ($party.When -cnotmatch 'Celebrant' -or $party.Key -cne '75160247') { throw 'Review birthday trigger' }
        Confirm-EventRow $party $true Now
    }
    $facts.Time = 2400
    [void]$flags.Add('HasTownKey')
    Confirm-Event 75160247 $false Blocked
    Reset-EventFixture
    $points.Jio = 2249
    Confirm-Event 75160200 $false Blocked
    $points.Jio = 2250
    Confirm-Event 75160200 $true Now
    $points.Daia = 1000
    Confirm-Event 75160202 $false Blocked
    $null = $seen.Add('75160201')
    Confirm-Event 75160202 $true Now
    $points.Daia = 999
    Confirm-Event 75160202 $false Blocked
    Confirm-Event 75160262 $false Blocked
    $null = $seen.Add('75160256')
    Confirm-Event 75160262 $true Now
    Reset-EventFixture
    Confirm-Event 75160264 $false Blocked
    $null = $seen.Add('75160263')
    Confirm-Event 75160264 $true Now
    $green = $true
    Confirm-Event 75160264 $false Blocked
    $green = $false
    $facts.Day = 3
    $points.Yuuma = 500
    Confirm-Event 75160110 $false Blocked
    $facts.WednesdayShopping = $true
    Confirm-Event 75160110 $true Now
}
if ($installed.SVE) {
    # Each patch has its own outer conditions. Check both alternatives for
    # the shared keys, and all three seasonal keys at the Railroad.
    $followUps = $dll.GetType('StardewCompanion.ExpandedFollowUp').GetField('Visits','Static,NonPublic').GetValue($null)
    $branches = @{
        '6951321' = '{"HasSeenEvent |contains=6951319":true}'
        '65360188' = '{"HasSeenEvent":"65360187"}'
        '65360182' = @(
            '{"Hearts:Lance":"{{Range: 2, 14}}","HasSeenEvent |contains=6951321":true}'
            '{"HasSeenEvent |contains=6951321":true,"HasFlag |contains=galaxySword":true,"HasFlag":"ccMovieTheater, ccMovieTheaterJoja","HasWalletItem":"SkullKey"}'
        )
        '5407916' = @(
            '{"HasFlag":"OliviaReception","Year":"1"}'
            '{"HasFlag":"OliviaReception","Year":"2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20"}'
        )
        '5407917' = @(
            '{"Season":"Spring","HasFlag":"SusanQualityFertilizer"}'
            '{"Season":"Summer","HasFlag":"SusanQualityFertilizer"}'
            '{"Season":"Fall","HasFlag":"SusanQualityFertilizer"}'
        )
        '1090507' = @(
            '{"HasFlag":"GaveVoidSouls"}'
            '{"HasFlag":"GaveVoidSouls","Spouse":"Lance","HasSeenEvent|contains=65360198":true}'
        )
        '746153084' = '{"HasFlag":"AuroraVineyardDeedOfLand"}'
    }
    foreach ($id in $branches.Keys) {
        $visits = @($rows | Where-Object { $_.Pack -ceq 'SVE' -and $_.Id -ceq $id })
        if ($visits.Count -eq 0 -or (Compare-Object @($branches[$id]) @($visits.When) -CaseSensitive)) {
            throw "Check the installed Expanded follow-up conditions for $id"
        }
        foreach ($visit in $visits) {
            Reset-EventFixture
            $facts.Time = 1000
            $patch = $visit.When | ConvertFrom-Json
            if ($patch.Season) { $facts.Season = $patch.Season.ToLowerInvariant() }
            if ($patch.Year -ceq '1') { $facts.Year = 1 }
            if ($id -ceq '1090507') { $facts.Time = 2000 }
            if (!$followUps[$id].Matches($visit.Map,$visit.Key,$facts.Season)) { throw "Check the installed Expanded key $id" }
            Confirm-EventRow $visit $false Blocked
            switch ($id) {
                '6951321' {
                    [void]$seen.Add('6951319')
                    $facts.FreeSlots = 0
                    Confirm-EventRow $visit $false Blocked
                    $facts.FreeSlots = 1
                }
                '65360188' {
                    [void]$seen.Add('67363138')
                    Confirm-EventRow $visit $false Blocked
                    [void]$seen.Remove('67363138')
                    [void]$seen.Add('65360187')
                    $facts.FreeSlots = 0
                    Confirm-EventRow $visit $false Blocked
                    $facts.FreeSlots = 1
                }
                '65360182' {
                    [void]$seen.Add('6951321')
                    if ($patch.'Hearts:Lance') { $points.Lance = 500 }
                    else { $flags.UnionWith([string[]]@('galaxySword','ccMovieTheater','HasSkullKey')) }
                }
                default {
                    [void]$flags.Add($patch.HasFlag)
                    if ($patch.Spouse) { $facts.Spouse = 'Lance'; [void]$seen.Add('65360198') }
                }
            }
            Confirm-EventRow $visit $true Now
            [void]$seen.Add($id)
            Confirm-EventRow $visit $false Now
        }
    }
    foreach ($theater in @($rows | Where-Object Id -eq '015305930')) {
        Reset-EventFixture
        if ($theater.When -match '191393":true') { [void]$seen.Add('191393') }
        if ($theater.When -match 'Claire":true') { $facts.Spouse='Claire' }
        Confirm-EventRow $theater $true Now
        $admission.SetValue($facts,$null)
        Confirm-EventRow $theater $false Check
    }
    Reset-EventFixture
    [void]$bag.Add('724')
    Confirm-Event 2120303 $false Blocked
    [void]$notes.Add(23)
    Confirm-Event 2120303 $true Now
    foreach ($entry in @('6184644','3917586')) {
        Reset-EventFixture
        $facts.Spouse=if ($entry -eq '6184644') { 'Haley' } else { 'Shane' }
        [void]$bag.Add('220')
        $seen.UnionWith([string[]]@('8675611','3917585'))
        Confirm-Event $entry $true Now
        $topics.UnionWith([string[]]@('haleyCakewalk2','shaneSaloon2'))
        Confirm-Event $entry $false Blocked
    }
    Reset-EventFixture
    $facts.MostKills=999
    Confirm-Event 5555295 $false Blocked
    $facts.MostKills=1000
    Confirm-Event 5555295 $true Now
    $facts.Host=$false
    Confirm-Event 5555295 $false Blocked
    $facts.Host=$true
    [void]$flags.Add('CompletedCamillaTask')
    Confirm-Event 5555295 $false Blocked
    Confirm-Event 5407921 $true Now 'CompletedCamillaTask'
    Reset-EventFixture
    $variants=@($rows | Where-Object Id -ceq '1724095')
    if ($variants.Count -ne 2) { throw 'Review wizard letter variants.' }
    foreach ($variant in $variants) {
        $facts.Male=$variant.Key.Contains('/g male/')
        [void]$flags.Remove('ShrineOfIllusionsLetter')
        Confirm-EventRow $variant $false Blocked
        [void]$flags.Add('ShrineOfIllusionsLetter')
        Confirm-EventRow $variant $true Now
        $facts.Male=!$facts.Male
        Confirm-EventRow $variant $false Blocked
    }
    Reset-EventFixture
    $points.Penny=2000
    Confirm-Event 181928 $true Now
    $facts.TroutDerby=$true
    Confirm-Event 181928 $false Blocked
    $facts.TroutDerby=$false
    foreach ($date in 16,17,18,19,20) {
        $facts.Day=$date
        if ($date -in 17,18,19) { Confirm-Event 181928 $false Blocked }
        else { Confirm-Event 181928 $true Now }
    }
    Reset-EventFixture
    $facts.BaseFishing=4
    Confirm-Event 1054932 $false Blocked 'SkillLevel:Fishing'
    $facts.BaseFishing=5
    Confirm-Event 1054932 $true Now
    $facts.Season='winter'
    Confirm-Event 1054932 $false Blocked
    $facts.Season='fall'
    Confirm-Event 69069247 $false Blocked '908079, 7775926'
    $null=$seen.Add('1054932')
    Confirm-Event 69069247 $false Blocked
    $null=$seen.Add('908079')
    Confirm-Event 69069247 $true Now
    $null=$seen.Remove('908079')
    $null=$seen.Add('7775926')
    Confirm-Event 69069247 $true Now
    $facts.Season='winter'
    Confirm-Event 69069247 $false Blocked
    Reset-EventFixture
    $null=$seen.Add('1056732')
    Confirm-Event 1056733 $false Blocked
    $null=$bag.Add('FlashShifter.StardewValleyExpandedCP_Razor_Trout')
    Confirm-Event 1056733 $true Now
    Reset-EventFixture
    Confirm-Event 1337932 $false Blocked '1925178'
    $seen.UnionWith([string[]]@('1925178','55134263','1004200'))
    Confirm-Event 1337932 $false Blocked '55134263'
    $null=$seen.Add('181091231')
    Confirm-Event 1337932 $true Now '1337731, 181091231'
    $null=$seen.Remove('181091231')
    $null=$seen.Add('1337731')
    Confirm-Event 1337932 $true Now '1004200'
    Confirm-Event 1337930 $false Blocked
    $null=$seen.Add('1337932')
    Confirm-Event 1337930 $false Blocked
    $null=$flags.Add('guildMember')
    Confirm-Event 1337930 $true Today
    $facts.Time=2300
    Confirm-Event 1337930 $true Now
    Confirm-Event 1337931 $false Blocked 'LegendaryTrioSlayed'
    $null=$flags.Add('LegendaryTrioSlayed')
    Confirm-Event 1337931 $true Now
    Reset-EventFixture
    $paths = @($rows | Where-Object Id -ceq '908078')
    if ($paths.Count -ne 4 -or ($paths.Key | Select-Object -Unique) -cne '908078/t 600 2400' -or
        $paths[0].When -notmatch '908077' -or $paths[1].When -notmatch '908075' -or
        $paths[2].When -match '908075|908077' -or $paths[2].When -notmatch 'jojaMember' -or
        $paths[3].When -notmatch '28' -or $paths[3].When -notmatch '35') { throw 'Review northeast portal gate' }
    Confirm-Event 908074 $false Blocked '908072'
    Confirm-Event 908079 $false Blocked
    Confirm-Event 1925178 $false Blocked
    $null = $seen.Add('908072')
    Confirm-Event 908074 $true Now
    $seen.UnionWith([string[]]@('1337098','908073','908074','908076'))
    Confirm-EventRow $paths[0] $false Blocked
    $null = $flags.Add('JojaMember')
    Confirm-EventRow $paths[2] $true Now
    $null = $flags.Remove('JojaMember')
    $seen.UnionWith([string[]]@('908075','908077'))
    Confirm-EventRow $paths[0] $true Now
    Confirm-EventRow $paths[1] $true Now
    $seen.Clear()
    $null = $seen.Add('908072')
    $facts.Year = 3
    $facts.Day = 28
    Confirm-EventRow $paths[3] $true Now
    $facts.Year = 36
    Confirm-EventRow $paths[3] $false Blocked
    $null = $seen.Add('908078')
    Confirm-Event 908079 $true Now
    Confirm-Event 1925178 $true Now
    Confirm-Event 9514263 $false Now
    $null = $flags.Add('LegendaryTrioSlayed')
    Confirm-Event 67363139 $false Now 'LegendaryTrioSlayed'
    $facts.Time = 1920
    Confirm-Event 1925178 $false Blocked
    Reset-EventFixture
    Confirm-Event 3691371 $false Blocked '8185295'
    $null = $seen.Add('8185295')
    Confirm-Event 3691371 $false Blocked
    $null = $seen.Add('191393')
    Confirm-Event 3691371 $true Now
    $null = $seen.Remove('191393')
    $null = $seen.Add('502261')
    Confirm-Event 3691371 $true Now
    $points.Scarlett = 2500
    $seen.UnionWith([string[]]@('SVE.Scarlett.10heart.p1','SVE.Scarlett.14heart.p1'))
    $facts.Spouse = 'Scarlett'
    foreach ($id in '3691373','3691374','3691375','3691376','SVE.Scarlett.10heart.p2','SVE.Scarlett.14heart.p2') {
        Confirm-Event $id $false Blocked
    }
    $null = $seen.Add('3691371')
    $facts.Money = 999
    Confirm-Event 3691373 $false Blocked
    $facts.AtPondwood = $true
    Confirm-Event 3691373 $true Now
    $facts.AtPondwood = $false
    $facts.Money = 1000
    Confirm-Event 3691373 $true Now
    Confirm-Event 3691374 $true Now
    Confirm-Event 3691375 $false Blocked '3691374'
    $null = $seen.Add('3691374')
    Confirm-Event 3691375 $true Now
    Confirm-Event 3691376 $false Blocked '3691375'
    $null = $seen.Add('3691375')
    $six = @($rows | Where-Object Id -ceq '3691376')
    if ($six.Count -ne 3) { throw 'Review the house visit weather and time variants.' }
    Confirm-EventRow $six[0] $true Now
    Confirm-EventRow $six[1] $true Today
    Confirm-EventRow $six[2] $false Blocked
    Confirm-Event 'SVE.Scarlett.10heart.p2' $true Now
    Confirm-Event 'SVE.Scarlett.14heart.p2' $true Now
    $facts.Spouse = $null
    Confirm-Event 'SVE.Scarlett.14heart.p2' $false Blocked
    $facts.Time = 1810
    Confirm-EventRow $six[0] $false Blocked
    Confirm-EventRow $six[1] $true Now
    Reset-EventFixture
    $facts.Time = 700
    $null = $flags.Add('galaxySword')
    $seen.UnionWith([string[]]@('8050109','7502582'))
    Confirm-Event 908070 $false Blocked '6951319'
    $null = $seen.Add('6951319')
    Confirm-Event 908070 $true Now
    $green = $true
    Confirm-Event 908070 $false Blocked
    Reset-EventFixture
    $facts.Time = 1000
    $null = $seen.Add('1000034')
    Confirm-Event 7502582 $true Today
    $facts.Time = 1200
    Confirm-Event 7502582 $true Now
    $null = $bag.Add('446')
    Confirm-Event 6469705 $false Blocked 'Relationship:Victor'
    $dating.UnionWith([string[]]@('Victor','Olivia'))
    Confirm-Event 6469705 $true Now
    Reset-EventFixture
    Confirm-Event 8050107 $false Blocked 'SkullKey'
    $null = $flags.Add('HasSkullKey')
    Confirm-Event 8050107 $true Now
    Confirm-Event 8050109 $false Blocked 'RailroadBoulderRemoved'
    $null = $flags.Add('RailroadBoulderRemoved')
    Confirm-Event 8050109 $true Now
    Confirm-Event 2554901 $true Now
    Confirm-Event 2554902 $false Blocked '2554901'
    $null = $seen.Add('2554901')
    Confirm-Event 2554902 $true Now

    # SVE records the key on three maps. The prison has two rescue
    # alternatives around an optional first visit without the key.
    Reset-EventFixture
    $markers = @($rows | Where-Object { $_.Pack -eq 'SVE' -and $_.Id -eq '55134261' })
    $prison = @($rows | Where-Object { $_.Pack -eq 'SVE' -and $_.Map -eq 'Custom_HighlandsCavernPrison' -and
        $_.Id -in '55134259','55134260' })
    if (($markers.Map -join ',') -ne 'Custom_HighlandsCavern,Custom_Highlands,FarmHouse' -or
        ($prison.Id -join ',') -ne '55134259,55134260,55134259') { throw 'Recheck SVE Highlands event variants.' }
    Confirm-EventRow $prison[1] $false Blocked
    $null = $flags.Add('HasDwarvishTranslationGuide')
    Confirm-EventRow $prison[1] $true Now
    $keyItem = 'FlashShifter.StardewValleyExpandedCP_Golden_Key'
    $null = $bag.Add($keyItem)
    foreach ($marker in $markers) { Confirm-EventRow $marker $false Now }
    Confirm-EventRow $prison[1] $false Blocked
    Confirm-EventRow $prison[0] $false Blocked
    $null = $seen.Add('55134261')
    Confirm-EventRow $prison[0] $true Now
    Confirm-EventRow $prison[2] $false Blocked
    $queue = [Activator]::CreateInstance($dll.GetType('StardewCompanion.EventQueue'))
    $null = $queue.Consider($prison[0].Id, (Read-EventFixture $prison[0]), $facts.Time)
    $prelude = $queue.Consider($prison[1].Id, (Read-EventFixture $prison[1]), $facts.Time)
    if ($prelude.State -ne 'Check' -or (Test-EventSuggestion $prison[1] $prelude)) {
        throw 'The first rescue must take precedence over the optional prison visit.'
    }
    $assertions++
    $null = $seen.Add('55134260')
    Confirm-EventRow $prison[0] $false Blocked
    Confirm-EventRow $prison[2] $true Now
    $null = $bag.Remove($keyItem)
    Confirm-EventRow $prison[2] $false Blocked
    $null = $bag.Add($keyItem)
    $null = $flags.Remove('HasDwarvishTranslationGuide')
    Confirm-EventRow $prison[2] $false Blocked
    $null = $seen.Remove('55134260')
    $null = $seen.Add('55134259')
    Confirm-Event 55134263 $false Blocked
    $null = $flags.Add('HasDwarvishTranslationGuide')
    Confirm-EventRow $prison[1] $false Blocked
    Confirm-Event 55134263 $true Now
    $null = $seen.Add('55134263')
    Confirm-Event 55134263 $false Now

    Reset-EventFixture
    $points.Lance=2500
    Confirm-Event 65360191 $false Blocked 'lanceMonsterCrops'
    $null=$flags.Add('lanceMonsterCrops')
    Confirm-Event 65360135 $false Blocked 'Island_UpgradeHouse'
    $null=$flags.Add('Island_UpgradeHouse')
    Confirm-Event 65360135 $true Now
    Confirm-Event 65360191 $true Now
    Confirm-Event 65360192 $false Blocked '65360191'
    Confirm-Event 65360193 $false Blocked
    $null=$seen.Add('65360191')
    Confirm-Event 65360135 $false Blocked
    Confirm-Event 65360192 $true Now
    $null=$seen.Add('65360192')
    Confirm-Event 65360193 $true Now
    $facts.Time=1000
    $sun=$factType.GetProperty('IslandSun',[Reflection.BindingFlags]'NonPublic,Instance')
    $sun.SetValue($facts,$false)
    Confirm-Event 65360194 $false Blocked 'Weather:Island'
    $sun.SetValue($facts,$true)
    Confirm-Event 65360194 $true Now
    Confirm-Event 65360195 $false Blocked
    $null=$seen.Add('65360194')
    $facts.Time=1800
    Confirm-Event 65360195 $true Now
    Confirm-Event 65360196 $true Today
    $facts.Time=1810
    Confirm-Event 65360195 $false Blocked
    Confirm-Event 65360196 $true Now
    $null=$seen.Add('65360195')
    Confirm-Event 65360196 $false Blocked
    $null=$seen.Remove('65360195')
    $null=$seen.Add('65360196')
    $facts.Time=900
    Confirm-Event 65360195 $true Now
    Reset-EventFixture
    $match = $dll.GetType('StardewCompanion.Highlands').GetMethod('Matches',[Reflection.BindingFlags]'NonPublic,Static')
    $highlands = @($rows | Where-Object { $_.Pack -eq 'SVE' -and $_.Id -in '65360185','65360186','65360187','65360190','55134259','55134260','55134263' })
    if ($highlands.Count -ne 11) { throw "Recheck Highlands alternatives $($highlands.Count)." }
    foreach ($entry in $highlands) {
        if (!$match.Invoke($null,@($entry.Map,$entry.Key))) { throw "Recheck Highlands map and key for $($entry.Id)." }
    }
    Confirm-Event 65360185 $false Blocked
    $null = $seen.Add('65360184')
    Confirm-Event 65360185 $true Now
    Confirm-Event 65360186 $false Blocked
    $null = $seen.Add('65360185')
    Confirm-Event 65360186 $true Now
    $null = $seen.Add('65360186')
    Confirm-Event 65360187 $false Blocked 'HasFlag.*lanceMonsterCrops'
    $null = $flags.Add('lanceMonsterCrops')
    Confirm-Event 65360187 $true Now
    $null = $seen.Add('65360187')
    Confirm-Event 67363138 $false Now
    $points.Lance = 1499
    Confirm-Event 65360190 $false Blocked
    $points.Lance = 1500
    Confirm-Event 65360190 $true Now
    $facts.Time = 2250
    Confirm-Event 65360190 $false Blocked

    Reset-EventFixture
    $facts.Time = 1100
    $points.Abigail = 2000
    $points.Apples = 2500
    $seen.UnionWith([string[]]@('77760017','908072'))
    foreach ($id in '1000037','1000007','7776008','908077','1111200','908076') {
        $visit = @($rows | Where-Object Id -ceq $id)
        if ($visit.Length -ne 1 -or $visit[0].Pack -cne 'SVE') { throw "Review Expanded visit $id" }
        Confirm-EventRow $visit[0] $false Blocked
    }
    $seen.UnionWith([string[]]@('191393','418172'))
    Confirm-Event 1000037 $true Now
    Confirm-Event 1111200 $true Now
    Confirm-Event 908076 $false Blocked '1111200'
    Confirm-Event 908077 $false Blocked 'jojaMember'
    Confirm-Event 1000007 $false Blocked
    Confirm-Event 7776008 $true Now
    $seen.UnionWith([string[]]@('1000037','1111200'))
    Confirm-Event 908076 $true Now
    Confirm-Event 908077 $true Now
    Confirm-Event 1000007 $true Now
    $facts.Time = 1200
    $points.Apples = 2499
    $null = $flags.Add('JojaMember')
    Confirm-Event 1000007 $false Blocked
    Confirm-Event 7776008 $false Blocked
    Confirm-Event 908077 $false Blocked
    Reset-EventFixture
    $basement = @($rows | Where-Object Id -eq '1000035')
    $starts = @($rows | Where-Object Key -CEQ '520702/t 600 1600/z spring/z fall/z summer')
    if ($starts.Count -ne 1) { throw 'Review the Expanded winter encounter' }
    Confirm-EventRow $starts[0] $false Blocked
    $facts.Season = 'winter'
    Confirm-EventRow $starts[0] $true Now
    $facts.Time = 1610
    Confirm-EventRow $starts[0] $false Blocked
    $facts.Time = 1600
    Confirm-EventRow $starts[0] $true Now
    [void]$flags.Add('HasMagnifyingGlass')
    Confirm-EventRow $starts[0] $false Blocked
    Reset-EventFixture
    $first = @($rows | Where-Object Key -CEQ '0/n somethingToDonate/l somethingWasDonated')
    if ($first.Count -ne 1) { throw 'Review the Expanded museum encounter' }
    Confirm-EventRow $first[0] $false Blocked
    [void]$flags.Add('somethingToDonate')
    Confirm-EventRow $first[0] $true Now
    [void]$flags.Add('somethingWasDonated')
    Confirm-EventRow $first[0] $false Blocked
    $handoff = @($rows | Where-Object Id -eq '418172')
    if ($basement.Count -ne 2 -or $handoff.Count -ne 2) { throw 'Review Wizard visit variants.' }
    foreach ($visit in $basement) {
        if ($visit.Key -cne '1000035/y 1/k 418172' -or $visit.When -notmatch 'jojaMember') { throw 'Review basement visit.' }
        Reset-EventFixture
        Confirm-EventRow $visit $false Blocked
        $facts.Year = 1
        Confirm-EventRow $visit $true Now
        [void]$flags.Add('hasPickedUpMagicInk')
        Confirm-EventRow $visit $false Check
        [void]$seen.Add('418172')
        Confirm-EventRow $visit $false Blocked
    }
    foreach ($visit in $handoff) {
        if ($visit.Key -cne '418172/n hasPickedUpMagicInk') { throw 'Review tower visit.' }
        Reset-EventFixture
        Confirm-EventRow $visit $false Blocked
        [void]$flags.Add('hasPickedUpMagicInk')
        Confirm-EventRow $visit $true Now
        [void]$seen.Add('418172')
        Confirm-EventRow $visit $false Now
    }
    Reset-EventFixture
    Confirm-Event 1337728 $true Now 'WitchSwampOverhaulCP'
    $null = $seen.Add('1337728')
    Confirm-Event 1337728 $false Now
    Confirm-Event 1337729 $false Blocked
    $null = $seen.Add('1337730')
    Confirm-Event 1337729 $true Now
    Confirm-Event 1337731 $false Blocked 'HasFlag: anyPlayer.*HenchmanHouseFixed'
    $null = $flags.Add('HenchmanHouseFixed')
    Confirm-Event 1337731 $true Now
    $null = $seen.Add('1337731')
    Confirm-Event 1337731 $false Now
    foreach ($hearts in 2,4,6) {
        Reset-EventFixture
        $id = "SVE.Henchman.${hearts}heart"
        $points['SVE_Henchman'] = $hearts * 250 - 1
        Confirm-Event $id $false Blocked
        $points['SVE_Henchman']++
        if ($hearts -gt 2) {
            Confirm-Event $id $false Blocked
            $null = $seen.Add("SVE.Henchman.$($hearts - 2)heart")
        }
        Confirm-Event $id $true Now
    }

    Reset-EventFixture
    $facts.Time = 800
    $points['MorrisTod'] = 1250
    Confirm-Event '6663406' $false Blocked 'HasFlag.*ccMovieTheaterJoja'
    $null = $flags.Add('ccMovieTheaterJoja')
    Confirm-Event '6663406' $true Now
    $facts.Host = $false
    Confirm-Event '6663406' $false Blocked
    $facts.Host = $true
    $facts.Time = 1200
    Confirm-Event '6663407' $false Blocked
    $null = $seen.Add('6663406')
    Confirm-Event '6663407' $true Now
    Confirm-Event '6663409' $false Blocked
    $facts.Joja = $true
    Confirm-Event '6663409' $false Blocked
    $null = $seen.Add('6663408')
    Confirm-Event '6663409' $true Now

    # Compare the shipped gate table against the external patch itself and
    # prove both sides. The synthetic clock is inside each listed scene.
    $table = $dll.GetType('StardewCompanion.EventEntry').GetField('FollowUps', 'Static,NonPublic').GetValue($null)
    if ($table.Count -lt 20) { throw 'Expansion follow-up coverage dropped.' }
    foreach ($entry in $table.GetEnumerator()) {
        Reset-EventFixture
        $id = $entry.Key
        if ($id -ceq 'SVE.Henchman.10heart') { $points['SVE_Henchman'] = 2500 }
        if ($id -eq '3219876') { $facts.Time = 1400 }
        if ($id -eq '55134263') { $null = $flags.Add('HasDwarvishTranslationGuide') }
        $gate = $entry.Value.Gate
        $condition = if ($entry.Value.Mail) { 'HasFlag' } else { 'HasSeenEvent' }
        Confirm-Event $id $false Blocked ($condition + '.*' + [regex]::Escape($gate))
        if ($entry.Value.Mail) { $null = $flags.Add($gate) } else { $null = $seen.Add($gate) }
        Confirm-Event $id $true Now
    }

    # Two mutually exclusive keys can match a single arrival. Check that
    # consuming the earlier variant doesn't also promise its alternative.
    Reset-EventFixture
    $seen.UnionWith([string[]]@('911526','528052','9581348','43','384882','233104'))
    foreach ($person in 'Victor','Shane','Sebastian','Sam','Harvey','Alex','Elliott') {
        $points[$person] = 2500
        $null = $dating.Add($person)
    }
    $null = $bag.Add('446')
    $pair = @($rows | Where-Object { $_.Id -in '195099','195013' -and $_.When -match 'Relationship:Victor":' })
    if ($pair.Count -ne 2) { throw 'Recheck the installed pair of mutually exclusive saloon events.' }
    $queue = [Activator]::CreateInstance($dll.GetType('StardewCompanion.EventQueue'))
    $first = $queue.Consider($pair[0].Id, (Read-EventFixture $pair[0]), $facts.Time)
    $next = $queue.Consider($pair[1].Id, (Read-EventFixture $pair[1]), $facts.Time)
    if (!(Test-EventSuggestion $pair[0] $first) -or (Test-EventSuggestion $pair[1] $next) -or !$next.Uncertain) {
        throw 'Conflicting event alternatives were not distinguished.'
    }
    $assertions++
}
Write-Output "Verified $assertions before/after event eligibility cases in the release assembly."

# Check the installed definition inventory, including explicit exceptions.
# Templates are never treated as evidence that an order is actually posted.
$nextScene = $dll.GetType('StardewCompanion.JournalRoutes').GetMethod('Next')
$offer = $dll.GetType('StardewCompanion.Orders').GetMethod('Offer')
$gate = $dll.GetType('StardewCompanion.Conditions').GetMethod('BundleGate')
$closed = [Func[string,bool]]{ param($id) $false }
$open = [Func[string,bool]]{ param($id) $true }
foreach ($pack in $roots.Keys) {
    if (!$installed[$pack]) { continue }
    $list = @($definitions | Where-Object Pack -eq $pack)
    $visits = $deferred = $typed = $public = $scripted = $bundles = 0
    $testedKeys = [Collections.Generic.HashSet[string]]::new()
    foreach ($entry in $list) {
        switch ($entry.Kind) {
            'Quests' {
                $type = $entry.Data.ToString().Split('/')[0]
                if ($type -in 'LostItem','Location','Monster','ItemDelivery') { $typed++; continue }
                if ($type -ne 'Basic') { throw "Review new $pack quest class $type" }
                if ($entry.Id -eq '72860003') { $deferred++; continue }
                foreach ($branch in @($closed, $open)) {
                    $scene = $nextScene.Invoke($null, @($entry.Id,$branch,$branch))
                    if (!$scene) { throw "Unmapped $pack Basic quest $($entry.Id)" }
                    if (!$testedKeys.Add($scene.Map + '/' + $scene.Key)) { continue }
                    $matchesForScene = @($rows | Where-Object { $_.Pack -eq $pack -and
                        $_.Key -ceq $scene.Key -and $_.Map -eq $scene.Map })
                    if (!$matchesForScene.Count) { throw "Missing $pack event route for $($entry.Id)" }
                }
                $visits++
            }
            'SpecialOrders' {
                $type = $entry.Data['OrderType'].ToString()
                $visible = $type -in '','RSVTownSO','RSVNinjaSO','Qi'
                if (!$visible -and $type -notin 'StardewValleyExpanded','QF:RSVDaiaBook','RSVNonexistent','QF:RSVNonexistent') {
                    throw "Review custom board $type"
                }
                if ($offer.Invoke($null, @($type,0,$false,$false,[long]1,0,$closed)) -or
                    $offer.Invoke($null, @($type,0,$false,$false,[long]200,110,$open)) -ne $visible -or
                    $offer.Invoke($null, @($type,1,$true,$false,[long]200,110,$open)) -or
                    $offer.Invoke($null, @($type,0,$false,$true,[long]200,110,$open))) {
                    throw "Incorrect eligibility for $pack order $($entry.Id)"
                }
                if ($visible) { $public++ } else { $scripted++ }
            }
            'Bundles' {
                $room = $entry.Id.Split('/')[0]
                if ($room -ne 'Abandoned Joja Mart' -and $null -eq $gate.Invoke($null, @($room))) {
                    throw "No understood threshold for $room"
                }
                $bundles++
            }
        }
    }
    $notes = @($list | Where-Object Kind -eq 'SecretNotes' | Select-Object -ExpandProperty Id -Unique)
    if ($pack -eq 'AGE' -and ($visits -ne 16 -or $deferred -ne 0 -or $notes.Count -ne 5) -or
        $pack -eq 'RSV' -and ($visits -ne 6 -or $deferred -ne 1 -or $notes.Count -ne 3) -or
        $pack -eq 'SVE' -and (!$bundles -or !$typed)) { throw "Re-audit changed $pack definitions" }
    Write-Output "$pack definitions. Typed quests $typed, story visits $visits ($($testedKeys.Count) map/key pairs), manual checks $deferred, board orders $public, scripted orders $scripted, bundle variants $bundles, distinct notes $($notes.Count)."
}
