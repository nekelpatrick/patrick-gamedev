[CmdletBinding()]
param(
    [string]$ProjectPath
)

$ErrorActionPreference = 'Continue'
$cliEnv = @{}
foreach ($name in 'UNITY_NON_INTERACTIVE', 'UNITY_NO_BANNER', 'UNITY_NO_PAGER') {
    $cliEnv[$name] = [Environment]::GetEnvironmentVariable($name)
}
$env:UNITY_NON_INTERACTIVE = '1'
$env:UNITY_NO_BANNER = '1'
$env:UNITY_NO_PAGER = '1'
$repoRoot = Split-Path -Parent $PSScriptRoot
if (-not $ProjectPath) { $ProjectPath = Join-Path $repoRoot 'game' }
$ProjectPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($ProjectPath).TrimEnd('\')

$rows = New-Object System.Collections.Generic.List[object]
$missingRequired = New-Object System.Collections.Generic.List[string]

function Add-DoctorRow {
    param([string]$Tool, [string]$Status, [string]$Detail, [switch]$Required)
    $rows.Add([pscustomobject]@{ Tool = $Tool; Status = $Status; Detail = $Detail })
    if ($Required -and $Status -eq 'MISSING') { $missingRequired.Add($Tool) }
}

function Test-OnPath {
    param([string]$Name)
    return [bool](Get-Command $Name -CommandType Application -ErrorAction SilentlyContinue)
}

function Get-CommandOutput {
    param([string]$Exe, [string[]]$Arguments)
    try {
        $out = & $Exe @Arguments 2>$null
    } catch {
        return @()
    }
    return @($out | ForEach-Object { "$_".Trim() } | Where-Object { $_ })
}

function Get-FirstLine {
    param([string]$Exe, [string[]]$Arguments)
    return (@(Get-CommandOutput $Exe $Arguments) | Select-Object -First 1)
}

function Get-FileVersionText {
    param([string]$Path, [switch]$Numeric)
    $info = (Get-Item -LiteralPath $Path).VersionInfo
    if ($Numeric -and ($info.FileMajorPart -or $info.FileMinorPart -or $info.FileBuildPart)) {
        return '{0}.{1}.{2}' -f $info.FileMajorPart, $info.FileMinorPart, $info.FileBuildPart
    }
    $v = $info.ProductVersion
    if (-not $v) { return 'installed' }
    $v = ($v -replace '\s', '') -replace ',', '.'
    if ($v -match '^(\d+\.\d+\.\d+)\.0$') { return $Matches[1] }
    return $v
}

function Get-UnityVersionKey {
    param([string]$Version)
    if ($Version -match '^(\d+)\.(\d+)\.(\d+)([a-z])(\d+)') {
        return '{0:D6}.{1:D6}.{2:D6}{3}{4:D6}' -f [int]$Matches[1], [int]$Matches[2], [int]$Matches[3], $Matches[4], [int]$Matches[5]
    }
    return $Version
}

function Find-ChildExe {
    param([string]$Root, [string]$DirFilter, [string]$RelativeExe)
    if (-not $Root -or -not (Test-Path -LiteralPath $Root -PathType Container)) { return $null }
    return Get-ChildItem -LiteralPath $Root -Directory -Filter $DirFilter -ErrorAction SilentlyContinue |
        Sort-Object { $v = $null; if ([version]::TryParse(($_.Name -replace '^\D+', ''), [ref]$v)) { $v } else { [version]'0.0' } }, Name -Descending |
        ForEach-Object { Join-Path $_.FullName $RelativeExe } |
        Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } |
        Select-Object -First 1
}

function Get-FileTailLines {
    param([string]$Path, [int]$MaxBytes = 1048576)
    $share = [System.IO.FileShare]'ReadWrite, Delete'
    $stream = [System.IO.File]::Open($Path, [System.IO.FileMode]::Open, [System.IO.FileAccess]::Read, $share)
    try {
        $partial = $stream.Length -gt $MaxBytes
        if ($partial) { [void]$stream.Seek(-$MaxBytes, [System.IO.SeekOrigin]::End) }
        $reader = New-Object System.IO.StreamReader($stream, [System.Text.Encoding]::UTF8)
        $lines = $reader.ReadToEnd() -split "`r?`n"
    } finally {
        $stream.Dispose()
    }
    if ($partial) { $lines = @($lines | Select-Object -Skip 1) }
    return $lines
}

function Resolve-UnityCli {
    param([string]$Name, [string]$FallbackPath)
    foreach ($hit in @(Get-Command $Name -CommandType Application -All -ErrorAction SilentlyContinue)) {
        $description = $null
        try { $description = (Get-Item -LiteralPath $hit.Source -ErrorAction Stop).VersionInfo.FileDescription } catch { $description = $null }
        $editorData = Join-Path (Split-Path -Parent $hit.Source) 'Data\Managed\UnityEngine.dll'
        # an editor folder on PATH makes Unity.com and Unity.exe answer to the name unity
        if ($description -eq 'Unity Editor' -or (Test-Path -LiteralPath $editorData -PathType Leaf)) { continue }
        return [pscustomobject]@{ Path = $hit.Source; Fallback = $false }
    }
    if ($FallbackPath -and (Test-Path -LiteralPath $FallbackPath -PathType Leaf)) {
        return [pscustomobject]@{ Path = $FallbackPath; Fallback = $true }
    }
    return $null
}

