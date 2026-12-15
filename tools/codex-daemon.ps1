param(
    [int]$IntervalSeconds = 30,
    [int]$TimeoutMinutes = 40,
    [int]$MaxBackoffMinutes = 15,
    [int]$MaxTries = 3,
    [switch]$Once,
    [switch]$NoRotation,
    [string]$Root = ''
)

$ErrorActionPreference = 'Continue'
if ($Root -eq '') {
    $Root = Split-Path -Parent $PSScriptRoot
}
$Root = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Root).TrimEnd('\')
$utf8 = New-Object System.Text.UTF8Encoding($false)
[Console]::OutputEncoding = $utf8
$base = Join-Path $Root 'Artifacts\codex'
$queue = Join-Path $base 'queue'
$failedDir = Join-Path $queue 'failed'
$answers = Join-Path $base 'answers'
$work = Join-Path $base 'work'
$inflight = Join-Path $work 'inflight'
foreach ($dir in @($base, $queue, $failedDir, $answers, $work, $inflight)) {
    if (-not (Test-Path -LiteralPath $dir)) {
        New-Item -ItemType Directory -Force -Path $dir | Out-Null
    }
}
$logFile = Join-Path $base 'daemon.log'
$lockFile = Join-Path $base 'daemon.lock'
$stopFile = Join-Path $base 'stop'
$lastCommitFile = Join-Path $base 'last-commit.txt'
$commitTriesFile = Join-Path $base 'commit-tries.txt'
$rotationFile = Join-Path $PSScriptRoot 'codex-rotation.txt'
$rotationIndexFile = Join-Path $base 'rotation-index.txt'
$rotationTriesFile = Join-Path $base 'rotation-tries.txt'
$rotationSeenFile = Join-Path $base 'rotation-seen.txt'
$ask = Join-Path $PSScriptRoot 'codex-ask.ps1'
$script:GitExit = 0

$workerJobSource = @'
using System;
using System.Runtime.InteropServices;

namespace CodexDaemon
{
    public static class WorkerJob
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct BasicLimit
        {
            public long PerProcessUserTimeLimit;
            public long PerJobUserTimeLimit;
            public uint LimitFlags;
            public UIntPtr MinimumWorkingSetSize;
            public UIntPtr MaximumWorkingSetSize;
            public uint ActiveProcessLimit;
            public UIntPtr Affinity;
            public uint PriorityClass;
            public uint SchedulingClass;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct IoCounters
        {
            public ulong ReadOperationCount;
            public ulong WriteOperationCount;
            public ulong OtherOperationCount;
            public ulong ReadTransferCount;
            public ulong WriteTransferCount;
            public ulong OtherTransferCount;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct ExtendedLimit
        {
            public BasicLimit Basic;
            public IoCounters Io;
            public UIntPtr ProcessMemoryLimit;
            public UIntPtr JobMemoryLimit;
            public UIntPtr PeakProcessMemoryUsed;
            public UIntPtr PeakJobMemoryUsed;
        }

        private const uint KillOnJobClose = 0x2000;
        private const uint BreakawayOk = 0x800;
        private const int ExtendedLimitInformation = 9;

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr CreateJobObject(IntPtr attributes, string name);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetInformationJobObject(IntPtr job, int infoClass, ref ExtendedLimit info, int length);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr handle);

        private static IntPtr _job;

        public static bool Hold(IntPtr process)
        {
            if (_job == IntPtr.Zero)
            {
                IntPtr job = CreateJobObject(IntPtr.Zero, null);
                if (job == IntPtr.Zero)
                {
                    return false;
                }
                ExtendedLimit limit = new ExtendedLimit();
                limit.Basic.LimitFlags = KillOnJobClose | BreakawayOk;
                if (!SetInformationJobObject(job, ExtendedLimitInformation, ref limit, Marshal.SizeOf(typeof(ExtendedLimit))))
                {
                    CloseHandle(job);
                    return false;
                }
                _job = job;
            }
            return AssignProcessToJobObject(_job, process);
        }
    }
}
'@
if (-not ('CodexDaemon.WorkerJob' -as [type])) {
    Add-Type -TypeDefinition $workerJobSource -Language CSharp
}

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

function Write-TextFile([string]$Path, [string]$Text) {
    $temp = $Path + '.tmp'
    [System.IO.File]::WriteAllText($temp, $Text, $utf8)
    if (Test-Path -LiteralPath $Path) {
        [System.IO.File]::Replace($temp, $Path, [NullString]::Value)
    }
    else {
        [System.IO.File]::Move($temp, $Path)
    }
}

function Get-Stamp {
    return (Get-Date).ToString('yyyyMMdd-HHmmss')
}

function Test-StopFile {
    if (Test-Path -LiteralPath $stopFile) {
        Remove-Item -LiteralPath $stopFile -Force
        Write-DaemonLog 'stop file found'
        return $true
    }
    return $false
}

function Wait-Quietly([int]$Seconds) {
    $until = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $until) {
        if (Test-StopFile) {
            return $false
        }
        Start-Sleep -Seconds 5
    }
    return $true
}

