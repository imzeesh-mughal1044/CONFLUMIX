param([Parameter(Mandatory)][ValidateSet('community','professional','haven')][string]$Role)
$ErrorActionPreference='Stop'
Import-Module (Join-Path $PSScriptRoot 'Conflumix.LocalCredentials.psm1') -Force
try {
    $credential=Get-ConflumixDemoCredential -Role $Role
    # Private IPC for approved harnesses only. Never run interactively, redirect to
    # a file, print child stdout, or put decrypted data into process arguments.
    [Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)
    [Console]::Out.Write((@{DEMO_EMAIL=$credential.UserName;DEMO_PASSWORD=$credential.GetNetworkCredential().Password}|ConvertTo-Json -Compress))
}catch{
    $message=$_.Exception.Message
    if($message.StartsWith('Approved local DPAPI credential unavailable (')){[Console]::Error.WriteLine($message)}
    else{[Console]::Error.WriteLine('Approved local encrypted credential unavailable ('+$_.Exception.GetType().Name+').')}
    exit 1
}
