# Static map evidence only. Never open a shop, generate stock or evaluate
# tile actions. A global stock limit doesn't establish the remaining count.
function Assert-VineyardLedger([string]$root,$dll) {
    $shopId = 'FlashShifter.StardewValleyExpandedCP_AuroraLedger'
    $deed = 'FlashShifter.StardewValleyExpandedCP_Aurora_Vineyard_Property_Deed'
    $houseFile = 'assets/Maps/NewLocations/MorrisHouse.tbin'
    $propertyFile = 'assets/Maps/NewLocations/MorrisProperty.tbin'
    $manifest = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root 'content.json'))) 'content.json'
    $houseEntries = 0
    foreach ($location in $manifest['CustomLocations']) {
        if ([string]$location['Name'] -cne 'Custom_MorrisHouse') { continue }
        Assert-Story ([string]$location['FromMapFile'] -ceq $houseFile -and $null -eq $location['When']) 'Morris house registration'
        $houseEntries++
    }
    $propertyEntries = 0
    $includes = 'code/Items/Objects.json','code/Shops/SVE/AuroraLedger.json','code/NPCs/Morris.json','code/OtherEvents/Aurora.json'
    $index = 0
    foreach ($row in $manifest['Changes']) {
        if ([string]$row['Target'] -ieq 'Maps/Custom_MorrisProperty' -and [string]$row['Action'] -ieq 'Load') {
            Assert-Story ([string]$row['FromFile'] -ceq $propertyFile -and $null -eq $row['When']) 'Morris property map registration'
            $propertyEntries++
        }
        if ([string]$row['Action'] -ine 'Include') { continue }
        foreach ($path in ([string]$row['FromFile']).Split(',')) {
            if ($path.Trim() -notin $includes) { continue }
            Assert-Story ($path.Trim() -ieq $includes[$index] -and $null -eq $row['When']) 'deed, ledger, entrance and purchase files'
            $index++
        }
    }
    Assert-Story ($houseEntries -eq 1 -and $propertyEntries -eq 1 -and $index -eq $includes.Length) 'vineyard sources registered'
    $file = 'code/Shops/SVE/AuroraLedger.json'
    $data = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
    $shops = 0
    foreach ($row in $data['Changes']) {
        if ([string]$row['Target'] -ine 'Data/Shops') { continue }
        $entry = $row['Entries'][$shopId]
        Assert-Story ([string]$row['Action'] -ceq 'EditData' -and $null -eq $row['When'] -and
            $null -ne $entry -and @($entry.Properties()).Count -eq 2 -and $entry['Owners'].Count -eq 1 -and
            [string]$entry['Owners'][0]['Name'] -ceq 'AnyOrNone' -and $null -eq $entry['Owners'][0]['Condition'] -and
            $entry['Items'].Count -eq 1) 'vineyard shop does not require Morris at the desk'
        $stock = $entry['Items'][0]
        Assert-Story (@($stock.Properties()).Count -eq 5 -and [string]$stock['Id'] -ceq $deed -and
            [string]$stock['ItemId'] -ceq $deed -and [int]$stock['Price'] -eq 5000000 -and
            [int]$stock['AvailableStock'] -eq 1 -and [string]$stock['AvailableStockLimit'] -ceq 'Global') 'one shared vineyard deed'
        $terms = $entry.ToObject([StardewValley.GameData.Shops.ShopData])
        $verify = $dll.GetType('StardewCompanion.SingleListing').GetMethod('DeedSale',[Reflection.BindingFlags]'Static,NonPublic')
        Assert-Story ($verify.Invoke($null,@($terms))) 'production ledger rule accepts the installed definition'
        $terms.Items[0].Price++
        Assert-Story (!$verify.Invoke($null,@($terms))) 'a different price needs review'
        $shops++
    }
    Assert-Story ($shops -eq 1) 'one Aurora ledger definition'

    $file = 'code/Items/Objects.json'
    $data = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
    $objects = 0
    foreach ($row in $data['Changes']) {
        if ([string]$row['Target'] -ine 'Data/Objects' -or $null -eq $row['Entries'] -or $null -eq $row['Entries'][$deed]) { continue }
        $item = $row['Entries'][$deed]
        Assert-Story ([string]$row['Action'] -ceq 'EditData' -and $null -eq $row['When'] -and
            [string]$item['Name'] -ceq 'Aurora Vineyard Property Deed' -and
            [string]$item['CanBeTrashed'] -ieq 'false' -and [string]$item['ExcludeFromShippingCollection'] -ieq 'true' -and
            [string]$item['ExcludeFromRandomSale'] -ieq 'true' -and $item['ContextTags'].ToString().Contains('"not_giftable"')) 'vineyard deed identity and exclusions'
        $objects++
    }
    Assert-Story ($objects -eq 1) 'one vineyard deed object'

    $file = 'code/OtherEvents/Aurora.json'
    $data = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
    $patchFile = 'Assets/Maps/MapPatches/AuroraVineyardDeedShop.tbin'
    $patches = 0
    foreach ($row in $data['Changes']) {
        if ([string]$row['Target'] -ine 'Maps/Custom_MorrisHouse') { continue }
        $area = $row['ToArea']
        Assert-Story ([string]$row['Action'] -ceq 'EditMap' -and [string]$row['FromFile'] -ceq $patchFile -and
            [string]$row['Update'] -ceq 'OnLocationChange' -and $null -eq $row['FromArea'] -and
            @($row['When'].Properties()).Count -eq 1 -and [string]$row['When']['HasSeenEvent: anyPlayer| contains=746153083'] -ieq 'true' -and
            [int]$area['X'] -eq 4 -and [int]$area['Y'] -eq 6 -and [int]$area['Width'] -eq 2 -and [int]$area['Height'] -eq 1) 'shared ledger appears on a location change'
        $patches++
    }
    Assert-Story ($patches -eq 1) 'one office ledger patch'
    $reader = [xTile.Format.FormatManager]::Instance
    $patch = $reader.LoadMap((Join-Path $root $patchFile))
    $house = $reader.LoadMap((Join-Path $root $houseFile))
    $property = $reader.LoadMap((Join-Path $root $propertyFile))
    $walls = $patch.GetLayer('Buildings')
    foreach ($x in 0,1) {
        Assert-Story ([string]$walls.Tiles[$x,0].Properties['Action'] -ceq "OpenShop $shopId") "ledger shop action $x"
    }
    Assert-Story ([string]$house.Properties['Warp'] -ceq '15 30 Custom_MorrisProperty 30 20' -and
        [string]$house.Properties['Doors'] -ceq '7 13 1 120 12 13 1 120') 'house exit and interior doors'

    # Assert-Townhouse already checks Town -> property (15,28) for both
    # Town layouts. Use the front entrance instead of the rear LoadMap
    # actions or the Shearwater approach affected by Victor's barricade.
    Assert-Story ([string]$property.GetLayer('Buildings').Tiles[30,19].Properties['Action'] -ceq
        'LockedDoorWarp 15 29 Custom_MorrisHouse 600 2400') 'Morris front door opens at 6 am and closes at midnight'
    Assert-Story ([string]$property.GetLayer('Back').Tiles[28,7].Properties['TouchAction'] -ceq 'LoadMap Custom_MorrisHouse 17 18 2' -and
        [string]$house.GetLayer('Back').Tiles[17,17].Properties['TouchAction'] -ceq 'LoadMap Custom_MorrisProperty 27 7 3') 'alternate Morris rear pair'

    # Every pair of waypoints below represents one straight walk. Only
    # the unqualified office Door may be opened on the indoor path.
    foreach ($map in $property,$house) {
        $walls = $map.GetLayer('Buildings')
        $back = $map.GetLayer('Back')
        if ($map -eq $property) {
            $path = (15,28),(30,28),(30,20)
        } else {
            $path = (15,29),(15,28),(16,28),(16,27),(17,27),(17,19),(13,19),(13,18),(12,18),(12,14),(7,14),(7,9),(5,9),(5,7)
        }
        $x,$y = $path[0]
        foreach ($stop in $path) {
            $u,$v = $stop
            Assert-Story ($u -eq $x -or $v -eq $y) 'straight vineyard approach'
            do {
                $x += [Math]::Sign($u-$x)
                $y += [Math]::Sign($v-$y)
                $wall = $walls.Tiles[$x,$y]
                $tile = $back.Tiles[$x,$y]
                Assert-Story ($null -ne $tile -and !$tile.Properties.ContainsKey('TouchAction') -and
                    !$tile.TileIndexProperties.ContainsKey('Water')) "vineyard floor $x,$y"
                if ($map -eq $house -and $x -eq 7 -and $y -eq 13) {
                    Assert-Story ([string]$wall.Properties['Action'] -ceq 'Door') 'plain office door'
                } else {
                    Assert-Story ($null -eq $wall) "vineyard approach $x,$y"
                }
            } until ($x -eq $u -and $y -eq $v)
        }
    }
    Write-Output 'Vineyard ledger, deed, shared stock cap and walk through the office door verified.'
}
