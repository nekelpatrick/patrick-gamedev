[CmdletBinding()]
param(
    [string]$UnityYamlMergePath
)

$ErrorActionPreference = 'Stop'
$RepoRoot = Split-Path -Parent $PSScriptRoot

function Get-GitConfigValue {
    param([string]$Scope, [string]$Key)
    $value = & git -C $RepoRoot config $Scope --get $Key
    if ($LASTEXITCODE -ne 0) { return $null }
    return ($value | Select-Object -Last 1)
}

function Set-GitConfigValue {
    param([string]$Scope, [string]$Key, [string]$Value)
    if ((Get-GitConfigValue -Scope $Scope -Key $Key) -ceq $Value) { return $false }
    & git -C $RepoRoot config $Scope $Key $Value
    if ($LASTEXITCODE -ne 0) { throw "git config $Scope $Key failed (exit $LASTEXITCODE)" }
    return $true
}

function Resolve-YamlMergePath {
    if ($UnityYamlMergePath) {
        if (Test-Path -LiteralPath $UnityYamlMergePath -PathType Leaf) { return (Resolve-Path -LiteralPath $UnityYamlMergePath).ProviderPath }
        Write-Warning "-UnityYamlMergePath not found: $UnityYamlMergePath"
        return $null
    }

    if ($env:UNITY_EDITOR_PATH) {
        $editorDir = $env:UNITY_EDITOR_PATH
        if (Test-Path -LiteralPath $editorDir -PathType Leaf) { $editorDir = Split-Path -Parent $editorDir }
        $candidate = Join-Path $editorDir 'Data\Tools\UnityYAMLMerge.exe'
        if (Test-Path -LiteralPath $candidate -PathType Leaf) { return $candidate }
        Write-Warning "UNITY_EDITOR_PATH is set but $candidate does not exist. Falling back to Hub editors."
    }

    $hubRoots = @(
        (Join-Path $env:ProgramFiles 'Unity\Hub\Editor'),
        (Join-Path $env:USERPROFILE 'Unity\Hub\Editor')
    ) | Where-Object { Test-Path -LiteralPath $_ -PathType Container }

    $projectVersion = Join-Path $RepoRoot 'game\ProjectSettings\ProjectVersion.txt'
    if (Test-Path -LiteralPath $projectVersion -PathType Leaf) {
        $version = $null
        foreach ($line in Get-Content -LiteralPath $projectVersion) {
            if ($line -match '^m_EditorVersion:\s*(\S+)') { $version = $Matches[1]; break }
        }
        if ($version) {
            foreach ($root in $hubRoots) {
                $candidate = Join-Path $root "$version\Editor\Data\Tools\UnityYAMLMerge.exe"
                if (Test-Path -LiteralPath $candidate -PathType Leaf) { return $candidate }
            }
            Write-Warning "Unity $version from game/ProjectSettings/ProjectVersion.txt is not installed. Using the newest installed editor."
        }
    }

    $installed = foreach ($root in $hubRoots) {
        foreach ($dir in Get-ChildItem -LiteralPath $root -Directory) {
            $m = [regex]::Match($dir.Name, '^(\d+)\.(\d+)\.(\d+)([a-z])(\d+)')
            if (-not $m.Success) { continue }
            $exe = Join-Path $dir.FullName 'Editor\Data\Tools\UnityYAMLMerge.exe'
            if (-not (Test-Path -LiteralPath $exe -PathType Leaf)) { continue }
            [pscustomobject]@{
                Exe     = $exe
                Version = [version]('{0}.{1}.{2}' -f $m.Groups[1].Value, $m.Groups[2].Value, $m.Groups[3].Value)
                Stage   = $m.Groups[4].Value
                Build   = [int]$m.Groups[5].Value
            }
        }
    }
    $newest = $installed | Sort-Object Version, Stage, Build -Descending | Select-Object -First 1
    if ($newest) { return $newest.Exe }
    return $null
}

if (-not (Get-Command git -ErrorAction SilentlyContinue)) {
    Write-Host 'git not found on PATH.'
    exit 1
}
$null = & git -C $RepoRoot rev-parse --show-toplevel
if ($LASTEXITCODE -ne 0) {
    Write-Host "Not a git repository: $RepoRoot"
    exit 1
}
$null = & git lfs version
if ($LASTEXITCODE -ne 0) {
    Write-Host 'git-lfs not found. Install Git LFS, then rerun.'
    exit 1
}

$hooksDir = & git -C $RepoRoot rev-parse --git-path hooks
if (-not [System.IO.Path]::IsPathRooted($hooksDir)) { $hooksDir = Join-Path $RepoRoot $hooksDir }
$missingHooks = @('pre-push', 'post-checkout', 'post-commit', 'post-merge') | Where-Object {
    $hook = Join-Path $hooksDir $_
    -not ((Test-Path -LiteralPath $hook -PathType Leaf) -and (Select-String -LiteralPath $hook -Pattern 'git lfs' -SimpleMatch -Quiet))
}
if ((Get-GitConfigValue -Scope '--global' -Key 'filter.lfs.process') -and -not $missingHooks) {
    Write-Host '[1/4] git lfs: already installed (global filters and repo hooks)'
}
else {
    $null = & git -C $RepoRoot lfs install
    if ($LASTEXITCODE -ne 0) { throw "git lfs install failed (exit $LASTEXITCODE)" }
    Write-Host '[1/4] git lfs: installed global filters and repo hooks'
}

if (Set-GitConfigValue -Scope '--global' -Key 'core.longpaths' -Value 'true') {
    Write-Host '[2/4] core.longpaths (global): set to true'
}
else {
    Write-Host '[2/4] core.longpaths (global): already true'
}

$yamlMerge = Resolve-YamlMergePath
if (-not $yamlMerge) {
    Write-Warning '[3/4] merge driver: UnityYAMLMerge.exe not found, skipped. Pass -UnityYamlMergePath or set UNITY_EDITOR_PATH, then rerun.'
}
else {
    $yamlMergeUnix = $yamlMerge -replace '\\', '/'
    # git runs merge drivers through sh, so single quotes keep the spaced path intact.
    $driver = "'$yamlMergeUnix' merge -h -p --force %O %B %A %A"
    $changes = @(
        Set-GitConfigValue -Scope '--local' -Key 'merge.unityyamlmerge.name' -Value 'Unity SmartMerge (UnityYAMLMerge)'
        Set-GitConfigValue -Scope '--local' -Key 'merge.unityyamlmerge.driver' -Value $driver
        Set-GitConfigValue -Scope '--local' -Key 'merge.unityyamlmerge.recursive' -Value 'binary'
    )
    if ($changes -contains $true) {
        Write-Host "[3/4] merge driver unityyamlmerge (repo): set to $yamlMergeUnix"
    }
    else {
        Write-Host "[3/4] merge driver unityyamlmerge (repo): already $yamlMergeUnix"
    }
}

if (Set-GitConfigValue -Scope '--local' -Key 'core.autocrlf' -Value 'false') {
    Write-Host '[4/4] core.autocrlf (repo): set to false, line endings come from .gitattributes'
}
else {
    Write-Host '[4/4] core.autocrlf (repo): already false'
}

exit 0
