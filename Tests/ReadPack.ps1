# Both installed-content audits run under PowerShell 7. Read data only.
function Read-CompanionPackJson([string]$Text, [string]$Name) {
    # JToken.Parse without explicit settings can return a leading comment
    # instead of the root object, losing all of SVE's asNPCs patches.
    $settings = [Newtonsoft.Json.Linq.JsonLoadSettings]::new()
    $settings.CommentHandling = [Newtonsoft.Json.Linq.CommentHandling]::Ignore
    # Mixed CP documents can repeat unrelated schedule keys. Preserve the
    # normal last-value behavior. StoryAudit checks distinct story IDs.
    $settings.DuplicatePropertyNameHandling = [Newtonsoft.Json.Linq.DuplicatePropertyNameHandling]::Replace
    $reader = [Newtonsoft.Json.JsonTextReader]::new([IO.StringReader]::new($Text))
    try {
        # SVE's templates.json contains only a block comment with examples.
        $hasData = $false
        while ($reader.Read()) {
            if ($reader.TokenType -ne [Newtonsoft.Json.JsonToken]::Comment) { $hasData = $true; break }
        }
        if (!$hasData) { return $null }
        $doc = [Newtonsoft.Json.Linq.JToken]::ReadFrom($reader, $settings)
        if ($doc -isnot [Newtonsoft.Json.Linq.JObject] -and $doc -isnot [Newtonsoft.Json.Linq.JArray]) {
            throw "Unexpected JSON root in $Name"
        }
        while ($reader.Read()) {
            if ($reader.TokenType -ne [Newtonsoft.Json.JsonToken]::Comment) { throw "Trailing data in $Name" }
        }
        return ,$doc
    } finally { $reader.Close() }
}
