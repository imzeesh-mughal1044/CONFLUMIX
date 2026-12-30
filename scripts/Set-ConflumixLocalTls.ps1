param(
    [Parameter(Mandatory)][ValidateSet('Inspect','Backup','Activate','Rollback')][string]$Mode,
    [string]$BackupDirectory,
    [string]$CertificatePath,
    [string]$PreflightReport
)
$ErrorActionPreference='Stop'
# Only the established local API connection is edited. No secret is passed to a
# subprocess, printed, stored in history, or written into this repository.
$repository=Split-Path -Parent $PSScriptRoot
$secretFile=Join-Path $env:APPDATA 'Microsoft/UserSecrets/358379f0-303c-4c1f-93b2-43f9d9d8cb9e/secrets.json'
function Read-Connection($Object) {
    if($Object.PSObject.Properties['ConnectionStrings:Conflumix']){return [string]$Object.'ConnectionStrings:Conflumix'}
    if($Object.ConnectionStrings.PSObject.Properties['Conflumix']){return [string]$Object.ConnectionStrings.Conflumix}
    throw 'The established connection was not found.'
}
function Set-Connection($Object,[string]$Value) {
    if($Object.PSObject.Properties['ConnectionStrings:Conflumix']){$Object.'ConnectionStrings:Conflumix'=$Value;return}
    $Object.ConnectionStrings.Conflumix=$Value
}
function Parse-Connection([string]$Value) {
    $builder=[System.Data.Common.DbConnectionStringBuilder]::new();$builder.set_ConnectionString($Value);return ,$builder
}
function Normalize-Key([string]$Key){return ($Key-replace '[^a-zA-Z]','').ToLowerInvariant()}
function Set-Dacl([string]$Path,$Rules){
    # .NET applies only modified DACL sections. Do not request SACL/audit
    # privileges through PowerShell's broader Set-Acl provider operation.
    $item=Get-Item -LiteralPath $Path
    if($item.PSObject.Methods['SetAccessControl']){$item.SetAccessControl($Rules)}
    else{[Security.AccessControl.FileSystemAclExtensions]::SetAccessControl($item,$Rules)}
}
function Protected-Directory([string]$Path) {
    $full=[IO.Path]::GetFullPath($Path)
    if($full.Equals($repository,[StringComparison]::OrdinalIgnoreCase)-or$full.StartsWith($repository+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)){throw 'Rollback material must stay outside the repository.'}
    [void](New-Item -ItemType Directory -Path $full -Force)
    $acl=[Security.AccessControl.DirectorySecurity]::new();$acl.SetAccessRuleProtection($true,$false)
    foreach($sid in @([Security.Principal.WindowsIdentity]::GetCurrent().User,[Security.Principal.SecurityIdentifier]::new('S-1-5-18'))){
        $acl.AddAccessRule([Security.AccessControl.FileSystemAccessRule]::new($sid,'FullControl','ContainerInherit,ObjectInherit','None','Allow'))
    }
    Set-Dacl $full $acl
    return $full
}
function Unprotect-Connection([string]$Path){
    $secure=Import-Clixml -LiteralPath $Path
    if($secure -isnot [Security.SecureString]){throw 'Expected a DPAPI SecureString rollback file.'}
    $pointer=[Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
    try{return [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer)}finally{[Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer);$secure.Dispose()}
}
$raw=[IO.File]::ReadAllText($secretFile)
$original=$raw|ConvertFrom-Json
$stored=Read-Connection $original
$builder=Parse-Connection $stored
$sslKeys=@($builder.Keys|Where-Object{(Normalize-Key $_)-in @('sslmode')})
$rootKeys=@($builder.Keys|Where-Object{(Normalize-Key $_)-in @('rootcertificate','rootcert')})
if($sslKeys.Count-ne1-or$rootKeys.Count-gt1){throw 'Review ambiguous TLS parameter aliases.'}
if($Mode-eq'Inspect'){
    [pscustomobject]@{SslMode=[string]$builder[$sslKeys[0]];RootCertificateConfigured=$rootKeys.Count-eq1;Port=[int]$builder['Port'];SettingsNotDisplayed='Host, credentials and connection string'}|ConvertTo-Json
    return
}
if(!$BackupDirectory){throw 'External protected rollback directory required.'}
$backupFull=Protected-Directory $BackupDirectory
$backupFile=Join-Path $backupFull 'connection-before.dpapi.clixml'
$manifestFile=Join-Path $backupFull 'local-tls-state.json'
if($Mode-eq'Backup'){
    if(Test-Path -LiteralPath $backupFile){throw 'Rollback material already exists; do not overwrite it.'}
    $secure=ConvertTo-SecureString $stored -AsPlainText -Force
    try{$secure|Export-Clixml -LiteralPath $backupFile}finally{$secure.Dispose()}
    if((Unprotect-Connection $backupFile)-cne$stored){throw 'Protected rollback roundtrip failed.'}
    [pscustomobject]@{CreatedUtc=[DateTime]::UtcNow.ToString('o');Protection='DPAPI CurrentUser; owner/SYSTEM ACL';OriginalSslMode=[string]$builder[$sslKeys[0]];BackupSha256=(Get-FileHash -LiteralPath $backupFile -Algorithm SHA256).Hash;Activated=$false}|ConvertTo-Json|Set-Content -LiteralPath $manifestFile -Encoding UTF8
    Write-Output 'Protected rollback configuration saved and verified. No application setting changed.'
    return
}
if(!(Test-Path -LiteralPath $manifestFile)-or!(Test-Path -LiteralPath $backupFile)){throw 'Verified rollback material required.'}
$manifest=Get-Content -LiteralPath $manifestFile -Raw|ConvertFrom-Json
if((Get-FileHash -LiteralPath $backupFile -Algorithm SHA256).Hash-cne$manifest.BackupSha256){throw 'Rollback file integrity mismatch.'}
$prior=Unprotect-Connection $backupFile
if($Mode-eq'Activate'){
    if($stored-cne$prior){throw 'Connection changed since backup; stop rather than overwrite it.'}
    if(!$CertificatePath-or!$PreflightReport){throw 'Downloaded CA and successful TLS acceptance report required.'}
    $path=[IO.Path]::GetFullPath($CertificatePath)
    $certificate=[Security.Cryptography.X509Certificates.X509Certificate2]::new($path)
    try{
        $fingerprint=[BitConverter]::ToString(([Security.Cryptography.SHA256]::Create()).ComputeHash($certificate.RawData)).Replace('-','')
        if($fingerprint-ne'807025AD50D4ED219D2C9C7D299C004F824EB00CF7F65AFEF607D07B72E6CAFA'-or$certificate.NotAfter.ToUniversalTime()-le[DateTime]::UtcNow){throw 'Downloaded CA differs from verified public trust evidence.'}
    }finally{$certificate.Dispose()}
    $preflight=Get-Content -LiteralPath $PreflightReport -Raw|ConvertFrom-Json
    if(!$preflight.passed){throw 'TLS preflight did not pass.'}
    foreach($name in @('chain_and_hostname_positive','untrusted_ca_rejected','mismatched_hostname_rejected','npgsql_verify_full_positive','npgsql_untrusted_ca_rejected','npgsql_mismatched_hostname_rejected')){
        if(@($preflight.checks|Where-Object{$_.name-eq$name-and$_.passed-eq$true}).Count-ne1){throw 'Required TLS/negative acceptance evidence missing.'}
    }
    foreach($key in @($builder.Keys)){if((Normalize-Key $key)-in @('sslmode','rootcertificate','rootcert')){[void]$builder.Remove($key)}}
    $builder['SSL Mode']='VerifyFull';$builder['Root Certificate']=$path
    $updated=$builder.get_ConnectionString()
    $old=Parse-Connection $prior
    foreach($key in @($old.Keys)){
        if((Normalize-Key $key)-notin @('sslmode','rootcertificate','rootcert')-and(!$builder.ContainsKey($key)-or[string]$old[$key]-cne[string]$builder[$key])){throw 'A non-TLS setting would change.'}
    }
    foreach($key in @($builder.Keys)){if((Normalize-Key $key)-notin @('sslmode','rootcertificate','rootcert')-and!$old.ContainsKey($key)){throw 'Unexpected non-TLS parameter added.'}}
    $manifest|Add-Member -NotePropertyName RootCertificate -NotePropertyValue $path -Force
    $manifest|Add-Member -NotePropertyName CertificateSha256 -NotePropertyValue $fingerprint -Force
}else{
    if(!$manifest.RootCertificate){throw 'This rollback manifest does not record a prepared activation.'}
    $expected=Parse-Connection $prior
    foreach($key in @($expected.Keys)){if((Normalize-Key $key)-in @('sslmode','rootcertificate','rootcert')){[void]$expected.Remove($key)}}
    $expected['SSL Mode']='VerifyFull';$expected['Root Certificate']=[string]$manifest.RootCertificate
    if($builder.get_ConnectionString()-cne$expected.get_ConnectionString()){throw 'Connection differs from this activation; do not overwrite another change.'}
    $updated=$prior
}
# Preserve every other secret and use an ACL-protected same-volume atomic replace.
$changed=$raw|ConvertFrom-Json;Set-Connection $changed $updated
$newJson=$changed|ConvertTo-Json -Depth 100
$roundtrip=$newJson|ConvertFrom-Json;Set-Connection $roundtrip $stored
if(($roundtrip|ConvertTo-Json -Compress -Depth 100)-cne($original|ConvertTo-Json -Compress -Depth 100)){throw 'Another secret would change.'}
if([IO.File]::ReadAllText($secretFile)-cne$raw){throw 'User Secrets changed concurrently; stop safely.'}
$accessSection=[Security.AccessControl.AccessControlSections]::Access
$originalSddl=(Get-Acl -LiteralPath $secretFile).GetSecurityDescriptorSddlForm($accessSection)
$originalAcl=[Security.AccessControl.FileSecurity]::new()
$originalAcl.SetSecurityDescriptorSddlForm($originalSddl,$accessSection)
# Persist non-secret intent before the atomic replace so an interrupted
# activation can still be rolled back after validating the exact new string.
$manifest|ConvertTo-Json|Set-Content -LiteralPath $manifestFile -Encoding UTF8
$temporary=Join-Path (Split-Path -Parent $secretFile) ([IO.Path]::GetRandomFileName())
try{
    [void](New-Item -ItemType File -Path $temporary)
    Set-Dacl $temporary $originalAcl
    [IO.File]::WriteAllText($temporary,$newJson,[Text.UTF8Encoding]::new($false))
    # Windows PowerShell coerces $null to an empty string for this overload.
    [IO.File]::Replace($temporary,$secretFile,[NullString]::Value)
    if((Get-Acl -LiteralPath $secretFile).GetSecurityDescriptorSddlForm($accessSection)-cne$originalSddl){throw 'User Secrets DACL changed unexpectedly; use the prepared rollback.'}
}finally{if(Test-Path -LiteralPath $temporary){Remove-Item -LiteralPath $temporary}}
if((Read-Connection (Get-Content -LiteralPath $secretFile -Raw|ConvertFrom-Json))-cne$updated){throw 'Stored configuration verification failed.'}
$manifest.Activated=$Mode-eq'Activate'
$manifest|Add-Member -NotePropertyName UpdatedUtc -NotePropertyValue ([DateTime]::UtcNow.ToString('o')) -Force
$manifest|ConvertTo-Json|Set-Content -LiteralPath $manifestFile -Encoding UTF8
Write-Output ('Local TLS configuration '+$Mode.ToLowerInvariant()+' verified. Only the two TLS parameters changed; credentials not displayed.')
