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
    [int]$TimeoutSeconds = 180,
    [switch]$Visible,
    [switch]$Sound
)

$repo = Split-Path -Parent $PSScriptRoot
if (-not $Exe) { $Exe = Join-Path $repo 'Artifacts\builds\Windows\game.exe' }
if (-not (Test-Path -LiteralPath $Exe)) {
    Write-Output "No build at $Exe. Run tools\build.ps1 first."
    exit 2
}
$Exe = (Resolve-Path -LiteralPath $Exe).Path
if (-not $Out) { $Out = Join-Path $repo ("Artifacts\runs\" + $Label) }
New-Item -ItemType Directory -Force -Path $Out | Out-Null
$perf = Join-Path $Out 'perf.jsonl'
$log = Join-Path $Out 'player.log'
if (Test-Path -LiteralPath $perf) { Remove-Item -LiteralPath $perf }

$helper = @'
using System;
using System.Runtime.InteropServices;
using System.Text;

namespace PlayBuild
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
        [PreserveSig] int GetDevice(IntPtr id, out IMMDevice device);
        [PreserveSig] int RegisterEndpointNotificationCallback(IntPtr client);
        [PreserveSig] int UnregisterEndpointNotificationCallback(IntPtr client);
    }

    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IMMDeviceCollection
    {
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int Item(int index, out IMMDevice device);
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
        [PreserveSig] int GetSession(int index, out IAudioSessionControl2 session);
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
        [PreserveSig] int GetProcessId(out int pid);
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
        public static int MuteProcess(int pid)
        {
            int muted = 0;
            if (pid <= 0)
            {
                return 0;
            }
            IMMDeviceEnumerator enumerator = (IMMDeviceEnumerator)(new MMDeviceEnumeratorClass());
            IMMDeviceCollection devices;
            if (enumerator.EnumAudioEndpoints(0, 1, out devices) != 0 || devices == null)
            {
                return 0;
            }
            int count;
            devices.GetCount(out count);
            Guid managerId = typeof(IAudioSessionManager2).GUID;
            for (int d = 0; d < count; d++)
            {
                IMMDevice device;
                if (devices.Item(d, out device) != 0 || device == null)
                {
                    continue;
                }
                object instance;
                if (device.Activate(ref managerId, 23, IntPtr.Zero, out instance) != 0 || instance == null)
                {
                    continue;
                }
                IAudioSessionManager2 manager = (IAudioSessionManager2)instance;
                IAudioSessionEnumerator sessions;
                if (manager.GetSessionEnumerator(out sessions) != 0 || sessions == null)
                {
                    continue;
                }
                int sessionCount;
                sessions.GetCount(out sessionCount);
                for (int i = 0; i < sessionCount; i++)
                {
                    IAudioSessionControl2 control;
                    if (sessions.GetSession(i, out control) != 0 || control == null)
                    {
                        continue;
                    }
                    int owner;
                    if (control.GetProcessId(out owner) != 0 || owner != pid)
                    {
                        continue;
                    }
                    ISimpleAudioVolume volume = control as ISimpleAudioVolume;
                    if (volume == null)
                    {
                        continue;
                    }
                    Guid context = Guid.Empty;
                    volume.SetMute(1, ref context);
                    int state;
                    if (volume.GetMute(out state) == 0 && state != 0)
                    {
                        muted++;
                    }
                }
            }
            return muted;
        }
    }

    public static class Hidden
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

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr CreateDesktop(string name, IntPtr device, IntPtr mode, int flags, int access, IntPtr attributes);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool CloseDesktop(IntPtr desktop);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CreateProcess(string application, StringBuilder commandLine, IntPtr processAttributes, IntPtr threadAttributes, bool inheritHandles, int flags, IntPtr environment, string directory, ref StartupInfo startup, out ProcessInformation info);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr handle);

        public static IntPtr OpenDesktop(string name)
        {
            return CreateDesktop(name, IntPtr.Zero, IntPtr.Zero, 0, 0x10000000, IntPtr.Zero);
        }

        public static bool Close(IntPtr desktop)
        {
            return CloseDesktop(desktop);
        }

        public static int Start(string exe, string arguments, string desktop, string directory)
        {
            StartupInfo startup = new StartupInfo();
            startup.cb = Marshal.SizeOf(typeof(StartupInfo));
            if (!string.IsNullOrEmpty(desktop))
            {
                startup.lpDesktop = "WinSta0\\" + desktop;
            }
            StringBuilder line = new StringBuilder("\"" + exe + "\" " + arguments);
            ProcessInformation info;
            if (!CreateProcess(null, line, IntPtr.Zero, IntPtr.Zero, false, 0, IntPtr.Zero, directory, ref startup, out info))
            {
                return -Marshal.GetLastWin32Error();
            }
            CloseHandle(info.hThread);
            CloseHandle(info.hProcess);
            return info.dwProcessId;
        }
    }
}
'@
if (-not ('PlayBuild.Hidden' -as [type])) { Add-Type -TypeDefinition $helper -Language CSharp }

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
$commandArgs = ($argList | ForEach-Object { "$_" }) -join ' '

$desktopName = ''
$desktop = [IntPtr]::Zero
if (-not $Visible) {
    $desktopName = 'pgd-play-' + $PID
    $desktop = [PlayBuild.Hidden]::OpenDesktop($desktopName)
    if ($desktop -eq [IntPtr]::Zero) {
        Write-Output 'Could not create the hidden desktop, so the player was not started.'
        exit 5
    }
}

$procId = [PlayBuild.Hidden]::Start($Exe, $commandArgs, $desktopName, (Split-Path -Parent $Exe))
if ($procId -le 0) {
    if ($desktop -ne [IntPtr]::Zero) { [PlayBuild.Hidden]::Close($desktop) | Out-Null }
    Write-Output ("The player did not start, Win32 error " + (-$procId) + ".")
    exit 5
}

$clock = [Diagnostics.Stopwatch]::StartNew()
$muted = 0
$nextMute = 0
$timedOut = $false
while ($true) {
    $running = Get-Process -Id $procId -ErrorAction SilentlyContinue
    if (-not $running) { break }
    if (-not $Sound) {
        $now = $clock.ElapsedMilliseconds
        if ($now -ge $nextMute) {
            $count = [PlayBuild.Quiet]::MuteProcess($procId)
            if ($count -gt $muted) { $muted = $count }
            if ($muted -gt 0) { $nextMute = $now + 250 } else { $nextMute = $now + 10 }
        }
    }
    if ($clock.Elapsed.TotalSeconds -gt $TimeoutSeconds) {
        Stop-Process -Id $procId -Force -ErrorAction SilentlyContinue
        $timedOut = $true
        break
    }
    Start-Sleep -Milliseconds 10
}
if ($desktop -ne [IntPtr]::Zero) { [PlayBuild.Hidden]::Close($desktop) | Out-Null }

$mode = 'hidden desktop'
if ($Visible) { $mode = 'on screen' }
$audio = 'muted audio sessions: ' + $muted
if ($Sound) { $audio = 'sound on' }
Write-Output ("Player ran on a " + $mode + ", " + $audio + ".")
if ($timedOut) {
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
