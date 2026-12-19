function Assert-CinemaMethods($game) {
    # Inspect method bodies only. Neither entering the lobby nor calling
    # the game's achievement or movie selection routines is read-only.
    $mart = $game.MainModule.GetType('StardewValley.Locations.JojaMart')
    $offer = ($mart.Methods | Where-Object Name -CEQ 'checkAction').Body.Instructions
    $visitor = $offer | Where-Object Offset -EQ 0x221
    $shopper = $offer | Where-Object Offset -EQ 0x237
    Assert-Story ($visitor.Operand.Name -ceq 'get_player' -and $visitor.Next.Operand.Name -ceq 'eventsSeen' -and
        $visitor.Next.Next.Operand -ceq '502261' -and $visitor.Next.Next.Next.Operand.Name -ceq 'Contains' -and
        $visitor.Next.Next.Next.Next.OpCode.Name -ceq 'brfalse.s' -and $visitor.Next.Next.Next.Next.Operand.Offset -eq 0x27e -and
        $shopper.Operand.Name -ceq 'get_player' -and $shopper.Next.Operand -ceq 'ccMovieTheater' -and
        $shopper.Next.Next.Operand.Name -ceq 'hasOrWillReceiveMail' -and $shopper.Next.Next.Next.OpCode.Name -ceq 'brtrue.s' -and
        $shopper.Next.Next.Next.Operand.Offset -eq 0x27e -and
        ($offer | Where-Object Offset -EQ 0x269).Operand.Name -ceq 'buyMovieTheater') 'current farmer theater offer'
    $ids = $game.MainModule.GetType('StardewValley.Constants.AchievementIds')
    $award = $ids.Fields | Where-Object Name -CEQ 'TwoThumbsUp'
    $movie = $game.MainModule.GetType('StardewValley.Locations.MovieTheater')
    $start = ($movie.Methods | Where-Object Name -CEQ 'resetLocalState').Body.Instructions
    Assert-Story ($award.HasConstant -and $award.Constant -eq 36 -and
        ($start[0..4].OpCode.Name -join ',') -ceq 'ldarg.0,call,ldc.i4.s,ldc.i4.1,call' -and
        $start[1].Operand.FullName -ceq 'System.Void StardewValley.GameLocation::resetLocalState()' -and
        $start[2].Operand -eq $award.Constant -and
        $start[4].Operand.FullName -ceq 'System.Void StardewValley.Game1::getAchievement(System.Int32,System.Boolean)') 'Two Thumbs Up at lobby entry'
    $game1 = $game.MainModule.GetType('StardewValley.Game1')
    $credit = ($game1.Methods | Where-Object Name -CEQ 'getAchievement').Body.Instructions
    $add = $credit | Where-Object Offset -EQ 0x3e
    Assert-Story ($credit[0].Operand.Name -ceq 'get_player' -and $credit[1].Operand.Name -ceq 'achievements' -and
        $credit[2].OpCode.Name -ceq 'ldarg.0' -and $credit[3].Operand.Name -ceq 'Contains' -and
        $credit[4].OpCode.Name -ceq 'brtrue' -and $credit[4].Operand.OpCode.Name -ceq 'ret' -and
        $add.Operand.Name -ceq 'get_player' -and $add.Next.Operand.Name -ceq 'achievements' -and
        $add.Next.Next.OpCode.Name -ceq 'ldarg.0' -and $add.Next.Next.Next.Operand.Name -ceq 'Add') 'personal achievement record'
    $shared = @($credit | Where-Object { $_.Offset -ge 0x4f -and $_.Offset -le 0x56 })
    Assert-Story (($shared.OpCode.Name -join ',') -ceq 'ldarg.0,ldc.i4.s,clt,ldarg.1,and,brfalse.s' -and
        $shared[1].Operand -eq 32 -and $shared[5].Operand.Offset -eq 0xb7) 'award 36 bypasses the shared achievement branch'

    $town = $game.MainModule.GetType('StardewValley.Locations.Town')
    $overrides = ($town.Methods | Where-Object Name -CEQ 'MakeMapModifications').Body.Instructions
    $built = $overrides | Where-Object Offset -EQ 0x2c8
    $paid = $built.Next.Next.Next
    $hostCheck = 'doesMasterPlayerHaveMailReceivedButNotMailForTomorrow'
    $store = $overrides | Where-Object Offset -EQ 0x38a
    Assert-Story ($store.Operand -ceq '191393' -and $store.Next.Operand.Name -ceq 'HasAnyPlayerSeenEvent' -and
        ($overrides | Where-Object Offset -EQ 0x39c).Operand -ceq 'abandonedJojaMartAccessible' -and
        ($overrides | Where-Object Offset -EQ 0x3a1).Operand.Name -ceq $hostCheck -and
        ($overrides | Where-Object Offset -EQ 0x3a9).Operand.Name -ceq 'crackOpenAbandonedJojaMartDoor') 'ruins and actual store door'
    $utility = $game.MainModule.GetType('StardewValley.Utility')
    $delivered = ($utility.Methods | Where-Object Name -CEQ $hostCheck).Body.Instructions
    Assert-Story ($delivered[0].Operand.Name -ceq 'get_MasterPlayer' -and
        @($delivered | Where-Object { $_.Operand.Name -ceq 'mailReceived' }).Count -eq 2 -and
        @($delivered | Where-Object { $_.Operand.Name -ceq 'mailForTomorrow' }).Count -eq 2 -and
        @($delivered | Where-Object { $_.Operand -ceq '%&NL&%' }).Count -eq 2) 'plain and silent host flags'
    $night = ($utility.NestedTypes.Methods | Where-Object Name -CEQ '<pickFarmEvent>b__213_0').Body.Instructions
    $trigger = $night | Where-Object Offset -EQ 0x34a
    $newDay = (($game1.NestedTypes | Where-Object Name -CLike '<_newDayAfterFade>*').Methods |
        Where-Object Name -CEQ 'MoveNext').Body.Instructions
    $weather = $newDay | Where-Object { $_.Operand.Name -ceq 'ApplyWeatherForNewDay' }
    $choose = $newDay | Where-Object { $_.Operand.Name -ceq 'pickFarmEvent' }
    Assert-Story ($weather -and $choose -and $weather.Offset -lt $choose.Offset -and
        $trigger.Operand.Name -ceq 'get_MasterPlayer' -and $trigger.Next.Operand.Name -ceq 'eventsSeen' -and
        $trigger.Next.Next.Operand -ceq '191393' -and $trigger.Next.Next.Next.Next.Operand.Offset -eq 0x3a2 -and
        ($night | Where-Object Offset -EQ 0x360).Operand.Name -ceq 'isRaining' -and
        ($night | Where-Object Offset -EQ 0x367).Operand.Name -ceq 'isLightning' -and
        ($night | Where-Object Offset -EQ 0x378).Operand -ceq 'abandonedJojaMartAccessible' -and
        ($night | Where-Object Offset -EQ 0x38e).Operand -ceq 'ccMovieTheater') 'host celebration and incoming weather'
    Assert-Story ($built.Operand -ceq 'ccMovieTheater' -and $built.Next.Operand.Name -ceq $hostCheck -and
        $built.Next.Next.OpCode.Name -ceq 'brfalse' -and $built.Next.Next.Operand.Offset -eq 0x38a -and
        $paid.Operand -ceq 'ccMovieTheaterJoja' -and $paid.Next.Operand.Name -ceq $hostCheck -and
        $paid.Next.Next.OpCode.Name -ceq 'brfalse.s' -and $paid.Next.Next.Operand.Offset -eq 0x360 -and
        ($overrides | Where-Object Offset -EQ 0x334).Operand -ceq 'Town-TheaterCC' -and
        ($overrides | Where-Object Offset -EQ 0x370).Operand -ceq 'Town-Theater') 'host theater records select the Town facade'
    $offset = ($town.Methods | Where-Object Name -CEQ 'GetTheaterTileOffset').Body.Instructions
    Assert-Story ($offset[0].Operand -ceq 'ccMovieTheaterJoja' -and $offset[1].Operand.Name -ceq $hostCheck -and
        $offset[2].OpCode.Name -ceq 'brfalse.s' -and $offset[2].Operand.Offset -eq $offset[7].Offset -and
        $offset[3].Operand -eq -43 -and $offset[4].Operand -eq -31 -and
        $offset[7].OpCode.Name -ceq 'ldc.i4.0' -and $offset[8].OpCode.Name -ceq 'ldc.i4.0') 'theater exit offset on both paths'

    $location=$game.MainModule.GetType('StardewValley.GameLocation')
    Assert-MethodEvidence $location 'performAction' @(
        'ldstr Theater_Entrance','ldstr Theater_BoxOffice','ldstr ccMovieTheater','ldstr BoxOffice',
        'call StardewValley.Game1::isFestival','ldfld StardewValley.FarmerTeam::movieMutex',
        'callvirt StardewValley.Network.NetMutex::IsLocked','ldfld StardewValley.Farmer::lastSeenMovieWeek',
        'callvirt StardewValley.WorldDate::get_TotalWeeks','ldstr (O)809','ldstr EnterTheaterSpendTicket')
    Assert-MethodEvidence $location 'answerDialogueAction' @(
        'ldstr (O)809','callvirt StardewValley.Inventories.Inventory::ReduceId','ldstr MovieTheater','call StardewValley.Game1::warpFarmer')
    Assert-MethodEvidence $movie 'performTouchAction' @(
        'ldstr Theater_Exit','call StardewValley.Locations.Town::GetTheaterTileOffset')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.Internal.ShopBuilder')) 'GetBasePrice' @(
        'callvirt StardewValley.ISalable::salePrice','callvirt StardewValley.GameData.Shops.ShopItemData::get_ApplyProfitMargins')
    $sale=($game.MainModule.GetType('StardewValley.Object').Methods | Where-Object Name -ceq 'salePrice').Body.Instructions -join ' '
    $date=$game.MainModule.GetType('StardewValley.WorldDate')
    $week=($date.Methods | Where-Object Name -ceq 'get_TotalWeeks').Body.Instructions -join ' '
    $days=($date.Methods | Where-Object Name -ceq 'GetDaysPlayed').Body.Instructions
    Assert-Story (($days.OpCode.Name -join ',') -ceq
        'ldarg.0,ldc.i4.1,sub,ldc.i4.4,mul,ldarg.1,add,ldc.i4.s,mul,ldarg.2,ldc.i4.1,sub,add,ret' -and
        $days[7].Operand -eq 28) 'zero-based movie days with four seasons of 28 days'
    Assert-Story ($sale -match '::price .{0,130}::get_Value\(\) IL_....: ldc.i4.2 IL_....: mul' -and
        $week -match '::get_TotalDays\(\) IL_....: ldc.i4.7 IL_....: div') 'ordinary price and movie week'
    $actions=($location.Methods | Where-Object Name -ceq 'performAction').Body.Instructions
    $entry=$actions -join ' '
    Assert-Story ($entry -match 'MovieTheater_ClosedFestival.{0,450}ldc.i4 2100 IL_....: bgt.s.{0,125}ldc.i4 900 IL_....: bge.s' -and
        $entry -match '::get_TotalWeeks\(\) IL_....: blt.s') 'inclusive movie hours and week cutoff'
    $last = $actions | Where-Object Offset -EQ 0x43c9
    $ticket = $actions | Where-Object Offset -EQ 0x4474
    $close = $actions | Where-Object Offset -EQ 0x4529
    $open = $close.Next.Operand
    Assert-Story ($last.Previous.Operand.Name -ceq 'get_player' -and $last.Operand.Name -ceq 'lastSeenMovieWeek' -and
        $last.Next.Next.Operand.Name -ceq 'get_Date' -and $last.Next.Next.Next.Operand.Name -ceq 'get_TotalWeeks' -and
        $last.Next.Next.Next.Next.OpCode.Name -ceq 'blt.s' -and $ticket.Previous.Previous.Operand.Name -ceq 'get_player' -and
        $ticket.Previous.Operand.Name -ceq 'get_Items' -and $ticket.Operand -ceq '(O)809' -and
        $ticket.Next.Operand.Name -ceq 'ContainsId') 'current farmer movie week and carried ticket'
    Assert-Story ($close.Operand -eq 2100 -and $close.Next.OpCode.Name -ceq 'ble.s' -and
        $open.Operand.Name -ceq 'GetMovieToday' -and $open.Next.OpCode.Name -ceq 'brfalse' -and
        $open.Next.Next.Operand -ceq 'BoxOffice') 'movie required for box office'
    $selection = ($movie.Methods | Where-Object Name -CEQ 'GetMovieForDate').Body.Instructions
    Assert-Story ($selection[1].Operand.Name -ceq 'GetMoviesForSeason' -and $selection[4].Operand.Name -ceq 'get_Count' -and
        $selection[5].OpCode.Name -ceq 'brtrue.s' -and $selection[5].Operand.Previous.Previous.Operand.Name -ceq 'GetMovieData') 'empty season falls back to all movies'
    $reply = ($location.Methods | Where-Object Name -CEQ 'answerDialogueAction').Body.Instructions
    $yes = $reply | Where-Object Offset -EQ 0x6d6
    $spend = $yes.Next.Next.Operand
    $warp = $reply | Where-Object Offset -EQ 0x156f
    Assert-Story ($yes.Operand -ceq 'EnterTheaterSpendTicket_Yes' -and $yes.Next.Next.OpCode.Name -ceq 'brtrue' -and
        $spend.Operand.Name -ceq 'get_player' -and $spend.Next.Operand.Name -ceq 'get_Items' -and
        $spend.Next.Next.Operand -ceq '(O)809' -and $spend.Next.Next.Next.OpCode.Name -ceq 'ldc.i4.1' -and
        $spend.Next.Next.Next.Next.Operand.Name -ceq 'ReduceId' -and $warp.Operand -ceq 'MovieTheater' -and
        $warp.Next.Operand -eq 13 -and $warp.Next.Next.Operand -eq 15 -and
        $warp.Next.Next.Next.Next.Operand.Name -ceq 'warpFarmer') 'one ticket to enter the theater lobby'
}

