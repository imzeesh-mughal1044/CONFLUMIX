$ErrorActionPreference = 'Stop'
$repository = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
Import-Module (Join-Path $repository 'scripts/Conflumix.Database.psm1') -Force
$checks = 0
function Assert-Startup($condition, [string]$message) {
    if (-not $condition) { throw $message }
    $script:checks++
}
# Dummy values only: tests never open a connection or read credentials.
$original = 'Host=example.invalid;Port=5432;Username=restricted;Password="dummy;quoted=value";SSL Mode=Require'
$broken = [System.Data.Common.DbConnectionStringBuilder]::new()
$broken.ConnectionString = $original
$broken['Port'] = 6543
Assert-Startup ($broken.ConnectionString -eq $original) 'Reproduce the property-adapter regression.'
$runtime = New-ConflumixDatabaseConnection -ConnectionString $original
$parsed = [System.Data.Common.DbConnectionStringBuilder]::new()
$parsed.set_ConnectionString($runtime.ConnectionString)
Assert-Startup (-not $parsed.ContainsKey('ConnectionString')) 'Do not serialize a nested ConnectionString entry.'
Assert-Startup ([int]$parsed['Port'] -eq 5432) 'Keep the configured session endpoint.'
Assert-Startup ([int]$parsed['Maximum Pool Size'] -eq 4) 'Apply a bounded client pool.'
Assert-Startup ([int]$parsed['Minimum Pool Size'] -eq 0) 'Retain no minimum idle connections.'
Assert-Startup ([int]$parsed['Connection Idle Lifetime'] -eq 30) 'Release idle connections promptly.'
Assert-Startup ([int]$parsed['Max Auto Prepare'] -eq 0) 'Disable implicit prepared statements.'
Assert-Startup (-not [bool]::Parse($parsed['No Reset On Close'])) 'Keep connection security-context reset enabled.'
Assert-Startup ($parsed['SSL Mode'] -eq 'Require') 'Preserve existing TLS.'
Assert-Startup ($parsed['Username'] -eq 'restricted') 'Preserve the configured restricted role.'
Assert-Startup ($parsed['Password'] -eq 'dummy;quoted=value') 'Round-trip quoted credentials without modification.'
$diagnostic = New-ConflumixDatabaseConnection -ConnectionString $original -TransactionPoolDiagnostic
$parsed.set_ConnectionString($diagnostic.ConnectionString)
Assert-Startup ([int]$parsed['Port'] -eq 6543) 'Transaction mode requires explicit diagnostic selection.'
$safe = $runtime.Settings | ConvertTo-Json
Assert-Startup ($safe -notmatch 'dummy|restricted|example.invalid') 'The runtime manifest contains no credentials or endpoint identity.'
$application = Get-Content -LiteralPath (Join-Path $repository 'apps/api/appsettings.json') -Raw | ConvertFrom-Json
Assert-Startup (-not $application.Database.UseTransactionPool) 'Application defaults must not override the approved session launcher with transaction pooling.'
Assert-Startup ($application.Database.MaxPoolSize -eq 4) 'Application and launcher retain the four-connection shared budget.'
Write-Output "PASS $checks startup configuration assertions; no network or database writes."