function Invoke-UnityCliJson {
    param([string]$Exe, [string[]]$Arguments)
    $result = [pscustomobject]@{ ExitCode = $null; Json = $null }
    if (-not $Exe) { return $result }
    $out = $null
    try {
        $out = & $Exe @Arguments --non-interactive --format json 2>$null
        $result.ExitCode = $LASTEXITCODE
    } catch {
        return $result
    }
    $text = (@($out) -join "`n").Trim()
    if ($text) {
        try { $result.Json = $text | ConvertFrom-Json -ErrorAction Stop } catch { $result.Json = $null }
    }
    return $result
}

function Get-UnityCliVersion {
    param($Result)
    if ($Result -and $Result.ExitCode -eq 0 -and $Result.Json -and $Result.Json.data) {
        $version = [string]$Result.Json.data.version
        if ($version) { return $version }
    }
    return $null
}

function Test-PathListHasFolder {
    param([string]$PathList, [string]$Folder)
    if (-not $PathList -or -not $Folder) { return $false }
    $want = $Folder.TrimEnd('\')
    foreach ($entry in ($PathList -split ';')) {
        $item = [Environment]::ExpandEnvironmentVariables($entry.Trim().Trim('"')).TrimEnd('\')
        if ($item -and $item -ieq $want) { return $true }
    }
    return $false
}

function Add-UnityCliRow {
    param($Cli, $Version, [string]$ProcessPath, [string]$UserPath, [string]$UpdateCheckFile)
    if (-not $Cli) {
        Add-DoctorRow 'Unity CLI' 'MISSING' 'not on PATH and not at %LOCALAPPDATA%\Unity\bin\unity.exe (install: irm https://unity.com/install.ps1 | iex)' -Required
        return
    }
    $current = Get-UnityCliVersion $Version
    if (-not $current) {
        $reason = 'did not run'
        if ($Version -and $null -ne $Version.ExitCode) {
            $reason = "exit $($Version.ExitCode)"
            if ($Version.ExitCode -eq 0) { $reason = 'printed no version' }
        }
        Add-DoctorRow 'Unity CLI' 'WARN' "$($Cli.Path), unity version $reason" -Required
        return
    }
    $status = 'OK'
    $detail = "$current at $($Cli.Path)"
    if ($Cli.Fallback) {
        $folder = Split-Path -Parent $Cli.Path
        if (Test-PathListHasFolder $UserPath $folder) {
            $detail += ', not on this shell PATH yet (resolved by fallback)'
        } elseif (-not (Test-PathListHasFolder $ProcessPath $folder)) {
            $status = 'WARN'
            $detail += ', resolved by fallback, its folder is not on the user PATH'
        }
    }
    if ($UpdateCheckFile -and (Test-Path -LiteralPath $UpdateCheckFile -PathType Leaf)) {
        try {
            $latest = [string](Get-Content -LiteralPath $UpdateCheckFile -Raw -Encoding UTF8 -ErrorAction Stop | ConvertFrom-Json -ErrorAction Stop).latestVersion
            if ($latest -and ([version]$latest -gt [version]$current)) { $detail += ", $latest available" }
        } catch {
            $latest = $null
        }
    }
    Add-DoctorRow 'Unity CLI' $status $detail -Required
}

function Add-UnityHubRow {
    param([string]$PackageName, [string]$HubInfoFile, [string]$LegacyExe)
    $package = $null
    if ($PackageName) {
        try {
            $package = @(Get-AppxPackage -Name $PackageName -ErrorAction Stop) |
                Sort-Object { [version]$_.Version } -Descending | Select-Object -First 1
        } catch {
            $package = $null
        }
    }
    if ($package) {
        Add-DoctorRow 'Unity Hub' 'OK' "$($package.Version) (MSIX)"
        return
    }
    $info = $null
    if ($HubInfoFile -and (Test-Path -LiteralPath $HubInfoFile -PathType Leaf)) {
        try {
            $info = Get-Content -LiteralPath $HubInfoFile -Raw -Encoding UTF8 -ErrorAction Stop | ConvertFrom-Json -ErrorAction Stop
        } catch {
            $info = $null
        }
    }
    if ($info -and $info.executablePath -and (Test-Path -LiteralPath $info.executablePath -PathType Leaf)) {
        Add-DoctorRow 'Unity Hub' 'OK' "$($info.version) at $($info.executablePath)"
    } elseif ($LegacyExe -and (Test-Path -LiteralPath $LegacyExe -PathType Leaf)) {
        Add-DoctorRow 'Unity Hub' 'OK' (Get-FileVersionText $LegacyExe)
    } else {
        Add-DoctorRow 'Unity Hub' 'WARN' 'not found (optional: the unity CLI manages editors and projects)'
    }
}

function Get-LicenseUpdateDate {
    param([string]$Path)
    try { $text = @(Get-FileTailLines $Path) -join "`n" } catch { return $null }
    $style = [System.Globalization.DateTimeStyles]'AdjustToUniversal, AssumeUniversal'
    $dates = @([regex]::Matches($text, '<UpdateDate>([^<]+)</UpdateDate>') | ForEach-Object {
        $d = [datetime]::MinValue
        if ([datetime]::TryParse($_.Groups[1].Value.Trim(), [System.Globalization.CultureInfo]::InvariantCulture, $style, [ref]$d)) { $d }
    } | Sort-Object)
    if ($dates.Count -eq 0) { return $null }
    return $dates[0]
}

function Add-UnityLicenseRow {
    param([string[]]$LicenseFiles, [string]$ClientLog, [datetime]$NowUtc = [datetime]::UtcNow)
    $license = @($LicenseFiles | Where-Object { $_ -and (Test-Path -LiteralPath $_ -PathType Leaf) }) | Select-Object -First 1
    if (-not $license) {
        Add-DoctorRow 'Unity license' 'WARN' 'no license file, sign in with: unity auth login (batchmode needs it)'
        return
    }
    $name = Split-Path -Leaf $license
    $lines = @()
    if ($ClientLog -and (Test-Path -LiteralPath $ClientLog -PathType Leaf)) {
        try { $lines = @(Get-FileTailLines $ClientLog) } catch { $lines = @() }
    }
    $ignoredCount = @{}
    $ignoredReason = @{}
    $verdict = $null
    $verdictTime = $null
    foreach ($line in $lines) {
        if ($line -notlike '*license*') { continue }
        if ($line -notmatch '^(\d{4}-\d\d-\d\d \d\d:\d\d)\S* - \[\s*(\d+)\] - \[([^\]]*)\]') { continue }
        $when = $Matches[1]
        $key = $Matches[2] + '/' + $Matches[3]
        if ($line -match 'Ignoring license:') {
            $ignoredCount[$key] = 1 + [int]$ignoredCount[$key]
            $reason = 'ignored'
            if ($line -match '\((\w+)\)\s*$') { $reason = $Matches[1] }
            $ignoredReason[$key] = $reason
        } elseif ($line -match 'Processed (\d+) license files') {
            $processed = [int]$Matches[1]
            if ($processed -eq 0) {
                $verdict = 'no license loaded'
            } elseif ($processed -gt [int]$ignoredCount[$key]) {
                $verdict = 'valid'
            } else {
                $verdict = $ignoredReason[$key]
            }
            $verdictTime = $when
            $ignoredCount.Remove($key)
            $ignoredReason.Remove($key)
        }
    }
    $updateUtc = $null
    if ($verdict -eq 'valid') { $updateUtc = Get-LicenseUpdateDate $license }
    $verdictUtc = $null
    if ($updateUtc) {
        $verdictUtc = [datetime]::ParseExact($verdictTime, 'yyyy-MM-dd HH:mm', [System.Globalization.CultureInfo]::InvariantCulture, [System.Globalization.DateTimeStyles]'AdjustToUniversal, AssumeUniversal')
    }
    # a valid verdict logged before the license UpdateDate says nothing once that date has passed
    if ($updateUtc -and $updateUtc -gt $verdictUtc -and $updateUtc -lt $NowUtc) {
        Add-DoctorRow 'Unity license' 'WARN' ("last verdict valid ($verdictTime UTC), but license UpdateDate {0:yyyy-MM-dd HH:mm} UTC has passed since, sign in with: unity auth login" -f $updateUtc)
    } elseif ($verdict -eq 'valid') {
        Add-DoctorRow 'Unity license' 'OK' "$name valid per licensing client log ($verdictTime UTC)"
    } elseif ($verdict) {
        Add-DoctorRow 'Unity license' 'WARN' "not valid: $verdict ($verdictTime UTC), sign in with: unity auth login"
    } else {
        Add-DoctorRow 'Unity license' 'WARN' "$name present, validity unknown (no verdict in licensing client log), sign in with: unity auth login"
    }
}

function Add-UnityLicenseStatusRow {
    param($Result, [string[]]$LicenseFiles, [string]$ClientLog)
    $code = $null
    if ($Result) { $code = $Result.ExitCode }
    $data = $null
    if ($code -eq 0 -and $Result.Json) { $data = $Result.Json.data }
    $inactive = $code -eq 3 -or $code -eq 4 -or ($data -and $data.active -is [bool] -and -not $data.active)
    if ($inactive) {
        Add-DoctorRow 'Unity license' 'WARN' 'no active license (sign in with: unity auth login)'
    } elseif ($data -and $data.active -is [bool] -and $data.signedIn -is [bool]) {
        $products = @($data.licenses | ForEach-Object { [string]$_.product } | Where-Object { $_ }) -join ', '
        if (-not $products) { $products = 'license active' }
        if ($data.signedIn) {
            Add-DoctorRow 'Unity license' 'OK' "$products (signed in)"
        } else {
            Add-DoctorRow 'Unity license' 'WARN' "$products, not signed in (sign in with: unity auth login)"
        }
    } elseif ($null -eq $code) {
        Add-UnityLicenseRow -LicenseFiles $LicenseFiles -ClientLog $ClientLog
    } elseif ($code -eq 0) {
        Add-DoctorRow 'Unity license' 'WARN' 'unity license status gave no readable status, so the license state is unknown'
    } else {
        Add-DoctorRow 'Unity license' 'WARN' "unity license status exited $code, so the license state is unknown"
    }
}

function Add-MergeDriverRow {
    param([string]$Driver, [string]$Recursive)
    if (-not $Driver) {
        Add-DoctorRow 'UnityYAMLMerge driver' 'WARN' 'not set, run tools/setup-git.ps1'
        return
    }
    if ($Driver -notmatch '^''([A-Za-z]:/[^'']*/UnityYAMLMerge\.exe)'' merge -h -p --force %O %B %A %A$') {
        Add-DoctorRow 'UnityYAMLMerge driver' 'WARN' "set to a command tools/setup-git.ps1 does not write ($Driver), rerun it"
        return
    }
    $exe = $Matches[1]
    if (-not (Test-Path -LiteralPath $exe -PathType Leaf)) {
        Add-DoctorRow 'UnityYAMLMerge driver' 'WARN' "set, but $exe is missing"
    } elseif ($Recursive -ne 'binary') {
        Add-DoctorRow 'UnityYAMLMerge driver' 'WARN' "set, but merge.unityyamlmerge.recursive is '$Recursive', not binary; run tools/setup-git.ps1"
    } else {
        Add-DoctorRow 'UnityYAMLMerge driver' 'OK' 'set, UnityYAMLMerge.exe found'
    }
}

function Add-UnityTermsRow {
    param($Result)
    $items = @()
    if ($Result -and $Result.ExitCode -eq 0 -and $Result.Json -and $Result.Json.data) {
        $items = @($Result.Json.data.items | Where-Object { $null -ne $_ })
    }
    $unreadable = @($items | Where-Object { $_.accepted -isnot [bool] -or -not $_.version })
    if ($items.Count -eq 0 -or $unreadable.Count -gt 0) {
        Add-DoctorRow 'Unity terms' 'INFO' 'not checked'
        return
    }
    $pending = @($items | Where-Object { -not $_.accepted } | ForEach-Object { [string]$_.version } | Sort-Object { Get-UnityVersionKey $_ } -Unique)
    if ($pending.Count -gt 0) {
        $target = '<version>'
        if ($pending.Count -eq 1) { $target = $pending[0] }
        Add-DoctorRow 'Unity terms' 'WARN' ('not accepted for {0} (accept with: unity terms accept {1})' -f ($pending -join ', '), $target)
    } else {
        $accepted = @($items | ForEach-Object { [string]$_.version } | Sort-Object { Get-UnityVersionKey $_ } -Unique)
        Add-DoctorRow 'Unity terms' 'OK' ('accepted for ' + ($accepted -join ', '))
    }
}

function Add-EditorBridgeRow {
    param([string]$Version, [bool]$ProjectExists, [string]$ProjectPath)
    if ($Version -notmatch '^(\d+)\.(\d+)\.(\d+)') {
        Add-DoctorRow 'Editor bridge' 'INFO' 'no editor to check'
        return
    }
    $major = [int]$Matches[1]
    $minor = [int]$Matches[2]
    $patch = [int]$Matches[3]
    if ($major -lt 6000) {
        Add-DoctorRow 'Editor bridge' 'WARN' "$Version is older than Unity 6; com.unity.pipeline needs 6000.0 or later"
    } elseif ($major -eq 6000 -and $minor -eq 5 -and $patch -le 2) {
        Add-DoctorRow 'Editor bridge' 'WARN' "$Version cannot run com.unity.pipeline (Unity excludes 6000.5.0 to 6000.5.2); unity status, command, recompile and MCP editor tools stay offline until 6000.5.3f1 or later is installed"
    } elseif (-not $ProjectExists) {
        Add-DoctorRow 'Editor bridge' 'INFO' "$Version supports com.unity.pipeline; added when game/ is created"
    } else {
        $manifest = Join-Path $ProjectPath 'Packages\manifest.json'
        $text = ''
        if (Test-Path -LiteralPath $manifest -PathType Leaf) {
            try { $text = [System.IO.File]::ReadAllText($manifest) } catch { $text = '' }
        }
        if ($text -match '"com\.unity\.pipeline"\s*:') {
            Add-DoctorRow 'Editor bridge' 'OK' "$Version, com.unity.pipeline in manifest"
        } else {
            Add-DoctorRow 'Editor bridge' 'WARN' 'com.unity.pipeline not in Packages/manifest.json (add it with: unity pipeline install)'
        }
    }
}

function Add-UnityModulesRow {
    param([string]$EditorDir, [string]$Version, [System.Collections.IDictionary]$Modules)
    $modulesFile = Join-Path $EditorDir 'modules.json'
    if (-not (Test-Path -LiteralPath $modulesFile -PathType Leaf)) {
        Add-DoctorRow 'Unity modules' 'WARN' "$Version has no modules.json, check the install: unity editors verify $Version"
        return
    }
    $json = [System.IO.File]::ReadAllText($modulesFile)
    $found = New-Object System.Collections.Generic.List[string]
    $problems = New-Object System.Collections.Generic.List[string]
    $problemIds = New-Object System.Collections.Generic.List[string]
    foreach ($id in $Modules.Keys) {
        $idPattern = '"id"\s*:\s*"' + [regex]::Escape($id) + '"'
        # modules.json repeats keys that differ only in case, so ConvertFrom-Json fails on it
        $states = @([regex]::Matches($json, $idPattern + '(?:(?!"id"\s*:)[\s\S])*?"selected"\s*:\s*(true|false)') |
            ForEach-Object { $_.Groups[1].Value })
        $problem = $null
        if ($states.Count -eq 0) {
            if ($json -match $idPattern) { $problem = 'state unreadable' } else { $problem = 'not listed' }
        } elseif ($states -notcontains 'true') {
            $problem = 'not installed'
        } elseif (-not (Test-Path -LiteralPath (Join-Path $EditorDir $Modules[$id]))) {
            $problem = 'files missing'
        }
        if ($problem) {
            $problems.Add("$id $problem")
            $problemIds.Add($id)
        } else {
            $found.Add($id)
        }
    }
    if ($problems.Count -gt 0) {
        Add-DoctorRow 'Unity modules' 'WARN' ("$Version " + ($problems -join ', ') + ", add it with: unity install-modules --editor-version $Version -m " + ($problemIds -join ' '))
    } else {
        Add-DoctorRow 'Unity modules' 'OK' ("$Version " + ($found -join ', '))
    }
}

function Add-CsharpLsRow {
    param([string]$ToolExe)
    $exe = Get-Command 'csharp-ls' -CommandType Application -ErrorAction SilentlyContinue |
        Select-Object -First 1 -ExpandProperty Source
    if ($exe) {
        $line = Get-FirstLine $exe '--version'
        if ($line -match '(\d+\.\d+\.\d+)') {
            Add-DoctorRow 'csharp-ls' 'OK' $Matches[1]
        } else {
            Add-DoctorRow 'csharp-ls' 'WARN' "$exe --version printed no version"
        }
    } elseif ($ToolExe -and (Test-Path -LiteralPath $ToolExe -PathType Leaf)) {
        Add-DoctorRow 'csharp-ls' 'WARN' "$ToolExe not on PATH, the csharp-lsp plugin starts it by name"
    } else {
        Add-DoctorRow 'csharp-ls' 'WARN' 'not installed (dotnet tool install --global csharp-ls)'
    }
}

function Expand-McpVariables {
    param([string]$Text)
    $evaluator = [System.Text.RegularExpressions.MatchEvaluator]{
        param($m)
        $value = [Environment]::GetEnvironmentVariable($m.Groups[1].Value)
        if ($value) { return $value }
        return $m.Groups[2].Value
    }
    return [regex]::Replace($Text, '\$\{(\w+)(?::-([^}]*))?\}', $evaluator)
}

function Add-McpConfigRow {
    param([string]$Path, [string]$Bridge, [string[]]$Others, [string]$ProjectPath)
    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
        Add-DoctorRow '.mcp.json' 'WARN' "missing at $Path"
        return
    }
    $config = $null
    try {
        $config = Get-Content -LiteralPath $Path -Raw -Encoding UTF8 -ErrorAction Stop | ConvertFrom-Json -ErrorAction Stop
    } catch {
        $config = $null
    }
    if ($null -eq $config) {
        Add-DoctorRow '.mcp.json' 'WARN' 'not valid JSON'
        return
    }
    $servers = [ordered]@{}
    if ($config.mcpServers) {
        foreach ($property in $config.mcpServers.PSObject.Properties) {
            $serverArgs = @($property.Value.args | Where-Object { $null -ne $_ } | ForEach-Object { Expand-McpVariables ([string]$_) })
            $servers[$property.Name] = [pscustomobject]@{
                Command = Expand-McpVariables ([string]$property.Value.command)
                Args = $serverArgs
            }
        }
    }
    $expected = @($Bridge) + @($Others)
    $problems = New-Object System.Collections.Generic.List[string]
    foreach ($name in $expected) {
        if (-not $servers.Contains($name)) { $problems.Add("$name not registered") }
    }
    if ($problems.Count -eq 0) {
        foreach ($name in $expected) {
            $command = $servers[$name].Command
            $serverArgs = $servers[$name].Args
            if (-not $command) {
                if ($name -eq $Bridge) { $problems.Add("$name has no command") }
                continue
            }
            if ($command -eq 'cmd' -and $serverArgs.Count -ge 2 -and $serverArgs[0] -eq '/c') { $command = $serverArgs[1] }
            if ($command -match '[\\/]') {
                $resolved = Test-Path -LiteralPath $command -PathType Leaf
            } else {
                $resolved = Test-OnPath $command
            }
            if (-not $resolved) { $problems.Add("$name command $command not found") }
        }
    }
    if ($problems.Count -eq 0) {
        $bridgeArgs = $servers[$Bridge].Args
        $index = [array]::IndexOf($bridgeArgs, '--project-path')
        if ($bridgeArgs -notcontains 'mcp') {
            $problems.Add("$Bridge args have no 'mcp'")
        } elseif ($index -lt 0 -or $index + 1 -ge $bridgeArgs.Count) {
            $problems.Add("$Bridge has no --project-path")
        } elseif ($bridgeArgs[$index + 1].Replace('/', '\').TrimEnd('\') -ine $ProjectPath.Replace('/', '\').TrimEnd('\')) {
            $problems.Add("$Bridge points at $($bridgeArgs[$index + 1])")
        }
    }
    if ($problems.Count -eq 0) {
        $leftovers = @(foreach ($name in $servers.Keys) {
            $text = $servers[$name].Command + ' ' + ($servers[$name].Args -join ' ')
            if ($name -eq 'unity' -or $text -match 'gamedev-mcp-server|unity-mcp-cli') { $name }
        })
        if ($leftovers.Count -gt 0) { $problems.Add('third-party bridge still registered as ' + ($leftovers -join ', ')) }
    }
    if ($problems.Count -gt 0) {
        Add-DoctorRow '.mcp.json' 'WARN' ($problems -join ', ')
    } else {
        Add-DoctorRow '.mcp.json' 'OK' (($expected -join ', ') + ' registered')
    }
}

function Add-UnitySkillsRow {
    param([string]$ProjectSkillDir, [string]$UserSkillDir)
    $inProject = Test-Path -LiteralPath (Join-Path $ProjectSkillDir 'SKILL.md') -PathType Leaf
    $inUser = [bool]($UserSkillDir -and (Test-Path -LiteralPath $UserSkillDir))
    if ($inProject -and -not $inUser) {
        Add-DoctorRow 'Unity skills' 'OK' 'unity-cli (project scope)'
    } elseif ($inProject) {
        Add-DoctorRow 'Unity skills' 'WARN' 'unity-cli also installed at user scope (project scope only is the rule)'
    } elseif ($inUser) {
        Add-DoctorRow 'Unity skills' 'WARN' 'unity-cli installed at user scope only (project scope: unity skill install claude --local)'
    } else {
        Add-DoctorRow 'Unity skills' 'WARN' 'unity-cli not installed in .claude\skills (unity skill install claude --local)'
    }
}

function Get-NpmGlobalVersion {
    param([string]$Name, [string[]]$Prefixes)
    $shim = Get-Command $Name -CommandType Application -ErrorAction SilentlyContinue |
        Select-Object -First 1 -ExpandProperty Source
    $candidates = @()
    if ($shim) { $candidates += Split-Path -Parent $shim }
    $candidates += $Prefixes
    $package = $candidates | Where-Object { $_ } |
        ForEach-Object { Join-Path $_ "node_modules\$Name\package.json" } |
        Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } |
        Select-Object -First 1
    if (-not $package) { return $null }
    $version = 'unknown version'
    try {
        $declared = (Get-Content -LiteralPath $package -Raw -Encoding UTF8 | ConvertFrom-Json).version
        if ($declared) { $version = [string]$declared }
    } catch {
        $version = 'unknown version'
    }
    return $version
}

function Add-ThirdPartyBridgeRow {
    param([string]$ServerExe, [string]$NpmName, [string[]]$NpmPrefixes)
    $found = New-Object System.Collections.Generic.List[string]
    if ($ServerExe -and (Test-Path -LiteralPath $ServerExe -PathType Leaf)) {
        $serverVersion = Get-FileVersionText $ServerExe -Numeric
        if ($serverVersion -eq 'installed') { $serverVersion = 'unknown version' }
        $found.Add("gamedev-mcp-server $serverVersion")
    }
    $npmVersion = Get-NpmGlobalVersion -Name $NpmName -Prefixes $NpmPrefixes
    if ($npmVersion) { $found.Add("$NpmName $npmVersion") }
    if ($found.Count -gt 0) {
        Add-DoctorRow 'Third-party bridge' 'INFO' (($found -join ', ') + ' installed, not used')
    }
}

$hasGit = Test-OnPath 'git'
if ($hasGit) {
    Add-DoctorRow 'git' 'OK' ((Get-FirstLine 'git' '--version') -replace '^git version\s*', '') -Required
} else {
    Add-DoctorRow 'git' 'MISSING' 'not found on PATH' -Required
}

$lfsLine = $null
if ($hasGit) { $lfsLine = Get-FirstLine 'git' 'lfs', 'version' }
if ($lfsLine -match '^git-lfs/(\S+)') {
    $lfsVersion = $Matches[1]
    if (Get-FirstLine 'git' 'config', '--global', '--get', 'filter.lfs.process') {
        Add-DoctorRow 'git-lfs' 'OK' $lfsVersion -Required
    } elseif (Get-FirstLine 'git' 'config', '--system', '--get', 'filter.lfs.process') {
        Add-DoctorRow 'git-lfs' 'WARN' "$lfsVersion, filters only in system config, run tools/setup-git.ps1"
    } else {
        Add-DoctorRow 'git-lfs' 'WARN' "$lfsVersion, filters not installed, run tools/setup-git.ps1"
    }
} else {
    Add-DoctorRow 'git-lfs' 'MISSING' 'git lfs not available' -Required
}

if ($hasGit) {
    $longPaths = Get-FirstLine 'git' 'config', '--global', '--get', 'core.longpaths'
    if ($longPaths -eq 'true') {
        Add-DoctorRow 'core.longpaths' 'OK' 'true (global)'
    } elseif ($longPaths) {
        Add-DoctorRow 'core.longpaths' 'WARN' "global is $longPaths, run tools/setup-git.ps1"
    } else {
        Add-DoctorRow 'core.longpaths' 'WARN' 'not set globally, run tools/setup-git.ps1'
    }

    $driver = Get-FirstLine 'git' '-C', $repoRoot, 'config', '--get', 'merge.unityyamlmerge.driver'
    $recursive = Get-FirstLine 'git' '-C', $repoRoot, 'config', '--get', 'merge.unityyamlmerge.recursive'
    Add-MergeDriverRow -Driver $driver -Recursive $recursive
}

if (Test-OnPath 'dotnet') {
    $sdks = @(Get-CommandOutput 'dotnet' '--list-sdks' | ForEach-Object { ($_ -split '\s+')[0] })
    if ($sdks.Count -gt 0) {
        Add-DoctorRow '.NET SDK' 'OK' ($sdks -join ', ') -Required
    } else {
        Add-DoctorRow '.NET SDK' 'MISSING' 'dotnet found, no SDK installed' -Required
    }
} else {
    Add-DoctorRow '.NET SDK' 'MISSING' 'dotnet not found on PATH' -Required
}

$cliFallback = $null
if ($env:LOCALAPPDATA) { $cliFallback = Join-Path $env:LOCALAPPDATA 'Unity\bin\unity.exe' }
$cli = Resolve-UnityCli -Name 'unity' -FallbackPath $cliFallback
$cliVersion = $null
if ($cli) { $cliVersion = Invoke-UnityCliJson $cli.Path 'version' }
$cliReady = [bool](Get-UnityCliVersion $cliVersion)
$hubData = $null
if ($env:APPDATA) { $hubData = Join-Path $env:APPDATA 'UnityHub' }
$updateCheck = $null
$hubInfo = $null
if ($hubData) {
    $updateCheck = Join-Path $hubData 'cli-update-check.json'
    $hubInfo = Join-Path $hubData 'hubInfo.json'
}
Add-UnityCliRow -Cli $cli -Version $cliVersion -ProcessPath $env:Path -UserPath ([Environment]::GetEnvironmentVariable('Path', 'User')) -UpdateCheckFile $updateCheck

Add-UnityHubRow -PackageName 'UnityTechnologies.UnityHub' -HubInfoFile $hubInfo -LegacyExe 'C:\Program Files\Unity Hub\Unity Hub.exe'

$editorRoots = @('C:\Program Files\Unity\Hub\Editor', (Join-Path $env:USERPROFILE 'Unity\Hub\Editor'))
$editorDirs = @{}
foreach ($root in $editorRoots) {
    if (Test-Path -LiteralPath $root) {
        Get-ChildItem -LiteralPath $root -Directory |
            Where-Object { Test-Path -LiteralPath (Join-Path $_.FullName 'Editor\Unity.exe') } |
            ForEach-Object { if (-not $editorDirs.ContainsKey($_.Name)) { $editorDirs[$_.Name] = $_.FullName } }
    }
}
$editors = @($editorDirs.Keys | Sort-Object { Get-UnityVersionKey $_ })
if ($editors.Count -gt 0) {
    Add-DoctorRow 'Unity editors' 'OK' ($editors -join ', ') -Required
} else {
    Add-DoctorRow 'Unity editors' 'MISSING' 'none installed, install one with: unity install <version>' -Required
}

if ($env:UNITY_EDITOR_PATH) {
    if (Test-Path -LiteralPath $env:UNITY_EDITOR_PATH -PathType Leaf) {
        Add-DoctorRow 'UNITY_EDITOR_PATH' 'INFO' $env:UNITY_EDITOR_PATH
    } else {
        Add-DoctorRow 'UNITY_EDITOR_PATH' 'WARN' "not a file, set it to the full Unity.exe path: $env:UNITY_EDITOR_PATH"
    }
}

$projectExists = Test-Path -LiteralPath $ProjectPath
$projectVersion = $null
$versionFile = Join-Path $ProjectPath 'ProjectSettings\ProjectVersion.txt'
if (-not $projectExists) {
    Add-DoctorRow 'Project editor' 'INFO' 'Unity project not created yet (game/ reserved)'
} elseif (-not (Test-Path -LiteralPath $versionFile)) {
    Add-DoctorRow 'Project editor' 'WARN' "$ProjectPath has no ProjectSettings\ProjectVersion.txt"
} else {
    $versionLine = @(Get-Content -LiteralPath $versionFile) | Where-Object { $_ -match '^m_EditorVersion:' } | Select-Object -First 1
    if ($versionLine) { $projectVersion = ($versionLine -split ':', 2)[1].Trim() }
    if (-not $projectVersion) {
        Add-DoctorRow 'Project editor' 'WARN' "no m_EditorVersion in $versionFile"
    } elseif ($editors -contains $projectVersion) {
        Add-DoctorRow 'Project editor' 'OK' "$projectVersion installed"
    } else {
        Add-DoctorRow 'Project editor' 'WARN' "$projectVersion not installed, install it with: unity install $projectVersion"
    }
}

$modulesVersion = $null
if ($projectExists) {
    if ($projectVersion -and $editorDirs.ContainsKey($projectVersion)) { $modulesVersion = $projectVersion }
} elseif ($editors.Count -gt 0) {
    $modulesVersion = $editors[-1]
}
$unityModules = [ordered]@{
    'windows-il2cpp' = 'Editor\Data\PlaybackEngines\windowsstandalonesupport\Variations\win64_player_nondevelopment_il2cpp'
    'documentation' = 'Editor\Data\Documentation\en\ScriptReference'
}
if ($modulesVersion) {
    Add-UnityModulesRow $editorDirs[$modulesVersion] $modulesVersion $unityModules
} elseif ($editors.Count -eq 0) {
    Add-DoctorRow 'Unity modules' 'INFO' 'skipped, no Unity editor installed'
} else {
    Add-DoctorRow 'Unity modules' 'INFO' 'skipped, project editor version unknown or not installed'
}

$programData = $env:ProgramData
if (-not $programData) { $programData = 'C:\ProgramData' }
$licenseResult = $null
if ($cliReady) { $licenseResult = Invoke-UnityCliJson $cli.Path 'license', 'status' }
Add-UnityLicenseStatusRow -Result $licenseResult -LicenseFiles @(
    (Join-Path $env:LOCALAPPDATA 'Unity\licenses\UnityEntitlementLicense.xml'),
    (Join-Path $programData 'Unity\licenses\UnityEntitlementLicense.xml'),
    (Join-Path $programData 'Unity\Unity_lic.ulf')
) -ClientLog (Join-Path $env:LOCALAPPDATA 'Unity\Unity.Licensing.Client.log')

$termsResult = $null
if ($cliReady) { $termsResult = Invoke-UnityCliJson $cli.Path 'terms', 'status' }
Add-UnityTermsRow -Result $termsResult
foreach ($name in $cliEnv.Keys) { [Environment]::SetEnvironmentVariable($name, $cliEnv[$name]) }

$bridgeVersion = $null
if ($projectExists) {
    $bridgeVersion = $projectVersion
} elseif ($editors.Count -gt 0) {
    $bridgeVersion = $editors[-1]
}
Add-EditorBridgeRow -Version $bridgeVersion -ProjectExists $projectExists -ProjectPath $ProjectPath

$vswhere = 'C:\Program Files (x86)\Microsoft Visual Studio\Installer\vswhere.exe'
if (Test-Path $vswhere) {
    $vsArgs = @('-latest', '-products', '*', '-requires', 'Microsoft.VisualStudio.Workload.ManagedGame')
    $vsName = Get-FirstLine $vswhere ($vsArgs + @('-property', 'displayName'))
    $vsVersion = Get-FirstLine $vswhere ($vsArgs + @('-property', 'catalog_productDisplayVersion'))
    if ($vsName) {
        Add-DoctorRow 'Visual Studio' 'OK' "$vsName $vsVersion, Unity workload" -Required
    } else {
        Add-DoctorRow 'Visual Studio' 'MISSING' 'no install with the Unity workload (ManagedGame)' -Required
    }
} else {
    Add-DoctorRow 'Visual Studio' 'MISSING' 'vswhere.exe not found, Visual Studio not installed' -Required
}

Add-CsharpLsRow -ToolExe (Join-Path $env:USERPROFILE '.dotnet\tools\csharp-ls.exe')

Add-McpConfigRow -Path (Join-Path $repoRoot '.mcp.json') -Bridge 'unity-editor-mcp' -Others 'context7' -ProjectPath $ProjectPath

$userSkillDir = $null
if ($env:USERPROFILE) { $userSkillDir = Join-Path $env:USERPROFILE '.claude\skills\unity-cli' }
Add-UnitySkillsRow -ProjectSkillDir (Join-Path $repoRoot '.claude\skills\unity-cli') -UserSkillDir $userSkillDir

$bridgeServerExe = $null
if ($env:LOCALAPPDATA) { $bridgeServerExe = Join-Path $env:LOCALAPPDATA 'Programs\gamedev-mcp-server\win-x64\gamedev-mcp-server.exe' }
$npmPrefixes = @()
if ($env:APPDATA) { $npmPrefixes += Join-Path $env:APPDATA 'npm' }
Add-ThirdPartyBridgeRow -ServerExe $bridgeServerExe -NpmName 'unity-mcp-cli' -NpmPrefixes $npmPrefixes

if (Test-OnPath 'gh') {
    $ghLine = Get-FirstLine 'gh' '--version'
    if ($ghLine -match '^gh version (\S+)') { $ghLine = $Matches[1] }
    Add-DoctorRow 'gh' 'OK' $ghLine
} else {
    Add-DoctorRow 'gh' 'WARN' 'not found on PATH'
}

if (Test-OnPath 'python') {
    $pyLine = Get-FirstLine 'python' '--version'
    if ($pyLine -match '^Python (\S+)') {
        Add-DoctorRow 'python' 'OK' $Matches[1]
    } else {
        Add-DoctorRow 'python' 'WARN' 'python on PATH reports no version (Microsoft Store alias?)'
    }
} else {
    Add-DoctorRow 'python' 'WARN' 'not found on PATH'
}

if (Test-OnPath 'ffmpeg') {
    $ffLine = Get-FirstLine 'ffmpeg' '-version'
    if ($ffLine -match '^ffmpeg version (\d[\d.]*)') { $ffLine = $Matches[1] }
    Add-DoctorRow 'ffmpeg' 'OK' $ffLine
} else {
    Add-DoctorRow 'ffmpeg' 'WARN' 'not found on PATH'
}

foreach ($app in @(
    @{ Name = '7-Zip'; Path = 'C:\Program Files\7-Zip\7z.exe' },
    @{ Name = 'Audacity'; Path = 'C:\Program Files\Audacity\Audacity.exe' }
)) {
    if (Test-Path $app.Path) {
        Add-DoctorRow $app.Name 'OK' (Get-FileVersionText $app.Path)
    } else {
        Add-DoctorRow $app.Name 'WARN' "not found at $($app.Path)"
    }
}

$wingetPackages = $null
if ($env:LOCALAPPDATA) { $wingetPackages = Join-Path $env:LOCALAPPDATA 'Microsoft\WinGet\Packages' }
# Pixelorama has no Command: its winget alias in WinGet\Links cannot find Pixelorama.pck
foreach ($app in @(
    @{ Name = 'Blender'; Command = 'blender'; Paths = @(Find-ChildExe 'C:\Program Files\Blender Foundation' 'Blender*' 'blender.exe') },
    @{ Name = 'Krita'; Command = 'krita'; Paths = @('C:\Program Files\Krita (x64)\bin\krita.exe') },
    @{ Name = 'Pixelorama'; Command = $null; Paths = @(Find-ChildExe $wingetPackages 'OramaInteractive.Pixelorama_*' 'Pixelorama-Windows-64bit\Pixelorama.exe') },
    @{ Name = 'Aseprite'; Command = 'aseprite'; Paths = @('C:\Program Files\Aseprite\Aseprite.exe', 'C:\Program Files (x86)\Steam\steamapps\common\Aseprite\Aseprite.exe') }
)) {
    $exe = $null
    if ($app.Command) {
        $exe = Get-Command $app.Command -CommandType Application -ErrorAction SilentlyContinue |
            Select-Object -First 1 -ExpandProperty Source
    }
    if (-not $exe) {
        $exe = $app.Paths | Where-Object { $_ -and (Test-Path -LiteralPath $_ -PathType Leaf) } | Select-Object -First 1
    }
    if ($exe) {
        Add-DoctorRow $app.Name 'OK' (Get-FileVersionText $exe -Numeric)
    } else {
        Add-DoctorRow $app.Name 'INFO' 'not installed (optional, pick after GDD art style)'
    }
}

Write-Host "Repo:    $repoRoot"
Write-Host "Project: $ProjectPath"
Write-Host ''

$toolWidth = ($rows | ForEach-Object { $_.Tool.Length } | Measure-Object -Maximum).Maximum + 2
$statusWidth = 9
Write-Host ('Tool'.PadRight($toolWidth) + 'Status'.PadRight($statusWidth) + 'Detail')
Write-Host (('-' * ($toolWidth - 2)).PadRight($toolWidth) + ('-' * 7).PadRight($statusWidth) + ('-' * 6))
foreach ($row in $rows) {
    $color = switch ($row.Status) {
        'OK' { 'Green' }
        'WARN' { 'Yellow' }
        'MISSING' { 'Red' }
        default { 'Cyan' }
    }
    Write-Host $row.Tool.PadRight($toolWidth) -NoNewline
    Write-Host $row.Status.PadRight($statusWidth) -NoNewline -ForegroundColor $color
    Write-Host $row.Detail
}

Write-Host ''
if ($missingRequired.Count -gt 0) {
    Write-Host ("Required missing: {0}" -f ($missingRequired -join ', ')) -ForegroundColor Red
    exit 1
}
Write-Host 'All required tools present.' -ForegroundColor Green
exit 0
