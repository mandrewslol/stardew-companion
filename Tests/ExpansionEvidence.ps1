# PowerShell 7. Verify the installed Content Patcher and FTM inputs without running either framework.
param([Parameter(Mandatory)][string] $GamePath)
$ErrorActionPreference = 'Stop'
$mods = Join-Path $GamePath 'Mods'
$verified = 0

function Read-ExpansionInput([string] $RelativePath) {
    $path = Join-Path $mods $RelativePath
    if (Test-Path -LiteralPath $path -PathType Leaf) {
        Get-Content -LiteralPath $path -Raw | ConvertFrom-Json -AsHashtable
    }
}

$rsv = Read-ExpansionInput 'Ridgeside Village/[CP] Ridgeside Village/Data/DynamicChanges/MapChanges.json'
if ($rsv) {
    $entry = $rsv.Changes | Where-Object LogName -eq 'RSV: Undreya initial message'
    $tile = $entry.MapTiles[0]
    if ($entry.Target -ne 'Maps/Custom_Ridgeside_RSVTheHike' -or $tile.Position.X -ne 57 -or $tile.Position.Y -ne 42 -or
        $tile.SetProperties.Action -notlike 'MessageOnce 75160181 *' -or $entry.When.Count -ne 4 -or
        $entry.When.Weather -ne 'Sun, Wind' -or $entry.When.Time -ne '{{Range: 2300, 2550}}' -or
        $entry.When['HasSeenEvent: hostPlayer |contains=75160181'] -ne $false -or
        $entry.When['HasSeenEvent: hostPlayer |contains=75160384'] -ne $true) {
        throw 'Review the RSV cliff window and its conditions.'
    }
    $verified++
}

$age = Read-ExpansionInput "[CP] Adventurer's Guild Expanded for 1.6/Data/secretnotes.json"
if ($age) {
    $entry = $age.Changes | Where-Object Target -eq 'Data/SecretNotes'
    if ($entry.When.Count -ne 1 -or $entry.When['HasSeenEvent: anyPlayer |contains=9280019'] -ne 'true' -or
        ($entry.Entries.Keys -join ',') -ne '928,929,930,931,932') {
        throw 'Review the AGE book page IDs and unlock.'
    }
    $verified++
}