function Invoke-Git([string[]]$GitArgs) {
    $output = & git -C $Root @GitArgs 2>$null | Out-String
    $script:GitExit = $LASTEXITCODE
    return $output
}

function Test-Commit([string]$Sha) {
    if ($Sha -notmatch '^[0-9a-f]{7,40}$') {
        return $false
    }
    $null = Invoke-Git @('cat-file', '-e', ($Sha + '^{commit}'))
    return ($script:GitExit -eq 0)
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
    try {
        $proc = Start-Process -FilePath 'powershell.exe' -ArgumentList $argLine -WindowStyle Hidden -PassThru -ErrorAction Stop
    }
    catch {
        Write-DaemonLog ('failed ' + $Name + ', could not start: ' + $_.Exception.Message)
        return $false
    }
    $null = $proc.Handle
    if (-not [CodexDaemon.WorkerJob]::Hold($proc.Handle)) {
        Write-DaemonLog ('warning: the worker for ' + $Name + ' is not tied to the daemon and can outlive a kill')
    }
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

function Move-QueueItem([string]$Stem, [string]$From, [string]$To) {
    $target = $Stem
    $n = 1
    while (Test-Path -LiteralPath (Join-Path $To ($target + '.md'))) {
        $target = $Stem + '-' + (Get-Stamp) + '-' + $n
        $n++
    }
    foreach ($ext in @('.images', '.tries', '.md')) {
        $source = Join-Path $From ($Stem + $ext)
        if (Test-Path -LiteralPath $source) {
            Move-Item -LiteralPath $source -Destination (Join-Path $To ($target + $ext)) -Force -ErrorAction Stop
        }
    }
    return $target
}

function Complete-Inflight([string]$Stem) {
    $mark = Join-Path $inflight ($Stem + '.answered')
    try {
        Write-TextFile $mark (Get-Stamp)
    }
    catch {
        Write-DaemonLog ('warning: could not mark ' + $Stem + '.md answered: ' + $_.Exception.Message)
    }
    $kept = @()
    foreach ($ext in @('.md', '.images', '.tries')) {
        $file = Join-Path $inflight ($Stem + $ext)
        if (-not (Test-Path -LiteralPath $file)) {
            continue
        }
        try {
            Remove-Item -LiteralPath $file -Force -ErrorAction Stop
        }
        catch {
            $kept += $file
        }
    }
    if ($kept.Count -gt 0) {
        Write-DaemonLog ('warning: ' + $Stem + '.md was answered but ' + ($kept -join ', ') + ' could not be removed; the next start drops it without asking again')
        return $false
    }
    Remove-Item -LiteralPath $mark -Force -ErrorAction SilentlyContinue
    return $true
}

function Restore-Inflight {
    $left = @(Get-ChildItem -LiteralPath $inflight -Filter '*.md' -File -ErrorAction SilentlyContinue)
    foreach ($item in $left) {
        $stem = [System.IO.Path]::GetFileNameWithoutExtension($item.Name)
        if (Test-Path -LiteralPath (Join-Path $inflight ($stem + '.answered'))) {
            if (Complete-Inflight $stem) {
                Write-DaemonLog ('dropped ' + $stem + '.md after a stop, it was answered already')
            }
            continue
        }
        $back = Move-QueueItem $stem $inflight $queue
        Write-DaemonLog ('back in the queue after a stop: ' + $back + '.md')
    }
}

function Invoke-QueuedJob {
    $next = Get-ChildItem -LiteralPath $queue -Filter '*.md' -File -ErrorAction SilentlyContinue | Sort-Object LastWriteTime | Select-Object -First 1
    if (-not $next) {
        return 'idle'
    }
    try {
        $stem = Move-QueueItem ([System.IO.Path]::GetFileNameWithoutExtension($next.Name)) $queue $inflight
    }
    catch {
        Write-DaemonLog ('cannot take ' + $next.Name + ': ' + $_.Exception.Message)
        return 'failed'
    }
    $held = Join-Path $inflight ($stem + '.md')
    $text = [System.IO.File]::ReadAllText($held, $utf8)
    $images = @()
    $heldImages = Join-Path $inflight ($stem + '.images')
    if (Test-Path -LiteralPath $heldImages) {
        $images = @(Get-Content -LiteralPath $heldImages -Encoding UTF8 | Where-Object { $_.Trim() -ne '' })
    }
    $triesFile = Join-Path $inflight ($stem + '.tries')
    if (Invoke-CodexJob ('queue-' + $stem) $text $images) {
        $null = Complete-Inflight $stem
        return 'ok'
    }
    $tries = 1
    $saved = Read-TextFile $triesFile
    if ($saved -match '^\d+$') {
        $tries = [int]$saved + 1
    }
    if ($tries -ge $MaxTries) {
        Remove-Item -LiteralPath $triesFile -Force -ErrorAction SilentlyContinue
        $gone = Move-QueueItem $stem $inflight $failedDir
        Write-DaemonLog ('gave up on ' + $stem + '.md after ' + $tries + ' tries, moved to queue\failed as ' + $gone + '.md')
    }
    else {
        Write-TextFile $triesFile ([string]$tries)
        $back = Move-QueueItem $stem $inflight $queue
        Write-DaemonLog ($back + '.md back in the queue, try ' + $tries + ' of ' + $MaxTries + ' failed')
    }
    return 'failed'
}

function New-CommitPrompt([string]$From, [string]$To) {
    if ($From -ne '') {
        $log = Invoke-Git @('log', '--format=%h %s', ($From + '..' + $To))
        if ($script:GitExit -ne 0) { return $null }
        $stat = Invoke-Git @('diff', '--stat', $From, $To)
        if ($script:GitExit -ne 0) { return $null }
        $diff = Invoke-Git @('diff', $From, $To)
        if ($script:GitExit -ne 0) { return $null }
    }
    else {
        $log = Invoke-Git @('log', '-1', '--format=%h %s', $To)
        if ($script:GitExit -ne 0) { return $null }
        $stat = Invoke-Git @('show', '--stat', '--format=%n', $To)
        if ($script:GitExit -ne 0) { return $null }
        $diff = Invoke-Git @('show', '--format=%n', $To)
        if ($script:GitExit -ne 0) { return $null }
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
    $headOut = Invoke-Git @('rev-parse', 'HEAD')
    if ($script:GitExit -ne 0) {
        Write-DaemonLog ('git rev-parse HEAD failed, exit ' + $script:GitExit)
        return 'failed'
    }
    $head = $headOut.Trim()
    $last = Read-TextFile $lastCommitFile
    if ($head -eq $last) {
        return 'idle'
    }
    $from = ''
    if ($last -ne '' -and (Test-Commit $last)) {
        $null = Invoke-Git @('merge-base', '--is-ancestor', $last, $head)
        if ($script:GitExit -eq 0) {
            $from = $last
        }
        else {
            $mb = (Invoke-Git @('merge-base', $last, $head)).Trim()
            if ($script:GitExit -eq 0 -and $mb -eq $head) {
                Write-TextFile $lastCommitFile $head
                Write-DaemonLog ('HEAD moved back to ' + $head.Substring(0, 7) + ', nothing new to review')
                return 'idle'
            }
            if ($script:GitExit -eq 0 -and $mb -match '^[0-9a-f]{40}$') {
                $from = $mb
                Write-DaemonLog ('checkpoint ' + $last.Substring(0, 7) + ' is not behind HEAD, reviewing from their merge base ' + $mb.Substring(0, 7))
            }
            else {
                Write-DaemonLog ('checkpoint ' + $last.Substring(0, 7) + ' shares no history with HEAD, reviewing HEAD alone')
            }
        }
    }
    elseif ($last -ne '') {
        Write-DaemonLog 'checkpoint is not a commit in this repo, reviewing HEAD alone'
    }
    $prompt = New-CommitPrompt $from $head
    if ($null -eq $prompt) {
        Write-DaemonLog ('git failed while building the review of ' + $head.Substring(0, 7) + ', exit ' + $script:GitExit)
        return 'failed'
    }
    if (Invoke-CodexJob ('commit-' + $head.Substring(0, 7)) $prompt @()) {
        Write-TextFile $lastCommitFile $head
        Remove-Item -LiteralPath $commitTriesFile -Force -ErrorAction SilentlyContinue
        return 'ok'
    }
    $tries = 1
    $saved = Read-TextFile $commitTriesFile
    if ($saved -match '^([0-9a-f]{40})\|(\d+)$' -and $Matches[1] -eq $head) {
        $tries = [int]$Matches[2] + 1
    }
    if ($tries -ge $MaxTries) {
        $kept = Join-Path $failedDir ('commit-' + $head.Substring(0, 7) + '-' + (Get-Stamp) + '.md')
        [System.IO.File]::WriteAllText($kept, $prompt, $utf8)
        Write-TextFile $lastCommitFile $head
        Remove-Item -LiteralPath $commitTriesFile -Force -ErrorAction SilentlyContinue
        Write-DaemonLog ('gave up on the review of ' + $head.Substring(0, 7) + ' after ' + $tries + ' tries; its prompt is in queue\failed, move it into the queue to run it again')
    }
    else {
        Write-TextFile $commitTriesFile ($head + '|' + $tries)
    }
    return 'failed'
}

function Read-RotationSeen {
    $map = @{}
    foreach ($line in @((Read-TextFile $rotationSeenFile) -split "`r?`n")) {
        $pair = $line.Split('|', 2)
        if ($pair.Count -eq 2 -and $pair[0].Trim() -ne '') {
            $map[$pair[0].Trim()] = $pair[1].Trim()
        }
    }
    return $map
}

function Write-RotationSeen([hashtable]$Map) {
    $rows = @($Map.Keys | Sort-Object | ForEach-Object { $_ + '|' + $Map[$_] })
    Write-TextFile $rotationSeenFile ($rows -join "`r`n")
}

function Invoke-RotationReview {
    if ($NoRotation -or -not (Test-Path -LiteralPath $rotationFile)) {
        return 'idle'
    }
    $lines = @(Get-Content -LiteralPath $rotationFile -Encoding UTF8 | Where-Object { $_.Contains('|') })
    if ($lines.Count -eq 0) {
        return 'idle'
    }
    $start = 0
    $saved = Read-TextFile $rotationIndexFile
    if ($saved -match '^\d+$') {
        $start = [int]$saved % $lines.Count
    }
    $seen = Read-RotationSeen
    $index = -1
    $tree = ''
    for ($step = 0; $step -lt $lines.Count; $step++) {
        $candidate = ($start + $step) % $lines.Count
        $path = $lines[$candidate].Split('|', 2)[0].Trim()
        $hash = (Invoke-Git @('rev-parse', ('HEAD:' + $path))).Trim()
        if ($script:GitExit -ne 0 -or $hash -eq '') {
            continue
        }
        if ($seen[$path] -ne $hash) {
            $index = $candidate
            $tree = $hash
            break
        }
    }
    if ($index -lt 0) {
        return 'idle'
    }
    $parts = $lines[$index].Split('|', 2)
    $target = $parts[0].Trim()
    $lens = $parts[1].Trim()
    $slug = ($target -replace '[^A-Za-z0-9]+', '-').Trim('-').ToLowerInvariant()
    $earlier = @(Get-ChildItem -LiteralPath $answers -Filter ('rotation-' + $slug + '-*.md') -File -ErrorAction SilentlyContinue | Where-Object { $_.Length -gt 40 } | Sort-Object LastWriteTime -Descending | Select-Object -First 6 | ForEach-Object { 'Artifacts/codex/answers/' + $_.Name })
    $text = "You are a standing reviewer for this Unity game repository. The project rules are in CLAUDE.md; read it first.`n"
    $text += "Review " + $target + " through this lens: " + $lens + ".`n"
    $text += "Read the files you need. Report at most 8 findings, most severe first. Give each one a file:line, the problem, why it matters, and a concrete fix. Write 'nothing new' when you find nothing worth fixing.`n"
    if ($earlier.Count -gt 0) {
        $text += "Skip anything these earlier answers already reported: " + ($earlier -join ', ') + ".`n"
    }
    $next = [string](($index + 1) % $lines.Count)
    if (Invoke-CodexJob ('rotation-' + $slug + '-' + (Get-Stamp)) $text @()) {
        $seen[$target] = $tree
        Write-RotationSeen $seen
        Write-TextFile $rotationIndexFile $next
        Remove-Item -LiteralPath $rotationTriesFile -Force -ErrorAction SilentlyContinue
        return 'ok'
    }
    $tries = 1
    $saved = Read-TextFile $rotationTriesFile
    if ($saved -match '^(\d+)\|(\d+)$' -and [int]$Matches[1] -eq $index) {
        $tries = [int]$Matches[2] + 1
    }
    if ($tries -ge $MaxTries) {
        $seen[$target] = $tree
        Write-RotationSeen $seen
        Write-TextFile $rotationIndexFile $next
        Remove-Item -LiteralPath $rotationTriesFile -Force -ErrorAction SilentlyContinue
        Write-DaemonLog ('gave up on the rotation review of ' + $target + ' after ' + $tries + ' tries, moving on')
    }
    else {
        Write-TextFile $rotationTriesFile ([string]$index + '|' + $tries)
    }
    return 'failed'
}

$sha = New-Object System.Security.Cryptography.SHA1Managed
$key = [BitConverter]::ToString($sha.ComputeHash($utf8.GetBytes($Root.ToLowerInvariant()))).Replace('-', '').Substring(0, 16)
$mutex = New-Object System.Threading.Mutex($false, ('Global\codex-daemon-' + $key))
$owned = $false
try {
    $owned = $mutex.WaitOne(0)
}
catch [System.Threading.AbandonedMutexException] {
    $owned = $true
}
if (-not $owned) {
    Write-Host 'codex-daemon: another copy is already running for this repo'
    exit 3
}
Write-TextFile $lockFile ([string]$PID)
Write-DaemonLog ('codex-daemon up, pid ' + $PID)
$exitCode = 0
$failures = 0
try {
    Restore-Inflight
    while ($true) {
        if (Test-StopFile) {
            break
        }
        try {
            $result = Invoke-QueuedJob
            if ($result -eq 'idle') {
                $result = Invoke-CommitReview
            }
            if ($result -eq 'idle') {
                $result = Invoke-RotationReview
            }
        }
        catch {
            Write-DaemonLog ('error: ' + $_.Exception.Message)
            $result = 'failed'
        }
        if ($Once) {
            if ($result -eq 'failed') {
                $exitCode = 1
            }
            break
        }
        if ($result -eq 'failed') {
            $failures++
            $wait = [int][Math]::Min($IntervalSeconds * [Math]::Pow(2, $failures), $MaxBackoffMinutes * 60)
            Write-DaemonLog ('waiting ' + $wait + ' s after ' + $failures + ' failed jobs in a row')
            if (-not (Wait-Quietly $wait)) {
                break
            }
            continue
        }
        $failures = 0
        if ($result -eq 'idle') {
            if (-not (Wait-Quietly $IntervalSeconds)) {
                break
            }
        }
    }
}
finally {
    if ((Read-TextFile $lockFile) -eq [string]$PID) {
        Remove-Item -LiteralPath $lockFile -Force -ErrorAction SilentlyContinue
    }
    $mutex.ReleaseMutex()
    $mutex.Dispose()
    Write-DaemonLog 'codex-daemon down'
}
exit $exitCode
