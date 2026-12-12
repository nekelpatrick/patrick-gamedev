param(
    [string]$Exe = '',
    [string]$Out = '',
    [string]$Label = 'run',
    [string]$GameArgs = '',
    [int]$Width = 1920,
    [int]$Height = 1080,
    [double]$Warmup = 5,
    [double]$Seconds = 20,
    [int]$Shots = 3,
    [int]$TimeoutSeconds = 180
)

$repo = Split-Path -Parent $PSScriptRoot
if (-not $Exe) { $Exe = Join-Path $repo 'Artifacts\builds\Windows\game.exe' }
if (-not (Test-Path -LiteralPath $Exe)) {
    Write-Output "No build at $Exe. Run tools\build.ps1 first."
    exit 2
}
if (-not $Out) { $Out = Join-Path $repo ("Artifacts\runs\" + $Label) }
New-Item -ItemType Directory -Force -Path $Out | Out-Null
$perf = Join-Path $Out 'perf.jsonl'
$log = Join-Path $Out 'player.log'
if (Test-Path -LiteralPath $perf) { Remove-Item -LiteralPath $perf }

$inv = [Globalization.CultureInfo]::InvariantCulture
$delay = ($Warmup + 1).ToString($inv)
$interval = ([Math]::Max(1, ($Seconds - 2) / [Math]::Max(1, $Shots))).ToString($inv)
$argList = @(
    '-screen-width', $Width, '-screen-height', $Height, '-screen-fullscreen', '0',
    '-logFile', "`"$log`"",
    '-perf', "`"$perf`"", '-perfLabel', $Label, '-perfWarmup', $Warmup.ToString($inv), '-perfSeconds', $Seconds.ToString($inv), '-perfQuit'
)
if ($Shots -gt 0) {
    $argList += @('-autoshot', "`"$Out`"", '-autoshotDelay', $delay, '-autoshotInterval', $interval, '-autoshotCount', $Shots, '-autoshotKeep')
}
$argList += @($GameArgs -split '\s+' | Where-Object { $_ })

$process = Start-Process -FilePath $Exe -ArgumentList $argList -PassThru
if (-not $process.WaitForExit($TimeoutSeconds * 1000)) {
    Stop-Process -Id $process.Id -Force
    Write-Output "Timed out after $TimeoutSeconds s; the player was stopped."
    exit 3
}

Write-Output "Run folder: $Out"
if (Test-Path -LiteralPath $perf) {
    Get-Content -LiteralPath $perf
} else {
    Write-Output 'No perf.jsonl was written.'
    exit 4
}
$errors = @(Select-String -LiteralPath $log -Pattern 'Exception|error CS|NullReference' -ErrorAction SilentlyContinue)
Write-Output ("Player log errors: " + $errors.Count)
$errors | Select-Object -First 5 | ForEach-Object { $_.Line }
Get-ChildItem -LiteralPath $Out -Filter 'shot-*.png' | ForEach-Object { $_.FullName }
if ($errors.Count -gt 0) { exit 1 }
exit 0
