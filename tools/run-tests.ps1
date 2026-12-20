[CmdletBinding()]
param(
    [string]$ProjectPath,
    [ValidateSet('EditMode', 'PlayMode')]
    [string]$Platform = 'EditMode',
    [string]$UnityPath,
    [ValidateRange(1, 1440)]
    [int]$TimeoutMinutes = 30,
    [string]$Filter
)

$ErrorActionPreference = 'Stop'
if ($Platform -eq 'PlayMode') { $Platform = 'PlayMode' } else { $Platform = 'EditMode' }
$repoRoot = Split-Path -Parent $PSScriptRoot
if (-not $ProjectPath) { $ProjectPath = Join-Path $repoRoot 'game' }
$ProjectPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($ProjectPath).TrimEnd('\')

$versionFile = Join-Path $ProjectPath 'ProjectSettings\ProjectVersion.txt'
if (-not (Test-Path -LiteralPath $versionFile)) {
    Write-Host "No Unity project at $ProjectPath. Clone with Git LFS and check the path."
    exit 3
}

$versionLine = @(Get-Content -LiteralPath $versionFile) | Where-Object { $_ -match '^m_EditorVersion:' } | Select-Object -First 1
if (-not $versionLine) {
    Write-Host "No m_EditorVersion in $versionFile."
    exit 3
}
$version = ($versionLine -split ':', 2)[1].Trim()

if ($UnityPath) {
    if (-not (Test-Path -LiteralPath $UnityPath -PathType Leaf)) {
        Write-Host "Unity editor not found at $UnityPath."
        exit 3
    }
} else {
    $UnityPath = @(
        $env:UNITY_EDITOR_PATH,
        "C:\Program Files\Unity\Hub\Editor\$version\Editor\Unity.exe",
        "$env:USERPROFILE\Unity\Hub\Editor\$version\Editor\Unity.exe"
    ) | Where-Object { $_ -and (Test-Path -LiteralPath $_ -PathType Leaf) } | Select-Object -First 1
    if (-not $UnityPath) {
        Write-Host "Unity $version not found. Set UNITY_EDITOR_PATH or pass -UnityPath."
        exit 3
    }
}

$artifacts = Join-Path $repoRoot "Artifacts\tests\$Platform"
New-Item -ItemType Directory -Force -Path $artifacts | Out-Null
$resultsXml = Join-Path $artifacts 'results.xml'
$logFile = Join-Path $artifacts 'test.log'
Remove-Item -LiteralPath $resultsXml, $logFile -Force -ErrorAction SilentlyContinue
if (Test-Path -LiteralPath $resultsXml) {
    Write-Host "Could not delete the previous $resultsXml, so this run's results could not be told apart from it."
    exit 3
}

# Never add -quit: it ends the test run early. The runner exits on its own.
$unityArgs = @(
    '-batchmode',
    '-projectPath', "`"$ProjectPath`"",
    '-runTests',
    '-testPlatform', $Platform,
    '-testResults', "`"$resultsXml`"",
    '-logFile', "`"$logFile`""
)
if ($Filter) { $unityArgs += @('-testFilter', "`"$Filter`"") }

Write-Host "Unity:    $UnityPath"
Write-Host "Project:  $ProjectPath"
Write-Host "Platform: $Platform"
if ($Filter) { Write-Host "Filter:   $Filter" }
Write-Host "Log:      $logFile"

$proc = Start-Process -FilePath $UnityPath -ArgumentList $unityArgs -WindowStyle Hidden -PassThru
# Touch the handle so ExitCode stays readable after the process exits.
$null = $proc.Handle
if (-not $proc.WaitForExit($TimeoutMinutes * 60 * 1000)) {
    # Kill the tree so child compilers release their locks on Library/.
    Start-Process -FilePath 'taskkill.exe' -ArgumentList '/PID', $proc.Id, '/T', '/F' -WindowStyle Hidden -Wait
    Write-Host "TIMEOUT after $TimeoutMinutes minutes. Log tail:"
    if (Test-Path -LiteralPath $logFile) { Get-Content -LiteralPath $logFile -Tail 40 }
    exit 4
}
$unityExit = $proc.ExitCode

if (-not (Test-Path -LiteralPath $resultsXml)) {
    Write-Host "No results.xml produced (Unity exit $unityExit). Log tail:"
    if (Test-Path -LiteralPath $logFile) { Get-Content -LiteralPath $logFile -Tail 60 }
    exit 3
}

$xml = New-Object System.Xml.XmlDocument
try {
    $xml.Load($resultsXml)
} catch {
    Write-Host "results.xml is not valid XML (Unity exit $unityExit): $($_.Exception.Message)"
    exit 3
}
$run = $xml.SelectSingleNode('/test-run')
if (-not $run) {
    Write-Host "results.xml has no test-run element (Unity exit $unityExit)."
    exit 3
}

$total = [int]$run.GetAttribute('total')
$passed = [int]$run.GetAttribute('passed')
$failed = [int]$run.GetAttribute('failed')
$skipped = [int]$run.GetAttribute('skipped')
Write-Host ("RESULT {0}: {1}, total {2}, passed {3}, failed {4}, skipped {5}, duration {6}s (Unity exit {7})" -f
    $Platform, $run.GetAttribute('result'), $total, $passed, $failed, $skipped, $run.GetAttribute('duration'), $unityExit)
Write-Host "Results:  $resultsXml"

if ($failed -gt 0) {
    foreach ($case in $xml.SelectNodes("//test-case[@result='Failed']")) {
        Write-Host ("FAILED: {0}" -f $case.GetAttribute('fullname'))
        $msg = $case.SelectSingleNode('failure/message')
        if ($msg) { Write-Host ("        {0}" -f $msg.InnerText.Trim()) }
    }
    exit 2
}
if ($total -eq 0) {
    Write-Host 'Zero tests ran. Treating as run error.'
    exit 3
}
if ($unityExit -ne 0) {
    Write-Host "Unity exited $unityExit although results.xml shows no failures. Treating as run error."
    exit 3
}
exit 0
