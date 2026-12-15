# Run only from the installed package, after the user clicks Update. No elevation.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][int]$OwnerId,
    [Parameter(Mandatory)][int]$FollowId,
    [Parameter(Mandatory)][ValidatePattern('^[0-9a-f]{32}$')][string]$Nonce,
    [Parameter(Mandatory)][ValidatePattern('^v[0-9]+\.[0-9]+\.[0-9]+$')][string]$Tag,
    [Parameter(Mandatory)][ValidatePattern('^[0-9a-f]{64}$')][string]$Digest
)
$ErrorActionPreference = 'Stop'
$prefix = 'Local\CodexPulse_28B7167C_'
$relative = 'plugins\codex-pulse'
$pluginId = 'codex-pulse@pulse-local'
$zip = [IO.Path]::Combine([IO.Path]::GetTempPath(), "CodexPulse-$Nonce.zip")
$version = $Tag.Substring(1)
$profileDir = if ($env:CODEX_HOME) { $env:CODEX_HOME } else { $env:USERPROFILE + '\.codex' }
$cache = [IO.Path]::GetFullPath((Join-Path $profileDir 'plugins\cache\pulse-local\codex-pulse'))
$sourceExe = Join-Path $PSScriptRoot 'CodexPulse.exe'
$old = [Diagnostics.FileVersionInfo]::GetVersionInfo($sourceExe).FileVersion
$old = ([version]$old).ToString(3)
$oldCache = Join-Path $cache $old
$newCache = Join-Path $cache $version

