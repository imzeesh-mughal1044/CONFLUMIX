# Run in a dedicated powershell.exe controller, never dot-source this script.
param([Parameter(Mandatory)][string]$Manifest,[Parameter(Mandatory)][int[]]$Ports)
$ErrorActionPreference='Stop'
$owner=Get-Content -LiteralPath $Manifest -Raw|ConvertFrom-Json
$ownedId=if($owner.TaskStartedLauncher){[int]$owner.TaskStartedLauncher}else{[int]$owner.Pid}
$process=Get-Process -Id $ownedId
if([Math]::Abs((([DateTimeOffset]$process.StartTime).ToUniversalTime()-[DateTimeOffset]::Parse($owner.StartedUtc)).TotalSeconds)-gt 2){throw 'Owner timestamp mismatch.'}
$all=Get-CimInstance Win32_Process
$tree=[Collections.Generic.HashSet[int]]::new();[void]$tree.Add($ownedId)
do{$count=$tree.Count;foreach($child in $all){if($tree.Contains([int]$child.ParentProcessId)){[void]$tree.Add([int]$child.ProcessId)}}}while($count-ne$tree.Count)
foreach($listener in @(Get-NetTCPConnection -State Listen -LocalPort $Ports -ErrorAction SilentlyContinue)){if(!$tree.Contains([int]$listener.OwningProcess)){throw 'Listener is outside owned process tree.'}}
Add-Type @'
using System;using System.Runtime.InteropServices;
public static class ConflumixOwnedConsole {
 [DllImport("kernel32.dll")]public static extern bool FreeConsole();
 [DllImport("kernel32.dll")]public static extern bool AttachConsole(uint pid);
 [DllImport("kernel32.dll")]public static extern uint GetConsoleProcessList(uint[] list,uint length);
 [DllImport("kernel32.dll")]public static extern bool SetConsoleCtrlHandler(IntPtr handler,bool add);
 [DllImport("kernel32.dll")]public static extern bool GenerateConsoleCtrlEvent(uint code,uint group);
}
'@
[void][ConflumixOwnedConsole]::FreeConsole()
if(![ConflumixOwnedConsole]::AttachConsole($ownedId)){throw 'Cannot attach owned console.'}
try{
 $members=New-Object System.UInt32[] 256
 $length=[ConflumixOwnedConsole]::GetConsoleProcessList($members,256)
 if($length-eq 0-or$length-gt256){throw 'Cannot bound console ownership.'}
 foreach($member in $members[0..($length-1)]){
  if($member-eq$PID){continue}
  $entry=$all|Where-Object ProcessId -eq $member
  if(!$tree.Contains([int]$member)-and$entry.Name-ne'conhost.exe'){throw "Console member $member is outside owned tree."}
 }
 [void][ConflumixOwnedConsole]::SetConsoleCtrlHandler([IntPtr]::Zero,$true)
 if(![ConflumixOwnedConsole]::GenerateConsoleCtrlEvent(0,0)){throw 'Graceful cancellation failed.'}
 Start-Sleep -Seconds 2
}finally{[void][ConflumixOwnedConsole]::FreeConsole()}
for($attempt=0;$attempt-lt60;$attempt++){
 # The controller detached its console. Exit directly so PowerShell does not
 # attempt to format its final pipeline through a detached console handle.
 if(!(Get-NetTCPConnection -State Listen -LocalPort $Ports -ErrorAction SilentlyContinue)){[Environment]::Exit(0)}
 Start-Sleep -Milliseconds 500
}
throw 'Owned listeners did not stop; no forced termination performed.'
