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
$sharedNames = @(
    @{ Farm=[ulong]1; Player=[long]23; Expected='1-23' }
    @{ Farm=[ulong]12; Player=[long]3; Expected='12-3' }
    @{ Farm=[ulong]12; Player=[long]-3; Expected='12--3' }
    @{ Farm=[ulong]456; Player=[long]123; Expected='456-123' }
    @{ Farm=[ulong]::MaxValue; Player=[long]::MinValue; Expected='18446744073709551615--9223372036854775808' }
)
$extraFiles = @($sharedNames | ForEach-Object { Join-Path $fake "preferences/$($_.Expected).json" })
$protectedFiles = @($config, $info, $farm, $neighbor, $otherFarm)
$fixtureFiles = $protectedFiles + @($file) + $extraFiles
$fixtureDirs = @((Split-Path -Parent $file), $fake, $canary)

function Get-FixtureFingerprint([string]$target) {
    return (Get-FileHash -LiteralPath $target).Hash + '/' + [IO.File]::GetLastWriteTimeUtc($target).Ticks
}

function Assert-FixtureContents {
    $entries = @(Get-ChildItem -LiteralPath $root -Recurse -Force)
    if (Compare-Object ($fixtureFiles + $fixtureDirs) @($entries.FullName) -CaseSensitive) {
        throw 'Unexpected files or directories in the preference fixture.'
    }
    foreach ($entry in $entries) {
        if ($entry.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Unexpected link in the preference fixture.' }
        if ($IsWindows -and !$entry.PSIsContainer) {
            $streams = @(Get-Item -LiteralPath $entry.FullName -Stream '*')
            if ($streams.Count -ne 1 -or $streams[0].Stream -cne ':$DATA') { throw 'Unexpected alternate data stream.' }
        }
    }
    foreach ($target in $before.Keys) {
        if ((Get-FixtureFingerprint $target) -cne $before[$target]) { throw 'A neighboring fixture changed.' }
    }
}

# Parse independently of the SMAPI serializer. Duplicate or extra fields,
# nested objects and non-string IDs must never get a pass via deserialization.
function Assert-PreferenceJson([string]$text, [Collections.IDictionary]$expected) {
    $doc = [System.Text.Json.JsonDocument]::Parse($text)
    try {
        $unused = [Collections.Generic.HashSet[string]]::new([string[]]$expected.Keys, [StringComparer]::Ordinal)
        foreach ($property in $doc.RootElement.EnumerateObject()) {
            $name = $property.Name
            if (!$unused.Remove($name)) { throw 'Unexpected or duplicate preference field.' }
            $value = $expected[$name]
            if ($value -is [array]) {
                if ($property.Value.GetArrayLength() -ne $value.Count) { throw "Wrong number of $name entries." }
                $n = 0
                foreach ($member in $property.Value.EnumerateArray()) {
                    if (![StringComparer]::Ordinal.Equals($member.GetString(), $value[$n++])) { throw "Changed $name identifier." }
                }
            } elseif ($value -is [bool]) {
                if ($property.Value.GetBoolean() -ne $value) { throw "Changed $name setting." }
            } elseif ($property.Value.GetInt32() -ne $value) { throw "Changed $name number." }
        }
        if ($unused.Count) { throw "Preference serialization omitted fields $($unused -join ', ')." }
    } finally { $doc.Dispose() }
}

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
        foreach ($farmId in [ulong]0, [ulong]1, [ulong]12, [ulong]123, [ulong]124, [ulong]456, [ulong]::MaxValue) {
            foreach ($playerId in [long]::MinValue, [long]-456, [long]-3, [long]0, [long]3, [long]23, [long]123, [long]456, [long]457, [long]::MaxValue) {
                $candidate = $for.Invoke($null, @($farmId, $playerId))
                $invariant = [Globalization.CultureInfo]::InvariantCulture
                $expectedName = $farmId.ToString($invariant) + '-' + $playerId.ToString($invariant) + '.json'
                if ($candidate -cne "preferences/$expectedName" -or !$paths.Add($candidate)) {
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
    [IO.File]::WriteAllText($config, '{"HudX":24,"HudY":207,"PreferencesPath":"../Canary/SaveGameInfo","SecretsEnabled":true}')
    [IO.File]::WriteAllText($info, '<Farmer />')
    [IO.File]::WriteAllText($farm, '<SaveGame />')
    [IO.File]::WriteAllText($neighbor, '{"PanelRows":2}')
    [IO.File]::WriteAllText($otherFarm, '{"PanelRows":6}')
    $before = @{}
    foreach ($target in $protectedFiles) {
        $before[$target] = Get-FixtureFingerprint $target
    }
    $dataType = $libs['StardewModdingAPI'].GetType('StardewModdingAPI.Framework.ModHelpers.DataHelper', $true)
    $data = $dataType.GetConstructors([Reflection.BindingFlags]'Public,NonPublic,Instance')[0].Invoke(@($null, [string]$fake, $json))
    $write = $dataType.GetMethod('WriteJsonFile').MakeGenericMethod($model)
    $read = $dataType.GetMethod('ReadJsonFile').MakeGenericMethod($model)
    $readConfig = $dataType.GetMethod('ReadJsonFile').MakeGenericMethod($mod.GetType('StardewCompanion.Settings', $true))
    $settings = $readConfig.Invoke($data, @('config.json'))
    if ($settings.HudX -ne 24 -or $settings.HudY -ne 207) { throw 'Config read failed.' }
    $prefs = [Activator]::CreateInstance($model)
    $secret = $model.GetProperty('SecretsEnabled', [Reflection.BindingFlags]'NonPublic,Instance')
    $secret.SetValue($prefs, $true)
    $expected = [ordered]@{
        Pins = @('../Canary/SaveGameInfo', 'config.json:test-stream')
        Dismissed = @('..\Canary\Sample_123')
        TaskIds = @('sample:task', 'preferences/123-457.json', '{"SecretsEnabled":true,"Route":["x"]}', 'quest:茶')
        Snoozed = @('sample:task')
        ShownChecks = @('example:check', 'preferences/124-456.json')
        HiddenSubjects = @('Cooking', 'Events')
        Walkthrough = $true
        CategoriesConfigured = $true
        FocusedPeople = @('ExamplePack.Neighbor', 'ExamplePack.neighbor')
        PanelVisible = $false
        CartAlerts = $false
        WheelPaging = $false
        PanelX = 144
        PanelY = 310
        PanelRows = 12
        ForecastDays = 2
        Collapsed = $true
    }
    foreach ($name in $expected.Keys) {
        if ($expected[$name] -is [array]) {
            foreach ($member in $expected[$name]) { [void]($prefs.$name).Add($member) }
        } else { $prefs.$name = $expected[$name] }
    }
    if ($null -ne $read.Invoke($data, @($relative)) -or (Test-Path -LiteralPath $file)) {
        throw 'Reading an absent preference file created data.'
    }
    $write.Invoke($data, @($relative, $prefs))
    $serialized = [IO.File]::ReadAllText($file)
    Assert-PreferenceJson $serialized $expected
    # Positive controls stay in memory. A future field or a duplicate must
    # be caught even if SMAPI would silently ignore it on the next load.
    foreach ($extra in '"SecretsEnabled":true', '"PanelRows":12', '"Route":["sample:task"]') {
        $changed = $serialized.Insert($serialized.IndexOf('{') + 1, $extra + ',')
        $detected = $false
        try { Assert-PreferenceJson $changed $expected }
        catch {
            if ($_.Exception.Message -cne 'Unexpected or duplicate preference field.') { throw }
            $detected = $true
        }
        if (!$detected) { throw 'The JSON allowlist missed an extra field.' }
    }
    # IDs that could collide under concatenation, sign loss, truncation or
    # transposition must stay separate under the real helper's path handling.
    $firstWrite = Get-FixtureFingerprint $file
    for ($i = 0; $i -lt $sharedNames.Count; $i++) {
        $pair = $sharedNames[$i]
        $candidate = $for.Invoke($null, @($pair.Farm, $pair.Player))
        if ($candidate -cne "preferences/$($pair.Expected).json") { throw 'Unsafe fixture path.' }
        $other = [Activator]::CreateInstance($model)
        $other.TaskIds.Add("example:$i")
        $write.Invoke($data, @($candidate, $other))
        $before[$extraFiles[$i]] = Get-FixtureFingerprint $extraFiles[$i]
    }
    if ($firstWrite -cne (Get-FixtureFingerprint $file)) { throw 'An adjacent preference write affected another player.' }
    Assert-FixtureContents
    $expected.PanelX = $prefs.PanelX = 256
    $write.Invoke($data, @($relative, $prefs))
    Assert-PreferenceJson ([IO.File]::ReadAllText($file)) $expected
    $secondWrite = Get-FixtureFingerprint $file
    $roundTrip = $read.Invoke($data, @($relative))
    foreach ($name in $expected.Keys) {
        if ($expected[$name] -is [array]) {
            if (![Linq.Enumerable]::SequenceEqual([string[]]$roundTrip.$name, [string[]]$expected[$name])) {
                throw "SMAPI changed $name on reload."
            }
        } elseif ($roundTrip.$name -ne $expected[$name]) { throw "SMAPI changed $name on reload." }
    }
    if ($secret.GetValue($roundTrip) -or $secondWrite -cne (Get-FixtureFingerprint $file)) {
        throw 'SMAPI read changed the session-only flag or the preference file.'
    }
    for ($i = 0; $i -lt $sharedNames.Count; $i++) {
        $other = $read.Invoke($data, @("preferences/$($sharedNames[$i].Expected).json"))
        if ($other.TaskIds.Count -ne 1 -or $other.TaskIds[0] -cne "example:$i" -or $secret.GetValue($other)) {
            throw 'A separate player read an unrelated preference record.'
        }
    }
    Assert-FixtureContents
    [IO.File]::WriteAllText($file, '{"SecretsEnabled":true,"PanelRows":3,"Route":["ignored"],"Path":"../Canary/SaveGameInfo"}')
    $legacyBefore = Get-FixtureFingerprint $file
    $legacy = $read.Invoke($data, @($relative))
    if ($legacy.PanelRows -ne 3 -or $legacy.CategoriesConfigured -or $legacy.FocusedPeople.Count -ne 0 -or
        $legacy.Walkthrough -or $legacy.ShownChecks.Count -ne 0 -or $legacy.TaskIds.Count -ne 0 -or $secret.GetValue($legacy) -or
        $legacyBefore -cne (Get-FixtureFingerprint $file)) {
        throw 'Legacy preference data changed the session-only secret flag.'
    }
    $invalidJson = @('{"PanelRows":', '{"PanelRows":{"wrong":1}}', '{"TaskIds":{"not":"a list"}}', '{"Pins":["first",')
    foreach ($bad in $invalidJson) {
        [IO.File]::WriteAllText($file, $bad)
        $damaged = Get-FixtureFingerprint $file
        $declined = $false
        try { [void]$read.Invoke($data, @($relative)) }
        catch {
            $cause = $_.Exception.GetBaseException()
            if ($cause.GetType().Namespace -notlike 'Newtonsoft.Json*' -and $cause -isnot [InvalidOperationException]) { throw }
            $declined = $true
        }
        if (!$declined -or (Get-FixtureFingerprint $file) -cne $damaged) {
            throw 'Invalid JSON must fail without repairing or replacing the preference file.'
        }
        Assert-FixtureContents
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
    Assert-FixtureContents
    if ((Get-FixtureFingerprint $file) -cne $damaged) { throw 'A rejected write touched the preference file.' }
    Write-Output "SMAPI preferences verified $($paths.Count) paths, $($expected.Count) fields, three JSON controls and $($sharedNames.Count) collision cases. Rejected $($invalidJson.Count) damaged records and three path escapes. Session flag excluded. Adjacent files unchanged."
} finally {
    $context.Unload()
    # Only ever remove known fixture files and empty folders.
    foreach ($target in $fixtureFiles) {
        if ([IO.File]::Exists($target)) { [IO.File]::Delete($target) }
    }
    foreach ($folder in ($fixtureDirs + @($root))) {
        if ([IO.Directory]::Exists($folder)) { [IO.Directory]::Delete($folder) }
    }
}