function Assert-CinemaFacade($dll, $front, $lobby, [bool]$joja, [string]$label) {
    $test=$dll.GetType('StardewCompanion.Cinema').GetMethod('Door',[Reflection.BindingFlags]'Static,NonPublic')
    $tile=[Func[string,int,int,bool,string]]{
        param($map,$x,$y,$back)
        if ($map -ceq 'MovieTheater' -and $back) { return [string]$lobby.GetLayer('Back').Tiles[$x,$y].Properties['TouchAction'] }
        if ($map -cne 'Town' -or $back) { return '' }
        if ($front -is [xml]) {
            return $front.SelectSingleNode("/map/objectgroup[@name='Buildings']/object[@x='$($x*16)' and @y='$($y*16)']/properties/property[@name='Action']").value
        }
        return [string]$front.GetLayer('Buildings').Tiles[$x,$y].Properties['Action']
    }
    Assert-Story ($test.Invoke($null,@($joja,$tile,$true)) -and $null -ne $lobby.GetLayer('Back').Tiles[13,15] -and
        $null -eq $lobby.GetLayer('Buildings').Tiles[13,15]) "theater gates on $label"
}

function Assert-VanillaCinema($dll,$cm) {
    $achievements = $cm.Load[Collections.Generic.Dictionary[int,string]]('Data/Achievements')
    $movies = $cm.Load[Collections.Generic.List[StardewValley.GameData.Movies.MovieData]]('Data/Movies')
    Assert-Story ($achievements.ContainsKey(36)) 'Two Thumbs Up record'
    $fields = $achievements[36].Split('^')
    Assert-Story ($fields[2] -ceq 'false' -and $fields[3] -ceq '-1') 'public movie achievement without a prior award'
    Assert-Story (@($movies | Where-Object { ![string]::IsNullOrWhiteSpace($_.Id) }).Count -gt 0) 'nonempty movie catalogue'
    $shop = $cm.Load[Collections.Generic.Dictionary[string,StardewValley.GameData.Shops.ShopData]]('Data/Shops')['BoxOffice']
    $ticket = $cm.Load[Collections.Generic.Dictionary[string,StardewValley.GameData.Objects.ObjectData]]('Data/Objects')['809']
    $price = $dll.GetType('StardewCompanion.Cinema').GetField('Price',[Reflection.BindingFlags]'Static,NonPublic').GetRawConstantValue()
    Assert-Story ($shop.Items.Count -eq 1 -and $shop.Owners.Count -eq 1 -and !$shop.Owners[0].Condition -and
        $shop.Items[0].ItemId -ceq '(O)809' -and $shop.Items[0].AvailableStock -eq -1 -and
        !$shop.Items[0].Condition -and $shop.Items[0].Price -eq -1 -and $ticket.Name -ceq 'Movie Ticket' -and
        $price -eq 1000 -and $ticket.Price * 2 -eq $price) 'ordinary unlimited ticket at the base box office'
    $lobby = $cm.Load[xTile.Map]('Maps/MovieTheater')
    foreach ($name in 'Town-Theater','Town-TheaterCC') {
        $front = $cm.Load[xTile.Map]("Maps/$name")
        Assert-CinemaFacade $dll $front $lobby ($name -ceq 'Town-TheaterCC') "base $name"
    }
    Write-Output 'Cinema verified personal achievement 36, both base entrances, ticket counters and lobby exits.'
}

