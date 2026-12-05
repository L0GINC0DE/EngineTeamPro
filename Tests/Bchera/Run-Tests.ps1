param([string]$ValidationPath)
$ErrorActionPreference = 'Stop'
$repoPath = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
if (!$ValidationPath) { $ValidationPath = Join-Path $repoPath '.utmp/Bchera/Validation' }
New-Item -ItemType Directory -Force $ValidationPath | Out-Null
foreach ($folder in @('Assets', 'Packages', 'ProjectSettings')) {
    Copy-Item -LiteralPath (Join-Path $repoPath $folder) -Destination $ValidationPath -Recurse -Force
}
$testPath = Join-Path $ValidationPath 'Assets/BcheraTests'
New-Item -ItemType Directory -Force $testPath | Out-Null
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'BcheraUITests.cs') -Destination $testPath -Force
'{"name":"Bchera.Tests","references":["Bchera.UI","Unity.ugui","Unity.TextMeshPro","Unity.InputSystem","Unity.InputSystem.TestFramework"],"optionalUnityReferences":["TestAssemblies"]}' |
    Set-Content -LiteralPath (Join-Path $testPath 'Bchera.Tests.asmdef') -Encoding utf8
$unity = 'C:/Program Files/Unity/Hub/Editor/6000.3.20f1/Editor/Unity.exe'
$buildLog = Join-Path $ValidationPath 'build.log'
$buildArgs = @('-batchmode', '-nographics', '-quit', '-projectPath', "`"$ValidationPath`"", '-executeMethod', 'Bchera.Editor.BcheraUIBuilder.Build', '-logFile', "`"$buildLog`"")
$process = Start-Process -FilePath $unity -ArgumentList $buildArgs -WindowStyle Hidden -PassThru
$process.WaitForExit()
if ($process.ExitCode -ne 0) { Get-Content -LiteralPath $buildLog -Tail 60; throw 'Bchera UI generation failed.' }
$resultPath = Join-Path $ValidationPath 'results.xml'
$testLog = Join-Path $ValidationPath 'tests.log'
if (Test-Path -LiteralPath $resultPath) { Remove-Item -LiteralPath $resultPath }
$testArgs = @('-batchmode', '-projectPath', "`"$ValidationPath`"", '-runTests', '-testPlatform', 'PlayMode', '-testFilter', 'BcheraUITests', '-testResults', "`"$resultPath`"", '-logFile', "`"$testLog`"", '-screen-width', '1280', '-screen-height', '720')
$process = Start-Process -FilePath $unity -ArgumentList $testArgs -WindowStyle Hidden -PassThru
$process.WaitForExit()
if (!(Test-Path -LiteralPath $resultPath)) { Get-Content -LiteralPath $testLog -Tail 60; throw 'Unity did not produce test results.' }
[xml]$results = Get-Content -LiteralPath $resultPath
$summary = $results.'test-run'
Write-Output "Result=$($summary.result) Total=$($summary.total) Passed=$($summary.passed) Failed=$($summary.failed)"
foreach ($failure in $results.SelectNodes('//test-case[@result="Failed"]')) {
    Write-Output "$($failure.fullname): $($failure.failure.message.InnerText)"
}
if ($process.ExitCode -ne 0 -or $summary.failed -ne '0' -or $summary.total -eq '0') { throw "Bchera tests failed. See $resultPath" }
