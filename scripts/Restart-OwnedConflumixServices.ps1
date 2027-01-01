param([Parameter(Mandatory)][string]$Manifest, [switch]$StopOnly)
$ErrorActionPreference='Stop'
$owner=Get-Content -LiteralPath $Manifest -Raw|ConvertFrom-Json
$ownedId=if($owner.TaskStartedLauncher){[int]$owner.TaskStartedLauncher}else{[int]$owner.Pid}
$process=Get-Process -Id $ownedId -ErrorAction Stop
$recorded=[DateTimeOffset]::Parse($owner.StartedUtc)
if([Math]::Abs((([DateTimeOffset]$process.StartTime).ToUniversalTime()-$recorded.ToUniversalTime()).TotalSeconds)-gt 2){throw 'PID timestamp does not match task ownership.'}
if($process.ProcessName -notin @('cmd','node')){throw 'Unexpected task process type.'}
$all=Get-CimInstance Win32_Process
$descendants=[Collections.Generic.HashSet[int]]::new();[void]$descendants.Add($ownedId)
do{$count=$descendants.Count;foreach($child in $all){if($descendants.Contains([int]$child.ParentProcessId)){[void]$descendants.Add([int]$child.ProcessId)}}}while($count-ne$descendants.Count)
$ports=if($StopOnly){@(3100)}else{@(3000,5000,8000)}
foreach($listener in @(Get-NetTCPConnection -State Listen -LocalPort $ports -ErrorAction SilentlyContinue)){
 if(!$descendants.Contains([int]$listener.OwningProcess)){throw "Port $($listener.LocalPort) is not owned by this task launcher."}
}
Add-Type -TypeDefinition @'
using System.Runtime.InteropServices;
public static class OwnedConsole {
 [DllImport("kernel32.dll")]public static extern bool FreeConsole();
 [DllImport("kernel32.dll")]public static extern bool AttachConsole(uint pid);
 [DllImport("kernel32.dll")]public static extern bool SetConsoleCtrlHandler(System.IntPtr handler,bool add);
 [DllImport("kernel32.dll")]public static extern bool GenerateConsoleCtrlEvent(uint code,uint group);
}
'@
[void][OwnedConsole]::FreeConsole()
if(![OwnedConsole]::AttachConsole([uint32]$ownedId)){throw 'Unable to attach to the owned console; no processes were terminated.'}
[void][OwnedConsole]::SetConsoleCtrlHandler([IntPtr]::Zero,$true)
try{if(![OwnedConsole]::GenerateConsoleCtrlEvent(0,0)){throw 'Graceful cancellation could not be sent.'};Start-Sleep -Seconds 2}finally{[void][OwnedConsole]::FreeConsole()}
for($attempt=0;$attempt-lt 20;$attempt++){
 if(!(Get-NetTCPConnection -State Listen -LocalPort $ports -ErrorAction SilentlyContinue)){break}
 Start-Sleep -Milliseconds 500
}
if(Get-NetTCPConnection -State Listen -LocalPort $ports -ErrorAction SilentlyContinue){throw 'Owned services have not stopped; no forced termination performed.'}
if($StopOnly){Write-Output 'Temporary production listener stopped.';return}
$evidence=Split-Path -Parent (Resolve-Path -LiteralPath $Manifest)
$launched=Start-Process cmd.exe -ArgumentList @('/d','/c','npm.cmd run dev') -WorkingDirectory (Split-Path -Parent $PSScriptRoot) -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $evidence 'continuation-services.log') -RedirectStandardError (Join-Path $evidence 'continuation-services-error.log')
[pscustomobject]@{TaskStartedLauncher=$launched.Id;StartedUtc=([DateTimeOffset]$launched.StartTime).ToUniversalTime().ToString('O');KeepForAcceptance=$true}|ConvertTo-Json|Set-Content -LiteralPath (Join-Path $evidence 'continuation-service-owner.json')
Write-Output "Owned normal service launcher started: $($launched.Id)"