function Assert-Cinema([string]$root,$dll,$cm) {
    $file='code/OtherEvents/Other.json'
    $doc=Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
    $branches=@($doc['Changes'] | Where-Object { [string]$_['Target'] -ieq 'data/events/MovieTheater' -and
        $null -ne $_['Entries']['015305930/'] })
    Assert-Story ($branches.Count -eq 3) 'three movie branches'
    $conditions=New-StringSet
    foreach ($branch in $branches) {
        $when=$branch['When']
        $cc=[string]$when['HasSeenEvent|contains=191393']
        $spouse=[string]$when['Spouse |contains=Claire']
        $null=$conditions.Add("$cc/$spouse")
        $scriptText=[string]$branch['Entries']['015305930/']
        if ($cc -ieq 'true') { Assert-Story ($scriptText -clike '*Martin*Claire*skippable*') 'theater scene' }
        else { Assert-Story ($scriptText -clike '*/pause 50/end' -and $scriptText.Length -lt 100) 'theater marker' }
    }
    Assert-Story ($conditions.SetEquals([string[]]@('True/False','True/True','False/'))) 'movie branch gates'
    $folder=Join-Path $root 'assets/Maps'
    $reader=[xTile.Format.FormatManager]::Instance
    $patches=Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root 'code/Locations/MapPatches.json'))) 'Expanded map patches'
    $loads=@($patches['Changes'] | Where-Object { [string]$_['Action'] -ieq 'Load' -and
        [string]$_['Target'] -in 'Maps/Town-Theater','Maps/Town-TheaterCC','Maps/MovieTheater' })
    Assert-Story ($loads.Count -eq 4) 'Expanded theater map selections'
    $inside=@($loads | Where-Object { [string]$_['Target'] -ieq 'Maps/MovieTheater' })
    Assert-Story ($inside.Count -eq 1 -and [string]$inside[0]['FromFile'] -ieq 'Assets/Maps/Locations/MovieTheater.tbin' -and
        @($inside[0]['When'].Properties()).Count -eq 1 -and
        [string]$inside[0]['When']['HasFlag |contains=ccMovieTheaterJoja'] -ieq 'false') 'Expanded replacement lobby selector'
    foreach ($name in 'Town-Theater','Town-TheaterCC','Town-TheaterCC_Pavement') {
        $joja=$name -ne 'Town-Theater'
        $source = if ($name -ceq 'Town-TheaterCC') { "MapPatches/$name.tmx" } else { "MapPatches/$name.tbin" }
        $match=@($loads | Where-Object { [string]$_['FromFile'] -ieq "Assets/Maps/$source" })
        $target=if ($joja) { 'Maps/Town-TheaterCC' } else { 'Maps/Town-Theater' }
        Assert-Story ($match.Count -eq 1 -and [string]$match[0]['Target'] -ieq $target -and
            ((!$joja -and $null -eq $match[0]['When']) -or ($joja -and @($match[0]['When'].Properties()).Count -eq 1 -and
                [string]$match[0]['When']['HasSeenEvent: hostPlayer|contains=5553210'] -ieq [string]($name -ceq 'Town-TheaterCC_Pavement')))) "Expanded theater selector $name"
        $lobby=if ($joja) { $cm.Load[xTile.Map]('Maps/MovieTheater') }
            else { $reader.LoadMap((Join-Path $folder 'Locations/MovieTheater.tbin')) }
        if ($name -eq 'Town-TheaterCC') { $front=[xml][IO.File]::ReadAllText((Join-Path $folder $source)) }
        else { $front=$reader.LoadMap((Join-Path $folder $source)) }
        Assert-CinemaFacade $dll $front $lobby $joja "Expanded $name"
    }
    Write-Output 'Cinema verified three event branches, three facades and two lobby layouts.'
}
