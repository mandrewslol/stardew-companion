# Use the two Cecil readers already open in StoryAudit. No NPC lookup,
# relationship queries, patch registration or proposal is executed.
function Assert-FriendshipEvidence($game) {
    $utility = $game.MainModule.GetType('StardewValley.Utility')
    # Perfection reads the character definition for each counted person.
    $score = ($utility.Methods | Where-Object Name -CEQ 'getMaxedFriendshipPercent').Body.Instructions
    $candidate = $score | Where-Object Offset -EQ 0x62
    $ten = $candidate.Next.Next
    $eight = $ten.Next.Next
    Assert-Story ($candidate.OpCode.Name -ceq 'ldfld' -and $candidate.Operand.DeclaringType.Name -ceq 'CharacterData' -and
        $candidate.Operand.Name -ceq 'CanBeRomanced' -and $candidate.Next.OpCode.Name -ceq 'brtrue.s' -and
        $candidate.Next.Operand.Offset -eq $eight.Offset -and $eight.OpCode.Name -ceq 'ldc.i4.8' -and
        $ten.OpCode.Name -ceq 'ldc.i4.s' -and $ten.Operand -eq 10 -and $ten.Next.OpCode.Name -ceq 'br.s' -and
        $ten.Next.Operand.Offset -eq $eight.Next.Offset -and $eight.Next.OpCode.Name -ceq 'ldc.i4' -and
        $eight.Next.Operand -eq 250 -and $eight.Next.Next.OpCode.Name -ceq 'mul') 'Perfection friendship points'

    # The personal limit reads the live NPC and the farmer's relationship.
    $cap = ($utility.Methods | Where-Object Name -CEQ 'GetMaximumHeartsForCharacter').Body.Instructions
    $base = $cap | Where-Object Offset -EQ 0x05
    $datable = $cap | Where-Object Offset -EQ 0x13
    $married = $cap | Where-Object Offset -EQ 0x3b
    $dating = $cap | Where-Object Offset -EQ 0x48
    Assert-Story ($base.OpCode.Name -ceq 'ldc.i4.s' -and $base.Operand -eq 10 -and
        $datable.OpCode.Name -ceq 'ldfld' -and $datable.Operand.DeclaringType.Name -ceq 'NPC' -and
        $datable.Operand.Name -ceq 'datable' -and $datable.Next.Next.OpCode.Name -ceq 'brfalse.s' -and
        $datable.Next.Next.Next.OpCode.Name -ceq 'ldc.i4.8') 'Live friendship heart limit'
    Assert-Story ($married.Operand.DeclaringType.Name -ceq 'Friendship' -and $married.Operand.Name -ceq 'IsMarried' -and
        $married.Next.OpCode.Name -ceq 'brfalse.s' -and $married.Next.Next.Operand -eq 14 -and
        $dating.Operand.DeclaringType.Name -ceq 'Friendship' -and $dating.Operand.Name -ceq 'IsDating' -and
        $dating.Next.OpCode.Name -ceq 'brfalse.s' -and $dating.Next.Next.Operand -eq 10) 'Spouse and dating heart limits'
}

function Assert-ProposalEvidence($assembly) {
    $patcher = $assembly.MainModule.GetTypes() | Where-Object Name -CEQ 'Patcher'
    $dates = $assembly.MainModule.GetTypes() | Where-Object Name -CEQ 'Dateables'
    Assert-MethodEvidence $patcher 'PerformPatching' @("call $($dates.FullName)::ApplyPatch")
    Assert-MethodEvidence $dates 'ApplyPatch' @('ldstr engagementResponse','ldstr NPC_engagementResponse_Prefix')
    $body = ($dates.Methods | Where-Object Name -CEQ 'NPC_engagementResponse_Prefix').Body.Instructions
    $name = $body | Where-Object Offset -EQ 0x70
    $master = $name.Next.Next.Next
    $flag = $master.Next.Next
    Assert-Story ($name.OpCode.Name -ceq 'ldstr' -and $name.Operand -ceq 'Kiarra' -and
        $name.Next.Operand.Name -ceq 'op_Equality' -and $name.Next.Next.OpCode.Name -ceq 'brfalse.s' -and
        $master.Operand.DeclaringType.Name -ceq 'Game1' -and $master.Operand.Name -ceq 'get_MasterPlayer' -and
        $master.Next.OpCode.Name -ceq 'ldfld' -and $master.Next.Operand.DeclaringType.Name -ceq 'Farmer' -and
        $master.Next.Operand.Name -ceq 'eventsSeen' -and $flag.OpCode.Name -ceq 'ldstr' -and
        $flag.Operand -ceq '502261' -and $flag.Next.Operand.Name -ceq 'Contains' -and
        $flag.Next.Next.OpCode.Name -ceq 'brfalse.s') 'Kiarra proposal checks the host ceremony'
    $message = $body | Where-Object Offset -EQ 0xb3
    $show = $body | Where-Object Offset -EQ 0xcd
    Assert-Story ($message.Operand -ceq 'Kiarra.RejectProposal' -and $show.Operand.DeclaringType.Name -ceq 'Game1' -and
        $show.Operand.Name -ceq 'drawDialogue' -and $show.Next.OpCode.Name -ceq 'ldc.i4.0' -and
        $show.Next.Next.OpCode.Name -ceq 'ret' -and $show.Next.Next.Next.OpCode.Name -ceq 'ldc.i4.1' -and
        $show.Next.Next.Next.Next.OpCode.Name -ceq 'ret') 'Kiarra refusal suppresses the original proposal'
}
