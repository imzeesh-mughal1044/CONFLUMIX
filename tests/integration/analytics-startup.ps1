$ErrorActionPreference = 'Continue' # Expected native stderr is inspected below (Windows PowerShell 5.1).
$repository = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$launcher = Join-Path $repository 'scripts/Start-ConflumixAnalytics.ps1'
$apiKey = $env:Analytics__ApiKey
$pythonKey = $env:ANALYTICS_API_KEY
$checks = 0
try {
    $env:Analytics__ApiKey = 'launcher-validation-only-00000000000000000000'
    $env:ANALYTICS_API_KEY = $null
    $result = & powershell -NoProfile -File $launcher -ValidateOnly 2>&1 | Out-String
    if ($LASTEXITCODE -ne 0 -or $result -notmatch 'SharedKeyConfigured') { throw 'Valid shared configuration was rejected.' }
    if ($result.Contains($env:Analytics__ApiKey)) { throw 'Launcher exposed a key.' }
    $checks++
    $env:ANALYTICS_API_KEY = 'different-validation-only-0000000000000000'
    $result = & powershell -NoProfile -File $launcher -ValidateOnly 2>&1 | Out-String
    if ($LASTEXITCODE -eq 0 -or $result -notmatch 'does not match') { throw 'Mismatched service key was accepted.' }
    $checks++
    $env:ANALYTICS_API_KEY = $null
    $env:Analytics__ApiKey = 'short'
    $result = & powershell -NoProfile -File $launcher -ValidateOnly 2>&1 | Out-String
    if ($LASTEXITCODE -eq 0 -or $result -notmatch 'at least 32') { throw 'Short service key was accepted.' }
    $checks++
} finally {
    $env:Analytics__ApiKey = $apiKey
    $env:ANALYTICS_API_KEY = $pythonKey
}
"PASS: $checks startup configuration/isolation checks; no services or secrets changed."
