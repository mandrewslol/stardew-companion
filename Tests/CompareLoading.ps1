# Run from a local Git checkout with the selected tag available. Separate builds and fresh
# processes. The framework and fixture are shared. No game or save is opened.
param([ValidateRange(1,31)][int]$Rounds = 9,
    [ValidateSet('v1.1.1','v1.2.0','v1.2.1','v1.2.2','v1.2.3','v1.2.4')][string]$Baseline = 'v1.2.4')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$env:DOTNET_CLI_HOME = Join-Path $root '.tools'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
$env:DOTNET_NOLOGO = 'true'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = 'false'
$work = Join-Path $root "obj/load-$([guid]::NewGuid().ToString('N'))"
[void][IO.Directory]::CreateDirectory($work)
$prior = Join-Path $work 'baseline'
$archive = Join-Path $work 'source.zip'
$expectedCommit = switch ($Baseline) {
    'v1.1.1' { '2dc68fe1b8634a779a2cd4da743225cd78bd7d91' }
    'v1.2.0' { 'c93f5b92f5c0045b20b17a2950693a8ccdb9654d' }
    'v1.2.1' { '486c89cca82a558e651781729c4966ba16d0ae3d' }
    'v1.2.2' { '6c9a4f33dde7e2ca11c5ca801fbccf3fee698302' }
    'v1.2.3' { 'ee833ed7d05c86c1d7c558a5fdeaf7527eb28357' }
    'v1.2.4' { 'e2c083915acd76136df6b52c6601ca5455521b29' }
}
$commit = git -C $root rev-parse "$Baseline^{commit}"
if ($LASTEXITCODE -or $commit -ne $expectedCommit) { throw 'Unrecognized baseline' }
git -C $root archive --format=zip "--output=$archive" $expectedCommit Core Providers/Session.cs Providers/LiveWorld.cs
if ($LASTEXITCODE) { throw 'Could not export the baseline' }
Expand-Archive -LiteralPath $archive -DestinationPath $prior
& (Join-Path $PSScriptRoot 'FileBuild.ps1')
$project = Join-Path $PSScriptRoot 'Lifecycle/Lifecycle.csproj'
$builds = @{}
$compareScenes = $Baseline -in 'v1.2.3','v1.2.4'
foreach ($name in 'old','new') {
    $source = if ($name -eq 'old') { $prior } else { $root }
    $symbols = if ($compareScenes) { 'SCENES' }
        elseif ($name -eq 'old' -and $Baseline -ne 'v1.2.2') { 'BASELINE_PICKER' }
        else { 'CURRENT' }
    $out = Join-Path $work $name
    dotnet build $project -c Release --nologo -v:q -p:UseSharedCompilation=false "-p:CompanionSource=$source" "-p:DefineConstants=$symbols" --artifacts-path "$out/artifacts" -o "$out/bin"
    if ($LASTEXITCODE) { throw "Build failed for $name" }
    $builds[$name] = Join-Path $out 'bin/Lifecycle.dll'
}
function Get-LoadMedian([double[]]$Values) {
    [Array]::Sort($Values)
    return $Values[[int][Math]::Floor($Values.Length / 2)]
}
foreach ($mode in 'panel','guide','all') {
    $samples = @{old=@(); new=@()}
    $expected = $null
    for ($i = 0; $i -lt $Rounds; $i++) {
        $order = if ($i % 2) { 'new','old' } else { 'old','new' }
        foreach ($name in $order) {
            $row = dotnet $builds[$name] --loading $mode
            if ($LASTEXITCODE) { throw "Benchmark failed for $name, $mode" }
            $cells = $row.Split('|')
            if ($cells.Count -ne 9 -or $cells[0] -ne $mode) { throw "Invalid measurement $row" }
            if ($null -eq $expected) { $expected = $cells[8] }
            if ($expected -cne $cells[8]) { throw "Task results differ for $name, $mode" }
            $samples[$name] += ,$cells
            Add-Content -LiteralPath (Join-Path $work 'samples.txt') -Value "$name|$row"
        }
    }
    $labels = 'first ms','final ms','first work ms','total work ms','longest tick ms','first tick','final tick'
    for ($n = 1; $n -le 7; $n++) {
        $before = foreach ($record in $samples.old) { [double]$record[$n] }
        $after = foreach ($record in $samples.new) { [double]$record[$n] }
        $a = Get-LoadMedian $before
        $b = Get-LoadMedian $after
        Write-Output ('{0} {1}   {2} -> {3}   {4:F2}x' -f $mode,$labels[$n-1],$a,$b,($a/$b))
    }
}
Write-Output "Matched task IDs and order over $Rounds pairs per profile. Measurements at $work"
if ($Baseline -ne 'v1.1.1') {
    $samples = @{old=@(); new=@()}
    $expected = $null
    for ($i = 0; $i -lt $Rounds; $i++) {
        $order = if ($i % 2) { 'new','old' } else { 'old','new' }
        foreach ($name in $order) {
            $row = dotnet $builds[$name] --loading routes
            if ($LASTEXITCODE) { throw "Route comparison failed for $name" }
            $cells = $row.Split('|')
            if ($cells.Count -ne 6) { throw "Invalid measurement $row" }
            if ($null -eq $expected) { $expected = $cells[2]; $appointments = $cells[3] }
            if ($expected -cne $cells[2]) { throw "Route results differ for $name" }
            if ($Baseline -ne 'v1.2.0' -and $appointments -cne $cells[3]) { throw "Appointments differ for $name" }
            if ($name -eq 'new' -and ($cells[4] -ne '2' -or $cells[5] -ne 'True')) { throw "Missed feasible appointment in $row" }
            $samples[$name] += ,$cells
            Add-Content -LiteralPath (Join-Path $work 'routes.txt') -Value "$name|$row"
        }
    }
    foreach ($name in 'old','new') {
        $times = foreach ($record in $samples[$name]) { [double]$record[0] }
        $allocations = foreach ($record in $samples[$name]) { [double]$record[1] }
        Write-Output ('{0} 8-stop chest search {1:F3} ms, {2:N0} bytes, route {3}, separate appointment case {4}' -f
            $name,(Get-LoadMedian $times),(Get-LoadMedian $allocations),$expected,$samples[$name][0][3])
        Write-Output ("{0} stops on pickup day {1}/2, protected closing door among twelve visits {2}" -f
            $name,$samples[$name][0][4],$samples[$name][0][5])
    }
}
if ($compareScenes) {
    foreach ($name in 'old','new') {
        Write-Output "$name example-map coverage"
        dotnet $builds[$name] --doors
        if ($LASTEXITCODE) { throw "Door comparison failed for $name" }
    }
    $previous = Import-Csv -LiteralPath (Join-Path $work 'old/bin/scene-doors.tsv') -Delimiter "`t"
    $current = Import-Csv -LiteralPath (Join-Path $work 'new/bin/scene-doors.tsv') -Delimiter "`t"
    $byId = [Collections.Generic.Dictionary[string,object]]::new([StringComparer]::Ordinal)
    $oldPairs = $newPairs = 0
    foreach ($item in $current) {
        $byId.Add($item.Id, $item)
        if ($item.Result -cin 'Grouped','Linked') { $newPairs++ }
    }
    $added = 0
    $reordered = 0
    foreach ($item in $previous) {
        $next = $byId[$item.Id]
        if (!$next -or $item.Pack -cne $next.Pack -or $item.ExampleMap -cne $next.ExampleMap -or $item.Origin -cne $next.Origin) {
            throw "Review changes to $($item.Id)"
        }
        if ($item.Result -cin 'Grouped','Linked') { $oldPairs++ }
        # A new pairing elsewhere must not mask a lost visit. Linked pairs use
        # separate floors and cannot safely assume a handoff in a private room.
        if (($item.Result -cin 'Grouped','EntryOrder' -and $next.Result -cne 'Grouped') -or
            ($item.Result -ceq 'Linked' -and $next.Result -cne 'Linked')) { throw "Lost visit $($item.Id)" }
        if ($item.Result -eq 'EntryOrder' -and $next.Result -eq 'Grouped') { $reordered++ }
        if ($item.Result -in 'NoDoor','LocalOnly','NoWalk' -and $next.Result -in 'Grouped','Linked') { $added++ }
    }
    if ($Baseline -eq 'v1.2.4' -and ($previous.Count -ne 896 -or $oldPairs -ne 806 -or $newPairs -lt 806)) {
        throw "Review v1.2.4 coverage. Expected 806 paired out of 896 examples, found $oldPairs out of $($previous.Count), current $newPairs."
    }
    Write-Output "Matched $($previous.Count) earlier IDs. $added new example pairs, $reordered corrected entrance orders, $($current.Count - $previous.Count) new IDs."
    Write-Output "Grouped or linked examples $oldPairs -> $newPairs"
}
