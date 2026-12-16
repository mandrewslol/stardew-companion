# PowerShell 7. Everything writable is a disposable fixture below the workspace's obj directory.
param(
    [Parameter(Mandatory)][string]$GamePath,
    [Parameter(Mandatory)][string]$Output
)
$ErrorActionPreference = 'Stop'
$obj = Join-Path (Split-Path -Parent $PSScriptRoot) 'obj'
if ((Get-Item -LiteralPath $obj).Attributes -band [IO.FileAttributes]::ReparsePoint) {
    throw 'Preference fixtures require a local workspace obj directory.'
}
$root = Join-Path $obj ('preferences-' + [Guid]::NewGuid().ToString('N'))
$fake = Join-Path $root 'FakeMod'
$canary = Join-Path $root 'Canary'
$config = Join-Path $fake 'config.json'
$info = Join-Path $canary 'SaveGameInfo'
$farm = Join-Path $canary 'Sample_123'
$file = Join-Path $fake 'preferences/123-456.json'
$neighbor = Join-Path $fake 'preferences/123-457.json'
$otherFarm = Join-Path $fake 'preferences/124-456.json'

# PowerShell ships its own Newtonsoft.Json. Isolate SMAPI and its exact installed serializer.
$context = [System.Runtime.Loader.AssemblyLoadContext]::new('PreferenceChecks', $true)
try {
    $libs = @{}
    foreach ($lib in 'smapi-internal/Newtonsoft.Json', 'MonoGame.Framework', 'StardewValley.GameData', 'xTile',
        'smapi-internal/SMAPI.Toolkit.CoreInterfaces', 'smapi-internal/SMAPI.Toolkit', 'Stardew Valley', 'StardewModdingAPI') {
        $path = (Resolve-Path -LiteralPath (Join-Path $GamePath "$lib.dll")).Path
        $libs[$lib] = $context.LoadFromAssemblyPath($path)
    }
    $mod = $context.LoadFromAssemblyPath((Resolve-Path -LiteralPath (Join-Path $Output 'StardewCompanion.dll')).Path)
    $model = $mod.GetType('StardewCompanion.Preferences', $true)
    $for = $mod.GetType('StardewCompanion.PreferenceFiles', $true).GetMethod('For')
    $relative = $for.Invoke($null, @([ulong]123,[long]456))
    $previous = [Globalization.CultureInfo]::CurrentCulture
    try {
        $testCulture = $previous.Clone()
        $testCulture.NumberFormat.NegativeSign = 'nonstandard'
        [Globalization.CultureInfo]::CurrentCulture = $testCulture
        if ($relative -cne 'preferences/123-456.json' -or
            $for.Invoke($null, @([ulong]::MaxValue,[long]::MinValue)) -cne 'preferences/18446744073709551615--9223372036854775808.json') {
            throw 'Unexpected preference filename.'
        }
        $paths = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
        foreach ($farmId in [ulong]0, [ulong]123, [ulong]124, [ulong]::MaxValue) {
            foreach ($playerId in [long]::MinValue, [long]-456, [long]0, [long]456, [long]457, [long]::MaxValue) {
                $candidate = $for.Invoke($null, @($farmId, $playerId))
                if ($candidate -cnotmatch '^preferences/[0-9]+--?[0-9]+\.json$' -or !$paths.Add($candidate)) {
                    throw 'Preference paths must be unique and contain only invariant numeric identifiers.'
                }
            }
        }
    } finally { [Globalization.CultureInfo]::CurrentCulture = $previous }
    $jsonType = $libs['smapi-internal/SMAPI.Toolkit'].GetType('StardewModdingAPI.Toolkit.Serialization.JsonHelper', $true)
    $json = [Activator]::CreateInstance($jsonType, $true)
    if ($json.JsonSettings.GetType().Assembly -ne $libs['smapi-internal/Newtonsoft.Json']) {
        throw 'Wrong Newtonsoft.Json loaded.'
    }
    [void][IO.Directory]::CreateDirectory($fake)
    [void][IO.Directory]::CreateDirectory($canary)
    [void][IO.Directory]::CreateDirectory((Split-Path -Parent $file))
    [IO.File]::WriteAllText($config, '{"HudX":24}')
    [IO.File]::WriteAllText($info, '<Farmer />')
    [IO.File]::WriteAllText($farm, '<SaveGame />')
    [IO.File]::WriteAllText($neighbor, '{"PanelRows":2}')
    [IO.File]::WriteAllText($otherFarm, '{"PanelRows":6}')
    $before = @{}
    foreach ($target in $config, $info, $farm, $neighbor, $otherFarm) {
        $before[$target] = @((Get-FileHash -LiteralPath $target).Hash, [IO.File]::GetLastWriteTimeUtc($target))
    }
    $dataType = $libs['StardewModdingAPI'].GetType('StardewModdingAPI.Framework.ModHelpers.DataHelper', $true)
    $data = $dataType.GetConstructors([Reflection.BindingFlags]'Public,NonPublic,Instance')[0].Invoke(@($null, [string]$fake, $json))
    $write = $dataType.GetMethod('WriteJsonFile').MakeGenericMethod($model)
    $read = $dataType.GetMethod('ReadJsonFile').MakeGenericMethod($model)
    $prefs = [Activator]::CreateInstance($model)
    $secret = $model.GetProperty('SecretsEnabled', [Reflection.BindingFlags]'NonPublic,Instance')
    $secret.SetValue($prefs, $true)
    $prefs.PanelX = 144
    $prefs.Collapsed = $true
    $prefs.CartAlerts = $false
    $prefs.CategoriesConfigured = $true
    [void]$prefs.FocusedPeople.Add('ExamplePack.Neighbor')
    [void]$prefs.ShownChecks.Add('example:check')
    $prefs.TaskIds.Add('sample:task')
    [void]$prefs.Pins.Add('../Canary/SaveGameInfo')
    if ($null -ne $read.Invoke($data, @($relative)) -or (Test-Path -LiteralPath $file)) {
        throw 'Reading an absent preference file created data.'
    }
    $write.Invoke($data, @($relative, $prefs))
    $prefs.PanelX = 256
    $write.Invoke($data, @($relative, $prefs))
    $roundTrip = $read.Invoke($data, @($relative))
    if ($roundTrip.PanelX -ne 256 -or !$roundTrip.Collapsed -or $roundTrip.CartAlerts -or !$roundTrip.TaskIds.Contains('sample:task') -or
        !$roundTrip.CategoriesConfigured -or !$roundTrip.FocusedPeople.Contains('ExamplePack.Neighbor') -or
        !$roundTrip.ShownChecks.Contains('example:check') -or
        !$roundTrip.Pins.Contains('../Canary/SaveGameInfo') -or $secret.GetValue($roundTrip) -or
        [IO.File]::ReadAllText($file) -match 'SecretsEnabled') {
        throw 'SMAPI preference round trip or session-only secret flag check failed.'
    }
    [IO.File]::WriteAllText($file, '{"SecretsEnabled":true,"PanelRows":3}')
    $legacy = $read.Invoke($data, @($relative))
    if ($legacy.PanelRows -ne 3 -or $legacy.CategoriesConfigured -or $legacy.FocusedPeople.Count -ne 0 -or $legacy.ShownChecks.Count -ne 0 -or $secret.GetValue($legacy)) {
        throw 'Legacy preference data changed the session-only secret flag.'
    }
    [IO.File]::WriteAllText($file, '{"PanelRows":')
    $damaged = (Get-FileHash -LiteralPath $file).Hash
    $declined = $false
    try { [void]$read.Invoke($data, @($relative)) }
    catch {
        $cause = $_.Exception.GetBaseException()
        if ($cause.GetType().Namespace -notlike 'Newtonsoft.Json*' -and $cause -isnot [InvalidOperationException]) { throw }
        $declined = $true
    }
    if (!$declined -or (Get-FileHash -LiteralPath $file).Hash -ne $damaged) {
        throw 'Invalid JSON must fail without repairing or replacing the preference file.'
    }
    # Probe only other paths in this isolated fixture, even if the helper ever accepts traversal.
    foreach ($invalid in '../Canary/SaveGameInfo', '..\Canary\Sample_123', $farm) {
        $rejected = $false
        try { $write.Invoke($data, @([string]$invalid, $prefs)) }
        catch {
            $errorCause = $_.Exception.GetBaseException()
            if ($errorCause -isnot [InvalidOperationException] -or $errorCause.Message -notmatch 'relative path') { throw }
            $rejected = $true
        }
        if (!$rejected) { throw 'SMAPI accepted a path outside the fake mod directory.' }
    }
    $actual = @(Get-ChildItem -LiteralPath $root -Recurse -Force -File | ForEach-Object FullName)
    if (Compare-Object @($config, $info, $farm, $file, $neighbor, $otherFarm) $actual) { throw 'Unexpected preference fixture files.' }
    foreach ($target in $before.Keys) {
        if ((Get-FileHash -LiteralPath $target).Hash -ne $before[$target][0] -or
            [IO.File]::GetLastWriteTimeUtc($target) -ne $before[$target][1]) {
            throw 'A canary file or the mock config changed.'
        }
    }
    Write-Output "SMAPI preference checks passed for $($paths.Count) generated paths. Rejected malformed JSON and three path escapes. Session flag excluded. Config, both mock saves and both adjacent preferences unchanged."
} finally {
    $context.Unload()
    # Only ever remove known fixture files and empty folders.
    foreach ($target in $file, $config, $info, $farm, $neighbor, $otherFarm) {
        if ([IO.File]::Exists($target)) { [IO.File]::Delete($target) }
    }
    foreach ($folder in (Split-Path -Parent $file), $fake, $canary, $root) {
        if ([IO.Directory]::Exists($folder)) { [IO.Directory]::Delete($folder) }
    }
}
