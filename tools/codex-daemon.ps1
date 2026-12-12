param(
    [int]$IntervalSeconds = 30,
    [int]$TimeoutMinutes = 40,
    [switch]$Once,
    [switch]$NoRotation,
    [string]$Root = ''
)

$ErrorActionPreference = 'Continue'
if ($Root -eq '') {
    $Root = Split-Path -Parent $PSScriptRoot
}
$utf8 = New-Object System.Text.UTF8Encoding($false)
[Console]::OutputEncoding = $utf8
$base = Join-Path $Root 'Artifacts\codex'
$queue = Join-Path $base 'queue'
$answers = Join-Path $base 'answers'
$work = Join-Path $base 'work'
foreach ($dir in @($base, $queue, $answers, $work)) {
    if (-not (Test-Path -LiteralPath $dir)) {
        New-Item -ItemType Directory -Force -Path $dir | Out-Null
    }
}
$logFile = Join-Path $base 'daemon.log'
$lockFile = Join-Path $base 'daemon.lock'
$stopFile = Join-Path $base 'stop'
$lastCommitFile = Join-Path $base 'last-commit.txt'
$rotationFile = Join-Path $PSScriptRoot 'codex-rotation.txt'
$rotationIndexFile = Join-Path $base 'rotation-index.txt'
$ask = Join-Path $PSScriptRoot 'codex-ask.ps1'

function Write-DaemonLog([string]$Text) {
    $line = (Get-Date).ToString('yyyy-MM-dd HH:mm:ss') + '  ' + $Text
    [System.IO.File]::AppendAllText($logFile, $line + "`r`n", $utf8)
    Write-Host $line
}

function Read-TextFile([string]$Path) {
    if (-not (Test-Path -LiteralPath $Path)) {
        return ''
    }
    return ([System.IO.File]::ReadAllText($Path, $utf8)).Trim()
}

function Get-Stamp {
    return (Get-Date).ToString('yyyyMMdd-HHmmss')
}

function Invoke-CodexJob([string]$Name, [string]$PromptText, [string[]]$Images) {
    $promptPath = Join-Path $work ($Name + '-prompt.md')
    [System.IO.File]::WriteAllText($promptPath, $PromptText, $utf8)
    $outPath = Join-Path $answers ($Name + '.md')
    $argLine = '-NoProfile -ExecutionPolicy Bypass -File "' + $ask + '" -PromptFile "' + $promptPath + '" -Out "' + $outPath + '" -Root "' + $Root + '"'
    if ($Images -and $Images.Count -gt 0) {
        $listPath = Join-Path $work ($Name + '-images.txt')
        [System.IO.File]::WriteAllLines($listPath, [string[]]$Images, $utf8)
        $argLine += ' -ImageList "' + $listPath + '"'
    }
    Write-DaemonLog ('start ' + $Name)
    $started = Get-Date
    $proc = Start-Process -FilePath 'powershell.exe' -ArgumentList $argLine -WindowStyle Hidden -PassThru
    $null = $proc.Handle
    $finished = $proc.WaitForExit($TimeoutMinutes * 60000)
    $seconds = [int]((Get-Date) - $started).TotalSeconds
    if (-not $finished) {
        & taskkill.exe /PID $proc.Id /T /F | Out-Null
        Write-DaemonLog ('timeout ' + $Name + ' after ' + $seconds + ' s')
        return $false
    }
    if ($proc.ExitCode -eq 0 -and (Test-Path -LiteralPath $outPath)) {
        Write-DaemonLog ('done ' + $Name + ' in ' + $seconds + ' s, ' + $outPath)
        return $true
    }
    Write-DaemonLog ('failed ' + $Name + ' exit ' + $proc.ExitCode + ' after ' + $seconds + ' s')
    return $false
}

function Invoke-QueuedJob {
    $next = Get-ChildItem -LiteralPath $queue -Filter '*.md' -File -ErrorAction SilentlyContinue | Sort-Object LastWriteTime | Select-Object -First 1
    if (-not $next) {
        return $false
    }
    $stem = [System.IO.Path]::GetFileNameWithoutExtension($next.Name)
    $text = [System.IO.File]::ReadAllText($next.FullName, $utf8)
    $images = @()
    $sidecar = Join-Path $queue ($stem + '.images')
    if (Test-Path -LiteralPath $sidecar) {
        $images = @(Get-Content -LiteralPath $sidecar -Encoding UTF8 | Where-Object { $_.Trim() -ne '' })
        Remove-Item -LiteralPath $sidecar -Force
    }
    Remove-Item -LiteralPath $next.FullName -Force
    Invoke-CodexJob ('queue-' + $stem) $text $images | Out-Null
    return $true
}