$sve = Read-ExpansionInput 'Stardew Valley Expanded/[FTM] Stardew Valley Expanded/content.json'
if ($sve) {
    $areas=$sve.Monster_Spawn_Settings.Areas
    foreach ($target in @(
        @('Mega Purple Mushroom','Custom_ForbiddenMaze','iridium crab',6000,60),
        @('Gold Slime Egg','Custom_Highlands','iridium golem',10000,80),
        @('Magic Lamp','Custom_CrimsonBadlands','iridium golem',12000,100))) {
        $source=@($areas | Where-Object { $_.MonsterTypes.Settings.Loot -ccontains $target[0] })
        if ($source.Length -ne 1) { throw "Review the monster source for $($target[0])." }
        $spawn=$source[0]
        if ($spawn.MapName -cne $target[1] -or $spawn.MonsterTypes.Count -ne 1 -or
            $spawn.MonsterTypes[0].MonsterName -cne $target[2] -or $spawn.MonsterTypes[0].Settings.HP -ne $target[3] -or
            $spawn.MonsterTypes[0].Settings.Damage -ne $target[4] -or
            $spawn.MinimumSpawnsPerDay -ne 1 -or $spawn.MaximumSpawnsPerDay -ne 1 -or
            $spawn.SpawnTiming.StartTime -ne 600 -or $spawn.SpawnTiming.EndTime -ne 600 -or
            $spawn.ExtraConditions.Seasons.Count -ne 0 -or $spawn.ExtraConditions.CPConditions.Count -ne 1 -or
            $spawn.ExtraConditions.CPConditions['HasSeenEvent:AnyPlayer|contains=1337930'] -cne 'true') {
            throw "Review the Legendary Trio schedule for $($target[0])."
        }
    }
    foreach ($season in 'Spring','Summer','Fall','Winter') {
        $seeds=@($areas | Where-Object UniqueAreaID -ceq "Highlands Slime Berry and Monster Fruit seeds [$season]")
        $dust=if ($season -eq 'Winter') { 'Fungus Seed - winter' } else { 'Highlands Ruins Seed Spawns' }
        $ruins=@($areas | Where-Object UniqueAreaID -ceq $dust)
        if ($seeds.Count -ne 1 -or $ruins.Count -ne 1 -or $seeds[0].MapName -cne 'Custom_Highlands' -or
            $ruins[0].MapName -cne 'Custom_Highlands' -or $seeds[0].ExtraConditions.Seasons -cnotcontains $season -or
            $ruins[0].ExtraConditions.Seasons -cnotcontains $season -or
            $seeds[0].MonsterTypes[0].MonsterName -cne 'green slime' -or
            $seeds[0].MonsterTypes[0].Settings.HP -ne 350 -or $seeds[0].MonsterTypes[0].Settings.Damage -ne 30 -or
            $seeds[0].MonsterTypes[0].Settings.Loot -cnotcontains 'Slime Seed' -or
            $seeds[0].MonsterTypes[1].MonsterName -cne 'Wilderness Golem' -or
            $seeds[0].MonsterTypes[1].Settings.HP -ne 525 -or $seeds[0].MonsterTypes[1].Settings.Damage -ne 45 -or
            $seeds[0].MonsterTypes[1].Settings.Loot -cnotcontains 'Stalk Seed' -or
            $ruins[0].MonsterTypes[0].MonsterName -cne 'Dust Spirit' -or
            ($ruins[0].IncludeCoordinates -join ',') -cne '148,85;101,44' -or
            $ruins[0].MonsterTypes[0].Settings.HP -ne 250 -or $ruins[0].MonsterTypes[0].Settings.Damage -ne 40 -or
            $ruins[0].MonsterTypes[0].Settings.Loot -cnotcontains 'Fungus Seed') {
            throw "Review Highlands seed enemies for $season."
        }
    }
    $ordinary=@($areas | Where-Object UniqueAreaID -ceq 'Highlands Cavern Monster Seeds')
    # Distinct spawn groups share the traits visible to the guide. Verify
    # both halves of each collision before relying on area-only directions.
    $ambush=@($areas | Where-Object UniqueAreaID -ceq 'Forest Ambush [SPRING]')
    $shadow=@($areas | Where-Object UniqueAreaID -ceq 'Highlands Cavern Shadow Monster Spawns')
    if ($ambush.Count -ne 1 -or $shadow.Count -ne 1 -or $ambush[0].MapName -cne 'Custom_Highlands' -or
        $shadow[0].MapName -cne 'Custom_HighlandsCavern') { throw 'Check Highlands lookalike areas.' }
    foreach ($source in @($ambush[0].MonsterTypes)+@($shadow[0].MonsterTypes)) {
        $name=$source.MonsterName
        $other=if ($name -clike 'Shadow *') { $ordinary[0] } else { $seeds[0] }
        $seeded=@($other.MonsterTypes | Where-Object MonsterName -ceq $name)
        if ($seeded.Count -ne 1 -or $seeded[0].Settings.HP -ne $source.Settings.HP -or
            $seeded[0].Settings.Damage -ne $source.Settings.Damage -or
            ($source.Settings.Loot -join ',') -match 'Seed') {
            throw "Check ambiguous Highlands loot for $name."
        }
    }
    $betrayal=@($areas | Where-Object UniqueAreaID -ceq 'Highlands Cavern Monster Seeds - betrayed')
    $roots=@($sve.Forage_Spawn_Settings.Areas | Where-Object UniqueAreaID -ceq 'Highland Caverns Void Root spawns')
    if ($ordinary.Count -ne 1 -or $betrayal.Count -ne 1 -or $roots.Count -ne 1 -or !$sve.ForageSpawnEnabled -or
        $roots[0].IncludeCoordinates.Count -ne 1 -or $roots[0].IncludeCoordinates[0] -cne '132,124;37,32' -or
        $roots[0].MinimumSpawnsPerDay -ne 5 -or $roots[0].MaximumSpawnsPerDay -ne 11 -or
        $roots[0].ExtraConditions.CPConditions.Count -ne 1 -or $roots[0].ExtraConditions.Seasons.Count -ne 0 -or
        $roots[0].MapName -cne 'Custom_HighlandsCavern' -or $roots[0].ExtraConditions.CPConditions.HasSeenEvent -cne '1090508' -or
        $ordinary[0].ExtraConditions.CPConditions['HasSeenEvent |contains=1090508'] -cne 'false' -or
        $betrayal[0].ExtraConditions.CPConditions['HasSeenEvent |contains=1090508'] -cne 'true' -or
        $betrayal[0].ExtraConditions.CPConditions['HasFlag |contains=SVE_BetrayalShrineActivated'] -cne 'true') {
        throw 'Review the alternate cavern sources.'
    }
    foreach ($season in 'Spring','Summer','Fall','Winter') {
        if (($roots[0][$season+'ItemIndex'] -join ',') -cne 'Void Root') { throw "Review $season cavern crop." }
    }
    foreach ($area in $ordinary+$betrayal) {
        if ($area.MapName -cne 'Custom_HighlandsCavern' -or $area.MonsterTypes.Count -ne 3) { throw 'Cavern source changed.' }
        $extra=if ($area.UniqueAreaID -clike '*betrayed') { 20 } else { 0 }
        $damage=@{'Shadow Brute'=60; 'Shadow Sniper'=45; 'Shadow Shaman'=50}
        foreach ($enemy in $area.MonsterTypes) {
            $hp=if ($enemy.MonsterName -ceq 'Shadow Brute') { 400 } else { 300 }
            if ($damage.Keys -cnotcontains $enemy.MonsterName -or $enemy.Settings.Loot -cnotcontains 'Void Seed' -or
                $enemy.Settings.HP -ne $hp -or $enemy.Settings.Damage -ne ($damage[$enemy.MonsterName]+$extra)) {
                throw 'Check shadow monster seed drops.'
            }
            $damage.Remove($enemy.MonsterName)
        }
    }
    $boss = @($sve.Monster_Spawn_Settings.Areas | Where-Object UniqueAreaID -ceq 'Highlands Boss')
    $repeat = @($sve.Monster_Spawn_Settings.Areas | Where-Object UniqueAreaID -ceq 'Custom_Highlands monster area 1')
    if (!$sve.MonsterSpawnEnabled -or $boss.Length -ne 1 -or $repeat.Length -ne 1 -or
        $boss[0].ExtraConditions.CPConditions['HasSeenEvent: AnyPlayer|contains=55134259'] -cne 'false' -or
        $repeat[0].ExtraConditions.CPConditions['HasSeenEvent: AnyPlayer|contains=55134259'] -cne 'true' -or
        $boss[0].MonsterTypes[0].Settings.Loot -cnotcontains 'Golden Key' -or
        $repeat[0].MonsterTypes[0].Settings.Loot -ccontains 'Golden Key') { throw 'Review the Golden Key team rules.' }
    foreach ($stage in $boss + $repeat) {
        $actor = $stage.MonsterTypes[0]
        if ($stage.MapName -cne 'Custom_Highlands' -or $stage.MonsterTypes.Count -ne 1 -or
            $actor.MonsterName -cne 'Pepper Rex' -or $actor.Settings.HP -ne 13000 -or
            $actor.Settings.Sprite -cne 'Characters/Monsters/BullyRex' -or
            ($stage.IncludeCoordinates -join ',') -cne '49,13;46,11' -or $stage.MaximumSpawnsPerDay -ne 1 -or
            $stage.SpawnTiming.StartTime -ne 600 -or $stage.SpawnTiming.EndTime -ne 600) {
            throw 'Review Highlands enemy identity and spawn area.'
        }
    }
    $weapons = Read-ExpansionInput 'Stardew Valley Expanded/[CP] Stardew Valley Expanded/code/Items/Weapons.json'
    foreach ($name in 'Monster Splitter','Heavy Shield') {
        $key = 'FlashShifter.StardewValleyExpandedCP_' + $name.Replace(' ','_')
        $data = @($weapons.Changes | Where-Object { $_.Target -eq 'Data/Weapons' -and $_.Entries -and $_.Entries[$key].Name -ceq $name })
        $chest = @($sve.Forage_Spawn_Settings.Areas | Where-Object UniqueAreaID -ceq "$name Chest")
        $coord = if ($name -eq 'Monster Splitter') { '29,37;29,37' } else { '27,37;27,37' }
        $cp = $chest[0].ExtraConditions.CPConditions
        if ($data.Length -ne 1 -or $chest.Length -ne 1 -or $chest[0].MapName -cne 'Custom_CastleVillageOutpost' -or
            ($chest[0].IncludeCoordinates -join ',') -cne $coord -or $chest[0].ExtraConditions.LimitedNumberOfSpawns -ne 1 -or
            $cp.Count -ne 2 -or $cp['HasSeenEvent|contains=67363139'] -cne 'false' -or
            $cp['HasFlag: anyPlayer|contains=LegendaryTrioSlayed'] -cne 'true') {
            throw "Review the $name spawn and item ID."
        }
        foreach ($season in 'Spring','Summer','Fall','Winter') {
            $spawn = $chest[0][$season+'ItemIndex'][0]
            if ($spawn.Category -cne 'Chest' -or $spawn.Contents[0].Category -cne 'Weapon' -or
                $spawn.Contents[0].Name -cne $name) { throw "Review $season reward $name" }
        }
    }
    $schedules = @($sve.Forage_Spawn_Settings.Areas | Where-Object UniqueAreaID -eq 'Galdoran Vendor Schedule Chest Spawn')
    if ($schedules.Count -ne 1) { throw 'Review the number of vendor schedule chest definitions.' }
    $entry = $schedules[0]
    if ($entry.MapName -ne 'Custom_CastleVillageOutpost' -or ($entry.IncludeCoordinates -join ',') -ne '35,25;35,25' -or
        $entry.ExtraConditions.CPConditions.Count -ne 1 -or
        $entry.ExtraConditions.CPConditions['HasSeenEvent |contains=9514263'] -cne 'false' -or
        $entry.ExtraConditions.LimitedNumberOfSpawns -ne 1) {
        throw 'Review the SVE vendor schedule spawn.'
    }
    foreach ($season in 'Spring','Summer','Fall','Winter') {
        $item = $entry[$season + 'ItemIndex'][0]
        if ($item.Category -ne 'Chest' -or
            $item.Contents[0].Name -ne 'FlashShifter.StardewValleyExpandedCP_Castle_Village_Outpost_Vendor_Schedule') {
            throw 'Review the SVE outpost chest contents.'
        }
    }
    $verified++
}
Write-Output "Expansion secret data verified for $verified of 3 pack inputs. Missing inputs are skipped."
