[CmdletBinding()]
param(
    [string]$ProjectPath,
    [string]$Method = 'PatrickGamedev.Core.Editor.BuildTools.BuildWindows',
    [string]$UnityPath,
    [ValidateRange(1, 1440)]
    [int]$TimeoutMinutes = 40,
    [string]$OutputDir
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
if (-not $ProjectPath) { $ProjectPath = Join-Path $repoRoot 'game' }
if (-not $OutputDir) { $OutputDir = Join-Path $repoRoot 'Artifacts\builds' }
$ProjectPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($ProjectPath).TrimEnd('\')
$OutputDir = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDir).TrimEnd('\')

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

$artifacts = Join-Path $repoRoot 'Artifacts'
New-Item -ItemType Directory -Force -Path $artifacts, $OutputDir | Out-Null
$logFile = Join-Path $artifacts 'build.log'
Remove-Item -LiteralPath $logFile -Force -ErrorAction SilentlyContinue

# Without -quit, a method that returns normally leaves the editor running until timeout.
$unityArgs = @(
    '-batchmode',
    '-quit',
    '-projectPath', "`"$ProjectPath`"",
    '-executeMethod', $Method,
    '-buildOutput', "`"$OutputDir`"",
    '-logFile', "`"$logFile`""
)

Write-Host "Unity:   $UnityPath"
Write-Host "Project: $ProjectPath"
Write-Host "Method:  $Method"
Write-Host "Output:  $OutputDir"
Write-Host "Log:     $logFile"

$buildInfo = Join-Path $OutputDir 'Windows\build-info.txt'
$started = Get-Date
$proc = Start-Process -FilePath $UnityPath -ArgumentList $unityArgs -PassThru
# Touch the handle so ExitCode stays readable after the process exits.
$null = $proc.Handle
if (-not $proc.WaitForExit($TimeoutMinutes * 60 * 1000)) {
    # Kill the tree so child compilers release their locks on Library/.
    Start-Process -FilePath 'taskkill.exe' -ArgumentList '/PID', $proc.Id, '/T', '/F' -WindowStyle Hidden -Wait
    Write-Host "TIMEOUT after $TimeoutMinutes minutes. Log tail:"
    if (Test-Path -LiteralPath $logFile) { Get-Content -LiteralPath $logFile -Tail 40 }
    exit 4
}

if ($proc.ExitCode -eq 0) {
    if ($Method -eq 'PatrickGamedev.Core.Editor.BuildTools.BuildWindows') {
        $info = Get-Item -LiteralPath $buildInfo -ErrorAction SilentlyContinue
        if (-not $info -or $info.PSIsContainer -or $info.LastWriteTime -lt $started) {
            Write-Host "BUILD FAILED: Unity exited 0, but this run wrote no $buildInfo. Log tail:"
            if (Test-Path -LiteralPath $logFile) { Get-Content -LiteralPath $logFile -Tail 40 }
            exit 1
        }
    }
    Write-Host "BUILD OK. Output: $OutputDir"
    exit 0
}

Write-Host "BUILD FAILED (Unity exit $($proc.ExitCode)). Log tail:"
if (Test-Path -LiteralPath $logFile) { Get-Content -LiteralPath $logFile -Tail 40 }
exit 1
