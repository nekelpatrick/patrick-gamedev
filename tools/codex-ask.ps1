param(
    [Parameter(Mandatory = $true)]
    [string]$PromptFile,
    [Parameter(Mandatory = $true)]
    [string]$Out,
    [string]$Model = 'gpt-5.6-sol',
    [string]$Effort = 'ultra',
    [string]$Root = '',
    [string[]]$Image = @(),
    [string]$ImageList = ''
)

$ErrorActionPreference = 'Stop'
if ($Root -eq '') {
    $Root = Split-Path -Parent $PSScriptRoot
}
if (-not (Test-Path -LiteralPath $PromptFile)) {
    Write-Host "codex-ask: prompt file not found: $PromptFile"
    exit 2
}
if ($ImageList -ne '') {
    if (-not (Test-Path -LiteralPath $ImageList)) {
        Write-Host "codex-ask: image list not found: $ImageList"
        exit 2
    }
    $Image = @($Image) + @(Get-Content -LiteralPath $ImageList -Encoding UTF8 | Where-Object { $_.Trim() -ne '' })
}
if (-not (Get-Command codex -ErrorAction SilentlyContinue)) {
    Write-Host 'codex-ask: the codex CLI is not on PATH'
    exit 3
}

$outFull = [System.IO.Path]::GetFullPath($Out)
$outDir = Split-Path -Parent $outFull
if (-not (Test-Path -LiteralPath $outDir)) {
    New-Item -ItemType Directory -Force -Path $outDir | Out-Null
}
$log = [System.IO.Path]::ChangeExtension($outFull, '.log')
if (Test-Path -LiteralPath $outFull) {
    Remove-Item -LiteralPath $outFull -Force
}

$codexArgs = @('exec', '-m', $Model, '-c', ('model_reasoning_effort=' + $Effort), '-s', 'read-only', '-C', $Root, '--color', 'never', '-o', $outFull)
foreach ($img in $Image) {
    $codexArgs += @('-i', [System.IO.Path]::GetFullPath($img))
}
$codexArgs += '-'

$utf8 = New-Object System.Text.UTF8Encoding($false)
$OutputEncoding = $utf8
[Console]::OutputEncoding = $utf8
$prompt = [System.IO.File]::ReadAllText([System.IO.Path]::GetFullPath($PromptFile), $utf8)
$started = Get-Date
$ErrorActionPreference = 'Continue'
$prompt | & codex @codexArgs *> $log
$code = $LASTEXITCODE
$seconds = [int]((Get-Date) - $started).TotalSeconds

if ($code -ne 0) {
    Write-Host ('codex-ask: codex exited {0} after {1} s, log {2}' -f $code, $seconds, $log)
    exit 1
}
if (-not (Test-Path -LiteralPath $outFull)) {
    Write-Host ('codex-ask: no answer written after {0} s, log {1}' -f $seconds, $log)
    exit 1
}
Write-Host ('codex-ask: {0} at {1} effort, {2} s, answer in {3}' -f $Model, $Effort, $seconds, $outFull)
exit 0
