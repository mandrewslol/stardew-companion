function Assert-CinemaMethods($game) {
    $location=$game.MainModule.GetType('StardewValley.GameLocation')
    Assert-MethodEvidence $location 'performAction' @(
        'ldstr Theater_Entrance','ldstr Theater_BoxOffice','ldstr ccMovieTheater','ldstr BoxOffice',
        'call StardewValley.Game1::isFestival','ldfld StardewValley.FarmerTeam::movieMutex',
        'callvirt StardewValley.Network.NetMutex::IsLocked','ldfld StardewValley.Farmer::lastSeenMovieWeek',
        'callvirt StardewValley.WorldDate::get_TotalWeeks','ldstr (O)809','ldstr EnterTheaterSpendTicket')
    Assert-MethodEvidence $location 'answerDialogueAction' @(
        'ldstr (O)809','callvirt StardewValley.Inventories.Inventory::ReduceId','ldstr MovieTheater','call StardewValley.Game1::warpFarmer')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.Locations.MovieTheater')) 'performTouchAction' @(
        'ldstr Theater_Exit','call StardewValley.Locations.Town::GetTheaterTileOffset')
    Assert-MethodEvidence ($game.MainModule.GetType('StardewValley.Internal.ShopBuilder')) 'GetBasePrice' @(
        'callvirt StardewValley.ISalable::salePrice','callvirt StardewValley.GameData.Shops.ShopItemData::get_ApplyProfitMargins')
    $sale=($game.MainModule.GetType('StardewValley.Object').Methods | Where-Object Name -ceq 'salePrice').Body.Instructions -join ' '
    $week=($game.MainModule.GetType('StardewValley.WorldDate').Methods | Where-Object Name -ceq 'get_TotalWeeks').Body.Instructions -join ' '
    Assert-Story ($sale -match '::price .{0,130}::get_Value\(\) IL_....: ldc.i4.2 IL_....: mul' -and
        $week -match '::get_TotalDays\(\) IL_....: ldc.i4.7 IL_....: div') 'ordinary price and movie week'
    $entry=($location.Methods | Where-Object Name -ceq 'performAction').Body.Instructions -join ' '
    Assert-Story ($entry -match 'MovieTheater_ClosedFestival.{0,450}ldc.i4 2100 IL_....: bgt.s.{0,125}ldc.i4 900 IL_....: bge.s' -and
        $entry -match '::get_TotalWeeks\(\) IL_....: blt.s') 'inclusive movie hours and week cutoff'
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
    $test=$dll.GetType('StardewCompanion.Cinema').GetMethod('Door',[Reflection.BindingFlags]'Static,NonPublic')
    [xml]$town=[IO.File]::ReadAllText((Join-Path $folder 'MapPatches/Town-TheaterCC.tmx'))
    foreach ($name in 'Town-Theater','Town-TheaterCC','Town-TheaterCC_Pavement') {
        $joja=$name -ne 'Town-Theater'
        $lobby=if ($joja) { $cm.Load[xTile.Map]('Maps/MovieTheater') }
            else { $reader.LoadMap((Join-Path $folder 'Locations/MovieTheater.tbin')) }
        if ($name -ne 'Town-TheaterCC') { $front=$reader.LoadMap((Join-Path $folder "MapPatches/$name.tbin")) }
        $tile=[Func[string,int,int,bool,string]]{
            param($map,$x,$y,$back)
            if ($map -ceq 'MovieTheater' -and $back) { return [string]$lobby.GetLayer('Back').Tiles[$x,$y].Properties['TouchAction'] }
            if ($map -cne 'Town' -or $back) { return '' }
            if ($name -ceq 'Town-TheaterCC') {
                return $town.SelectSingleNode("/map/objectgroup[@name='Buildings']/object[@x='$($x*16)' and @y='$($y*16)']/properties/property[@name='Action']").value
            }
            return [string]$front.GetLayer('Buildings').Tiles[$x,$y].Properties['Action']
        }
        Assert-Story ($test.Invoke($null,@($joja,$tile,$true)) -and $null -ne $lobby.GetLayer('Back').Tiles[13,15] -and
            $null -eq $lobby.GetLayer('Buildings').Tiles[13,15]) "theater gates on $name"
    }
    Write-Output 'Cinema verified three event branches, three facades and two lobby layouts.'
}
