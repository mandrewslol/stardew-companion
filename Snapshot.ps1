# Keep a portable, source-only record beside a locally verified Vortex archive.
param([Parameter(Mandatory)][string]$PackageHash)
$ErrorActionPreference = 'Stop'
if ($PackageHash -notmatch '^[a-fA-F0-9]{64}$') { throw 'Expected SHA256' }
$version = (Get-Content -LiteralPath (Join-Path $PSScriptRoot 'manifest.json') -Raw | ConvertFrom-Json).Version
$name = "StardewCompanion-$version-$($PackageHash.Substring(0,8))"
$package = Join-Path $PSScriptRoot "dist\$name.zip"
if ((Get-FileHash -LiteralPath $package).Hash -ne $PackageHash) { throw 'Wrong candidate' }
$target = Join-Path $PSScriptRoot "dist\$name-source.zip"
$files = @('AGENTS.md','README.md','Build.ps1','Snapshot.ps1','ModEntry.cs','StardewCompanion.csproj','manifest.json','.gitignore')
foreach ($folder in @('Core','Providers','UI','Tests','Tests\Safety','Tests\Lifecycle','docs','docs\research')) {
    foreach ($item in Get-ChildItem -File -LiteralPath (Join-Path $PSScriptRoot $folder)) {
        if ($item.Extension -in @('.cs','.csproj','.md','.ps1') -or $item.Name -in @('ReviewedEffects.txt','Panel-preview.png','Route-preview.png')) {
            $files += Join-Path $folder $item.Name
        }
    }
}
$zip = [IO.Compression.ZipFile]::Open($target,'Create')
try {
    foreach ($file in $files) {
        $path = Join-Path $PSScriptRoot $file
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$path,$file.Replace('\','/'))
    }
} finally { $zip.Dispose() }
$zip = [IO.Compression.ZipFile]::OpenRead($target)
try {
    if ($zip.Entries.Count -ne $files.Count) { throw 'Source count mismatch' }
    foreach ($entry in $zip.Entries) {
        $stream = $entry.Open()
        try { $actual = (Get-FileHash -InputStream $stream).Hash } finally { $stream.Dispose() }
        if ((Get-FileHash -LiteralPath (Join-Path $PSScriptRoot $entry.FullName)).Hash -ne $actual) { throw 'Source changed' }
    }
} finally { $zip.Dispose() }
Write-Output "Verified $($files.Count) source files. $target SHA256 $((Get-FileHash -LiteralPath $target).Hash)"