function New-CommitPrompt([string]$From, [string]$To) {
    if ($From -ne '') {
        $log = (& git -C $Root log --format='%h %s' ($From + '..' + $To) | Out-String)
        $stat = (& git -C $Root diff --stat $From $To | Out-String)
        $diff = (& git -C $Root diff $From $To | Out-String)
    }
    else {
        $log = (& git -C $Root log -1 --format='%h %s' $To | Out-String)
        $stat = (& git -C $Root show --stat --format=%n $To | Out-String)
        $diff = (& git -C $Root show --format=%n $To | Out-String)
    }
    if ($diff.Length -gt 90000) {
        $diff = $diff.Substring(0, 90000) + "`n[diff cut at 90000 characters; read the files for the rest]`n"
    }
    $text = "Review these commits of a Unity 6.5 game repository as a strict senior reviewer. The project rules are in CLAUDE.md; read it first.`n"
    $text += "Look for bugs, Unity pitfalls (allocations or GetComponent and Find calls in per-frame paths, .meta and GUID problems, serialization mistakes, asmdef references pointing the wrong way), broken project rules, docs that contradict the code, and claims in docs/PROGRESS.md the diff does not back up.`n"
    $text += "Report at most 8 findings, most severe first. Give each one a file:line, the problem, why it matters, and a concrete fix. Write 'no findings' when there is nothing worth fixing.`n`n"
    $text += "Commits:`n" + $log + "`nFiles:`n" + $stat + "`nDiff:`n" + $diff
    return $text
}

function Invoke-CommitReview {
    $head = (& git -C $Root rev-parse HEAD | Out-String).Trim()
    if ($head -eq '') {
        return $false
    }
    $last = Read-TextFile $lastCommitFile
    if ($head -eq $last) {
        return $false
    }
    [System.IO.File]::WriteAllText($lastCommitFile, $head, $utf8)
    Invoke-CodexJob ('commit-' + $head.Substring(0, 7)) (New-CommitPrompt $last $head) @() | Out-Null
    return $true
}

function Invoke-RotationReview {
    if ($NoRotation -or -not (Test-Path -LiteralPath $rotationFile)) {
        return $false
    }
    $lines = @(Get-Content -LiteralPath $rotationFile -Encoding UTF8 | Where-Object { $_.Contains('|') })
    if ($lines.Count -eq 0) {
        return $false
    }
    $index = 0
    $saved = Read-TextFile $rotationIndexFile
    if ($saved -match '^\d+$') {
        $index = [int]$saved % $lines.Count
    }
    [System.IO.File]::WriteAllText($rotationIndexFile, [string](($index + 1) % $lines.Count), $utf8)
    $parts = $lines[$index].Split('|', 2)
    $target = $parts[0].Trim()
    $lens = $parts[1].Trim()
    $slug = ($target -replace '[^A-Za-z0-9]+', '-').Trim('-').ToLowerInvariant()
    $earlier = @(Get-ChildItem -LiteralPath $answers -Filter ('rotation-' + $slug + '-*.md') -File -ErrorAction SilentlyContinue | ForEach-Object { 'Artifacts/codex/answers/' + $_.Name })
    $text = "You are a standing reviewer for this Unity game repository. The project rules are in CLAUDE.md; read it first.`n"
    $text += "Review " + $target + " through this lens: " + $lens + ".`n"
    $text += "Read the files you need. Report at most 8 findings, most severe first. Give each one a file:line, the problem, why it matters, and a concrete fix. Write 'nothing new' when you find nothing worth fixing.`n"
    if ($earlier.Count -gt 0) {
        $text += "Skip anything these earlier answers already reported: " + ($earlier -join ', ') + ".`n"
    }
    Invoke-CodexJob ('rotation-' + $slug + '-' + (Get-Stamp)) $text @() | Out-Null
    return $true
}

$existing = Read-TextFile $lockFile
if ($existing -match '^\d+$') {
    $other = Get-Process -Id ([int]$existing) -ErrorAction SilentlyContinue
    if ($other -and $other.ProcessName -match 'powershell|pwsh') {
        Write-Host ('codex-daemon: already running as pid ' + $existing)
        exit 3
    }
}
[System.IO.File]::WriteAllText($lockFile, [string]$PID, $utf8)
Write-DaemonLog ('codex-daemon up, pid ' + $PID)
try {
    while ($true) {
        if (Test-Path -LiteralPath $stopFile) {
            Remove-Item -LiteralPath $stopFile -Force
            Write-DaemonLog 'stop file found'
            break
        }
        $ran = Invoke-QueuedJob
        if (-not $ran) {
            $ran = Invoke-CommitReview
        }
        if (-not $ran) {
            $ran = Invoke-RotationReview
        }
        if ($Once) {
            break
        }
        if (-not $ran) {
            Start-Sleep -Seconds $IntervalSeconds
        }
    }
}
finally {
    Remove-Item -LiteralPath $lockFile -Force -ErrorAction SilentlyContinue
    Write-DaemonLog 'codex-daemon down'
}
exit 0
