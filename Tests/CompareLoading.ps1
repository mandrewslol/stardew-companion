# Compare the local tree with the last pre-reset build (1.3.31). Both builds
# use the same synthetic lifecycle fixtures in separate, fresh processes.
# Optionally compare two local story-ids.tsv reports produced by Build.ps1.
param([ValidateRange(1,31)][int]$Rounds = 9,
    [ValidateNotNullOrEmpty()][string]$PriorJournal,
    [ValidateNotNullOrEmpty()][string]$CurrentJournal)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$baseline = '66effc8529837d691f991db63923ac0c91784a40'
$expectedPairs = 845
function Get-ExpectedVisit([string]$Map, [string]$Original) {
    if ($Original -cnotin 'Grouped','Linked') { return $Original }
    switch -CaseSensitive ($Map) {
        'Custom_TreasureCave' { return 'Separate' }
        'Custom_HighlandsCavernPrison' { return 'Separate' }
        'Custom_FirstSlashGuestRoom' { return 'Separate' }
        'Custom_GrampletonSuburbsTrainStation' { return 'Linked' }
        'Custom_Ridgeside_LogCabinHotel2ndFloor' { return 'Grouped' }
        'Custom_Ridgeside_3Bros2ndFloor' { return 'Grouped' }
        'Custom_Ridgeside_PurpleMansion2ndFloor' { return 'Grouped' }
        default { return $Original }
    }
}
if ($PSBoundParameters.ContainsKey('PriorJournal') -ne $PSBoundParameters.ContainsKey('CurrentJournal')) {
    throw 'Supply both -PriorJournal and -CurrentJournal or omit both.'
}

