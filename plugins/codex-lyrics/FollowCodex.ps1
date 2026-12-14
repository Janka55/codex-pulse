# Register or remove the per-user launch rule for the Windows Store desktop app.
[CmdletBinding()]
param([switch]$Disable)
$ErrorActionPreference = 'Stop'
$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
$name = 'CodexLyrics-Follow-' + $identity.User.Value
$service = New-Object -ComObject Schedule.Service
$service.Connect()
$root = $service.GetFolder('\')
if ($Disable) {
    if ($root.GetTasks(1) | Where-Object Name -eq $name) {
        $root.DeleteTask($name, 0)
    }
    Write-Output 'Follow Codex disabled. Exit the current overlay from its menu.'
    return
}
$exe = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot 'CodexLyrics.exe')).Path
$task = $service.NewTask(0)
$task.RegistrationInfo.Description = 'Run Codex Lyrics when the OpenAI Codex desktop app opens, and close it when the desktop process exits.'
$task.Principal.UserId = $identity.Name
$task.Principal.LogonType = 3
$task.Principal.RunLevel = 0
$task.Settings.MultipleInstances = 2
$task.Settings.DisallowStartIfOnBatteries = $false
$task.Settings.StopIfGoingOnBatteries = $false
$task.Settings.ExecutionTimeLimit = 'PT0S'
$channel = 'Microsoft-Windows-AppModel-Runtime/Admin'
$filter = '*[System[EventID=201] and EventData[Data[@Name="ApplicationName"]="OpenAI.Codex_2p2nqsd0c76g0!App" and (Data[@Name="ImageName"]="ChatGPT.exe" or Data[@Name="ImageName"]="Codex.exe")]]'
$trigger = $task.Triggers.Create(0)
$trigger.Subscription = "<QueryList><Query Id='0' Path='$channel'><Select Path='$channel'>$filter</Select></Query></QueryList>"
$trigger.ValueQueries.Create('AppPid', "Event/EventData/Data[@Name='ProcessID']") | Out-Null
$action = $task.Actions.Create(0)
$action.Path = $exe
$action.Arguments = '--follow $(AppPid)'
$registered = $root.RegisterTaskDefinition($name, $task, 6, $null, $null, 3)
if (!$registered.Enabled -or $registered.Definition.Actions.Item(1).Path -ne $exe) {
    throw 'Could not verify the launch rule.'
}
Write-Output "Follow Codex enabled for this user. Task: $name"
