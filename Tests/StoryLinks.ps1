param(
    [Parameter(Mandatory)][string]$Journal,
    [Parameter(Mandatory)][string]$GamePath
)
# Compare the StoryAudit inventory to unpatched local files. This checks the
# stated earlier-scene references. A match does not prove reachability.
# No event scripts, live game queries, saves or Content Patcher evaluation.
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/ReadPack.ps1"
$rows = Import-Csv -LiteralPath $Journal -Delimiter "`t"
if (!$rows -or $rows[0].PSObject.Properties.Name -cnotcontains 'After') { throw 'Expected the StoryAudit TSV.' }
$events = [Collections.Generic.Dictionary[string,object]]::new([StringComparer]::Ordinal)
$entries = [Collections.Generic.Dictionary[string,object]]::new([StringComparer]::Ordinal)
$questLinks = [Collections.Generic.Dictionary[string,object]]::new([StringComparer]::Ordinal)
foreach ($row in $rows) {
    if ($row.Source -eq 'Event') {
        if ($events.ContainsKey($row.Id)) { throw "Duplicate event $($row.Id)" }
        $events[$row.Id] = $row
        $entries[$row.Id] = [Collections.Generic.List[object]]::new()
    } elseif ($row.Source -eq 'Quest') {
        foreach ($id in $row.Next.Split(',', [StringSplitOptions]::RemoveEmptyEntries)) {
            if (!$questLinks.ContainsKey($id)) { $questLinks[$id] = [Collections.Generic.List[string]]::new() }
            $questLinks[$id].Add($row.Id)
        }
    }
}
if (!$events.Count) { throw 'No event inventory' }
function Record-StoryLink([string]$Key, [string]$When, [string]$ScriptText) {
    $parts = $Key.Split('/')
    if (!$events.ContainsKey($parts[0])) { return }
    $singles = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $alternates = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $negative = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $overEight = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($part in $parts) {
        $terms = $part.Split(' ', [StringSplitOptions]::RemoveEmptyEntries)
        if ($terms.Count -le 1) { continue }
        if ($terms[0] -cin 'e','SawEvent','!k','!NotSawEvent') {
            if ($terms.Count -eq 2) { [void]$singles.Add($terms[1]) }
            else { for ($i=1; $i -lt $terms.Count; $i++) { [void]$alternates.Add($terms[$i]) } }
        }
        if ($terms[0] -cin 'k','NotSawEvent','!e','!SawEvent') {
            for ($i=1; $i -lt $terms.Count; $i++) { [void]$negative.Add($terms[$i]) }
        }
        if ($terms[0] -cin 'f','Friendship') {
            for ($i=1; $i + 1 -lt $terms.Count; $i += 2) {
                $points=0
                if ([int]::TryParse($terms[$i+1],[ref]$points) -and $points -gt 2000) { [void]$overEight.Add($terms[$i]) }
            }
        }
    }
    $entries[$parts[0]].Add([pscustomobject]@{ Positive=$singles; Any=$alternates; Negative=$negative; When=$When
        OverEight=$overEight
        Broadcast=($ScriptText -match '(^|/)broadcastEvent([ /]|$)')
        Gate=($When.Length -gt 0); Town=($Key -match '191393|502261|jojaMember' -or $When -match '191393|502261|jojaMember')
        Host=($parts -ccontains 'H' -or $parts -ccontains 'IsHost'); Spouse=($Key -cmatch '/(O|Spouse|!o|!NotSpouse) ') })
}
[void][Reflection.Assembly]::LoadFrom((Join-Path $GamePath 'MonoGame.Framework.dll'))
$cm=[Microsoft.Xna.Framework.Content.ContentManager]::new([Microsoft.Xna.Framework.GameServiceContainer]::new(),(Join-Path $GamePath 'Content'))
try {
    foreach ($file in Get-ChildItem -LiteralPath (Join-Path $GamePath 'Content/Data/Events') -File -Filter '*.xnb') {
        if ($file.BaseName.Contains('.')) { continue } # omit translated copies
        $scenes=$cm.Load[Collections.Generic.Dictionary[string,string]]("Data/Events/$($file.BaseName)")
        foreach ($key in $scenes.Keys) { Record-StoryLink $key '' $scenes[$key] }
    }
} finally { $cm.Dispose() }
$roots = [ordered]@{
    SVE = 'Stardew Valley Expanded\[CP] Stardew Valley Expanded'
    RSV = 'Ridgeside Village\[CP] Ridgeside Village'
    AGE = "[CP] Adventurer's Guild Expanded for 1.6"
}
foreach ($pack in $roots.Keys) {
    $folder=Join-Path $GamePath ('Mods\'+$roots[$pack])
    foreach ($file in Get-ChildItem -LiteralPath $folder -Recurse -File -Filter '*.json') {
        if ($file.FullName -match '[\\/]i18n[\\/]' -or $file.Name -eq 'CutContent.json') { continue }
        $raw=[IO.File]::ReadAllText($file.FullName)
        if ($raw -notmatch 'data/events/' -or $raw -notmatch '"Entries"') { continue }
        $doc=Read-CompanionPackJson $raw $file.Name
        if ($null -eq $doc) { continue }
        foreach ($target in $doc.SelectTokens('$..Target')) {
            if ($target.ToString() -notmatch '^data/events/.+') { continue }
            $patch=$target.Parent.Parent
            if ($patch['Entries'] -isnot [Newtonsoft.Json.Linq.JObject]) { continue }
            $when=if ($null -ne $patch['When']) { $patch['When'].ToString([Newtonsoft.Json.Formatting]::None) } else { '' }
            foreach ($prop in $patch['Entries'].Properties()) {
                if ($prop.Value.Type -ne 'Null') { Record-StoryLink $prop.Name $when $prop.Value.ToString() }
            }
        }
    }
}
$classifications = foreach ($eventRow in $events.Values) {
    $variants=$entries[$eventRow.Id]
    $match=0; $conflict=0; $any=0; $many=0; $or=0; $neg=0; $town=0; $hostGate=0; $spouse=0; $gate=0
    $local=0; $shared=0
    foreach ($v in $variants) {
        if ($v.Positive.Contains($eventRow.After)) { $match++ }
        elseif ($eventRow.After -and $v.When) {
            # Only exact single-event positive conditions imply one earlier scene.
            # Never treat a comma list, a negative test or a substring as proof.
            $condition=Read-CompanionPackJson $v.When "Event $($eventRow.Id)"
            foreach ($prop in $condition.Properties()) {
                $name=$prop.Name.Replace(' ','')
                $value=$prop.Value.ToString()
                if ($name -ieq 'HasSeenEvent' -and $value -ceq $eventRow.After) { $local++; break }
                if ($value -ine 'true') { continue }
                $suffix='|contains='+$eventRow.After
                if ($name -ieq ('HasSeenEvent'+$suffix) -or $name -ieq ('HasSeenEvent:currentPlayer'+$suffix)) {
                    $local++; break
                }
                if ($name -ieq ('HasSeenEvent:anyPlayer'+$suffix)) { $shared++; break }
            }
        }
        if ($v.Negative.Contains($eventRow.After)) { $conflict++ }
        if ($v.Any.Contains($eventRow.After)) { $any++ }
        if ($v.Positive.Count -gt 1) { $many++ }
        if ($v.Any.Count) { $or++ }
        if ($v.Negative.Count) { $neg++ }
        if ($v.Town) { $town++ }
        if ($v.Host) { $hostGate++ }
        if ($v.Spouse) { $spouse++ }
        if ($v.Gate) { $gate++ }
    }
    $kind=if (!$eventRow.After) { 'None' } elseif (!$variants.Count) { 'Unseen' } elseif ($conflict) { 'Conflict' }
          elseif ($match -eq $variants.Count) { 'Every' } elseif ($local -eq $variants.Count) { 'Local' }
          elseif ($shared -eq $variants.Count) { 'Shared' } elseif ($match) { 'Some' }
          elseif ($any) { 'Alternative' } else { 'Other' }
    [pscustomobject]@{Pack=$eventRow.Pack; Id=$eventRow.Id; After=$eventRow.After; Kind=$kind; Variants=$variants.Count; Many=$many; Choices=$or; Negative=$neg; Town=$town; Host=$hostGate; Spouse=$spouse; Gate=$gate; Flags=$eventRow.Flags}
}
foreach ($pack in 'Base','SVE','RSV','AGE') {
    $group=@($classifications | Where-Object Pack -CEQ $pack)
    $counts=foreach ($key in 'Nonempty','Many','Choices','Negative','Town','Host','Spouse','Gate','Multiple','Every','Local','Shared','Some','Alternative','Other','Conflict','Unseen') {
        $number=0
        foreach ($g in $group) {
            if ($key -eq 'Nonempty') { if ($g.Variants) { $number++ } }
            elseif ($key -eq 'Multiple') { if ($g.Variants -gt 1) { $number++ } }
            elseif ($g.Kind -eq $key -or $g.$key) { $number++ }
        }
        "$key=$number"
    }
    Write-Output "$pack $($group.Count) $($counts -join ' ')"
    foreach ($gate in 'Host','Spouse') {
        $gated=@($group | Where-Object { $_.Variants -gt 0 -and $_.$gate -eq $_.Variants })
        $check=@($gated | Where-Object Flags -NotMatch 'optional|script-or-repeat')
        if ($gate -eq 'Spouse' -and $check.Count) { throw "Review marriage-only scenes $($check.Id -join ',')" }
        Write-Output "$pack all variants $gate $($gated.Count), without optional/script flag $($check.Count) $($check.Id -join ',')"
        if ($gate -eq 'Host') {
            $localOnly=@(foreach ($row in $check) {
                if ($entries[$row.Id].Broadcast -notcontains $true) { $row.Id }
            })
            Write-Output "$pack without literal broadcast $($localOnly.Count) $($localOnly -join ',')"
        }
    }
    # Investigation candidates only. Many villagers aren't marriage candidates.
    foreach ($row in $group) {
        if (!$row.Variants -or $row.Flags -match 'optional|script-or-repeat') { continue }
        $candidates = $entries[$row.Id]
        foreach ($person in $candidates[0].OverEight) {
            if (!($candidates | Where-Object { !$_.OverEight.Contains($person) })) {
                Write-Output "Over eight hearts $pack $($row.Id) $person"
            }
        }
    }
}
foreach ($g in $classifications) {
    if (!$g.After) { continue }
    if ($g.Flags -notmatch 'optional|script-or-repeat' -and $events.ContainsKey($g.After) -and
        $events[$g.After].Flags -match 'optional') {
        Write-Output "Review conditional predecessor $($g.Pack) $($g.Id) after $($g.After)"
    }
    if ($g.Kind -notin 'Every','Local') { Write-Output "Review $($g.Pack) $($g.Id) after $($g.After) $($g.Kind)" }
    $path=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $id=$g.Id
    while ($id -and $events.ContainsKey($id)) {
        if (!$path.Add($id)) { throw "Cycle in recorded earlier scenes at $id" }
        $id=$events[$id].After
    }
}
function Test-QuestPath([string]$Id, [string[]]$Path) {
    if ($Path -ccontains $Id) { throw "Cycle in recorded quest continuations at $Id" }
    foreach ($parent in $questLinks[$Id]) { Test-QuestPath $parent ($Path + $Id) }
}
foreach ($k in $questLinks.Keys) {
    Test-QuestPath $k @()
    if ($questLinks[$k].Count -gt 1) { Write-Output "Converging quest $k from $($questLinks[$k] -join ',')" }
}
foreach ($pack in 'Base','SVE','RSV','AGE') {
    foreach ($source in 'Quest','Order') {
        $items=@($rows | Where-Object { $_.Pack -ceq $pack -and $_.Source -ceq $source })
        $next=@($items | Where-Object Next | ForEach-Object { $_.Next.Split(',') })
        Write-Output "$pack $source $($items.Count) next $($next.Count) starts $(@($items | Where-Object Starts).Count) ends $(@($items | Where-Object Ends).Count) mail $(@($items | Where-Object Flags -match 'mail-start').Count)"
    }
}
$unsupported=@($classifications | Where-Object { !$_.Variants -or ($_.After -and $_.Kind -notin 'Every','Local','Shared') })
if ($unsupported.Count) { throw "Review unsupported scene references or missing definitions for $($unsupported.Id -join ',')" }
# Both Town scenes need the Saloon. The Joja ceremony bypasses the
# four-heart prerequisite for six hearts. The SeedShop visit uses a CP gate.
$claireLinks = @{
    '3219872' = @('3219871','Every',3)
    '3219873' = @('3219871','Every',3)
    '3219874' = @('3219873','Local',1)
    '3219890' = @('','None',1)
}
foreach ($row in $classifications) {
    $link = $claireLinks[$row.Id]
    if ($null -eq $link) { continue }
    if ($row.Pack -cne 'SVE' -or $row.After -cne $link[0] -or $row.Kind -cne $link[1] -or $row.Variants -ne $link[2]) {
        throw "Review Claire's earlier-scene reference for $($row.Id)"
    }
    $claireLinks.Remove($row.Id)
}
if ($claireLinks.Count) { throw "Missing Claire scenes $($claireLinks.Keys -join ',')" }
$sharedIds=@($classifications | Where-Object Kind -CEQ 'Shared' | Select-Object -ExpandProperty Id | Sort-Object)
if (($sharedIds -join ',') -cne '1000038,1337932,908074') { throw 'Review any-player scene scope and guide wording.' }
Write-Output "Checked $($events.Count) event IDs and $(@($classifications | Where-Object After).Count) earlier-scene references including $($sharedIds.Count) any-player gates."
