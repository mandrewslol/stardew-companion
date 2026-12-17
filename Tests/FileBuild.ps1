# A regression check for common ways a test helper can start running source
# or assembly bytes. Manual review of all new commands is still required.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$patterns = @(
    '\b(?:Invoke-Expression|iex|EncodedCommand)\b',
    '\[scriptblock\]\s*::\s*Create',
    '\bAdd-Type\b',
    'Assembly\s*\]\s*::\s*Load\s*\(',
    '\bAssembly\s*\.\s*Load\s*\(',
    '\b(?:LoadFromStream|CompileAssemblyFromSource|CSharpCompilation|DynamicMethod)\b',
    '\b(?:powershell|pwsh)(?:\.exe)?\s+[^\r\n]*-(?:Command|EncodedCommand|c|ec)\b'
)
$count = 0
$pending = [Collections.Generic.Queue[string]]::new()
$pending.Enqueue($root)
while ($pending.Count -gt 0) {
    foreach ($file in Get-ChildItem -LiteralPath $pending.Dequeue()) {
        if ($file.Attributes -band [IO.FileAttributes]::ReparsePoint) { continue }
        if ($file.PSIsContainer) {
            if ($file.Name -notin '.tools', '.git', 'obj', 'bin', 'dist') { $pending.Enqueue($file.FullName) }
            continue
        }
        if ($file.Extension -notin '.ps1', '.psm1', '.cs', '.csproj', '.props', '.targets', '.cmd', '.bat', '.sh', '.js', '.py' -or
            $file.FullName -eq $PSCommandPath) { continue }
        $hit = Select-String -LiteralPath $file.FullName -Pattern $patterns -List
        if ($hit) { throw "Review file-based execution rule at $($file.Name) line $($hit.LineNumber)" }
        $count++
    }
}
Write-Output "File-based build preflight checked $count source and helper files."
