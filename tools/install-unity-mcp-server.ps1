[CmdletBinding()]
param(
    [ValidatePattern('^\d+\.\d+\.\d+$')]
    [string]$Version = '9.7.1',
    [string]$InstallRoot = (Join-Path $env:LOCALAPPDATA 'Programs\gamedev-mcp-server'),
    [switch]$Force
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

$rid = 'win-x64'
$zipName = "gamedev-mcp-server-$rid.zip"
$base = "https://github.com/IvanMurzak/GameDev-MCP-Server/releases/download/v$Version"
$target = Join-Path $InstallRoot $rid
$exe = Join-Path $target 'gamedev-mcp-server.exe'
$versionFile = Join-Path $target 'version'

function Test-InstalledExe([string]$Path) {
    $file = Get-Item -LiteralPath $Path -Force -ErrorAction SilentlyContinue
    if (-not $file -or $file.PSIsContainer -or $file.Length -lt 64) {
        return $false
    }
    $head = New-Object byte[] 2
    $read = 0
    try {
        $stream = [IO.File]::OpenRead($Path)
        try {
            $read = $stream.Read($head, 0, 2)
        } finally {
            $stream.Dispose()
        }
    } catch {
        return $false
    }
    return ($read -eq 2 -and $head[0] -eq 0x4D -and $head[1] -eq 0x5A)
}

if ((Test-InstalledExe $exe) -and (Test-Path -LiteralPath $versionFile -PathType Leaf) -and -not $Force) {
    $current = (Get-Content -LiteralPath $versionFile -Raw).Trim()
    if ($current -eq $Version) {
        Write-Host "gamedev-mcp-server $Version already installed at $exe"
        exit 0
    }
}

$work = Join-Path $env:TEMP ("gamedev-mcp-server-" + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force -Path $work | Out-Null
try {
    $zip = Join-Path $work $zipName
    $sums = Join-Path $work 'SHA256SUMS'
    Write-Host "Downloading $base/$zipName"
    Invoke-WebRequest -Uri "$base/$zipName" -OutFile $zip -UseBasicParsing
    Invoke-WebRequest -Uri "$base/SHA256SUMS" -OutFile $sums -UseBasicParsing

    $expected = $null
    foreach ($line in Get-Content -LiteralPath $sums) {
        $parts = $line.Trim() -split '\s+', 2
        if ($parts.Count -eq 2 -and $parts[1].TrimStart('*') -eq $zipName) { $expected = $parts[0].ToLowerInvariant() }
    }
    if (-not $expected) {
        Write-Host "No entry for $zipName in SHA256SUMS."
        exit 1
    }
    $actual = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($actual -ne $expected) {
        Write-Host "SHA256 mismatch for ${zipName}: expected $expected, got $actual"
        exit 1
    }
    Write-Host "SHA256 OK $actual"

    $extract = Join-Path $work 'x'
    Expand-Archive -LiteralPath $zip -DestinationPath $extract -Force
    $found = Get-ChildItem -LiteralPath $extract -Recurse -File -Filter 'gamedev-mcp-server.exe' | Sort-Object { $_.FullName.Length } | Select-Object -First 1
    if (-not $found) {
        Write-Host "gamedev-mcp-server.exe not found inside $zipName."
        exit 1
    }

    $running = Get-Process -Name 'gamedev-mcp-server' -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe }
    if ($running) {
        Write-Host "gamedev-mcp-server is running from $exe (PID $($running.Id -join ', ')). Close Claude Code sessions that use it, then rerun."
        exit 1
    }

    if (Test-Path -LiteralPath $target) { Remove-Item -LiteralPath $target -Recurse -Force }
    New-Item -ItemType Directory -Force -Path $target | Out-Null
    Get-ChildItem -LiteralPath $found.DirectoryName | Copy-Item -Destination $target -Recurse -Force
    if (-not (Test-InstalledExe $exe)) {
        Write-Host "The copy at $exe is not a Windows executable, so no version was recorded."
        exit 1
    }
    Set-Content -LiteralPath $versionFile -Value $Version -Encoding ASCII
    Write-Host "Installed gamedev-mcp-server $Version at $exe"
    exit 0
} finally {
    if (Test-Path -LiteralPath $work) {
        try {
            Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction Stop
        } catch {
            Write-Host "Could not remove the temporary folder ${work}: $($_.Exception.Message)"
        }
    }
}
