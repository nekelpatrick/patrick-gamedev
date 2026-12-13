[CmdletBinding()]
param(
    [string]$Path,
    [switch]$Previous,
    [ValidateRange(0, 1000000)]
    [int]$Tail = 200,
    [switch]$Follow,
    [switch]$Errors,
    [string]$Pattern,
    [ValidateRange(0, 200)]
    [int]$Context = 6
)

$ErrorActionPreference = 'Stop'

if (-not $Path) {
    $name = 'Editor.log'
    if ($Previous) { $name = 'Editor-prev.log' }
    # Unity 6000.5 moves the live log into the project's Logs folder after startup
    $Path = Join-Path (Split-Path -Parent $PSScriptRoot) "game\Logs\$name"
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) { $Path = Join-Path $env:LOCALAPPDATA "Unity\Editor\$name" }
}
if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
    Write-Host "Log not found: $Path"
    exit 1
}

$errorRegex = '\b\w*Exception\b(?!\.cs)|\berror CS\d{4}\b|Assertion failed|Compilation failed|compiler errors|\bFatal\b|Crash!!!|^\s*Error\b|\bError:\s|UnityEngine\.Debug:LogError'
$logErrorRegex = 'UnityEngine\.Debug:LogError'
$filter = $null
if ($Pattern) { $filter = $Pattern } elseif ($Errors) { $filter = $errorRegex }
if (-not $filter) { $Context = 0 }

$state = @{ Remaining = 0; Matches = 0; Previous = $null; Shown = $false }
$emit = {
    param($line)
    if (-not $filter) {
        Write-Output $line
        return
    }
    $shown = $false
    if ($line -match $filter) {
        $state.Matches++
        if ($filter -eq $errorRegex -and $line -match $logErrorRegex -and -not $state.Shown -and $null -ne $state.Previous) {
            Write-Output $state.Previous
        }
        Write-Output $line
        $state.Remaining = $Context
        $shown = $true
    } elseif ($state.Remaining -gt 0) {
        if ($line.Trim().Length -eq 0) {
            $state.Remaining = 0
        } else {
            Write-Output "    $line"
            $state.Remaining--
            $shown = $true
        }
    }
    $state.Previous = $line
    $state.Shown = $shown
}

Write-Host "Log: $Path"
if ($Follow) {
    Write-Host 'Following. Ctrl+C to stop.'
    Get-Content -LiteralPath $Path -Tail $Tail -Wait -Encoding UTF8 | ForEach-Object { & $emit $_ }
    exit 0
}

if ($Tail -gt 0) {
    $lines = Get-Content -LiteralPath $Path -Tail $Tail -Encoding UTF8
} else {
    $lines = Get-Content -LiteralPath $Path -Encoding UTF8
}
foreach ($line in $lines) { & $emit $line }

if ($filter) {
    Write-Host ("{0} matching line(s) in the last {1} line(s)." -f $state.Matches, @($lines).Count)
    if ($state.Matches -gt 0) { exit 2 }
}
exit 0
