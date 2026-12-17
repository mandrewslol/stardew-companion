# Run from a local Git checkout with v1.1.1 available. Separate builds and fresh
# processes. The framework and fixture are shared. No game or save is opened.
param([ValidateRange(1,31)][int]$Rounds = 9)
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
$commit = git -C $root rev-parse 'v1.1.1^{commit}'
if ($LASTEXITCODE -or $commit -ne '2dc68fe1b8634a779a2cd4da743225cd78bd7d91') { throw 'Unrecognized baseline' }
git -C $root archive --format=zip "--output=$archive" v1.1.1 Core Providers/Session.cs Providers/LiveWorld.cs
if ($LASTEXITCODE) { throw 'Could not export the baseline' }
Expand-Archive -LiteralPath $archive -DestinationPath $prior
& (Join-Path $PSScriptRoot 'FileBuild.ps1')
$project = Join-Path $PSScriptRoot 'Lifecycle/Lifecycle.csproj'
$builds = @{}
foreach ($name in 'old','new') {
    $source = if ($name -eq 'old') { $prior } else { $root }
    $out = Join-Path $work $name
    dotnet build $project -c Release --nologo -v:q -p:UseSharedCompilation=false "-p:CompanionSource=$source" --artifacts-path "$out/artifacts" -o "$out/bin"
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
