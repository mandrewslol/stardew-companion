# StoryAudit supplies the read-only CP parser, Cecil metadata and assertions.
function Assert-GuideEvidence([string]$pack, $assembly, [string]$root) {
    function Read-GuideData([string]$name) {
        $doc = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $name))) $name
        return ,$doc
    }
    if ($pack -ceq 'SVE') {
        $mail = Read-GuideData 'code/Other/Mail.json'
        $lang = Read-GuideData 'i18n/default.json'
        $cooking = Read-GuideData 'code/Items/CookingRecipes.json'
        $found = 0
        foreach ($change in $mail['Changes']) {
            if ([string]$change['Target'] -cne 'Data/TriggerActions') { continue }
            $trigger = $change['Entries']['{{ModID}}_SusanGinger']
            if ($null -eq $trigger) { continue }
            $found++
            Assert-Story ([string]$trigger['Trigger'] -ceq 'DayEnding' -and
                [string]$trigger['Condition'] -ceq 'PLAYER_HEARTS Current Susan 3, SEASON Winter' -and
                [string]$trigger['Actions'][0] -ceq 'AddMail Current SusanCooking tomorrow') 'Susan winter trigger'
        }
        Assert-Story ($found -eq 1 -and
            [string]$mail['Changes'][0]['Entries']['SusanCooking'] -ceq '{{i18n:Mail.SusanCooking}}' -and
            ([string]$lang['Mail.SusanCooking']).Contains('%item cookingRecipe Gingerbread Man %%') -and
            ([string]$cooking['Changes'][0]['Entries']['Gingerbread Man']).Split('/')[2] -ceq
                'FlashShifter.StardewValleyExpandedCP_Gingerbread_Man') 'Susan recipe letter and output'
        $fish = Read-GuideData 'code/Other/Fish.json'
        $locations = Read-GuideData 'code/Locations/LocationsData.json'
        $id = 'FlashShifter.StardewValleyExpandedCP_Dulse_Seaweed'
        $found = 0
        foreach ($change in $locations['Changes']) {
            if ([string]$change['Target'] -cne 'Data/Locations' -or $null -eq $change['TargetField'] -or
                [string]$change['TargetField'][0] -cne 'Beach' -or [string]$change['TargetField'][1] -cne 'Fish' -or
                $null -eq $change['Entries'] -or $null -eq $change['Entries'][$id]) { continue }
            $found++
            $spawn = $change['Entries'][$id]
            Assert-Story ([string]$spawn['ItemId'] -ceq "(O)$id" -and
                [string]$spawn['CanUseTrainingRod'] -eq 'false') 'Dulse Seaweed rejects the training rod'
        }
        Assert-Story ($found -eq 1 -and ([string]$fish['Changes'][0]['Entries'][$id]).Split('/')[1] -ceq 'null') 'Dulse Seaweed difficulty'
        return
    }
    if ($pack -cne 'RSV') { return }
    $shops = Read-GuideData 'Data/Shops.json'
    $orders = Read-GuideData 'Data/SpecialOrders/SpecialOrders.json'
    $village = 'Maps/Custom_Ridgeside_RidgesideVillage'
    $tiles = @{}
    $listings = $null
    foreach ($change in $shops['Changes']) {
        if ([string]$change['Target'] -ceq 'Data/Shops') { $listings = $change['Entries'] }
        if ([string]$change['Target'] -cne $village) { continue }
        foreach ($tile in $change['MapTiles']) {
            if ([int]$tile['Position']['Y'] -eq 39 -and [string]$tile['Layer'] -ceq 'Buildings') {
                $tiles[[int]$tile['Position']['X']] = [string]$tile['SetProperties']['Action']
            }
        }
    }
    foreach ($x in 90,91,98,99) {
        $shop = if ($x -lt 95) { 'RSVPikaRecipes' } else { 'RSVPikaShop' }
        Assert-Story ($tiles[$x] -clike "OpenShop $shop *") "Pika counter at $x,39"
    }
    $dishes = @{ Spring='Springtime_Primetime'; Summer='Summer_Mountain_Blessing'; Fall='Autumnal_Serenity'; Winter='Winter_Night_Feast' }
    foreach ($suffix in $dishes.Keys) {
        $season = $suffix.ToLowerInvariant()
        $flag = "RSV.Pika$suffix"
        $id = '(O)Rafseazz.RSVCP_' + $dishes[$suffix]
        $key = "RSV.SpecialOrder.ExoticIngredients-$season"
        $found = 0
        foreach ($change in $orders['Changes']) {
            if ([string]$change['Target'] -cne 'Data/SpecialOrders') { continue }
            $order = $change['Entries'][$key]
            if ($null -eq $order) { continue }
            Assert-Story ([string]$order['Requester'] -ceq 'Pika' -and [string]$order['OrderType'] -ceq 'RSVTownSO' -and
                [string]$order['RequiredTags'] -ceq "season_$season, !dropbox_RSVPikaHouse") "Pika $season order"
            foreach ($reward in $order['Rewards']) {
                if ([string]$reward['Type'] -ceq 'Mail' -and [string]$reward['Data']['MailReceived'] -ceq $flag -and
                    [string]$reward['Data']['NoLetter'] -ceq 'true') { $found++ }
            }
        }
        Assert-Story ($found -eq 1) "Pika $season unlock"
        foreach ($shop in 'RSVPikaShop','RSVPikaRecipes') {
            $gate = "PLAYER_HAS_MAIL Current $flag"
            if ($shop -ceq 'RSVPikaShop') { $gate = "SEASON $season, $gate" }
            $found = 0
            foreach ($entry in $listings[$shop]['Items']) {
                if ([string]$entry['ItemId'] -cne $id) { continue }
                Assert-Story ([string]$entry['Condition'] -ceq $gate -and
                    ([string]$entry['IsRecipe'] -eq 'true') -eq ($shop -ceq 'RSVPikaRecipes')) "$shop $season listing"
                $found++
            }
            Assert-Story ($found -eq 1) "unique $shop $season listing"
        }
    }
    $controller = $assembly.MainModule.GetType('RidgesideVillage.Questing.QuestController')
    $factory = $assembly.MainModule.GetType('RidgesideVillage.Questing.QuestFactory')
    Assert-MethodEvidence $controller 'OnDayStarted' @('ldstr 75160187',
        'call RidgesideVillage.Questing.QuestFactory::GetDailyQuest',
        'call RidgesideVillage.Questing.QuestFactory::GetDailyNinjaQuest')
    Assert-MethodEvidence $factory 'GetDailyNinjaQuest' @('ldsfld RidgesideVillage.Questing.QuestController::FinishedQuests')
    Assert-MethodEvidence $factory 'GetDailyQuest' @('call RidgesideVillage.Questing.QuestFactory::GetFishingQuest',
        'call RidgesideVillage.Questing.QuestFactory::GetRandomHandCraftedQuest')
    Assert-MethodEvidence $factory 'GetFishingQuest' @('ldstr 80000000','ldstr Carmen','ldstr (O)132',
        'ldstr Rafseazz.RSVCP_Cutthroat_Trout','ldstr Rafseazz.RSVCP_Ridgeside_Bass',
        'ldstr Rafseazz.RSVCP_Ridge_Bluegill','ldstr Rafseazz.RSVCP_Caped_Tree_Frog',
        'ldstr Rafseazz.RSVCP_Pebble_Back_Crab','ldstr Rafseazz.RSVCP_Harvester_Trout',
        'ldstr Rafseazz.RSVCP_Mountain_Redbelly_Dace','ldstr Rafseazz.RSVCP_Mountain_Whitefish',
        'ldstr Rafseazz.RSVCP_Skulpin_Fish')
    [xml]$town = [IO.File]::ReadAllText((Join-Path $root 'Assets/Maps/OutdoorMaps/Custom_Ridgeside_RidgesideVillage.tmx'))
    $action = $town.SelectSingleNode('/map/objectgroup/object[@x="1744" and @y="640"]/properties/property[@name="Action" and @value="RSVQuestBoard VillageQuestBoard"]')
    Assert-Story ($null -ne $action) 'village request board at tile 109,40'
    $edits = Read-GuideData 'Data/DynamicChanges/MapChanges.json'
    $found = 0
    foreach ($edit in $edits['Changes']) {
        if ([string]$edit['Target'] -cne 'Maps/Custom_Ridgeside_RSVNinjaHouse') { continue }
        foreach ($tile in $edit['MapTiles']) {
            if ($null -eq $tile['SetProperties'] -or [string]$tile['SetProperties']['Action'] -cne 'RSVQuestBoard RSVNinjaBoard') { continue }
            Assert-Story ([int]$tile['Position']['X'] -eq 6 -and [int]$tile['Position']['Y'] -eq 6 -and
                [string]$edit['When']['HasSeenEvent'] -ceq '75160187') 'Ninja House daily board at tile 6,6'
            $found++
        }
    }
    Assert-Story ($found -eq 1) 'one Ninja House daily board'
}