function Assert-JournalEvidence([string]$Folder, [string]$File, [string]$Expected) {
    $evidence = Get-Item -LiteralPath (Join-Path $Folder $File) -Force
    if ($evidence -isnot [IO.FileInfo] -or $evidence.LinkType -or
        ($evidence.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw "Expected an ordinary $File in the journal report directory."
    }
    if ((Get-FileHash -Algorithm SHA256 -LiteralPath $evidence.FullName).Hash -cne $Expected) {
        throw "Review changed evidence in $($evidence.FullName)."
    }
}

function Read-JournalReport([string]$Path, [switch]$Previous) {
    $full = [IO.Path]::GetFullPath($Path, $PWD.ProviderPath)
    $relative = [IO.Path]::GetRelativePath($root, $full)
    if ($relative -notmatch '\Aobj[\\/]verify-[a-f0-9]{32}[\\/]build[\\/]story-ids\.tsv\z') {
        throw 'Expected a local obj/verify-*/build/story-ids.tsv from Build.ps1.'
    }
    $cursor = $root
    foreach ($part in $relative -split '[\\/]') {
        $cursor = Join-Path $cursor $part
        $entry = Get-Item -LiteralPath $cursor -Force
        if ($entry.LinkType -or ($entry.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw 'Journal reports cannot use linked files or directories.'
        }
    }
    if ($entry -isnot [IO.FileInfo]) { throw 'Expected an ordinary journal report file.' }
    # Identical phase names must not hide a removed item, choice or harvest method.
    Assert-JournalEvidence $entry.DirectoryName 'order-choices.tsv' '10CF46A2E4A667A6AC2AADE02482660BAFC9B7484E1850D3A56D8DD08FD14F86'
    Assert-JournalEvidence $entry.DirectoryName 'harvest-evidence.tsv' '367571FB3F7078EDE90FF34932D59F3D4852EDCA2B6033BE9EEFCFC7489DE6BB'
    if ($Previous) {
        Assert-JournalEvidence $entry.DirectoryName 'story-ids.tsv' 'F0F77A2EBB8F529C5E5209610AC094EEC689A62B25BD9B55459EFDF5384060A8'
    }
    $header = 'Source','Pack','Id','Class','Map','After','Starts','Ends','Next','Flags','ExampleRoute','Shape','BoardRoute' -join [char]9
    $lines = [IO.File]::ReadAllLines($cursor, [Text.UTF8Encoding]::new($false,$true))
    if ($lines[0] -cne $header) { throw 'Expected the 13-column journal report header.' }
    $rows = [Collections.Generic.SortedDictionary[string,object]]::new([StringComparer]::Ordinal)
    for ($i = 1; $i -lt $lines.Length; $i++) {
        $f = $lines[$i].Split([char]9)
        if ($f.Length -ne 13 -or $f[0] -cnotin 'Quest','Order','Event','UnmatchedHook' -or
            $f[2] -cnotmatch '\A[A-Za-z0-9_][A-Za-z0-9_.:-]{0,511}\z' -or
            $f[10] -cnotmatch '\A[A-Za-z][A-Za-z0-9]*(?:,[A-Za-z][A-Za-z0-9]*)*\z' -or
            $f[12] -cnotmatch '\A[A-Za-z]*\z' -or ($f[0] -ceq 'Order') -ne [bool]$f[12]) {
            throw "Invalid journal row $i."
        }
        $rows.Add($f[0] + '/' + $f[2], $f)
    }
    return ,$rows
}

function Compare-JournalReports($Before, $After) {
    $phases = [Collections.Generic.List[string]]::new()
    $events = $pairs = 0
    foreach ($key in $Before.Keys) {
        $row = $Before[$key]
        if ($row[0] -cin 'Order','Quest') { $phases.Add(($row[0,2,10,12] -join [char]9)) }
        if ($row[0] -ceq 'Event') {
            $events++
            if ($row[10] -cin 'Grouped','Linked') { $pairs++ }
            $row[10] = Get-ExpectedVisit $row[4] $row[10]
        }
        if (!$After.ContainsKey($key)) { throw "Missing journal example $key." }
        # Match every variant, posting, counter and event field regardless of row order.
        if (($row -join [char]9) -cne ($After[$key] -join [char]9)) {
            throw "Review changed journal example $key."
        }
    }
    foreach ($key in $After.Keys) {
        if (!$Before.ContainsKey($key)) { throw "Unexpected journal example $key." }
    }
    $hash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData(
        [Text.Encoding]::UTF8.GetBytes(($phases -join [char]10) + [char]10)))
    if ($hash -cne 'F448AED5490443728668B3D512E98CF1410AD2D3DCB99ADFFD0A9E163CD08CCB' -or
        $Before.Count -ne 1116 -or $events -ne 896 -or $pairs -ne $expectedPairs) {
        throw 'Prior journal does not match the full 1.3.31 audit.'
    }
    Write-Output "Matched $($Before.Count) journal examples, 76 order target slots and all harvest inputs."
}

function Get-LoadMedian([double[]]$Values) {
    [Array]::Sort($Values)
    $middle = [int][Math]::Floor($Values.Length / 2)
    if ($Values.Length % 2) { return $Values[$middle] }
    return ($Values[$middle - 1] + $Values[$middle]) / 2
}

& (Join-Path $PSScriptRoot 'FileBuild.ps1')
if ($PriorJournal) {
    Compare-JournalReports (Read-JournalReport $PriorJournal -Previous) (Read-JournalReport $CurrentJournal)
}
$env:DOTNET_CLI_HOME = Join-Path $root '.tools'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
$env:DOTNET_NOLOGO = 'true'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = 'false'
$work = Join-Path $root "obj/load-$([guid]::NewGuid().ToString('N'))"
[void][IO.Directory]::CreateDirectory($work)
$prior = Join-Path $work 'baseline'
$archive = Join-Path $work 'source.zip'
git --no-lazy-fetch --no-replace-objects -C $root archive --format=zip "--output=$archive" $baseline Core Providers/Session.cs Providers/LiveWorld.cs
if ($LASTEXITCODE) { throw "Could not export the local baseline commit $baseline." }
Expand-Archive -LiteralPath $archive -DestinationPath $prior
$project = Join-Path $PSScriptRoot 'Lifecycle/Lifecycle.csproj'
$builds = @{}
foreach ($name in 'old','new') {
    $source = if ($name -eq 'old') { $prior } else { $root }
    $symbols = 'SCENES%3BREEF%3BVOLCANO%3BLANDING%3BRIDGEPOND%3BEMPORIUM'
    if ($name -eq 'old') { $symbols += '%3BBASELINE_PICKER' }
    $out = Join-Path $work $name
    dotnet build $project -c Release --nologo -v:q -p:UseSharedCompilation=false "-p:CompanionSource=$source" "-p:DefineConstants=$symbols" --artifacts-path "$out/artifacts" -o "$out/bin"
    if ($LASTEXITCODE) { throw "Build failed for $name" }
    $builds[$name] = Join-Path $out 'bin/Lifecycle.dll'
}

# Alternate process order. Loading.cs checks each version's published tasks
# and route limits. Repeat runs must give the same IDs and times of arrival.
$labels = 'first ms','final ms','first work ms','total work ms','longest tick ms','first tick','final tick'
foreach ($mode in 'panel','guide','all','routes') {
    $samples = @{old=@(); new=@()}
    $expected = @{}
    $file = if ($mode -eq 'routes') { 'routes.txt' } else { 'samples.txt' }
    for ($i = 0; $i -lt $Rounds; $i++) {
        $order = if ($i % 2) { 'new','old' } else { 'old','new' }
        foreach ($name in $order) {
            $row = dotnet $builds[$name] --loading $mode
            if ($LASTEXITCODE -or $row -isnot [string]) { throw "Benchmark failed for $name, $mode" }
            $cells = $row.Split('|')
            if ($mode -eq 'routes') {
                if ($cells.Count -ne 6) { throw "Invalid route measurement $row" }
                $result = $cells[2..5] -join '|'
            } else {
                if ($cells.Count -ne 9 -or $cells[0] -cne $mode) { throw "Invalid measurement $row" }
                $result = $cells[8]
            }
            if ($i -eq 0) { $expected[$name] = $result }
            if ($expected[$name] -cne $result) { throw "Inconsistent results for $name, $mode" }
            $samples[$name] += ,$cells
            Add-Content -LiteralPath (Join-Path $work $file) -Value "$name|$row"
        }
    }
    if ($mode -eq 'routes') {
        foreach ($name in 'old','new') {
            $times = foreach ($record in $samples[$name]) { [double]$record[0] }
            $allocations = foreach ($record in $samples[$name]) { [double]$record[1] }
            $route = $samples[$name][0]
            Write-Output ('{0} 8-stop chest search {1:F3} ms, {2:N0} bytes, route {3}, separate appointment case {4}' -f
                $name,(Get-LoadMedian $times),(Get-LoadMedian $allocations),$route[2],$route[3])
            Write-Output ("{0} stops on pickup day {1}/2, closing door among twelve visits {2}" -f $name,$route[4],$route[5])
        }
        continue
    }
    Write-Output "$mode task IDs and order $($expected.old) -> $($expected.new)"
    for ($n = 1; $n -le $labels.Length; $n++) {
        $before = foreach ($record in $samples.old) { [double]$record[$n] }
        $after = foreach ($record in $samples.new) { [double]$record[$n] }
        $a = Get-LoadMedian $before
        $b = Get-LoadMedian $after
        $ratio = if ($b -gt 0) { '{0:F2}x' -f ($a/$b) } else { 'below resolution' }
        Write-Output ('{0} {1}   {2} -> {3}   {4}' -f $mode,$labels[$n-1],$a,$b,$ratio)
    }
}
Write-Output "Recorded $Rounds pairs per profile at $work"

foreach ($name in 'old','new') {
    Write-Output "$name example-map coverage"
    dotnet $builds[$name] --doors
    if ($LASTEXITCODE) { throw "Door comparison failed for $name" }
}
$previous = Import-Csv -LiteralPath (Join-Path $work 'old/bin/scene-doors.tsv') -Delimiter ([char]9)
$current = Import-Csv -LiteralPath (Join-Path $work 'new/bin/scene-doors.tsv') -Delimiter ([char]9)
$byId = [Collections.Generic.Dictionary[string,object]]::new([StringComparer]::Ordinal)
$oldPairs = $newPairs = 0
foreach ($item in $current) {
    $byId.Add($item.Id, $item)
    if ($item.Result -cin 'Grouped','Linked') { $newPairs++ }
}
foreach ($item in $previous) {
    $next = $byId[$item.Id]
    if (!$next -or $item.Pack -cne $next.Pack -or $item.ExampleMap -cne $next.ExampleMap -or $item.Origin -cne $next.Origin) {
        throw "Review changes to $($item.Id)"
    }
    # A new pairing elsewhere must not mask a lost visit or turn a linked
    # visit on separate floors into an assumed handoff in a private room.
    if ($item.Result -cin 'Grouped','Linked') {
        $oldPairs++
        if ($next.Result -cne (Get-ExpectedVisit $item.ExampleMap $item.Result)) { throw "Lost visit $($item.Id)" }
    }
}
if ($previous.Count -ne 896 -or $current.Count -ne $previous.Count -or $oldPairs -ne $expectedPairs -or $newPairs -ne ($expectedPairs - 4)) {
    throw "Expected $expectedPairs former pairs and four newly separate visits. Found $oldPairs in $($previous.Count), current $newPairs."
}
Write-Output "Matched $($previous.Count) earlier IDs. Grouped or linked examples $oldPairs -> $newPairs."
