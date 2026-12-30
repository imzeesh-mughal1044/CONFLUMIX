param([Parameter(Mandatory)][ValidateSet('community','professional','haven')][string]$Role)
$ErrorActionPreference='Stop'
Import-Module (Join-Path $PSScriptRoot 'Conflumix.LocalCredentials.psm1') -Force
$email=if($Role-eq'haven'){'skill.learn1603@gmail.com'}else{Read-Host 'Existing approved account email (no account will be created)'}
$password=Read-Host 'Existing password (masked; never enter it in chat)' -AsSecureString
try {
    Set-ConflumixDemoCredential -Role $Role -Credential ([Management.Automation.PSCredential]::new($email,$password))
    [void](Get-ConflumixDemoCredential -Role $Role)
    Write-Output 'Credential saved with Windows CurrentUser DPAPI and owner/SYSTEM ACL. No account or password changed.'
}finally{$password.Dispose()}
