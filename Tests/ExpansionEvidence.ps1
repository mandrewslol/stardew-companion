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
            $cp['HasSeenEvent|contains=67363139'] -cne 'false' -or $cp['HasFlag: anyPlayer|contains=LegendaryTrioSlayed'] -cne 'true') {
            throw "Review the $name spawn and item ID."
        }
        foreach ($season in 'Spring','Summer','Fall','Winter') {
            $spawn = $chest[0][$season+'ItemIndex'][0]
            if ($spawn.Category -cne 'Chest' -or $spawn.Contents[0].Category -cne 'Weapon' -or
                $spawn.Contents[0].Name -cne $name) { throw "Review $season reward $name" }
        }
    }
    $entry = $sve.Forage_Spawn_Settings.Areas | Where-Object UniqueAreaID -eq 'Galdoran Vendor Schedule Chest Spawn'
    if ($entry.MapName -ne 'Custom_CastleVillageOutpost' -or ($entry.IncludeCoordinates -join ',') -ne '35,25;35,25' -or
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
