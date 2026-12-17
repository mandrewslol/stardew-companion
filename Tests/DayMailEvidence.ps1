# TriggerActions are data. Collect the IDs, evidence and output type without
# evaluating any game queries, invoking an action or storing script text.
function New-DayEvidence($cm,$dll) {
    $letters=$dll.GetType('StardewCompanion.DayLetter').GetField('ByMail','Static,NonPublic').GetValue($null)
    $table=@{Letters=$letters;Ids=(New-StringSet);Covered=(New-StringSet);Rows=[Collections.Generic.List[string]]::new()
        Mail=$cm.Load[Collections.Generic.Dictionary[string,string]]('Data/Mail')}
    foreach ($record in $cm.Load[Collections.Generic.List[StardewValley.GameData.TriggerActionData]]('Data/TriggerActions')) {
        $actions=if ($record.Action) { $record.Action } else { $record.Actions -join '+' }
        Add-DayEvidence $table 'Base' $record.Id $record.Trigger $record.Condition $actions '' $record.HostOnly $record.SkipPermanentlyCondition $record.MarkActionApplied
    }
    return $table
}
function Read-DayPatch($table,$pack,$patch) {
    $when=if ($null -ne $patch['When']) { $patch['When'].ToString([Newtonsoft.Json.Formatting]::None) } else {''}
    foreach ($pair in $patch['Entries'].Properties()) {
        $obj=$pair.Value
        $actions=if ($null -ne $obj['Action']) { [string]$obj['Action'] } else { $(foreach ($part in $obj['Actions']) { [string]$part }) -join '+' }
        Add-DayEvidence $table $pack ([string]$obj['Id']) ([string]$obj['Trigger']) ([string]$obj['Condition']) $actions $when ([string]$obj['HostOnly']) ([string]$obj['SkipPermanentlyCondition']) ([string]$obj['MarkActionApplied'])
    }
}
function Add-DayEvidence($table,$pack,$id,$clock,$condition,$actions,$when,$hostOnly,$skip,$mark) {
    Assert-Story ($id -and $table.Ids.Add("$pack/$id")) "unique trigger $id"
    $kind=''
    $mail=''
    if ($actions -cmatch '^AddMail Current ([A-Za-z0-9_.]+)(?: Now| tomorrow)?(?:\+MarkEventSeen Current (\d+))?$') {
        $mail=$Matches[1]
        $marker=[string]$Matches[2]
        $kind='Mail'
        Assert-Story ($table.Letters.ContainsKey($mail) -and $table.Letters[$mail].Marker -ceq $marker) "tracked notice $id $mail $marker"
        if ($table.Letters[$mail].Notice) { $kind='Reference' }
    } elseif ($pack -ceq 'RSV' -and $actions -cmatch '^Mark(Cooking|Crafting)RecipeKnown ' -and
        $condition -cmatch '^PLAYER_HAS_MAIL Current (OlgaSOLetter|AguarSOLetter) Received, ') {
        $mail=$Matches[1]
        $kind='Recipe'
    } elseif ($pack -ceq 'SVE') {
        if ($actions -cmatch '^MarkEventSeen Current (418172|1000035)$') { $kind='Silent marker' }
        elseif ($actions -cmatch '^{{(Challenging|LowMemory)\w+Token}} Current SVE_\w+ received$') { $kind='Configuration' }
        elseif ($actions -ceq 'RemoveMail Current SVE.LanceRice') { $kind='Cleanup' }
        elseif ($id -ceq 'SVE_Scarlettmarried' -and $actions -cmatch 'MarriageT received\+.*MarriageH received$') { $kind='Marriage flags' }
    }
    Assert-Story ([bool]$kind) "unknown trigger action $id"
    if ($mail) {
        Assert-Story ($table.Covered.Add($mail) -and $table.Letters[$mail].Pack -ceq $pack) "unique letter owner $pack $mail"
    }
    $inputText="$condition|$actions|$when|$hostOnly|$skip|$mark"
    $hash=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($inputText)))
    $table.Rows.Add((@($pack,$id,$clock,$kind,$mail,$hash) -join [char]9))
}
function Assert-DayEvidence($table,$known,$scriptIndex,$outputPath) {
    foreach ($letter in $table.Letters.Values) {
        if ($letter.Pack -cne 'Base' -and !$known.ContainsKey($letter.Pack)) { continue }
        $key=$letter.Mail
        Assert-Story ($table.Covered.Contains($key)) "missing day evidence $key"
        $defined=$table.Mail.ContainsKey($key) -or $scriptIndex.Mail.Contains($letter.Pack+'/'+$key)
        if (!$defined) {
            Assert-Story ($key -ceq 'WedReception' -and $scriptIndex.Mail.Contains('RSV/WedReceptionMail')) "missing letter definition $key"
            Write-Output 'RSV reception trigger and letter have different keys. Routing requires a matching live definition.'
        }
    }
    $rows=$table.Rows.ToArray()
    [Array]::Sort($rows,[StringComparer]::Ordinal)
    $body=($rows -join [char]10)+[char]10
    $sha=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($body)))
    if ($known.Count -eq 3) {
        Assert-Story ($rows.Count -eq 65 -and $table.Covered.Count -eq 56 -and
            $sha -ceq '65E1D68D3176631C55F7FAC4B5F0256FC6607FD957049092479F1EFF26CB3A27') 'review changed day triggers'
    }
    [IO.File]::WriteAllText((Join-Path $outputPath 'trigger-actions.tsv'),$body,[Text.UTF8Encoding]::new($false))
    Write-Output "Trigger evidence $($rows.Count) actions, $($table.Covered.Count) letter keys, SHA256 $sha"
}
