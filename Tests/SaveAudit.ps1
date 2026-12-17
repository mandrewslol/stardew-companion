#requires -Version 7.5
# Explicit opt-in only. Run in a fresh PowerShell 7 process after building Checks.dll.
# No save deserialization through game code, no mod startup and no report files.
param(
    [string]$SaveRoot = (Join-Path $env:APPDATA 'StardewValley\Saves'),
    [string]$ChecksPath = (Join-Path $PSScriptRoot 'bin\Release\net10.0\Checks.dll'),
    [string]$GamePath = 'C:\Program Files (x86)\Steam\steamapps\common\Stardew Valley'
)
$ErrorActionPreference = 'Stop'
$phase = 'finding the latest main save'
try {
    # The main XML has the same name as its directory. Exclude backups, SaveGameInfo
    # and temporary files. The main file's timestamp determines the latest farm.
    $main = Get-ChildItem -LiteralPath $SaveRoot -Directory | ForEach-Object {
        $file = Join-Path $_.FullName $_.Name
        if (Test-Path -LiteralPath $file -PathType Leaf) { Get-Item -LiteralPath $file }
    } | Sort-Object LastWriteTimeUtc -Descending | Select-Object -First 1
    if (!$main) { throw 'No main save.' }

    $phase = 'loading the test harness (build Tests/Checks.csproj in Release first)'
    $checks = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $ChecksPath).Path)
    $run = $checks.GetType('StardewCompanion.SaveReplay', $true).GetMethod('Run')
    if (!$run) { throw 'Missing replay method.' }
    $phase = 'reading local game definitions'
    foreach ($library in 'MonoGame.Framework','StardewValley.GameData') {
        [void][Reflection.Assembly]::LoadFrom((Join-Path $GamePath "$library.dll"))
    }
    $content = [Microsoft.Xna.Framework.Content.ContentManager]::new(
        [Microsoft.Xna.Framework.GameServiceContainer]::new(), (Join-Path $GamePath 'Content'))
    $names = [Collections.Generic.Dictionary[string,string]]::new()
    $growing = [Collections.Generic.Dictionary[string,int[]]]::new()
    $recipes = [Collections.Generic.Dictionary[string,string[]]]::new()
    try {
        $objects = $content.Load[Collections.Generic.Dictionary[string,StardewValley.GameData.Objects.ObjectData]]('Data/Objects')
        foreach ($entry in $objects.GetEnumerator()) { $names[$entry.Key] = $entry.Value.Name }
        $crops = $content.Load[Collections.Generic.Dictionary[string,StardewValley.GameData.Crops.CropData]]('Data/Crops')
        foreach ($row in $crops.Values) {
            if (!$row.HarvestItemId) { continue }
            $mask = $days = 0
            foreach ($season in $row.Seasons) { $mask = $mask -bor (1 -shl [int]$season) }
            foreach ($length in $row.DaysInPhase) { $days += $length }
            # Avoid inferring a single route for crops with multiple sources.
            if ($growing.ContainsKey($row.HarvestItemId)) { $mask = 0 }
            $key = $row.HarvestItemId
            $ordinary = $key -match '^\d{1,3}$' -and [int]$key -lt 800 -and $objects.ContainsKey($key) -and
                $objects[$key].Category -in -75,-79,-80,-74,-6,-5,-2
            $growing[$key] = [int[]]@($mask,$days,[int]$ordinary)
        }
        foreach ($kind in 'CraftingRecipes','CookingRecipes') {
            $base = $content.Load[Collections.Generic.Dictionary[string,string]]("Data/$kind")
            foreach ($entry in $base.GetEnumerator()) {
                $recipes["$kind/$($entry.Key)"] = [string[]]@('Base',$entry.Value)
            }
        }
    } finally { $content.Dispose() }

    $phase = 'matching expansion manifests'
    $packs = @{}
    foreach ($manifest in Get-ChildItem -LiteralPath (Join-Path $GamePath 'Mods') -Filter 'manifest.json' -File -Recurse) {
        try { $metadata = Get-Content -LiteralPath $manifest.FullName -Raw | ConvertFrom-Json -AsHashtable }
        catch { continue }
        if ($metadata.UniqueID) { $packs[$metadata.UniqueID] = $manifest.DirectoryName }
    }
    $rsv = $packs['Rafseazz.RSVCP']
    if ($rsv) {
        $file = Join-Path $rsv 'Data\Objects\Objects.json'
        if (Test-Path -LiteralPath $file -PathType Leaf) {
            $patches = Get-Content -LiteralPath $file -Raw | ConvertFrom-Json -AsHashtable
            foreach ($change in $patches.Changes) {
                if ($change.Target -ne 'Data/Objects' -or !$change.Entries -or $change.When) { continue }
                foreach ($entry in $change.Entries.GetEnumerator()) {
                    if ($entry.Value.Name) { $names[$entry.Key] = $entry.Value.Name }
                }
            }
        }
    }
    $installed = [string[]]@(
        if ($packs['FlashShifter.StardewValleyExpandedCP']) { 'SVE' }
        if ($rsv) { 'RSV' }
        if ($packs['supert.adventureguildexpanded']) { 'AGE' }
    )
    # Only literal recipe definitions in unconditional local patches. Never
    # expand a token, evaluate a condition or select among conflicting variants.
    $phase = 'reading expansion recipe definitions'
    $sources = @(
        @('SVE','FlashShifter.StardewValleyExpandedCP','code\Items\CraftingRecipes.json'),
        @('SVE','FlashShifter.StardewValleyExpandedCP','code\Items\CookingRecipes.json'),
        @('RSV','Rafseazz.RSVCP','Data\Objects\Recipes.json'),
        @('AGE','supert.adventureguildexpanded','Data\recipes.json')
    )
    $ambiguous = [Collections.Generic.HashSet[string]]::new()
    foreach ($source in $sources) {
        $label,$mod,$relative = $source
        if (!$packs[$mod]) { continue }
        $file = Join-Path $packs[$mod] $relative
        if (!(Test-Path -LiteralPath $file -PathType Leaf)) { continue }
        $patches = Get-Content -LiteralPath $file -Raw | ConvertFrom-Json -AsHashtable
        foreach ($patch in $patches.Changes) {
            if ($patch.Action -ne 'EditData' -or !$patch.Entries -or
                $patch.Target -notin 'Data/CookingRecipes','Data/CraftingRecipes') { continue }
            foreach ($entry in $patch.Entries.GetEnumerator()) {
                $key = "$($patch.Target.Split('/')[1])/$($entry.Key)"
                if ($patch.When -or $entry.Value -isnot [string] -or $entry.Key.Contains('{{') -or
                    $recipes.ContainsKey($key)) { [void]$ambiguous.Add($key); continue }
                $recipes[$key] = [string[]]@($label,$entry.Value)
            }
        }
    }
    foreach ($key in $ambiguous) { [void]$recipes.Remove($key) }

    $phase = 'reading the save and checking reconstructed stock, ranking and visibility'
    function Open-AuditInput {
        [IO.File]::Open($main.FullName, [IO.FileMode]::Open, [IO.FileAccess]::Read,
            [IO.FileShare]::ReadWrite -bor [IO.FileShare]::Delete)
    }
    $inputFile = Open-AuditInput
    try {
        $before = [Security.Cryptography.SHA256]::HashData($inputFile)
        $inputFile.Position = 0
        $report = $run.Invoke($null, [object[]]@($inputFile,$installed,$names,$growing,$recipes))
    } finally { $inputFile.Dispose() }
    $phase = 'verifying unchanged main save bytes (retry while the game is idle)'
    $inputFile = Open-AuditInput
    try { $after = [Security.Cryptography.SHA256]::HashData($inputFile) }
    finally { $inputFile.Dispose() }
    if (![Collections.StructuralComparisons]::StructuralEqualityComparer.Equals($before,$after)) { throw 'Changed.' }
    $report
    'Main save bytes unchanged across the read-only audit.'
} catch {
    # Suppress original exception messages, which can contain a path or XML content.
    throw "Save audit failed while $phase. No private error details displayed."
}
