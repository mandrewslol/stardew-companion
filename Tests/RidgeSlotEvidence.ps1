# RSV 2.5.17. These Farm entrances can consume space before another
# destination. A dialogue item is a possible pickup, not proof of receipt.
function Assert-RidgeSlotRewards([string]$root) {
    $pack = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root 'content.json'))) 'Ridge slot includes'
    $file = 'Data/Events/Events.json'
    $included = 0
    foreach ($patch in $pack['Changes']) {
        if ([string]$patch['Action'] -ine 'Include') { continue }
        foreach ($path in ([string]$patch['FromFile']).Split(',')) {
            if ($path.Trim() -ine $file) { continue }
            Assert-Story ($null -eq $patch['When'] -and $null -eq $patch['Enabled']) 'Ridge Farm event include'
            $included++
        }
    }
    Assert-Story ($included -eq 1) 'one Ridge Farm event include'

    $events = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) 'Ridge Farm events'
    $text = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root 'i18n/default.json'))) 'Ridge Farm dialogue'
    # Aguar's fork changes the choice but both paths use the same item line.
    # Lorenzo embeds three distinct objects in the command itself.
    $aguar = 'speak Aguar "{{i18n:event-75160064.15}}",end dialogue Aguar "{{i18n:event-75160064.18}}"'
    $irene = 'skippable,speak Irene "{{i18n:event-75160446.02}}",end'
    $expected = @{
        '75160064/H/f Aguar 2000/t 600 1000/e 75160063/w sunny/c 1' = 'broadcastEvent,fork 751600642 AguarFruit,' + $aguar
        'AguarFruit' = $aguar
        '75160333/w sunny/H/c 3/f Lorenzo 250' = 'broadcastEvent,skippable,speak Lorenzo "{{i18n:event-75160333.03.1}} [(O)466]#$b#{{i18n:event-75160333.03.2}} [(O)224]$h#$b#{{i18n:event-75160333.03.3}} [Rafseazz.RSVCP_Old_Lucky_Foxtail_Charm]",end'
        '75160446/D Irene/u 15/z summer/z fall/z winter' = $irene
        '75160446/D Irene/u 2/z spring/z summer/z winter' = $irene
        '75160455/e 75160453/D Bryle/f Bryle 2500/t 600 1200/c 3' = 'skippable,speak Bryle "{{i18n:event-75160455.02}}",end dialogue Bryle "{{i18n:event-75160455.07}}"'
    }
    $effects = '^(broadcastEvent|skippable|fork|question|quickQuestion|switchEvent|end|addItem)\b|\[|event-(75160064\.15|75160446\.02|75160455\.02)\}'
    $found = New-StringSet
    foreach ($patch in $events['Changes']) {
        $entries = $patch['Entries']
        if ($null -eq $entries) { continue }
        foreach ($row in $entries.Properties()) {
            $id = $row.Name.Split('/')[0]
            if ($id -notin '75160064','AguarFruit','75160333','75160446','75160455') { continue }
            $map = if ($id -ceq 'AguarFruit') { 'Temp' } else { 'Farm' }
            Assert-Story ($expected.Keys -ccontains $row.Name -and $found.Add($row.Name) -and
                [string]$patch['Action'] -ieq 'EditData' -and [string]$patch['Target'] -ieq "Data/Events/$map" -and
                $null -eq $patch['Enabled']) "Ridge Farm slot key $id"
            $when = $patch['When']
            if ($id -ceq '75160446') {
                Assert-Story ([string]$patch['Update'] -ceq 'OnLocationChange' -and $null -ne $when -and
                    @($when.Properties()).Count -eq 2 -and [string]$when['Relationship:Irene |contains=Dating, Engaged'] -eq 'true' -and
                    [string]$when['Relationship:Irene |contains=Married'] -eq 'false') 'Ridge Farm Irene relationship gate'
            } else { Assert-Story ($null -eq $when) "Ridge Farm slot patch $id" }
            $commands = ([string]$row.Value).Split('/')
            Assert-Story ((($commands -imatch $effects) -join ',') -ceq $expected[$row.Name]) "Ridge Farm reward placement $id"
        }
    }
    Assert-Story ($found.Count -eq $expected.Count) 'Ridge Farm visits and alternative branch'

    # Irene has one choice token. Bryle has three groups of three.
    $items = @{
        'event-75160064.15' = '[499]'
        'event-75160446.02' = '[204 241 201 733 904 907]'
        'event-75160455.02' = '[241][241][241][349][349][349][253][253][253]'
    }
    foreach ($key in $items.Keys) {
        $tokens = [regex]::Matches([string]$text[$key], '\[[^\]]+\]')
        Assert-Story (($tokens -join '') -ceq $items[$key]) "Ridge Farm dialogue items $key"
    }
}
