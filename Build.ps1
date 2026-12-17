# PowerShell 7. All outputs and local SDK state stay in this workspace.
param(
    [string]$GamePath = 'C:\Program Files (x86)\Steam\steamapps\common\Stardew Valley',
    [switch]$Package
)
$ErrorActionPreference = 'Stop'
$env:DOTNET_CLI_HOME = Join-Path $PSScriptRoot '.tools'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
$env:DOTNET_NOLOGO = 'true'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = 'false'
$GamePath=(Resolve-Path -LiteralPath $GamePath).Path
$run=[guid]::NewGuid().ToString('N')
$work=Join-Path $PSScriptRoot "obj\verify-$run"
$output=Join-Path $work 'build'
& (Join-Path $PSScriptRoot 'Tests\FileBuild.ps1')
function Build-TestProgram([string]$Project) {
    $path = Join-Path $PSScriptRoot $Project
    dotnet build $path -c Release --nologo "-p:GamePath=$GamePath" -p:UseSharedCompilation=false
    if ($LASTEXITCODE) { throw "Failed to compile $Project" }
}
Build-TestProgram 'Tests\Checks.csproj'
dotnet (Join-Path $PSScriptRoot 'Tests\bin\Release\net10.0\Checks.dll')
if ($LASTEXITCODE) { throw 'Offline checks failed' }
Build-TestProgram 'Tests\Lifecycle\Lifecycle.csproj'
dotnet (Join-Path $PSScriptRoot 'Tests\Lifecycle\bin\Release\net10.0\Lifecycle.dll')
if ($LASTEXITCODE) { throw 'Session lifecycle checks failed' }
dotnet build (Join-Path $PSScriptRoot 'StardewCompanion.csproj') -c Release -t:Rebuild --nologo "-p:GamePath=$GamePath" -p:UseSharedCompilation=false -o $output
if ($LASTEXITCODE) { throw 'Mod build failed' }
Build-TestProgram 'Tests\Safety\Safety.csproj'
dotnet (Join-Path $PSScriptRoot 'Tests\Safety\bin\Release\net10.0\Safety.dll') $GamePath (Join-Path $output 'StardewCompanion.dll')
if ($LASTEXITCODE) { throw 'Deep read or write boundary checks failed' }
pwsh -NoProfile -File (Join-Path $PSScriptRoot 'Tests\PreferenceSafety.ps1') -GamePath $GamePath -Output $output
if ($LASTEXITCODE) { throw 'Preference isolation checks failed' }
pwsh -NoProfile -File (Join-Path $PSScriptRoot 'Tests\MapDoors.ps1') -GamePath $GamePath
if ($LASTEXITCODE) { throw 'Map door checks failed' }
pwsh -NoProfile -File (Join-Path $PSScriptRoot 'Tests\ExpansionEvidence.ps1') -GamePath $GamePath
if ($LASTEXITCODE) { throw 'Expansion evidence checks failed' }
pwsh -NoProfile -File (Join-Path $PSScriptRoot 'Tests\Verify.ps1') -GamePath $GamePath -Output $output
if ($LASTEXITCODE) { throw 'Assembly or installed-data checks failed' }
pwsh -NoProfile -File (Join-Path $PSScriptRoot 'Tests\ExpansionEvents.ps1') -GamePath $GamePath -Output $output
if ($LASTEXITCODE) { throw 'Expansion prerequisite checks failed' }
pwsh -NoProfile -File (Join-Path $PSScriptRoot 'Tests\StoryAudit.ps1') -GamePath $GamePath -Output $output
if ($LASTEXITCODE) { throw 'Story coverage checks failed' }
if (!$Package) { return }

$metadata=Get-Content -LiteralPath (Join-Path $output 'manifest.json') -Raw | ConvertFrom-Json
$stage=Join-Path $work 'StardewCompanion'
$dist=Join-Path $PSScriptRoot 'dist'
[void][IO.Directory]::CreateDirectory($stage)
[void][IO.Directory]::CreateDirectory($dist)
$files=@('manifest.json','StardewCompanion.dll')
foreach ($file in $files) { Copy-Item -LiteralPath (Join-Path $output $file) -Destination $stage }
$archive=Join-Path $work 'candidate.zip'
Compress-Archive -LiteralPath $stage -DestinationPath $archive
$zip=[IO.Compression.ZipFile]::OpenRead($archive)
try {
    $entries=@($zip.Entries | ForEach-Object { $_.FullName.Replace('\','/') })
    $expected=@($files | ForEach-Object { "StardewCompanion/$_" })
    if ($entries.Count -ne $expected.Count -or (Compare-Object $entries $expected -CaseSensitive)) { throw 'Unexpected archive paths' }
} finally { $zip.Dispose() }
$test=Join-Path $work 'unpacked'
Expand-Archive -LiteralPath $archive -DestinationPath $test
foreach ($file in $files) {
    $source=(Get-FileHash -LiteralPath (Join-Path $output $file)).Hash
    $extracted=(Get-FileHash -LiteralPath (Join-Path $test "StardewCompanion\$file")).Hash
    if ($source -ne $extracted) { throw "Mismatched file $file" }
}
$hash=(Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash
$path=Join-Path $dist "StardewCompanion-$($metadata.Version)-$($hash.Substring(0,8)).zip"
Copy-Item -LiteralPath $archive -Destination $path
Write-Output "$path SHA256 $hash"
