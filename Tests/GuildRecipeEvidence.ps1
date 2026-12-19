# Installed AGE metadata only. No event execution or changes to the story inventory.
function Assert-GuildRecipeEvidence([string]$root) {
    $manifest = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root 'manifest.json'))) 'Guild manifest'
    Assert-Story ([string]$manifest['UniqueID'] -ceq 'supert.adventureguildexpanded' -and
        [string]$manifest['Version'] -ceq '2.3.2') 'Guild recipe release'
    $pack = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root 'content.json'))) 'Guild content'
    $includes = New-StringSet
    foreach ($patch in $pack['Changes']) {
        $file = [string]$patch['FromFile']
        if ($file -cnotin 'Data/recipes.json','Data/Events/events.json') { continue }
        Assert-Story ($includes.Add($file) -and [string]$patch['Action'] -ceq 'Include' -and
            $null -eq $patch['When'] -and $null -eq $patch['Enabled']) "Guild include $file"
    }
    Assert-Story ($includes.Count -eq 2) 'Guild recipe and event includes'

    # The two restoration conditions are separate overrides of a false default.
    $gates = @('IsCommunityCenterComplete','IsJojaMartComplete')
    $index = 0
    foreach ($token in $pack['DynamicTokens']) {
        if ([string]$token['Name'] -ine 'ccOrjoja') { continue }
        $when = $token['When']
        if ($index -eq 0) {
            Assert-Story ($null -eq $when -and [string]$token['Value'] -ceq 'false') 'Guild restoration default'
        } else {
            Assert-Story ($index -le 2 -and [string]$token['Value'] -ceq 'true' -and @($when.Properties()).Count -eq 1 -and
                [string]$when[$gates[$index-1]] -ceq 'true') "Guild restoration alternative $index"
        }
        $index++
    }
    Assert-Story ($index -eq 3) 'both Guild restoration alternatives'

    $ingredients = @{
        supert_LifeEssence     = @{ '72'=1; '268'=1; '422'=1 }
        supert_SlimeSoul       = @{ supert_SlimeGem=10; supert_LifeEssence=1 }
        supert_FrozenSlimeSoul = @{ supert_SlimeSoul=1; '84'=1; '380'=5 }
        supert_FireSlimeSoul   = @{ supert_SlimeSoul=1; '82'=1; '384'=5 }
        supert_SlimeHeartSeeds = @{ '766'=25; '390'=10 }
        supert_TrueSlimeEnergy = @{ supert_SlimeSoul=1; supert_FrozenSlimeSoul=1; supert_FireSlimeSoul=1; '386'=5 }
    }
    $recipes = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root 'Data/recipes.json'))) 'Guild recipes'
    $patch = $recipes['Changes'][0]
    Assert-Story ($recipes['Changes'].Count -eq 1 -and [string]$patch['Action'] -ceq 'EditData' -and
        [string]$patch['Target'] -ceq 'Data/CraftingRecipes' -and $null -eq $patch['When'] -and
        $null -eq $patch['Enabled'] -and @($patch['Entries'].Properties()).Count -eq $ingredients.Count) 'six Guild crafts'
    foreach ($row in $patch['Entries'].Properties()) {
        $name = $row.Name
        $fields = $row.Value.ToString().Split('/')
        Assert-Story ($ingredients.Keys -ccontains $name -and $fields.Length -eq 5 -and $fields[1] -ceq 'Field' -and
            $fields[2] -ceq $name -and $fields[3] -ceq 'false' -and $fields[4] -ceq 'none') "Guild object recipe $name"
        $parts = $fields[0].Split(' ')
        $seen = New-StringSet
        $expected = $ingredients[$name]
        Assert-Story ($parts.Length -eq 2 * $expected.Count) "Guild ingredient count $name"
        for ($i=0; $i -lt $parts.Length; $i+=2) {
            $item = $parts[$i]
            Assert-Story ($seen.Add($item) -and $expected.Keys -ccontains $item -and
                $parts[$i+1] -ceq [string]$expected[$item]) "Guild ingredient $item for $name"
        }
    }

    # Check the answer scripts separately from the entrance. The recovery
    # keys require the opposite ending and all eight personal heart scenes.
    $wing = 'Custom_GE_MonsterResearchWing'
    $hearts = '/y 2/e 8280006/e 8280001/e 8280005/e 8280004/e 8280015/e 8280002/e 8280012/e 8280014'
    $scenes = @{
        '9280006/i supert_SlimeGem' = @{ Map=$wing; Gates=@('HasActiveQuest: currentPlayer |contains=9280005'); Steps=@('removeQuest 9280005') }
        '9280007/e 9280006' = @{ Map='Farm'; Gates=@('HasSeenEvent: currentPlayer |contains=9280006')
            Grants='supert_LifeEssence,supert_SlimeSoul'; Steps=@('addQuest 9280006') }
        '9280008/e 9280006/i supert_SlimeSoul' = @{ Map=$wing; Steps=@('removeQuest 9280006','removeItem supert_SlimeSoul') }
        '9280008_gabe' = @{ Map=$wing; Grants='supert_FrozenSlimeSoul,supert_FireSlimeSoul'; Steps=@('mailReceived choseGabriel','addQuest 92800071') }
        '9280008_zinnia' = @{ Map=$wing; Steps=@('mailReceived choseZinnia','addQuest 92800072') }
        '9280016/n choseZinnia/e 9280015/f Silly 2000/t 600 1200/w sunny' = @{ Map='Farm'; Steps=@('addQuest 928000112') }
        '9280017/e 9280016/t 600 2000/f Silly 2000/w sunny' = @{ Map='Town'; Grants='supert_SlimeHeartSeeds'; Steps=@('removeQuest 928000112') }
        '9280018' = @{ Map='Farm'; Gates=@('HasActiveQuest: currentPlayer |contains=92800091'); Steps=@('addQuest 928000101') }
        '9280019/e 9280018' = @{ Map=$wing; Grants='supert_TrueSlimeEnergy'; Steps=@('removeQuest 928000101','addQuest 928000111') }
        '9280021/e 9280020' = @{ Map='Sewer'; Gates=@('HasActiveQuest: currentPlayer |contains=928000151','sewerChanges'); Steps=@('removeQuest 928000151') }
        "9280027/e 9280017$hearts" = @{ Map='Farm'; Gates=@('ccOrjoja'); Grants='supert_FireSlimeSoul,supert_FrozenSlimeSoul,supert_TrueSlimeEnergy' }
        "9280028/e 9280021$hearts" = @{ Map='Farm'; Gates=@('ccOrjoja'); Grants='supert_SlimeHeartSeeds' }
        '8280007/e 8280004/e 8280005/f Zinnia 3500/O Zinnia/t 600 900' = @{ Map='Farm'; Grants='supert_LifeEssence'; Steps=@('addQuest 8280007') }
    }
    $events = Read-CompanionPackJson ([IO.File]::ReadAllText((Join-Path $root 'Data/Events/events.json'))) 'Guild events'
    $found = New-StringSet
    foreach ($patch in $events['Changes']) {
        if ([string]$patch['Target'] -inotlike 'Data/Events/*' -or $null -eq $patch['Entries']) { continue }
        foreach ($row in $patch['Entries'].Properties()) {
            $key = $row.Name
            $body = $row.Value.ToString()
            if ($scenes.Keys -cnotcontains $key -and $body -inotlike '*addCraftingRecipe*') { continue }
            $scene = $scenes[$key]
            Assert-Story ($scenes.Keys -ccontains $key -and $found.Add($key) -and [string]$patch['Action'] -ceq 'EditData' -and
                $null -eq $patch['Enabled'] -and [string]$patch['Target'] -ceq ('Data/Events/' + $scene.Map)) "Guild grant source $key"
            $when = $patch['When']
            $outer = if ($null -eq $when) { 0 } else { @($when.Properties()).Count }
            Assert-Story ($outer -eq $scene.Gates.Count) "Guild outer gate count $key"
            foreach ($gate in $scene.Gates) { Assert-Story ([string]$when[$gate] -ceq 'true') "Guild outer gate $key" }
            $commands = $body.Split('/')
            foreach ($step in $scene.Steps) { Assert-Story ($commands -ccontains $step) "Guild handoff $key" }
            if ($key.StartsWith('9280008/')) {
                Assert-Story ($body.Contains('(break)switchEvent 9280008_gabe(break)switchEvent 9280008_zinnia') -and
                    $null -ne $patch['Entries']['9280008_gabe'] -and $null -ne $patch['Entries']['9280008_zinnia']) 'Guild research alternatives'
            }
            $grants = [Collections.Generic.List[string]]::new()
            foreach ($command in $commands) {
                if ($command -cmatch '^addCraftingRecipe (\S+)$') { $grants.Add($Matches[1]) }
            }
            Assert-Story (($grants -join ',') -ceq [string]$scene.Grants) "Guild recipe grants $key"
        }
    }
    Assert-Story ($found.Count -eq $scenes.Count) 'Guild grant and prerequisite scene coverage'
}
