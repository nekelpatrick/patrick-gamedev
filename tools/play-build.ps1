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
    [double]$ShotInterval = 0,
    [int]$TimeoutSeconds = 180,
    [switch]$Jpeg,
    [switch]$Visible,
    [switch]$Sound,
    [switch]$ClearMute
)

function ConvertTo-ArgText([string]$Value) {
    if ($Value.Length -gt 0 -and $Value -notmatch '[\s"]') { return $Value }
    $text = New-Object System.Text.StringBuilder
    [void]$text.Append('"')
    $slashes = 0
    foreach ($ch in $Value.ToCharArray()) {
        if ($ch -eq [char]'\') {
            $slashes++
            continue
        }
        if ($ch -eq [char]'"') {
            [void]$text.Append('\' * ($slashes * 2 + 1))
            [void]$text.Append('"')
            $slashes = 0
            continue
        }
        if ($slashes -gt 0) {
            [void]$text.Append('\' * $slashes)
            $slashes = 0
        }
        [void]$text.Append($ch)
    }
    [void]$text.Append('\' * ($slashes * 2))
    [void]$text.Append('"')
    return $text.ToString()
}

function Get-PngSize([string]$Path) {
    $stream = [IO.File]::OpenRead($Path)
    try {
        $head = New-Object byte[] 24
        if ($stream.Read($head, 0, 24) -lt 24) { return 'unreadable' }
        $w = ([int]$head[16] -shl 24) -bor ([int]$head[17] -shl 16) -bor ([int]$head[18] -shl 8) -bor [int]$head[19]
        $h = ([int]$head[20] -shl 24) -bor ([int]$head[21] -shl 16) -bor ([int]$head[22] -shl 8) -bor [int]$head[23]
        return ('{0}x{1}' -f $w, $h)
    } finally {
        $stream.Dispose()
    }
}

function New-HiddenTwin([string]$ExePath) {
    $dir = Split-Path -Parent $ExePath
    $twin = $dir + '-hidden'
    $mark = Join-Path $twin '.play-build-twin'
    if (Test-Path -LiteralPath $twin) {
        $root = Get-Item -LiteralPath $twin -Force
        if ($root.Attributes -band [IO.FileAttributes]::ReparsePoint) {
            throw ($twin + ' is a link, so it was left alone')
        }
        if (-not $root.PSIsContainer) {
            throw ($twin + ' is a file, so it was left alone')
        }
        $owner = ''
        if (Test-Path -LiteralPath $mark -PathType Leaf) { $owner = ([IO.File]::ReadAllText($mark)).Trim() }
        if ($owner -ne $dir) {
            throw ($twin + ' has no marker naming ' + $dir + ', so this script did not make it and left it alone')
        }
        foreach ($item in @(Get-ChildItem -LiteralPath $twin -Force)) {
            if ($item.FullName -eq $mark) { continue }
            if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) {
                if ($item.PSIsContainer) { [IO.Directory]::Delete($item.FullName) } else { [IO.File]::Delete($item.FullName) }
            }
            elseif ($item.PSIsContainer) {
                throw ($item.FullName + ' is a real folder, not a link')
            }
            else {
                Remove-Item -LiteralPath $item.FullName -Force -ErrorAction Stop
            }
        }
    }
    else {
        New-Item -ItemType Directory -Path $twin -ErrorAction Stop | Out-Null
        [IO.File]::WriteAllText($mark, $dir)
    }
    foreach ($item in @(Get-ChildItem -LiteralPath $dir -Force)) {
        if ($item.Name -eq '.play-build-twin') { continue }
        $target = Join-Path $twin $item.Name
        if ($item.PSIsContainer) {
            New-Item -ItemType Junction -Path $target -Target $item.FullName -ErrorAction Stop | Out-Null
        }
        else {
            New-Item -ItemType HardLink -Path $target -Target $item.FullName -ErrorAction Stop | Out-Null
        }
    }
    return (Join-Path $twin (Split-Path -Leaf $ExePath))
}

function Enter-NamedLock([string]$Prefix, [string]$Path, [int]$Seconds) {
    $sha = [Security.Cryptography.SHA256]::Create()
    try {
        $hash = $sha.ComputeHash([Text.Encoding]::UTF8.GetBytes([IO.Path]::GetFullPath($Path).TrimEnd('\').ToLowerInvariant()))
    } finally {
        $sha.Dispose()
    }
    $lock = New-Object System.Threading.Mutex($false, ('Global\' + $Prefix + ([BitConverter]::ToString($hash, 0, 8) -replace '-', '')))
    $held = $false
    try {
        $held = $lock.WaitOne([TimeSpan]::FromSeconds($Seconds))
    } catch [System.Threading.AbandonedMutexException] {
        $held = $true
    }
    if (-not $held) {
        $lock.Dispose()
        return $null
    }
    return $lock
}

function Exit-NamedLock($Lock) {
    if ($Lock) {
        $Lock.ReleaseMutex()
        $Lock.Dispose()
    }
}

$film = $ShotInterval -ne 0 -and -not $ClearMute
if ($film) {
    if (-not $PSBoundParameters.ContainsKey('Shots')) { $Shots = 30 }
    if (-not ($ShotInterval -ge 0.05) -or [double]::IsInfinity($ShotInterval) -or $Shots -lt 1) {
        Write-Output ('-ShotInterval takes 0.05 s or more and -Shots 1 or more with it; got ' + $ShotInterval.ToString([Globalization.CultureInfo]::InvariantCulture) + ' s and ' + $Shots + '.')
        exit 8
    }
}

$repo = Split-Path -Parent $PSScriptRoot
if (-not $Exe) { $Exe = Join-Path $repo 'Artifacts\builds\Windows\game.exe' }
if (-not (Test-Path -LiteralPath $Exe)) {
    Write-Output "No build at $Exe. Run tools\build.ps1 first."
    exit 2
}
$Exe = (Resolve-Path -LiteralPath $Exe).Path
if (-not $Out) { $Out = Join-Path $repo ('Artifacts\runs\' + $Label) }
$Out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Out)
New-Item -ItemType Directory -Force -Path $Out -ErrorAction Stop | Out-Null
$perf = Join-Path $Out 'perf.jsonl'
$log = Join-Path $Out 'player.log'

$helper = @'
using System;
using System.Runtime.InteropServices;
using System.Text;

namespace PlayRunner
{
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    public class MMDeviceEnumeratorClass
    {
    }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IMMDeviceCollection devices);
        [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice endpoint);
        [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
        [PreserveSig] int RegisterEndpointNotificationCallback(IntPtr client);
        [PreserveSig] int UnregisterEndpointNotificationCallback(IntPtr client);
    }

    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IMMDeviceCollection
    {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int Item(uint index, out IMMDevice device);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, int context, IntPtr parameters, [MarshalAs(UnmanagedType.IUnknown)] out object instance);
        [PreserveSig] int OpenPropertyStore(int access, out IntPtr properties);
        [PreserveSig] int GetId(out IntPtr id);
        [PreserveSig] int GetState(out int state);
    }

    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAudioSessionManager2
    {
        [PreserveSig] int GetAudioSessionControl(IntPtr session, int flags, out IntPtr control);
        [PreserveSig] int GetSimpleAudioVolume(IntPtr session, int flags, out IntPtr volume);
        [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator sessions);
        [PreserveSig] int RegisterSessionNotification(IntPtr notification);
        [PreserveSig] int UnregisterSessionNotification(IntPtr notification);
        [PreserveSig] int RegisterDuckNotification(IntPtr session, IntPtr notification);
        [PreserveSig] int UnregisterDuckNotification(IntPtr notification);
    }

    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAudioSessionEnumerator
    {
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int GetSession(int index, out IAudioSessionControl session);
    }

    [ComImport, Guid("F4B1A599-7266-4319-A8CA-E70ACB11E8CD"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAudioSessionControl
    {
        [PreserveSig] int GetState(out int state);
        [PreserveSig] int GetDisplayName(out IntPtr name);
        [PreserveSig] int SetDisplayName(IntPtr name, IntPtr context);
        [PreserveSig] int GetIconPath(out IntPtr path);
        [PreserveSig] int SetIconPath(IntPtr path, IntPtr context);
        [PreserveSig] int GetGroupingParam(out Guid grouping);
        [PreserveSig] int SetGroupingParam(IntPtr grouping, IntPtr context);
        [PreserveSig] int RegisterAudioSessionNotification(IntPtr client);
        [PreserveSig] int UnregisterAudioSessionNotification(IntPtr client);
    }

    [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAudioSessionControl2
    {
        [PreserveSig] int GetState(out int state);
        [PreserveSig] int GetDisplayName(out IntPtr name);
        [PreserveSig] int SetDisplayName(IntPtr name, IntPtr context);
        [PreserveSig] int GetIconPath(out IntPtr path);
        [PreserveSig] int SetIconPath(IntPtr path, IntPtr context);
        [PreserveSig] int GetGroupingParam(out Guid grouping);
        [PreserveSig] int SetGroupingParam(IntPtr grouping, IntPtr context);
        [PreserveSig] int RegisterAudioSessionNotification(IntPtr client);
        [PreserveSig] int UnregisterAudioSessionNotification(IntPtr client);
        [PreserveSig] int GetSessionIdentifier(out IntPtr id);
        [PreserveSig] int GetSessionInstanceIdentifier(out IntPtr id);
        [PreserveSig] int GetProcessId(out uint pid);
        [PreserveSig] int IsSystemSoundsSession();
        [PreserveSig] int SetDuckingPreference(int optOut);
    }

    [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface ISimpleAudioVolume
    {
        [PreserveSig] int SetMasterVolume(float level, ref Guid context);
        [PreserveSig] int GetMasterVolume(out float level);
        [PreserveSig] int SetMute(int mute, ref Guid context);
        [PreserveSig] int GetMute(out int mute);
    }

    public static class Quiet
    {
        public static int MuteProcess(uint pid, out int found, out int alreadyMuted)
        {
            int failed;
            return Visit(pid, 1, out found, out alreadyMuted, out failed);
        }

        public static int PeekProcess(uint pid, out int found, out int unreadable)
        {
            int muted;
            Visit(pid, -1, out found, out muted, out unreadable);
            return muted;
        }

        public static int UnmuteProcess(uint pid, out int found, out int mutedBefore)
        {
            int failed;
            Visit(pid, 0, out found, out mutedBefore, out failed);
            return found - failed;
        }

        private static int Visit(uint pid, int action, out int found, out int mutedBefore, out int failed)
        {
            found = 0;
            mutedBefore = 0;
            failed = 0;
            int mutedAfter = 0;
            if (pid == 0)
            {
                return 0;
            }
            IMMDeviceEnumerator enumerator = null;
            IMMDeviceCollection devices = null;
            try
            {
                enumerator = (IMMDeviceEnumerator)(new MMDeviceEnumeratorClass());
                if (enumerator.EnumAudioEndpoints(0, 1, out devices) < 0 || devices == null)
                {
                    return 0;
                }
                uint count;
                if (devices.GetCount(out count) < 0)
                {
                    return 0;
                }
                Guid managerId = typeof(IAudioSessionManager2).GUID;
                for (uint d = 0; d < count; d++)
                {
                    IMMDevice device = null;
                    object instance = null;
                    IAudioSessionEnumerator sessions = null;
                    try
                    {
                        if (devices.Item(d, out device) < 0 || device == null)
                        {
                            continue;
                        }
                        if (device.Activate(ref managerId, 23, IntPtr.Zero, out instance) < 0 || instance == null)
                        {
                            continue;
                        }
                        IAudioSessionManager2 manager = (IAudioSessionManager2)instance;
                        if (manager.GetSessionEnumerator(out sessions) < 0 || sessions == null)
                        {
                            continue;
                        }
                        int sessionCount;
                        if (sessions.GetCount(out sessionCount) < 0)
                        {
                            continue;
                        }
                        for (int i = 0; i < sessionCount; i++)
                        {
                            IAudioSessionControl control = null;
                            try
                            {
                                if (sessions.GetSession(i, out control) < 0 || control == null)
                                {
                                    continue;
                                }
                                IAudioSessionControl2 control2 = control as IAudioSessionControl2;
                                uint owner;
                                if (control2 == null || control2.GetProcessId(out owner) < 0 || owner != pid)
                                {
                                    continue;
                                }
                                ISimpleAudioVolume volume = control as ISimpleAudioVolume;
                                if (volume == null)
                                {
                                    continue;
                                }
                                found++;
                                int before;
                                bool readBefore = volume.GetMute(out before) >= 0;
                                if (readBefore && before != 0)
                                {
                                    mutedBefore++;
                                }
                                bool bad = false;
                                if (action < 0)
                                {
                                    bad = !readBefore;
                                }
                                else
                                {
                                    if (!readBefore || (before != 0) != (action != 0))
                                    {
                                        Guid context = Guid.Empty;
                                        if (volume.SetMute(action, ref context) < 0)
                                        {
                                            bad = true;
                                        }
                                    }
                                    int after;
                                    if (volume.GetMute(out after) < 0)
                                    {
                                        bad = true;
                                    }
                                    else
                                    {
                                        if (after != 0)
                                        {
                                            mutedAfter++;
                                        }
                                        if ((after != 0) != (action != 0))
                                        {
                                            bad = true;
                                        }
                                    }
                                }
                                if (bad)
                                {
                                    failed++;
                                }
                            }
                            finally
                            {
                                Release(control);
                            }
                        }
                    }
                    finally
                    {
                        Release(sessions);
                        Release(instance);
                        Release(device);
                    }
                }
            }
            finally
            {
                Release(devices);
                Release(enumerator);
            }
            return mutedAfter;
        }

        private static void Release(object item)
        {
            if (item != null && Marshal.IsComObject(item))
            {
                Marshal.ReleaseComObject(item);
            }
        }
    }

    public sealed class Player : IDisposable
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct StartupInfo
        {
            public int cb;
            public string lpReserved;
            public string lpDesktop;
            public string lpTitle;
            public int dwX;
            public int dwY;
            public int dwXSize;
            public int dwYSize;
            public int dwXCountChars;
            public int dwYCountChars;
            public int dwFillAttribute;
            public int dwFlags;
            public short wShowWindow;
            public short cbReserved2;
            public IntPtr lpReserved2;
            public IntPtr hStdInput;
            public IntPtr hStdOutput;
            public IntPtr hStdError;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct ProcessInformation
        {
            public IntPtr hProcess;
            public IntPtr hThread;
            public int dwProcessId;
            public int dwThreadId;
        }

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

        private const int CreateSuspended = 0x4;
        private const uint KillOnJobClose = 0x2000;
        private const uint DieOnUnhandledException = 0x400;
        private const int ExtendedLimitInformation = 9;
        private const int UiRestrictions = 4;
        private const uint UiLimitDesktop = 0x40;
        private const uint QuietErrorMode = 0x0001 | 0x0002 | 0x8000;
        private const int DesktopAccess = 0x10000000;

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr CreateDesktop(string name, IntPtr device, IntPtr mode, int flags, int access, IntPtr attributes);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool CloseDesktop(IntPtr desktop);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CreateProcess(string application, StringBuilder commandLine, IntPtr processAttributes, IntPtr threadAttributes, bool inheritHandles, int flags, IntPtr environment, string directory, ref StartupInfo startup, out ProcessInformation info);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr CreateJobObject(IntPtr attributes, string name);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetInformationJobObject(IntPtr job, int infoClass, ref ExtendedLimit info, int length);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetInformationJobObject(IntPtr job, int infoClass, ref uint info, int length);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool TerminateJobObject(IntPtr job, uint exitCode);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool TerminateProcess(IntPtr process, uint exitCode);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint ResumeThread(IntPtr thread);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint WaitForSingleObject(IntPtr handle, uint milliseconds);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetExitCodeProcess(IntPtr process, out uint exitCode);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr handle);

        [DllImport("kernel32.dll")]
        private static extern uint SetErrorMode(uint mode);

        [DllImport("ntdll.dll")]
        private static extern int NtSuspendProcess(IntPtr process);

        private IntPtr _desktop;
        private IntPtr _job;
        private IntPtr _process;

        public int ProcessId { get; private set; }
        public bool InJob { get; private set; }
        public string Error { get; private set; }

        public bool Start(string exe, string commandLine, string desktopName, string directory)
        {
            if (!string.IsNullOrEmpty(desktopName))
            {
                _desktop = CreateDesktop(desktopName, IntPtr.Zero, IntPtr.Zero, 0, DesktopAccess, IntPtr.Zero);
                if (_desktop == IntPtr.Zero)
                {
                    Error = "Could not create the hidden desktop, Win32 error " + Marshal.GetLastWin32Error() + ", so the player was not started";
                    return false;
                }
            }
            _job = CreateJobObject(IntPtr.Zero, null);
            if (_job != IntPtr.Zero)
            {
                ExtendedLimit limit = new ExtendedLimit();
                limit.Basic.LimitFlags = KillOnJobClose | DieOnUnhandledException;
                SetInformationJobObject(_job, ExtendedLimitInformation, ref limit, Marshal.SizeOf(typeof(ExtendedLimit)));
                uint ui = UiLimitDesktop;
                SetInformationJobObject(_job, UiRestrictions, ref ui, 4);
            }
            StartupInfo startup = new StartupInfo();
            startup.cb = Marshal.SizeOf(typeof(StartupInfo));
            if (!string.IsNullOrEmpty(desktopName))
            {
                startup.lpDesktop = "WinSta0\\" + desktopName;
            }
            StringBuilder line = new StringBuilder(commandLine);
            ProcessInformation info;
            uint previous = SetErrorMode(QuietErrorMode);
            SetErrorMode(previous | QuietErrorMode);
            bool created = CreateProcess(exe, line, IntPtr.Zero, IntPtr.Zero, false, CreateSuspended, IntPtr.Zero, directory, ref startup, out info);
            int createError = Marshal.GetLastWin32Error();
            SetErrorMode(previous);
            if (!created)
            {
                Error = "The player did not start, Win32 error " + createError;
                return false;
            }
            _process = info.hProcess;
            ProcessId = info.dwProcessId;
            InJob = _job != IntPtr.Zero && AssignProcessToJobObject(_job, info.hProcess);
            ResumeThread(info.hThread);
            CloseHandle(info.hThread);
            return true;
        }

        public bool WaitExit(int milliseconds)
        {
            return WaitForSingleObject(_process, (uint)milliseconds) == 0;
        }

        public bool Suspend()
        {
            return _process != IntPtr.Zero && NtSuspendProcess(_process) == 0;
        }

        public void Kill()
        {
            if (InJob)
            {
                TerminateJobObject(_job, 1);
            }
            else
            {
                TerminateProcess(_process, 1);
            }
            WaitForSingleObject(_process, 10000);
        }

        public long ExitCode()
        {
            uint code;
            if (_process != IntPtr.Zero && GetExitCodeProcess(_process, out code))
            {
                return code;
            }
            return -1;
        }

        public void Dispose()
        {
            if (_job != IntPtr.Zero)
            {
                CloseHandle(_job);
                _job = IntPtr.Zero;
            }
            if (_process != IntPtr.Zero)
            {
                CloseHandle(_process);
                _process = IntPtr.Zero;
            }
            if (_desktop != IntPtr.Zero)
            {
                CloseDesktop(_desktop);
                _desktop = IntPtr.Zero;
            }
        }
    }
}
'@
if (-not ('PlayRunner.Player' -as [type])) { Add-Type -TypeDefinition $helper -Language CSharp }

if ($ClearMute) {
    $clearLog = Join-Path $Out 'clear-mute.log'
    $clearLine = (@($Exe, '-screen-width', '640', '-screen-height', '360', '-screen-fullscreen', '0', '-logFile', $clearLog) | ForEach-Object { ConvertTo-ArgText $_ }) -join ' '
    $clearer = New-Object PlayRunner.Player
    $seen = 0
    $found = 0
    $mutedBefore = 0
    $verified = 0
    $frozen = $false
    try {
        if (-not $clearer.Start($Exe, $clearLine, ('pgd-clear-' + [guid]::NewGuid().ToString('N')), (Split-Path -Parent $Exe))) {
            Write-Output ($clearer.Error + '.')
            exit 5
        }
        $clock = [Diagnostics.Stopwatch]::StartNew()
        while (-not $clearer.WaitExit(5)) {
            $unreadable = 0
            $null = [PlayRunner.Quiet]::PeekProcess([uint32]$clearer.ProcessId, [ref]$seen, [ref]$unreadable)
            if ($seen -gt 0) { break }
            if ($clock.Elapsed.TotalSeconds -gt $TimeoutSeconds) { break }
        }
        if ($seen -gt 0) {
            $frozen = $clearer.Suspend()
            if ($frozen) {
                Start-Sleep -Milliseconds 600
                $verified = [PlayRunner.Quiet]::UnmuteProcess([uint32]$clearer.ProcessId, [ref]$found, [ref]$mutedBefore)
            }
        }
        $clearer.Kill()
    } finally {
        $clearer.Dispose()
    }
    if ($seen -eq 0) {
        Write-Output ('No audio session appeared for ' + $Exe + ' within ' + $TimeoutSeconds + ' s, so nothing changed.')
        exit 3
    }
    if (-not $frozen) {
        Write-Output 'The player could not be frozen, so it was stopped with its mute state as it was.'
        exit 1
    }
    if ($found -eq 0) {
        Write-Output 'The audio session closed while the player was frozen, so nothing could be checked.'
        exit 1
    }
    $before = 'no'
    if ($mutedBefore -gt 0) { $before = 'yes, on ' + $mutedBefore + ' of ' + $found + ' sessions' }
    Write-Output ('Windows had a mute remembered for ' + $Exe + ': ' + $before + '. Sessions that read back unmuted: ' + $verified + ' of ' + $found + '.')
    if ($verified -lt $found) { exit 1 }
    exit 0
}

$outLock = Enter-NamedLock 'pgd-play-out-' $Out $TimeoutSeconds
if (-not $outLock) {
    Write-Output ('Another run still used ' + $Out + ' after ' + $TimeoutSeconds + ' s, so the player was not started and its files were left alone.')
    exit 7
}
try {
    Get-ChildItem -LiteralPath $Out -File | Where-Object { $_.Name -eq 'perf.jsonl' -or $_.Name -eq 'player.log' -or $_.Name -like 'shot-*.png' } | Remove-Item -Force -ErrorAction Stop

    $inv = [Globalization.CultureInfo]::InvariantCulture
    $argList = New-Object System.Collections.Generic.List[string]
    $argList.AddRange([string[]]@(
        '-screen-width', "$Width", '-screen-height', "$Height", '-screen-fullscreen', '0',
        '-logFile', $log,
        '-perf', $perf, '-perfLabel', $Label, '-perfWarmup', $Warmup.ToString($inv), '-perfSeconds', $Seconds.ToString($inv)
    ))
    if ($film) {
        $argList.AddRange([string[]]@(
            '-autoshot', $Out, '-autoshotDelay', $Warmup.ToString($inv), '-autoshotInterval', $ShotInterval.ToString($inv),
            '-autoshotCount', "$Shots"
        ))
        $lastDue = $Warmup + ($Shots - 1) * $ShotInterval
        if ($lastDue + 15 -gt $TimeoutSeconds) {
            Write-Output ('Warning: the last shot is due ' + $lastDue.ToString('0.0', $inv) + ' s after start, close to -TimeoutSeconds ' + $TimeoutSeconds + '; raise it if the run times out.')
        }
    }
    else {
        $argList.Add('-perfQuit')
        if ($Shots -gt 0) {
            $interval = [Math]::Max(0.5, ($Seconds - 2) / $Shots)
            $argList.AddRange([string[]]@(
                '-autoshot', $Out, '-autoshotDelay', ($Warmup + 1).ToString($inv), '-autoshotInterval', $interval.ToString($inv),
                '-autoshotCount', "$Shots", '-autoshotKeep'
            ))
        }
    }
    foreach ($m in [regex]::Matches($GameArgs, '"([^"]*)"|(\S+)')) {
        if ($m.Groups[1].Success) { $argList.Add($m.Groups[1].Value) } else { $argList.Add($m.Groups[2].Value) }
    }
    $runExe = $Exe
    $twinNote = ''
    $twinLock = $null
    if (-not $Sound) {
        $twinDir = (Split-Path -Parent $Exe) + '-hidden'
        $twinLock = Enter-NamedLock 'pgd-play-twin-' $twinDir $TimeoutSeconds
        if (-not $twinLock) {
            Write-Output ('Another run still held ' + $twinDir + ' after ' + $TimeoutSeconds + ' s, so the player was not started.')
            exit 7
        }
        try {
            $runExe = New-HiddenTwin $Exe
        } catch {
            $reason = $_.Exception.Message
            Exit-NamedLock $twinLock
            Write-Output ('No linked twin (' + $reason + '), so the player was not started and no mute lands on ' + $Exe + '.')
            exit 7
        }
        $twinNote = 'Started from ' + $runExe + ', a linked twin, so the mute Windows remembers stays off ' + $Exe + '.'
    }
    $commandLine = ((@($runExe) + $argList.ToArray()) | ForEach-Object { ConvertTo-ArgText $_ }) -join ' '

    $desktopName = ''
    if (-not $Visible) { $desktopName = 'pgd-play-' + [guid]::NewGuid().ToString('N') }
    $player = New-Object PlayRunner.Player
    $timedOut = $false
    $muted = 0
    $firstSight = ''
    $soundSessions = 0
    $soundMuted = 0
    $exitCode = -1
    try {
        if (-not $player.Start($runExe, $commandLine, $desktopName, (Split-Path -Parent $runExe))) {
            Write-Output ($player.Error + '.')
            exit 5
        }
        if (-not $player.InJob) {
            Write-Output 'Warning: the player is outside a job object, so an interrupted run can leave it running.'
        }
        $clock = [Diagnostics.Stopwatch]::StartNew()
        $nextMute = 0
        $waitMs = 5
        while (-not $player.WaitExit($waitMs)) {
            if (-not $Sound) {
                $now = $clock.ElapsedMilliseconds
                if ($now -ge $nextMute) {
                    $found = 0
                    $already = 0
                    $count = [PlayRunner.Quiet]::MuteProcess([uint32]$player.ProcessId, [ref]$found, [ref]$already)
                    if ($found -gt 0 -and -not $firstSight) {
                        if ($already -gt 0) { $firstSight = 'Windows had it muted already' } else { $firstSight = 'muted by this script' }
                    }
                    if ($count -gt $muted) { $muted = $count }
                    if ($muted -gt 0) {
                        $nextMute = $now + 250
                        $waitMs = 10
                    }
                }
            }
            elseif ($soundSessions -eq 0) {
                $now = $clock.ElapsedMilliseconds
                if ($now -ge $nextMute) {
                    $unreadable = 0
                    $soundMuted = [PlayRunner.Quiet]::PeekProcess([uint32]$player.ProcessId, [ref]$soundSessions, [ref]$unreadable)
                    $nextMute = $now + 250
                }
            }
            if ($clock.Elapsed.TotalSeconds -gt $TimeoutSeconds) {
                $player.Kill()
                $timedOut = $true
                break
            }
        }
        $exitCode = $player.ExitCode()
    } finally {
        $player.Dispose()
        Exit-NamedLock $twinLock
    }

    $mode = 'hidden desktop'
    if ($Visible) { $mode = 'on screen' }
    $audio = 'muting off, no audio session seen'
    if ($soundSessions -gt 0) {
        if ($soundMuted -gt 0) { $audio = 'muting off, but Windows remembers a mute for this exe, so it stayed silent (clear it with -ClearMute)' } else { $audio = 'muting off, sound on' }
    }
    if (-not $Sound) {
        $audio = 'muted audio sessions: ' + $muted
        if ($firstSight) { $audio += ' (' + $firstSight + ')' }
    }
    Write-Output ('Player ran on a ' + $mode + ', ' + $audio + ', exit code ' + $exitCode + '.')
    if ($twinNote) { Write-Output $twinNote }
    Write-Output "Run folder: $Out"
    if ($timedOut) { Write-Output "Timed out after $TimeoutSeconds s; the player was stopped." }

    $graphics = @(Select-String -LiteralPath $log -Pattern 'Version:\s+(Direct3D|Vulkan|OpenGL)' -ErrorAction SilentlyContinue)
    if ($graphics.Count -gt 0) { Write-Output ('Graphics: ' + $graphics[0].Line.Trim()) }

    $hasPerf = Test-Path -LiteralPath $perf
    if ($hasPerf) { Get-Content -LiteralPath $perf } else { Write-Output 'No perf.jsonl was written.' }

    $errors = @(Select-String -LiteralPath $log -Pattern 'Exception|error CS|NullReference|Debug:LogError|Assertion failed|Crash!!!' -ErrorAction SilentlyContinue | Where-Object { $_.Line -notmatch '(?i)token|bearer|authorization' })
    Write-Output ('Player log errors: ' + $errors.Count)
    $errors | Select-Object -First 5 | ForEach-Object { $_.Line }

    $shotsOk = $true
    if ($film) {
        $shotFiles = @(Get-ChildItem -LiteralPath $Out -Filter 'shot-*.png' -File | Where-Object { $_.BaseName -match '^shot-\d+$' } | Sort-Object { [int]($_.BaseName.Substring(5)) })
        $wanted = '{0}x{1}' -f $Width, $Height
        $odd = 0
        foreach ($s in $shotFiles) {
            if ($s.Length -eq 0) {
                $shotsOk = $false
                Write-Output ('Empty: ' + $s.FullName)
                continue
            }
            $size = Get-PngSize $s.FullName
            if ($size -ne $wanted) {
                $odd++
                if ($odd -le 3) { Write-Output ('Warning: {0} is {1}, not the requested {2}.' -f $s.Name, $size, $wanted) }
            }
        }
        if ($odd -gt 3) { Write-Output ('Warning: ' + $odd + ' shots are not ' + $wanted + '.') }
        if ($shotFiles.Count -gt 0) {
            Write-Output ('First shot: ' + $shotFiles[0].FullName)
            Write-Output ('Last shot: ' + $shotFiles[$shotFiles.Count - 1].FullName)
        }
        if ($shotFiles.Count -gt 1) {
            $gapSum = 0.0
            $gapMin = [double]::MaxValue
            $gapMax = 0.0
            for ($i = 1; $i -lt $shotFiles.Count; $i++) {
                $gap = ($shotFiles[$i].LastWriteTimeUtc - $shotFiles[$i - 1].LastWriteTimeUtc).TotalSeconds
                $gapSum += $gap
                if ($gap -lt $gapMin) { $gapMin = $gap }
                if ($gap -gt $gapMax) { $gapMax = $gap }
            }
            $gapMean = $gapSum / ($shotFiles.Count - 1)
            Write-Output ('Shot spacing by file time: mean {0} s, min {1} s, max {2} s, asked {3} s' -f $gapMean.ToString('0.000', $inv), $gapMin.ToString('0.000', $inv), $gapMax.ToString('0.000', $inv), $ShotInterval.ToString($inv))
            if ($gapMean -gt 1.5 * $ShotInterval) {
                Write-Output 'Warning: the shots came slower than asked, so captures cost more than the interval; a smaller -Width and -Height make them cheaper.'
            }
        }
        Write-Output ('Film: {0} of {1} shots, every {2} s from {3} s. GIF: python -I tools\frames-gif.py "{4}"' -f $shotFiles.Count, $Shots, $ShotInterval.ToString($inv), $Warmup.ToString($inv), $Out)
        if ($shotFiles.Count -ne $Shots) { $shotsOk = $false }
    }
    elseif ($Shots -gt 0) {
        $shotFiles = @(Get-ChildItem -LiteralPath $Out -Filter 'shot-*.png' -File | Sort-Object Name)
        foreach ($s in $shotFiles) {
            $size = 'empty'
            if ($s.Length -gt 0) { $size = Get-PngSize $s.FullName } else { $shotsOk = $false }
            Write-Output ('{0}  {1}' -f $s.FullName, $size)
            if ($size -ne 'empty' -and $size -ne ('{0}x{1}' -f $Width, $Height)) {
                Write-Output ('Warning: {0} is {1}, not the requested {2}x{3}.' -f $s.Name, $size, $Width, $Height)
                $shotsOk = $false
            }
        }
        Write-Output ('Screenshots: {0} of {1}' -f $shotFiles.Count, $Shots)
        if ($shotFiles.Count -ne $Shots) { $shotsOk = $false }
    }

    if ($Jpeg -and $Shots -gt 0 -and $shotFiles.Count -gt 0) {
        $code = @'
import glob, os, sys
from PIL import Image
before = after = 0
for png in glob.glob(os.path.join(sys.argv[1], 'shot-*.png')):
    jpg = png[:-4] + '.jpg'
    with Image.open(png) as shot:
        size = shot.size
        shot.convert('RGB').save(jpg, quality=92, subsampling=0)
    with Image.open(jpg) as copy:
        copy.load()
        assert copy.size == size, jpg
    before += os.path.getsize(png)
    after += os.path.getsize(jpg)
    os.remove(png)
print('Shots kept as JPEG: %.0f MB in place of %.0f MB' % (after / 1e6, before / 1e6))
'@
        & python -I -c $code $Out
    }

    if ($timedOut) { exit 3 }
    if (-not $hasPerf) { exit 4 }
    if ($errors.Count -gt 0) { exit 1 }
    if ($exitCode -ne 0) {
        Write-Output ('The player exited with code ' + $exitCode + ', not 0.')
        exit 9
    }
    if (-not $shotsOk) { exit 6 }
    exit 0
} finally {
    Exit-NamedLock $outLock
}
