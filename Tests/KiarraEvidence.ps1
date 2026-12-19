# Ridgeside Village 2.5.17. Read the included definitions only. The
# personal dialogue flag, the later visit and the trade are distinct.
function Assert-Kiarra([string]$root) {
    $pack = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root 'content.json'))) 'Kiarra includes'
    $compat = 'Data/InterModCompat/StardewValleyExpanded.json'
    $objects = 'Data/Objects/ObjectContent.json'
    $recipes = 'Data/Objects/Recipes.json'
    $files = @('Data/Events/EventDialogue.json','Data/Events/EventExtras.json','Data/Events/Events.json',
        'Data/Mail/Mail.json',$compat,'Data/NPCData/Dispositions.json',$objects,'Data/Shops.json')
    $included = [Collections.Generic.List[string]]::new()
    foreach ($patch in $pack['Changes']) {
        if ([string]$patch['Action'] -ine 'Include') { continue }
        foreach ($path in ([string]$patch['FromFile']).Split(',')) {
            $file = $path.Trim()
            if ($file -notin $files) { continue }
            Assert-Story ($null -eq $patch['When'] -and $null -eq $patch['Enabled'] -and
                $null -eq $patch['Priority']) "Kiarra include $file"
            $included.Add($file)
        }
    }
    Assert-Story (($included -join ',') -ieq ($files -join ',')) 'Kiarra active includes'

    # Preserve answer order and repeated IDs. Keep the dialogue token suffixes
    # so a different response attached to the same points will fail the audit.
    $two = '$q 75163251 null #07#$r 75163251 0 kiarra2_choice1#08#$r 75163252 0 kiarra2_choice2#09#$r 75163253 0 kiarra2_choice3#10'
    $four = '$q 751603260 null #03#$r 751603261 50 kiarra4_choice1#04#$r 751603262 -100 kiarra4_choice2#05'
    $later = '$q 7516326 null #09#$r 7516326 20 kiarra4_choice3#10#$r 7516326 20 kiarra4_choice4#11#$r 7516326 0 kiarra4_choice5#12'
    $eight = '$q 7516328 null #06#$r 7516328 30 kiarra8_choice1#07#$r 7516328 -50 kiarra8_choice2#08'
    $visits = @{
        '75160325/f Kiarra 500' = @('Custom_Ridgeside_3Bros2ndFloor',"skippable,$two,end")
        '75160326/e 75160325/f Kiarra 1000/w sunny/t 600 1800' = @('Custom_Ridgeside_RSVCableCar',"skippable,$four,$later,end")
        '75160327/e 75160326/f Kiarra 1500/t 900 1400/w sunny' = @('Custom_Ridgeside_LennyHouse','skippable,end')
        '75160328/e 75160327/f Kiarra 2000/w sunny/t 900 1800' = @('Custom_Ridgeside_LennyHouse',"skippable,$eight,fork KiarraDisappointed,end")
        'KiarraDisappointed' = @('Custom_Ridgeside_LennyHouse','end')
        '75160365/e 75160328/D Kiarra/f Kiarra 2500/t 600 1200/w sunny' = @('Custom_Ridgeside_3Bros','skippable,end')
        '75160366/L/f Kiarra 3500/O Kiarra/t 1600 2000' = @('FarmHouse','skippable,end')
        '75160367/e 75160366/w sunny/t 600 1200' = @('FarmHouse','skippable,end')
    }
    $effects = '^(skippable|fork|question|quickQuestion|switchEvent|end|broadcastEvent|friendship|triggerAction)\b|\$[qr] '
    $lang = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root 'i18n/default.json'))) 'Kiarra dialogue'
    $found = New-StringSet
    foreach ($file in ($files + $recipes)) {
        $doc = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
        if ($file -ceq $compat) {
            # The engagement patch changes wedding staging only.
            foreach ($patch in $doc['Changes']) {
                Assert-Story ([string]$patch['Action'] -in 'EditData','EditMap' -and
                    [string]$patch['Target'] -notmatch 'Data[/\\]Events') 'Kiarra Expanded compatibility targets'
                if ([string]$patch['Target'] -ieq 'Data/Weddings' -and $null -ne $patch['When'] -and
                    [string]$patch['When']['Relationship:Kiarra'] -ceq 'Engaged') {
                    Assert-Story ($found.Add('wedding')) 'Kiarra Expanded wedding'
                }
            }
            continue
        }
        foreach ($patch in $doc['Changes']) {
            $target = [string]$patch['Target']
            $rows = $patch['Entries']
            $active = $null -eq $patch['Enabled'] -and $null -eq $patch['Priority']
            $plain = $active -and $null -eq $patch['When'] -and $null -eq $patch['Update'] -and $null -eq $patch['TargetField']
            $edit = $plain -and [string]$patch['Action'] -ieq 'EditData'
            if ($file -ceq $objects -and [string]$patch['FromFile'] -ieq $recipes) {
                Assert-Story ($plain -and [string]$patch['Action'] -ieq 'Include' -and $found.Add('include')) 'Kiarra recipe include'
            }
            if ($target -ieq 'Maps/Custom_Ridgeside_MysticFalls2') {
                foreach ($tile in $patch['MapTiles']) {
                    if ([string]$tile['SetProperties']['Action'] -cne 'OpenShop RSVMysticFalls2') { continue }
                    Assert-Story ($plain -and $found.Add('shop door') -and [string]$patch['Action'] -ieq 'EditMap' -and
                        [string]$tile['Layer'] -ceq 'Buildings' -and [int]$tile['Position']['X'] -eq 15 -and
                        [int]$tile['Position']['Y'] -eq 11) 'Kiarra shop action'
                }
            }
            if ($rows -isnot [Newtonsoft.Json.Linq.JObject]) { continue }
            if ($target -like 'Data/Events/*') {
                foreach ($row in $rows.Properties()) {
                    $id = $row.Name.Split('/')[0]
                    if ($id -notmatch '^(7516032[5-8]|7516036[5-7]|KiarraDisappointed)$') { continue }
                    $visit = $visits[$row.Name]
                    Assert-Story ($edit -and $file -ceq $files[2] -and $visits.Keys -ccontains $row.Name -and
                        $found.Add($id) -and $target -ieq ('Data/Events/' + $visit[0])) "Kiarra entrance $id"
                    $commands = ([string]$row.Value).Split('/') -imatch $effects
                    $terms = $commands -creplace '^speak Kiarra "(\$q .+)"$','$1' -creplace
                        ('\{\{i18n:event-' + $id + '\.(\d+)\}\}'),'$1' -creplace '^end dialogue Kiarra ".+"$','end'
                    Assert-Story (($terms -join ',') -ceq $visit[1]) "Kiarra choices and effects $id"
                }
            } elseif ($target -ieq 'Characters/Dialogue/Kiarra') {
                Assert-Story ($edit -and $found.Add('dialogue')) 'Kiarra response mappings'
                foreach ($pair in @(@(2,3),@(4,5),@(8,2))) {
                    for ($i = 1; $i -le $pair[1]; $i++) {
                        $key = 'kiarra' + $pair[0] + '_choice' + $i
                        $reply = [string]$lang[$key]
                        Assert-Story ([string]$rows[$key] -ceq ('{{i18n:' + $key + '}}') -and $reply -and
                            $reply.Contains('%fork') -eq ($key -ceq 'kiarra8_choice2')) "Kiarra response $key"
                    }
                }
                Assert-Story ([string]$lang['event-75160326.04'] -like '*Joja*worst*' -and
                    [string]$lang['event-75160326.05'] -like '*like Joja*' -and
                    [string]$lang['event-75160328.07'] -like '*help*' -and
                    [string]$lang['event-75160328.08'] -like '*errands*') 'Kiarra default answer order'
            } elseif ($target -ieq 'Data/Characters' -and $null -ne $rows['Kiarra']) {
                $person = $rows['Kiarra']
                Assert-Story ($edit -and $found.Add('baseline') -and [string]$person['CanBeRomanced'] -ieq 'true' -and
                    $null -eq $person['PerfectionScore'] -and $null -eq $person['CanSocialize']) 'Kiarra initial disposition'
            } elseif ($target -ieq 'Data/Characters' -and $null -ne $patch['TargetField'] -and
                [string]$patch['TargetField'][0] -ceq 'Kiarra') {
                if ($null -ne $rows['IntroductionsQuest'] -and @($rows.Properties()).Count -eq 1) { continue }
                $when = $patch['When']
                Assert-Story ($active -and [string]$patch['Action'] -ieq 'EditData' -and $found.Contains('baseline') -and
                    $found.Add('change') -and $patch['TargetField'].Count -eq 1 -and
                    @($when.Properties()).Count -eq 1 -and [string]$when['HasDialogueAnswer'] -ceq '751603262' -and
                    [string]$patch['Update'] -ceq 'OnLocationChange, OnTimeChange' -and @($rows.Properties()).Count -eq 1 -and
                    [string]$rows['CanBeRomanced'] -ieq 'false') 'Kiarra personal response gate'
            } elseif ($target -ieq 'Data/CookingRecipes' -and $null -ne $rows['Jumpy Coffee Cake']) {
                $recipe = ([string]$rows['Jumpy Coffee Cake']).Split('/')
                Assert-Story ($edit -and $file -ceq $recipes -and $found.Add('cake') -and
                    $recipe[2] -ceq 'Rafseazz.RSVCP_Jumpy_Coffee_Cake 1' -and $recipe[3] -ceq 'f Kiarra 8') 'Kiarra friendship recipe'
            } elseif ($target -ieq 'Data/mail' -and $null -ne $rows['KiarraCooking']) {
                Assert-Story ($edit -and $found.Add('letter') -and
                    [string]$rows['KiarraCooking'] -ceq '{{i18n:kiarra.recipe.text}} %item cookingRecipe %% [#]{{i18n:kiarra.recipe.title}}') 'Kiarra cooking letter'
            } elseif ($target -ieq 'Data/Shops' -and $null -ne $rows['RSVMysticFalls2']) {
                foreach ($item in $rows['RSVMysticFalls2']['Items']) {
                    if ([string]$item['Id'] -cne '{{ModId}}.LoveFallsItem11') { continue }
                    Assert-Story ($edit -and $found.Add('trade') -and @($item.Properties()).Count -eq 5 -and
                        [string]$item['ItemId'] -ceq '(W)Rafseazz.RSVCP_Free_Lance' -and
                        [string]$item['Condition'] -ceq 'PLAYER_HAS_SEEN_EVENT Current 75160328, PLAYER_FRIENDSHIP_POINTS Current Kiarra 2000' -and
                        [string]$item['TradeItemId'] -ceq '(O)Rafseazz.RSVCP_Spiritual_Essence' -and
                        [int]$item['TradeItemAmount'] -eq 50) 'Kiarra current friendship and trade price'
                }
            }
        }
    }
    Assert-Story ($found.Count -eq $visits.Count + 9) 'Kiarra visits, dialogue, dispositions, wedding, cooking and trade'
}
