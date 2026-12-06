param([string]$ValidationPath)
$ErrorActionPreference = 'Stop'
$repoPath = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
if (!$ValidationPath) { $ValidationPath = Join-Path $repoPath '.utmp/DLJ_EquippedUI/Validation' }
foreach ($folder in @('Assets/Runtime','Assets/Tests','Assets/Plugins','Assets/Resources','Packages','ProjectSettings')) {
    New-Item -ItemType Directory -Force -Path (Join-Path $ValidationPath $folder) | Out-Null
}
$sources = @('DLJ','TAE/Agents/HealthModule.cs','TAE/CoreLib/MonoSingleton.cs',
    'TAE/BattleUnit.cs','TAE/Attacker.cs','TAE/Interface/ICommand.cs','TAE/AttackCommand.cs',
    'TAE/Players/PlayerAttack.cs','TAE/Managers/TurnManager.cs','KTH/Parry','KTH/HitEffect',
    'KTH/Boss/KTH_Boss.cs','KTH/Boss/KTH_BossAction.cs','KTH/Boss/KTH_Enemy.cs')
foreach ($source in $sources) {
    $sourcePath = Join-Path $repoPath "Assets/01.Scripts/$source"
    if (Test-Path -LiteralPath $sourcePath -PathType Container) {
        Get-ChildItem -LiteralPath $sourcePath -Filter '*.cs' -Recurse | Where-Object {
            $_.Directory.Name -ne 'RPG' -and $_.Name -notin @('BattleSetup.cs', 'StageFlow.cs', 'StageFlowEditor.cs')
        } | ForEach-Object {
            Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $ValidationPath 'Assets/Runtime') -Force
        }
    } else { Copy-Item -LiteralPath $sourcePath -Destination (Join-Path $ValidationPath 'Assets/Runtime') -Force }
}
Copy-Item -LiteralPath (Join-Path $repoPath 'Assets/Plugins/Demigiant/DOTween/DOTween.dll') -Destination (Join-Path $ValidationPath 'Assets/Plugins') -Force
Copy-Item -Path (Join-Path $repoPath 'Assets/Plugins/Demigiant/DOTween/Modules/*.cs') -Destination (Join-Path $ValidationPath 'Assets/Runtime') -Force
Copy-Item -LiteralPath (Join-Path $repoPath 'ProjectSettings/ProjectVersion.txt') -Destination (Join-Path $ValidationPath 'ProjectSettings') -Force
Copy-Item -LiteralPath (Join-Path $repoPath 'ProjectSettings/ProjectSettings.asset') -Destination (Join-Path $ValidationPath 'ProjectSettings') -Force
foreach ($asset in @('DestructionCracks_DLJ.png','DestructionCracks_DLJ.png.meta',
    'CooldownOverlay_DLJ.png','CooldownOverlay_DLJ.png.meta',
    'PlayerBodySpin_DLJ.png','PlayerBodySpin_DLJ.png.meta',
    'PlayerConfirmPulse_DLJ.shader','PlayerConfirmPulse_DLJ.shader.meta',
    'ParrySuccessOrb_DLJ.png','ParrySuccessOrb_DLJ.png.meta')) {
    Copy-Item -LiteralPath (Join-Path $repoPath "Assets/Resources/$asset") -Destination (Join-Path $ValidationPath 'Assets/Resources') -Force
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'EquippedUITests.cs') -Destination (Join-Path $ValidationPath 'Assets/Tests') -Force
Copy-Item -LiteralPath (Join-Path $repoPath 'Assets/01.Scripts/DLJ/BattleTutorialSO_DLJ.cs.meta') -Destination (Join-Path $ValidationPath 'Assets/Runtime') -Force
Copy-Item -LiteralPath (Join-Path $repoPath 'Assets/04.So/DLJ/Stages/TutorialSO.asset') -Destination (Join-Path $ValidationPath 'Assets') -Force
foreach ($asset in @('UIFocusOutlineCanvas_DLJ.shadergraph', 'UIFocusOutlineCanvas_DLJ.shadergraph.meta',
    'OutlineSample.shadersubgraph', 'OutlineSample.shadersubgraph.meta')) {
    Copy-Item -LiteralPath (Join-Path $repoPath "Assets/05.Shaders/$asset") -Destination (Join-Path $ValidationPath 'Assets') -Force
}
'{"name":"DLJEquipped.Runtime","references":["Unity.2D.Animation.Runtime","Unity.ugui","Unity.TextMeshPro","Unity.Cinemachine","Unity.InputSystem"]}' | Set-Content -LiteralPath (Join-Path $ValidationPath 'Assets/Runtime/DLJEquipped.Runtime.asmdef') -Encoding ascii
'{"name":"DLJEquipped.Tests","references":["DLJEquipped.Runtime","Unity.ugui","Unity.2D.Animation.Runtime","Unity.TextMeshPro","Unity.InputSystem"],"optionalUnityReferences":["TestAssemblies"]}' | Set-Content -LiteralPath (Join-Path $ValidationPath 'Assets/Tests/DLJEquipped.Tests.asmdef') -Encoding ascii
'{"dependencies":{"com.unity.2d.animation":"13.0.5","com.unity.cinemachine":"3.1.7","com.unity.inputsystem":"1.19.0","com.unity.render-pipelines.universal":"17.3.0","com.unity.ugui":"2.0.0","com.unity.test-framework":"1.6.0","com.unity.modules.physics2d":"1.0.0","com.unity.modules.audio":"1.0.0","com.unity.modules.particlesystem":"1.0.0"}}' | Set-Content -LiteralPath (Join-Path $ValidationPath 'Packages/manifest.json') -Encoding ascii
$resultPath = Join-Path $ValidationPath 'results.xml'
$logPath = Join-Path $ValidationPath 'editor.log'
if (Test-Path -LiteralPath $resultPath) { Remove-Item -LiteralPath $resultPath }
$arguments = @('-batchmode','-nographics','-projectPath',"`"$ValidationPath`"",'-runTests','-testPlatform','PlayMode','-testResults',"`"$resultPath`"",'-logFile',"`"$logPath`"")
$process = Start-Process -FilePath 'C:/Program Files/Unity/Hub/Editor/6000.3.20f1/Editor/Unity.exe' -ArgumentList $arguments -WindowStyle Hidden -PassThru
$process.WaitForExit()
if (!(Test-Path -LiteralPath $resultPath)) {
    Get-Content -LiteralPath $logPath -Tail 70
    throw "Unity did not produce results (exit $($process.ExitCode))"
}
[xml]$results = Get-Content -LiteralPath $resultPath
$summary = $results.'test-run'
Write-Output "Result=$($summary.result) Total=$($summary.total) Passed=$($summary.passed) Failed=$($summary.failed)"
foreach ($failure in $results.SelectNodes('//test-case[@result="Failed"]')) {
    Write-Output "$($failure.fullname): $($failure.failure.message.InnerText)"
}
if ($process.ExitCode -ne 0 -or $summary.failed -ne '0' -or $summary.total -eq '0') { throw "Equipped UI tests failed. See $resultPath" }
