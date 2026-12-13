[CmdletBinding()]
param(
    [Parameter(Mandatory = $true, Position = 0)]
    [string]$Name,
    [switch]$Manual,
    [switch]$List,
    [ValidateRange(1, 1000)]
    [int]$Max = 40,
    [string]$EditorVersion
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot

function Get-UnityVersionKey {
    param([string]$Version)
    if ($Version -match '^(\d+)\.(\d+)\.(\d+)([a-z])(\d+)') {
        return '{0:D6}.{1:D6}.{2:D6}{3}{4:D6}' -f [int]$Matches[1], [int]$Matches[2], [int]$Matches[3], $Matches[4], [int]$Matches[5]
    }
    return $Version
}
$hubRoot = 'C:\Program Files\Unity\Hub\Editor'

if (-not $EditorVersion) {
    $versionFile = Join-Path $repoRoot 'game\ProjectSettings\ProjectVersion.txt'
    if (Test-Path -LiteralPath $versionFile) {
        $line = @(Get-Content -LiteralPath $versionFile) | Where-Object { $_ -match '^m_EditorVersion:' } | Select-Object -First 1
        if ($line) { $EditorVersion = ($line -split ':', 2)[1].Trim() }
        if (-not $EditorVersion) {
            Write-Host "$versionFile has no m_EditorVersion value, so the project's docs version is unknown. Pass -EditorVersion."
            exit 3
        }
    }
}
if (-not $EditorVersion) {
    $candidate = Get-ChildItem -LiteralPath $hubRoot -Directory -ErrorAction SilentlyContinue |
        Where-Object { Test-Path -LiteralPath (Join-Path $_.FullName 'Editor\Data\Documentation\en') } |
        Sort-Object { Get-UnityVersionKey $_.Name } -Descending | Select-Object -First 1
    if ($candidate) { $EditorVersion = $candidate.Name }
}
if (-not $EditorVersion) {
    Write-Host "No Unity editor with the Documentation module found under $hubRoot."
    exit 3
}

$section = 'ScriptReference'
if ($Manual) { $section = 'Manual' }
$docRoot = Join-Path $hubRoot "$EditorVersion\Editor\Data\Documentation\en\$section"
if (-not (Test-Path -LiteralPath $docRoot)) {
    Write-Host "Offline docs not installed for $EditorVersion ($docRoot). Add the Documentation module in Unity Hub."
    exit 3
}

$exact = Join-Path $docRoot ($Name + '.html')
if ($List -or -not (Test-Path -LiteralPath $exact -PathType Leaf)) {
    $pattern = '*' + $Name + '*.html'
    $hits = @(Get-ChildItem -LiteralPath $docRoot -Filter $pattern -File | Sort-Object { $_.BaseName.Length }, BaseName)
    if ($hits.Count -eq 0) {
        Write-Host "No $section page matches '$Name' in $EditorVersion."
        exit 2
    }
    Write-Host ("{0} {1} page(s) match '{2}' in {3}:" -f $hits.Count, $section, $Name, $EditorVersion)
    $hits | Select-Object -First $Max | ForEach-Object { Write-Output $_.BaseName }
    if (-not $List) { exit 2 }
    exit 0
}

$html = [IO.File]::ReadAllText($exact, [Text.Encoding]::UTF8)
$start = $html.IndexOf('id="content-wrap"')
if ($start -lt 0) { $start = 0 }
$end = $html.IndexOf('<div class="footer-wrapper">', $start)
if ($end -lt 0) { $end = $html.Length }
$body = $html.Substring($start, $end - $start)
$body = [regex]::Replace($body, '(?s)<div class="suggest">.*?Cancel</a>', '')
$body = [regex]::Replace($body, '(?s)<(script|style)\b.*?</\1>', '')
$body = [regex]::Replace($body, '(?i)<br\s*/?>|</(p|div|h\d|li|tr|pre|table|ul|ol)>', "`n")
$body = [regex]::Replace($body, '(?i)<h(\d)[^>]*>', "`n## ")
$body = [regex]::Replace($body, '<[^>]+>', '')
$body = [Net.WebUtility]::HtmlDecode($body)

$out = New-Object System.Collections.Generic.List[string]
$blank = $false
foreach ($raw in ($body -split "`r?`n")) {
    $line = $raw.TrimEnd()
    if ($line -match '^\s*(Leave feedback|id="content-wrap" class="content-wrap">)\s*$') { continue }
    if ($line.Trim().Length -eq 0) {
        if (-not $blank -and $out.Count -gt 0) { $out.Add('') }
        $blank = $true
        continue
    }
    $blank = $false
    $out.Add($line)
}
Write-Output ("Unity {0} {1}: {2}" -f $EditorVersion, $section, $Name)
Write-Output ("Source: {0}" -f $exact)
$out | ForEach-Object { Write-Output $_ }
exit 0
