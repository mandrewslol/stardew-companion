# Compare compiled route assumptions with local order definitions and both
# sets of maps. Read properties only. No quest, door or box is activated.
function Assert-CollectionEvidence($reader, $orders, $sve) {
    $monsters = $reader.Load[Collections.Generic.Dictionary[string,string]]('Data/Monsters')
    Assert-Story ($monsters['Skeleton'].Split('/')[6].StartsWith('881 .5 881 .4 881 .2 ', [StringComparison]::Ordinal) -and
        $monsters['Grub'].Split('/')[6].StartsWith('684 .6 ', [StringComparison]::Ordinal) -and
        $monsters['Fly'].Split('/')[6].StartsWith('684 .9 ', [StringComparison]::Ordinal)) 'mine collection drops'
    $jobs = @{
        Evelyn  = @('Month','season_spring','12','item_leek','JoshHouse','EvelynKitchen')
        Gus     = @('TwoWeeks','','24','egg_item','Saloon','GusFridge')
        Gunther = @('Week','','100','bone_item','ArchaeologyHouse','GuntherBox')
        Pam     = @('TwoWeeks','season_spring','12','juice_item, preserve_sheet_index_192','Trailer','PamKitchen')
        Linus   = @('Week','','20','trash_item','Railroad','Dumpster')
        Robin   = @('Week','','80','item_hardwood','ScienceHouse','RobinWood')
        Willy   = @('Week','','100','item_bug_meat','Beach','WillyBarrel')
    }
    foreach ($key in $jobs.Keys) {
        $duration,$tags,$count,$tag,$map,$box = $jobs[$key]
        $order = $orders[$key]
        $first,$last = $order.Objectives
        if ($key -ceq 'Gus') {
            $choice = $order.RandomizedElements[0]
            Assert-Story ($order.RandomizedElements.Count -eq 1 -and $choice.Name -ceq 'Greeting' -and
                $choice.Values.Count -eq 2 -and $choice.Values[0].RequiredTags -ceq '!mail_gusGiantOmelet' -and
                $choice.Values[1].RequiredTags -ceq 'mail_gusGiantOmelet') 'Gus greeting variants'
        } else { Assert-Story (!$order.RandomizedElements.Count) "literal collection terms $key" }
        Assert-Story ($order.Requester -ceq $key -and $order.Duration.ToString() -ceq $duration -and
            [string]$order.RequiredTags -ceq $tags -and $order.Repeatable -eq ($key -ceq 'Gus') -and
            !$order.OrderType -and !$order.SpecialRule -and !$order.Condition -and
            $order.Objectives.Count -eq 2 -and $first.Type -ceq 'Collect' -and $last.Type -ceq 'Donate' -and
            $first.RequiredCount -ceq $count -and $last.RequiredCount -ceq $count -and
            $first.Data['AcceptedContextTags'] -ceq $tag -and $last.Data['AcceptedContextTags'] -ceq $tag -and
            $last.Data['DropBox'] -ceq $box -and $last.Data['DropBoxGameLocation'] -ceq $map) "collection phases $key"
    }
    foreach ($room in @(
        @('JoshHouse',3,16,'EvelynKitchen','9 25 Town 57 64'),
        @('ArchaeologyHouse',6,9,'GuntherBox','3 15 Town 101 90'),
        @('Saloon',18,16,'GusFridge','14 25 Town 45 71'),
        @('Trailer',10,6,'PamKitchen','12 10 Town 72 69'),
        @('Trailer_Big',10,6,'PamKitchen','13 25 Town 72 69'),
        @('ScienceHouse',10,19,'RobinWood','6 25 Mountain 12 26'),
        @('SusanHouse',5,18,'SusanChest','10 22 Railroad 38 51')
    )) {
        $name,$x,$y,$box,$warp = $room
        if ($name -cne 'SusanHouse') {
            $map = $reader.Load[xTile.Map]("Maps/$name")
            Assert-Story ($map.GetLayer('Buildings').Tiles[$x,$y].Properties['Action'].ToString() -ceq "DropBox $box" -and
                ($map.Properties['Warp'].ToString() + ' ').StartsWith($warp + ' ', [StringComparison]::Ordinal)) "base collection box $name"
        }
        if ($sve) {
            $dir = if ($name -ceq 'SusanHouse') { 'NewLocations' } else { 'Locations' }
            $map = [xTile.Format.FormatManager]::Instance.LoadMap((Join-Path $sve "assets/Maps/$dir/$name.tbin"))
            Assert-Story ($map.GetLayer('Buildings').Tiles[$x,$y].Properties['Action'].ToString() -ceq "DropBox $box" -and
                ($map.Properties['Warp'].ToString() + ' ').StartsWith($warp + ' ', [StringComparison]::Ordinal)) "expanded collection box $name"
        }
    }
    $expanded = @{}
    foreach ($stop in @(
        @('Town',57,63,'LockedDoorWarp 9 24 JoshHouse 800 2000'),
        @('Town',101,89,'LockedDoorWarp 3 14 ArchaeologyHouse 800 1800'),
        @('Town',45,70,'LockedDoorWarp 14 24 Saloon 1200 2400'),
        @('Town',72,68,'LockedDoorWarp 12 9 Trailer 900 2000'),
        @('Mountain',12,25,'LockedDoorWarp 6 24 ScienceHouse 900 2000'),
        @('Beach',37,33,'DropBox WillyBarrel'),
        @('Railroad',28,36,'DropBox Dumpster'),
        @('Railroad',38,50,'LockedDoorWarp 10 21 Custom_SusanHouse 700 2100')
    )) {
        $place,$x,$y,$action = $stop
        if ($action -cnotmatch 'Custom_SusanHouse') {
            $layer = $reader.Load[xTile.Map]("Maps/$place").GetLayer('Buildings')
            Assert-Story ($layer.Tiles[$x,$y].Properties['Action'].ToString() -ceq $action) "collection entrance $place $x $y"
        }
        if (!$sve) { continue }
        $sites = if ($place -ceq 'Town') { 'Town','Town_Joja' } else { $place }
        foreach ($site in $sites) {
            if (!$expanded.ContainsKey($site)) {
                $expanded[$site] = [xml][IO.File]::ReadAllText((Join-Path $sve "assets/Maps/Locations/$site.tmx"))
            }
            $elements = $expanded[$site].SelectNodes("/map/objectgroup[@name='Buildings']/object[@x='$($x*16)' and @y='$($y*16)']/properties/property[@name='Action']")
            Assert-Story ($elements.Count -eq 1 -and $elements[0].value -ceq $action) "expanded entrance $site $x $y"
        }
    }
}
