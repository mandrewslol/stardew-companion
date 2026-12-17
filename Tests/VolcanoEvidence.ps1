# Check installed metadata without generating a dungeon or advancing a gate.
function Assert-VolcanoMethods($game) {
    $module=$game.MainModule
    $dungeon=$module.GetType('StardewValley.Locations.VolcanoDungeon')
    Assert-MethodEvidence $dungeon '.ctor' @('ldfld StardewValley.Locations.VolcanoDungeon::level',
        'call StardewValley.Locations.VolcanoDungeon::GetLevelName','ldfld StardewValley.GameLocation::name')
    Assert-MethodEvidence $dungeon 'CreateDwarfGate' @('newobj StardewValley.Locations.DwarfGate::.ctor',
        'ldfld StardewValley.Locations.VolcanoDungeon::dwarfGates')
    Assert-MethodEvidence ($module.GetType('StardewValley.Locations.DwarfGate')) 'UpdateLocalStates' @(
        'stfld StardewValley.Locations.DwarfGate::localOpened',
        'stfld StardewValley.Locations.DwarfGate::localPressedSwitches',
        'ldfld StardewValley.Locations.DwarfGate::localSwitches',
        'ldfld StardewValley.Locations.DwarfGate::switches')
    Assert-MethodEvidence ($module.GetType('StardewValley.GameLocation')) 'isCollidingWithWarp' @(
        'ldstr VolcanoEntrance','call StardewValley.Locations.VolcanoDungeon::GetLevelName')
    Assert-MethodEvidence $dungeon 'GenerateLevel' @('ldstr Caldera','ldstr volcanoShortcutUnlocked',
        'call StardewValley.Game1::get_MasterPlayer','ldfld StardewValley.Locations.VolcanoDungeon::dwarfGates')
    Assert-MethodEvidence $dungeon 'UseVolcanoShortcut' @('ldstr IslandNorth','call StardewValley.Game1::warpFarmer')
    Assert-MethodEvidence ($module.GetType('StardewValley.Locations.DwarfGate')) 'OpenGate' @(
        'ldstr volcanoShortcutUnlocked','call StardewValley.Game1::addMailForTomorrow')
    Assert-MethodEvidence ($module.GetType('StardewValley.Locations.Caldera')) 'DayUpdate' @(
        'ldstr volcanoShortcutUnlocked','ldfld StardewValley.Locations.Caldera::visited')
    $floor=($dungeon.Methods | Where-Object Name -ceq 'GenerateLevel').Body.Instructions -join ' '
    Assert-Story ($floor -match 'ldc.i4.0 IL_....: ldarg.0 IL_....: ldflda .{0,140}::endPosition .{0,500}::AddPossibleGateLocation') 'gate zero at the floor exit'
    Assert-Story ($floor -match 'ldc.i4.s 44 IL_....: ldc.i4.s 48 IL_....: ldstr "Caldera" IL_....: ldc.i4.s 11 IL_....: ldc.i4.s 36') 'volcano gate warp'
    $door=$module.GetType('StardewValley.Locations.VolcanoDungeon/<>c__DisplayClass62_0')
    $exit=($door.Methods | Where-Object Name -ceq '<GenerateLevel>b__1').Body.Instructions -join ' '
    $instructions=($door.Methods | Where-Object Name -ceq '<GenerateLevel>b__1').Body.Instructions
    $next=@($instructions | Where-Object { $_.Offset -ge 0x6d -and $_.Offset -le 0xa2 })
    Assert-Story (($next.OpCode.Name -join ' ') -ceq ('ldarg.1 ldarg.2 ldc.i4.2 sub ldarg.0 ldfld ldfld callvirt ldc.i4.1 add call '+
        'ldarg.1 ldarg.0 ldfld ldflda call ldfld sub ldc.i4.1 ldc.i4.0 ldc.i4.0 newobj') -and
        $next[6].Operand.Name -ceq 'level' -and $next[10].Operand.Name -ceq 'GetLevelName' -and
        $next[14].Operand.Name -ceq 'endPosition' -and $next[16].Operand.Name -ceq 'X' -and
        $next[21].Operand.DeclaringType.FullName -ceq 'StardewValley.Warp') 'current floor exit to next floor'
    Assert-Story ($exit -match 'ldc.i4.s 9 IL_....: bne.un.s .{0,500}ldstr "Caldera" IL_....: ldc.i4.s 21 IL_....: ldc.i4.s 39') 'floor nine exit'
    foreach ($method in 'GenerateEntities','spawnFlyingMonsterOffScreen') {
        $ops=($dungeon.Methods | Where-Object Name -ceq $method).Body.Instructions -join ' '
        Assert-Story ($ops -match 'ldc.i4 -555 .{0,100}ldc.i4 -556 .{0,100}StardewValley.Monsters.Bat::.ctor') "volcano combat sources $method"
    }
    Assert-MethodEvidence ($module.GetType('StardewValley.Monsters.Bat')) '.ctor' @('ldstr Magma Sprite','ldstr Magma Sparker')
}

function Assert-Volcano([string]$root,$dll,$cm) {
    $data=$cm.Load[Collections.Generic.Dictionary[string,StardewValley.GameData.MonsterSlayerQuestData]]('Data/MonsterSlayerQuests')
    $goal=$data['FlameSpirits']
    $rules=$dll.GetType('StardewCompanion.Volcano')
    $binding=[Reflection.BindingFlags]'Static,NonPublic'
    Assert-Story ($rules.GetMethod('Targets',$binding).Invoke($null,@($goal.Targets,$goal.Count))) 'Guild magma targets'
    $north=[string]$cm.Load[xTile.Map]('Maps/Island_N').Properties['Warp']
    $top=[string]$cm.Load[xTile.Map]('Maps/Caldera').Properties['Warp']
    [xml]$patch=[IO.File]::ReadAllText((Join-Path $root 'assets/Maps/MapPatches/Caldera.tmx'))
    $expanded=$patch.SelectSingleNode("/map/properties/property[@name='Warp']").value
    Assert-Story ($expanded -ceq $top) 'SVE retains summit exits'
    $warp=[Func[string,int,int,string,int,int,bool]]{
        param($from,$x,$y,$to,$u,$v)
        $raw=if ($from -ceq 'IslandNorth') { $north } elseif ($from -ceq 'Caldera') { $top }
        return " $raw ".Contains(" $x $y $to $u $v ")
    }
    Assert-Story ($rules.GetMethod('Entrance',$binding).Invoke($null,@($warp)) -and
        $rules.GetMethod('Return',$binding).Invoke($null,@($warp))) 'island and summit doors'
    $file='code/NPCs/Lance.json'
    $doc=Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root $file))) $file
    $rows=@($doc['Changes'] | Where-Object { [string]$_['Target'] -ieq 'Data/Events/Caldera' -and
        $null -ne $_['Entries']['6951319/'] -and $null -eq $_['When'] })
    Assert-Story ($rows.Count -eq 1) 'Lance summit entry'
    Write-Output 'Volcano verified island entrance, both summit exits, gate, Lance and two Guild targets.'
}
