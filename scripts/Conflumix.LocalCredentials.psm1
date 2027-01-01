# One local credential store, extending the established HAVEN CurrentUser DPAPI format.
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
if([Environment]::OSVersion.Platform -ne [PlatformID]::Win32NT){throw 'Windows CurrentUser DPAPI is required; no plaintext fallback is supported.'}
# Node/Python can inherit PowerShell7's PSModulePath when launching Windows
# PowerShell5. Resolve its own built-in ACL cmdlets from PSHOME explicitly.
Import-Module (Join-Path $PSHOME 'Modules/Microsoft.PowerShell.Security/Microsoft.PowerShell.Security.psd1') -ErrorAction Stop
function Get-ConflumixDemoRoot {
    $root=if($env:CONFLUMIX_DEMO_DIR){[IO.Path]::GetFullPath($env:CONFLUMIX_DEMO_DIR)}else{'F:\CONFLUMIX-DEMO'}
    $repository=Split-Path -Parent $PSScriptRoot
    if($root.Equals($repository,[StringComparison]::OrdinalIgnoreCase)-or$root.StartsWith($repository+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)){throw 'Local credentials must remain outside the repository.'}
    return $root
}
function Get-ConflumixDemoCredentialPath {
    param([ValidateSet('community','professional','haven')][string]$Role='haven')
    $name=if($Role-eq'haven'){'haven-demo.credential.xml'}else{$Role+'-demo.credential.xml'}
    return Join-Path (Get-ConflumixDemoRoot) ('haven\.credentials\'+$name)
}
function Set-ConflumixPrivateDacl {
    param([Parameter(Mandatory)][string]$Path)
    $item=Get-Item -LiteralPath $Path -ErrorAction Stop
    if($item.Attributes-band[IO.FileAttributes]::ReparsePoint){throw 'Credential paths must not be links or junctions.'}
    $rules=if($item.PSIsContainer){[Security.AccessControl.DirectorySecurity]::new()}else{[Security.AccessControl.FileSecurity]::new()}
    $rules.SetAccessRuleProtection($true,$false)
    foreach($sid in @([Security.Principal.WindowsIdentity]::GetCurrent().User,[Security.Principal.SecurityIdentifier]::new('S-1-5-18'))){
        $rule=if($item.PSIsContainer){[Security.AccessControl.FileSystemAccessRule]::new($sid,'FullControl','ContainerInherit,ObjectInherit','None','Allow')}else{[Security.AccessControl.FileSystemAccessRule]::new($sid,'FullControl','Allow')}
        [void]$rules.AddAccessRule($rule)
    }
    if($item.PSObject.Methods['SetAccessControl']){$item.SetAccessControl($rules)}else{[IO.FileSystemAclExtensions]::SetAccessControl($item,$rules)}
}
function Get-ConflumixDemoCredential {
    param([ValidateSet('community','professional','haven')][string]$Role='haven')
    $stage='path'
    try {
        $path=Get-ConflumixDemoCredentialPath -Role $Role
        $item=Get-Item -LiteralPath $path -ErrorAction Stop
        if($item.Attributes-band[IO.FileAttributes]::ReparsePoint){throw 'Reparse point.'}
        $stage='acl';$allowed=@([Security.Principal.WindowsIdentity]::GetCurrent().User.Value,'S-1-5-18')
        foreach($protectedPath in @($path,(Split-Path -Parent $path))){
            $acl=Get-Acl -LiteralPath $protectedPath
            if(!$acl.AreAccessRulesProtected){throw 'Credential ACL inheritance is not protected.'}
            foreach($rule in $acl.Access){if($rule.AccessControlType -eq 'Allow' -and $rule.IdentityReference.Translate([Security.Principal.SecurityIdentifier]).Value -notin $allowed){throw 'Unexpected credential access grant.'}}
        }
        $stage='decrypt';$credential=Import-Clixml -LiteralPath $path -ErrorAction Stop
        if($credential-isnot[Management.Automation.PSCredential]-or!$credential.UserName-or$credential.Password.Length-eq0){throw 'Invalid credential.'}
        if($Role-eq'haven'-and$credential.UserName-cne'skill.learn1603@gmail.com'){throw 'Unexpected HAVEN identity.'}
        return $credential
    }catch{throw ('Approved local DPAPI credential unavailable ('+$stage+'/'+$_.Exception.GetType().Name+'). Use the masked local setup command; never send credentials in chat.')}
}
function Set-ConflumixDemoCredential {
    param([Parameter(Mandatory)][ValidateSet('community','professional','haven')][string]$Role,[Parameter(Mandatory)][Management.Automation.PSCredential]$Credential)
    if($Credential.Password.Length-eq0){throw 'An empty password cannot be stored.'}
    if($Role-eq'haven'-and$Credential.UserName-cne'skill.learn1603@gmail.com'){throw 'Unexpected HAVEN identity.'}
    $path=Get-ConflumixDemoCredentialPath -Role $Role
    $directory=Split-Path -Parent $path
    [void][IO.Directory]::CreateDirectory($directory)
    Set-ConflumixPrivateDacl $directory
    $temporary=Join-Path $directory ([IO.Path]::GetRandomFileName())
    try{
        $Credential|Export-Clixml -LiteralPath $temporary -ErrorAction Stop
        Set-ConflumixPrivateDacl $temporary
        $roundtrip=Import-Clixml -LiteralPath $temporary
        if($roundtrip-isnot[Management.Automation.PSCredential]-or$roundtrip.UserName-cne$Credential.UserName-or$roundtrip.GetNetworkCredential().Password-cne$Credential.GetNetworkCredential().Password){throw 'DPAPI roundtrip failed.'}
        if(Test-Path -LiteralPath $path){[IO.File]::Replace($temporary,$path,[NullString]::Value)}else{[IO.File]::Move($temporary,$path)}
        Set-ConflumixPrivateDacl $path
    }finally{if(Test-Path -LiteralPath $temporary){Remove-Item -LiteralPath $temporary}}
}
function Get-ConflumixHavenCredentialPath {Get-ConflumixDemoCredentialPath -Role haven}
function Get-ConflumixHavenCredential {Get-ConflumixDemoCredential -Role haven}
Export-ModuleMember -Function Get-ConflumixDemoRoot,Get-ConflumixDemoCredentialPath,Get-ConflumixDemoCredential,Set-ConflumixDemoCredential,Set-ConflumixPrivateDacl,Get-ConflumixHavenCredentialPath,Get-ConflumixHavenCredential
