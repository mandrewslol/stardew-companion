# Called by StoryAudit.ps1 before expansion patches are read. The two Basic
# quests store their targets in English prose. Keep that text out of traces,
# test fixtures and the local ID report.
function Assert-MineEvidence($baseQuests, $baseOrders) {
    $milestones = @{ '20'='25'; '30'='100' }
    foreach ($id in $milestones.Keys) {
        Assert-Story ($baseQuests.ContainsKey($id)) "missing mine quest $id"
        $fields = $baseQuests[$id].Split('/')
        Assert-Story ($fields.Length -ge 4 -and $fields[0] -ceq 'Basic') "mine quest type $id"
        $description = $fields[2..3] -join ' '
        $levels = [regex]::Matches($description, '(?i)\b(?:level|floor)\s+([0-9]+)\b')
        Assert-Story ($description -match '\bSkull\s+Cavern\b' -and $levels.Count -gt 0) "mine quest objective $id"
        foreach ($level in $levels) {
            Assert-Story ($level.Groups[1].Value -ceq $milestones[$id]) "mine quest target $id"
        }
    }

    # Order type, duration, special rule, Skull Cavern flag, target depth.
    $expected = @{
        DesertFestivalMarlon2 = @('DesertFestivalMarlon','OneDay','',         $true, '30')
        QiChallenge5          = @('Qi',                  'Week',  'SC_NO_FOOD',$true, '100')
        QiChallenge9          = @('Qi',                  'Week',  'MINE_HARD', $false,'120')
        QiChallenge10         = @('Qi',                  'Week',  'SC_HARD',   $true, '100')
    }
    $observed = New-StringSet
    foreach ($pair in $baseOrders.GetEnumerator()) {
        $order = $pair.Value
        foreach ($objective in $order.Objectives) {
            if ($objective.Type -cne 'ReachMineFloor') { continue }
            $id = $pair.Key
            Assert-Story ($expected.ContainsKey($id) -and $observed.Add($id) -and
                $order.Objectives.Count -eq 1) "mine order objective set $id"
            $board,$duration,$rule,$skull,$depth = $expected[$id]
            Assert-Story ($order.OrderType -ceq $board -and [string]$order.Duration -ceq $duration -and
                [string]$order.SpecialRule -ceq $rule -and [string]$order.RequiredTags -ceq '') "mine order terms $id"
            Assert-Story ([string]$objective.RequiredCount -ceq $depth -and
                [string]$objective.FailOnCompletion -in '','false') "mine order counter $id"
            $data = $objective.Data
            if ($skull) {
                Assert-Story ($data.Count -eq 1 -and $data.Keys -ccontains 'SkullCave' -and
                    [string]$data['SkullCave'] -eq 'true') "desert mine order $id"
            } else {
                Assert-Story ($null -ne $data -and $data.Count -eq 0) "mountain mine order $id"
            }
        }
    }
    Assert-Story ($observed.SetEquals([string[]]$expected.Keys)) 'base mine order IDs'
}