function Get-Sha256($stream) {
    $hash = [Security.Cryptography.SHA256]::Create()
    try { [BitConverter]::ToString($hash.ComputeHash($stream)).Replace('-','') }
    finally { $hash.Dispose() }
}
function Read-Metadata($file) {
    [IO.File]::ReadAllText($file) | ConvertFrom-Json
}
function Confirm-Package($root, $expected, [switch]$Cached) {
    # Reject checkouts, customized files and symlinks. Never merge two trees.
    $plugin = if ($Cached) { $root } else { Join-Path $root $relative }
    $index = Read-Metadata (Join-Path $plugin 'release.json')
    if ($index.version -ne $expected -or $index.language -ne $language -or
        (Read-Metadata (Join-Path $plugin 'plugin.json')).name -ne 'codex-pulse' -or
        (Read-Metadata (Join-Path $plugin 'plugin.json')).version -ne $expected -or
        (Read-Metadata (Join-Path $plugin '.codex-plugin\plugin.json')).version -ne $expected -or
        [Diagnostics.FileVersionInfo]::GetVersionInfo((Join-Path $plugin 'CodexPulse.exe')).FileVersion -ne "$expected.0") {
        throw 'Unexpected package version or locale.'
    }
    if (!$Cached -and (Read-Metadata (Join-Path $root '.agents\plugins\marketplace.json')).name -ne 'pulse-local') {
        throw 'Unexpected marketplace.'
    }
    $fileCount = 0
    $stack = New-Object 'Collections.Generic.Stack[string]'
    $stack.Push($root)
    while ($stack.Count) {
        $dir = $stack.Pop()
        if ([IO.File]::GetAttributes($dir) -band [IO.FileAttributes]::ReparsePoint) { throw 'Linked directory.' }
        foreach ($item in (Get-ChildItem -LiteralPath $dir -Force)) {
            if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Linked file.' }
            $key = $item.FullName.Substring($root.Length + 1).Replace('\','/')
            if ($Cached) { $key = 'plugins/codex-pulse/' + $key }
            if ($item.PSIsContainer) {
                if (!($index.files.PSObject.Properties.Name -like "$key/*")) { throw 'Extra directory.' }
                $stack.Push($item.FullName)
            } elseif ($key -ne 'plugins/codex-pulse/release.json') {
                $fileStream = [IO.File]::OpenRead($item.FullName)
                try { $actual = Get-Sha256 $fileStream } finally { $fileStream.Dispose() }
                if ($index.files.$key -ne $actual) {
                    throw 'Package contains local changes.'
                }
                $fileCount++
            }
        }
    }
    $names = @($index.files.PSObject.Properties.Name)
    if ($Cached) { $names = @($names -like 'plugins/codex-pulse/*') }
    if ($fileCount -ne $names.Count -or $fileCount -lt 5) { throw 'Incomplete package.' }
}
function Expand-Release($destination) {
    Add-Type -AssemblyName System.IO.Compression
    $stream = [IO.File]::Open($zip,'Open','Read','Read')
    try {
        if ($stream.Length -gt 32MB -or (Get-Sha256 $stream) -ne $Digest) {
            throw 'ZIP checksum mismatch.'
        }
        $stream.Position = 0
        $archive = [IO.Compression.ZipArchive]::new($stream,[IO.Compression.ZipArchiveMode]::Read,$true)
        try {
            $remaining = 96MB
            if ($archive.Entries.Count -gt 1024) { throw 'Too many entries.' }
            foreach ($entry in $archive.Entries) {
                $name = $entry.FullName
                if ($name -cnotmatch '^CodexPulse/([a-zA-Z0-9_.-]+/)*[a-zA-Z0-9_.-]+$' -or
                    $name -match '\./|\.$|/(con|prn|nul|aux|com[0-9]|lpt[0-9])(\.|/|$)') { throw 'Invalid archive path.' }
                $file = [IO.Path]::GetFullPath((Join-Path $destination $name))
                if (!$file.StartsWith("$destination\CodexPulse\", [StringComparison]::OrdinalIgnoreCase)) { throw 'Invalid destination.' }
                [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($file))
                $inputStream = $entry.Open()
                try {
                    $outStream = [IO.File]::Open($file,'CreateNew','Write','None')
                    try {
                        $buffer = New-Object byte[] 32768
                        while (($count = $inputStream.Read($buffer,0,$buffer.Length)) -gt 0) {
                            $remaining -= $count
                            if ($remaining -lt 0) { throw 'Archive too large.' }
                            $outStream.Write($buffer,0,$count)
                        }
                    } finally { $outStream.Dispose() }
                } finally { $inputStream.Dispose() }
            }
        } finally { $archive.Dispose() }
    } finally { $stream.Dispose() }
}
function Invoke-PluginCli($arguments) {
    $info = New-Object Diagnostics.ProcessStartInfo
    $info.FileName = $cli
    $info.Arguments = $arguments
    $info.UseShellExecute = $false
    $info.CreateNoWindow = $true
    $info.RedirectStandardOutput = $true
    $info.StandardOutputEncoding = [Text.Encoding]::UTF8
    $process = [Diagnostics.Process]::Start($info)
    try {
        $result = $process.StandardOutput.ReadToEndAsync()
        if (!$process.WaitForExit(15000)) {
            # Only this short-lived CLI child, never the desktop or another overlay.
            $process.Kill()
            [void]$process.WaitForExit(3000)
            throw 'Plugin operation timed out.'
        }
        if ($process.ExitCode -ne 0 -or !$result.Wait(2000)) { throw 'Plugin command failed.' }
        $result.Result | ConvertFrom-Json
    } finally { $process.Dispose() }
}
function Set-InstalledVersion($expected,$path) {
    $installed = Invoke-PluginCli "plugin add $pluginId --json"
    if ($installed.pluginId -ne $pluginId -or $installed.version -ne $expected -or
        $installed.installedPath -ne $path) { throw 'Unexpected installed version.' }
    Confirm-Package $path $expected -Cached
}
function Move-Package($from,$to) {
    for ($i=0; $i -lt 12; $i++) {
        try { [IO.Directory]::Move($from,$to); return }
        catch [IO.IOException] { Start-Sleep -Milliseconds 150 }
        catch [UnauthorizedAccessException] { Start-Sleep -Milliseconds 150 }
    }
    throw 'Package is busy.'
}
function Move-ReplacedCache($path,$expected) {
    # Move the intact package first. A sharing violation must not leave half
    # of a cache under an active version number.
    if ($expected -notmatch '^\d+\.\d+\.\d+$' -or $path -ne (Join-Path $cache $expected)) {
        throw 'Unexpected cache.'
    }
    Confirm-Package $path $expected -Cached
    $retired = Join-Path $cache ".retired-$Nonce"
    Move-Package $path $retired
    return $retired
}
function Start-Overlay($exe,[switch]$Rollback) {
    $info = New-Object Diagnostics.ProcessStartInfo
    $info.FileName = $exe
    $info.UseShellExecute = $false
    $info.WorkingDirectory = [IO.Path]::GetTempPath()
    if ($FollowId) {
        if (!(Get-Process -Id $FollowId -ErrorAction SilentlyContinue)) { throw 'Codex closed during update.' }
        $info.Arguments = "--follow $FollowId"
    }
    $info.EnvironmentVariables['CODEX_PULSE_HANDOFF'] = $Nonce
    if ($Rollback) { $info.EnvironmentVariables['CODEX_PULSE_ROLLBACK'] = '1' }
    [void]$ready.Reset()
    $child = [Diagnostics.Process]::Start($info)
    try {
        for ($i=0; $i -lt 120; $i++) {
            if ($child.HasExited) { throw 'New instance exited.' }
            if ($ready.WaitOne(100)) {
                if ($child.WaitForExit(800)) { throw 'Overlay did not stay open.' }
                return
            }
        }
        [void]$child.CloseMainWindow()
        if (!$child.WaitForExit(3000)) { throw 'Instance has not released the lock.' }
        throw 'Startup timed out.'
    } finally { $child.Dispose() }
}

$prepared = [Threading.EventWaitHandle]::OpenExisting($prefix+$Nonce+'Prepared')
$ready = [Threading.EventWaitHandle]::new($false,'AutoReset',$prefix+$Nonce+'Ready')
$created = $false
$gate = [Threading.EventWaitHandle]::new($false,'ManualReset',$prefix+'Updating',[ref]$created)
if (!$created) { throw 'Another update is active.' }
$work = $null
$backup = $null
$ownerExited = $false
$swapped = $false
$committed = $false
$installed = $false
$taskChanged = $false
$pluginAttempted = $false
try {
    $owner = Get-Process -Id $OwnerId
    if ([IO.Path]::GetFullPath($owner.Path) -ne $sourceExe -or [version]$version -le [version]$old) { throw 'Invalid upgrade.' }
    $language = (Read-Metadata (Join-Path $PSScriptRoot 'release.json')).language
    $source = $PSScriptRoot
    if ($PSScriptRoot -eq $oldCache -or (Test-Path -LiteralPath $cache)) {
        # Only touch the installation explicitly registered with this Codex profile.
        $npm = Join-Path $env:APPDATA 'npm\node_modules\@openai\codex\node_modules\@openai\codex-win32-x64\vendor\x86_64-pc-windows-msvc\bin\codex.exe'
        $cli = if (Test-Path -LiteralPath $npm) { $npm } else { (Get-Command codex.exe -CommandType Application -ErrorAction Stop).Source }
        $plugin = @((Invoke-PluginCli 'plugin list --json').installed | Where-Object pluginId -eq $pluginId)
        if ($plugin.Count -ne 1 -or !$plugin[0].enabled -or $plugin[0].source.source -ne 'local' -or
            $plugin[0].version -ne $old -or (Test-Path -LiteralPath $newCache)) { throw 'Ambiguous plugin registration.' }
        $source = [IO.Path]::GetFullPath($plugin[0].source.path)
        if ($PSScriptRoot -ne $oldCache -and $PSScriptRoot -ne $source) { throw 'Another marketplace is active.' }
        Confirm-Package $oldCache $old -Cached
        $installed = $true
    }
    $root = [IO.Path]::GetDirectoryName([IO.Path]::GetDirectoryName($source))
    if ((Join-Path $root $relative) -ne $source -or $root -eq [IO.Path]::GetPathRoot($root)) { throw 'Not a packaged installation.' }
    Confirm-Package $root $old
    $taskName = 'CodexPulse-Follow-' + [Security.Principal.WindowsIdentity]::GetCurrent().User.Value
    $task = Get-ScheduledTask -TaskPath '\' -ErrorAction Stop | Where-Object TaskName -eq $taskName
    $portableExe = Join-Path $source 'CodexPulse.exe'
    $targetExe = if ($installed) { Join-Path $newCache 'CodexPulse.exe' } else { $portableExe }
    if ($task) {
        $previousTaskExe = $task.Actions[0].Execute
        if ($task.Actions.Count -ne 1 -or $task.Actions[0].Arguments -ne '--follow $(AppPid)' -or
            ($previousTaskExe -ne $portableExe -and (!$installed -or $previousTaskExe -ne (Join-Path $oldCache 'CodexPulse.exe')))) {
            throw 'Unexpected launch task.'
        }
    }

    $candidate = Join-Path ([IO.Path]::GetDirectoryName($root)) ".pulse-$Nonce"
    if (Test-Path -LiteralPath $candidate) { throw 'Staging collision.' }
    $work = (New-Item -ItemType Directory -Path $candidate -ErrorAction Stop).FullName
    $next = Join-Path $work 'CodexPulse'
    $backup = Join-Path $work 'previous'
    Expand-Release $work
    Confirm-Package $next $version

    # The parent keeps running until all checks above succeed. Never kill a lock holder.
    if ($owner.HasExited) { throw 'Cancelled.' }
    [void]$prepared.Set()
    if (!$owner.WaitForExit(12000)) { throw 'Previous instance is still running.' }
    $ownerExited = $true
    Confirm-Package $root $old
    Move-Package $root $backup
    Move-Package $next $root
    $swapped = $true
    if ($installed) {
        $pluginAttempted = $true
        Set-InstalledVersion $version $newCache
    }
    if ($task -and $previousTaskExe -ne $targetExe) {
        $taskChanged = $true
        $task.Actions[0].Execute = $targetExe
        Set-ScheduledTask -TaskName $taskName -TaskPath '\' -Action $task.Actions | Out-Null
        if ((Get-ScheduledTask -TaskName $taskName -TaskPath '\').Actions[0].Execute -ne $targetExe) { throw 'Launch rule not updated.' }
    }
    Start-Overlay $targetExe
    $committed = $true
    if ($installed -and (Test-Path -LiteralPath $oldCache)) {
        # This one verified, replaced cache only. Never sweep other plugin versions.
        $retired = Move-ReplacedCache $oldCache $old
        Remove-Item -LiteralPath $retired -Recurse -Force
    }
} catch {
    if ($ownerExited -and !$committed) {
        if ($swapped) { Move-Package $root $next }
        if ($backup -and (Test-Path -LiteralPath $backup)) { Move-Package $backup $root }
        if ($taskChanged) {
            try {
                $task.Actions[0].Execute = $previousTaskExe
                Set-ScheduledTask -TaskName $taskName -TaskPath '\' -Action $task.Actions | Out-Null
            } catch { Write-Warning 'Could not restore the previous launch rule.' }
        }
        if ($pluginAttempted) {
            try {
                Set-InstalledVersion $old $oldCache
                if (Test-Path -LiteralPath $newCache) {
                    $retired = Move-ReplacedCache $newCache $version
                    Remove-Item -LiteralPath $retired -Recurse -Force
                }
            } catch { Write-Warning 'Could not restore the plugin cache automatically.' }
        }
        $restart = if (Test-Path -LiteralPath $sourceExe) { $sourceExe } else { $portableExe }
        Start-Overlay $restart -Rollback
    }
    throw
} finally {
    $gate.Dispose()
    $ready.Dispose()
    $prepared.Dispose()
    Remove-Item -LiteralPath $zip -Force -ErrorAction SilentlyContinue
    # Keep the backup for manual recovery if a lock prevented a rollback.
    if ($work -and $work -eq $candidate -and [IO.Path]::GetFileName($work) -eq ".pulse-$Nonce" -and
        ($committed -or !$backup -or !(Test-Path -LiteralPath $backup))) {
        if ($committed) { Confirm-Package $backup $old }
        Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue
    }
}
