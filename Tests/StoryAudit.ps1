# PowerShell 7. Metadata only. Does not evaluate patches, dialogue, scripts
# or queries, construct quests, start the game, or read any save.
param(
    [Parameter(Mandatory)][string] $GamePath,
    [Parameter(Mandatory)][string] $Output
)
$ErrorActionPreference = 'Stop'
foreach ($lib in 'MonoGame.Framework','StardewValley.GameData','smapi-internal\Mono.Cecil') {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $GamePath "$lib.dll"))
}
$dll = [Reflection.Assembly]::LoadFrom((Join-Path $Output 'StardewCompanion.dll'))
$rules = $dll.GetType('StardewCompanion.StoryRules')
function Read-Rule([string]$method, [string]$id) {
    $rules.GetMethod($method).Invoke($null, [object[]]@($id))
}
function Assert-Story([bool]$valid, [string]$label) {
    if (!$valid) { throw "Story audit failed for $label" }
}
function New-StringSet {
    return ,([Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal))
}
$mods = Join-Path $GamePath 'Mods'
$roots = [ordered]@{
    AGE = "[CP] Adventurer's Guild Expanded for 1.6"
    RSV = 'Ridgeside Village\[CP] Ridgeside Village'
    SVE = 'Stardew Valley Expanded\[CP] Stardew Valley Expanded'
}
$quests = @{}
$orders = @{}
$starts = New-StringSet
$entries = New-StringSet
$deletions = New-StringSet
$commands = [Collections.Generic.List[object]]::new()
$stats = @{ Conditional=0; ScriptBranches=0; Mail=0; Successors=0; Stubs=0; Removed=0; Other=0; Hooks=0 }
function Read-Entry([string]$key, [string]$body) {
    $id = $key.Split('/')[0]
    $entry = $key.Contains('/') -or $key -match '^\d+$'
    if ($entry) { [void]$entries.Add($id) }
    foreach ($hit in [regex]::Matches($body, '(?i)(?:^|/)(addQuest|removeQuest)\s+([\w.]+)')) {
        if (!$entry) { $stats.ScriptBranches++ }
        $commands.Add([pscustomobject]@{Id=$hit.Groups[2].Value; Scene=$id.Split('_')[0]; Action=$hit.Groups[1].Value; Branch=!$entry})
    }
}
function Read-Letter([string]$letter) {
    $id = Read-Rule QuestMail $letter
    if ($id) { [void]$starts.Add($id); $stats.Mail++ }
}
function New-ContentReader([string]$path) {
    [Microsoft.Xna.Framework.Content.ContentManager]::new([Microsoft.Xna.Framework.GameServiceContainer]::new(), $path)
}
$cm = New-ContentReader (Join-Path $GamePath 'Content')
foreach ($pair in $cm.Load[System.Collections.Generic.Dictionary[string,string]]('Data/Quests').GetEnumerator()) {
    $quests[$pair.Key] = @{ Pack='Base'; Body=$pair.Value }
}
foreach ($pair in $cm.Load[System.Collections.Generic.Dictionary[string,StardewValley.GameData.SpecialOrders.SpecialOrderData]]('Data/SpecialOrders').GetEnumerator()) {
    $orders[$pair.Key] = @{ Pack='Base'; Type=$pair.Value.OrderType; Tags=$pair.Value.RequiredTags }
}
foreach ($letter in $cm.Load[System.Collections.Generic.Dictionary[string,string]]('Data/Mail').Values) { Read-Letter $letter }
foreach ($file in Get-ChildItem -LiteralPath (Join-Path $GamePath 'Content\Data\Events') -File -Filter '*.xnb') {
    if ($file.BaseName.Contains('.')) { continue }
    foreach ($pair in $cm.Load[System.Collections.Generic.Dictionary[string,string]]('Data/Events/' + $file.BaseName).GetEnumerator()) {
        Read-Entry $pair.Key $pair.Value
    }
}
$base = New-StringSet
$base.UnionWith($entries)
Write-Output "Story Base: $($quests.Count) quests, $($orders.Count) orders, $($entries.Count) event IDs"
foreach ($id in $entries) { Assert-Story ((Read-Rule EventPack $id) -eq 'Base') "base event $id" }
$known = @{}
foreach ($pack in $roots.Keys) {
    $path = Join-Path $mods $roots[$pack]
    if (!(Test-Path -LiteralPath $path -PathType Container)) { Write-Warning "Skipping unavailable $pack"; continue }
    $known[$pack] = $path
    $reader = New-ContentReader $path
    $q = $quests.Count
    $o = $orders.Count
    $n = $entries.Count
    foreach ($file in Get-ChildItem -LiteralPath $path -Recurse -File -Filter '*.json') {
        if ($file.FullName -match '[\\/](i18n|Translations)[\\/]' -or $file.Name -eq 'CutContent.json') { continue }
        $raw = [IO.File]::ReadAllText($file.FullName)
        if ($raw -notmatch 'data/(events/|quests|specialorders|mail)') { continue }
        $doc = [Newtonsoft.Json.Linq.JToken]::Parse($raw)
        foreach ($target in $doc.SelectTokens('$..Target')) {
            $name = $target.ToString()
            if ($name -notmatch '^data/(events/.+|quests|specialorders|mail)$') { continue }
            $patch = $target.Parent.Parent
            if ($name -match '^data/events/' -and $patch['Action'].ToString() -eq 'Load') {
                $from = $patch['FromFile'].ToString()
                if ($from -match '^assets/XNBs/[\w.]+\.xnb$') {
                    $asset = $from.Substring(0, $from.Length - 4)
                    foreach ($pair in $reader.Load[System.Collections.Generic.Dictionary[string,string]]($asset).GetEnumerator()) {
                        if ($pair.Key -like '100000000000/*FlashShifter.StardewValleyExpandedCP.0000') { $stats.Stubs++; continue }
                        Read-Entry $pair.Key $pair.Value
                    }
                }
                continue
            }
            if ($patch['Entries'] -isnot [Newtonsoft.Json.Linq.JObject]) { continue }
            foreach ($row in $patch['Entries'].Properties()) {
                $id = $row.Name
                if ($row.Value.Type -eq 'Null') {
                    $stats.Removed++
                    [void]$deletions.Add($id.Split('/')[0])
                    continue
                }
                if ($null -ne $patch['When']) { $stats.Conditional++ }
                switch -Regex ($name) {
                    '^data/quests$' {
                        if (!$quests.ContainsKey($id)) { $quests[$id] = @{Pack=$pack} }
                        $quests[$id].Body = $row.Value.ToString()
                    }
                    '^data/specialorders$' {
                        if (!$orders.ContainsKey($id)) { $orders[$id] = @{Pack=$pack} }
                        $orders[$id].Type = [string]$row.Value['OrderType']
                        $orders[$id].Tags = [string]$row.Value['RequiredTags']
                    }
                    '^data/mail$' { Read-Letter $row.Value.ToString() }
                    '^data/events/' {
                        Read-Entry $id $row.Value.ToString()
                        $eventId = $id.Split('/')[0]
                        if (($id.Contains('/') -or $id -match '^\d+$') -and !$base.Contains($eventId)) {
                            Assert-Story ((Read-Rule EventPack $eventId) -eq $pack) "$pack event $eventId"
                        }
                    }
                }
            }
        }
    }
    Write-Output "Story $pack additions: $($quests.Count-$q) quests, $($orders.Count-$o) orders, $($entries.Count-$n) event IDs"
}
foreach ($pair in $quests.GetEnumerator()) {
    Assert-Story ((Read-Rule QuestPack $pair.Key) -eq $pair.Value.Pack) "source for quest $($pair.Key)"
    $chain = $pair.Value.Body.Split('/')[5]
    foreach ($next in $rules.GetMethod('Next').Invoke($null, [object[]]@([string]$chain))) {
        Assert-Story ($quests.ContainsKey($next.Item1)) "continuation $($next.Item1)"
        [void]$starts.Add($next.Item1)
        $stats.Successors++
    }
}
foreach ($cmd in $commands) {
    Assert-Story ($quests.ContainsKey($cmd.Id)) "event uses undefined quest $($cmd.Id)"
    if ($cmd.Action -eq 'addQuest') {
        $first = Read-Rule QuestStart $cmd.Id
        Assert-Story ($first -eq $cmd.Scene -or ($cmd.Id -eq '92800082' -and $cmd.Scene -eq '9280012')) "opening scene $($cmd.Scene) for $($cmd.Id)"
        [void]$starts.Add($cmd.Id)
    } else {
        # Explicit script cleanup and optional refusal do not prove completion.
        if ($cmd.Scene -eq '1028000' -or ($cmd.Id -eq '8280020' -and $cmd.Branch)) { continue }
        $last = Read-Rule QuestEnd $cmd.Id
        $alternative = Read-Rule AlternateEnd $cmd.Id
        Assert-Story ($last -eq $cmd.Scene -or $alternative -eq $cmd.Scene) "closing scene $($cmd.Scene) for $($cmd.Id)"
    }
}
foreach ($id in $quests.Keys) {
    if ((Read-Rule QuestStart $id) -or (Read-Rule QuestHint $id)) { [void]$starts.Add($id) }
    Assert-Story ($starts.Contains($id)) "no start or guidance for quest $id"
}
foreach ($pair in $orders.GetEnumerator()) {
    $id = $pair.Key
    $type = [string]$pair.Value.Type
    $origin = $rules.GetMethod('OrderPack').Invoke($null,[object[]]@([string]$id,$type))
    Assert-Story ($origin -eq $pair.Value.Pack) "order source $id"
    $start = Read-Rule OrderStart $id
    if ($start) {
        Assert-Story ($entries.Contains($start)) "unknown trigger $start for order $id"
        $last = Read-Rule OrderEnd $id
        if ($last) { Assert-Story ($entries.Contains($last)) "unknown follow-up $last for order $id" }
        $stats.Hooks++
    } else {
        Assert-Story ($type -in '','Qi','RSVTownSO','RSVNinjaSO','DesertFestivalMarlon','QF:RSVNonexistent') "unknown board for order $id"
    }
}
# Verify the concrete dialogue keys used by NPC.tryToReceiveActiveObject.
foreach ($item in 864..869) {
    $who = Read-Rule TradeRecipient $item
    $lines = $cm.Load[System.Collections.Generic.Dictionary[string,string]]("Characters/Dialogue/$who")
    Assert-Story ($lines.ContainsKey("accept_$item")) "island exchange $item"
}
# Read the installed extension assemblies as metadata. Never load or invoke
# extension code. SVE's handler table has additional cross-pack hooks that
# are not installed order definitions. RSV adds direct orders by literal ID.
$missing = New-StringSet
$verified = New-StringSet
foreach ($pack in 'SVE','RSV') {
    if (!$known.ContainsKey($pack)) { continue }
    $folder = Split-Path -Parent $known[$pack]
    $fileName = if ($pack -eq 'SVE') { 'StardewValleyExpanded.dll' } else { 'RidgesideVillage.dll' }
    $file = Get-ChildItem -LiteralPath $folder -Recurse -File -Filter $fileName | Select-Object -First 1
    if ($null -eq $file) { Write-Warning "$pack code module unavailable"; continue }
    $asm = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($file.FullName)
    try {
        foreach ($type in $asm.MainModule.Types) {
            foreach ($method in $type.Methods) {
                if (!$method.HasBody) { continue }
                if ($type.Name -eq 'AddSpecialOrdersAfterEvents' -and $method.Name -eq '.cctor') {
                    $table = @($method.Body.Instructions | Where-Object { $_.OpCode.Code -eq 'Ldstr' } | ForEach-Object { $_.Operand })
                    Assert-Story ($table.Count % 3 -eq 0) 'SVE hook table layout'
                    for ($i=0; $i -lt $table.Count; $i+=3) {
                        $key = $table[$i]
                        if (!$orders.ContainsKey($key)) { [void]$missing.Add($key); continue }
                        Assert-Story ((Read-Rule OrderStart $key) -eq $table[$i+1] -and (Read-Rule OrderEnd $key) -eq $table[$i+2]) "SVE hook $key"
                        [void]$verified.Add($key)
                    }
                } elseif ($method.Name -eq 'OnEventFinished' -and $type.Name -in 'QuestController','SpecialOrders') {
                    foreach ($i in $method.Body.Instructions) {
                        if ($i.OpCode.Code -ne 'Ldstr' -or $i.Operand -notlike 'RSV.UntimedSpecialOrder.*') { continue }
                        Assert-Story ($orders.ContainsKey($i.Operand) -and (Read-Rule OrderStart $i.Operand)) 'RSV direct order'
                        [void]$verified.Add($i.Operand)
                    }
                }
            }
        }
    } finally { $asm.Dispose() }
}
Write-Output "Story code hooks with definitions $($verified.Count), standalone hooks excluded $($missing.Count)"
# Check other installed mod folders for additional direct patches. They are
# reported separately, never evaluated as enabled content or copied to disk.
foreach ($dir in Get-ChildItem -LiteralPath $mods -Directory) {
    if ($dir.Name -in @($roots.Values | ForEach-Object { $_.Split('\')[0] })) { continue }
    foreach ($file in Get-ChildItem -LiteralPath $dir.FullName -Recurse -File -Filter '*.json') {
        if ($file.FullName -match '[\\/](i18n|Translations)[\\/]') { continue }
        if ([IO.File]::ReadAllText($file.FullName) -match '"Target"\s*:\s*"Data/(Quests|SpecialOrders)"') { $stats.Other++ }
    }
}
Write-Output "Story audit: $($quests.Count) quests, $($orders.Count) orders, $($stats.Hooks) scripted orders, $($stats.Mail) mail starts, $($stats.Successors) continuations"
Write-Output "Event commands $($commands.Count), branch commands $($stats.ScriptBranches), patch-local conditional rows $($stats.Conditional), removal keys $($stats.Removed), stubs $($stats.Stubs), other direct patch files $($stats.Other)"
Write-Output 'Static reach only. Include conditions, settings, randomized board offers, removals and DLL behavior can change live availability.'
