param([switch]$ValidateOnly, [switch]$Reload)
$ErrorActionPreference = 'Stop'
$repository = Split-Path -Parent $PSScriptRoot
$python = Join-Path $repository 'services/analytics/.venv/Scripts/python.exe'
if (-not (Test-Path -LiteralPath $python)) {
    throw 'Analytics virtual environment is missing. Follow docs/DEVELOPMENT.md before starting services.'
}

# Match the API's Development configuration, without copying secrets to files,
# command arguments, logs, or browser configuration.
$key = $env:Analytics__ApiKey
if (-not $key) {
    $project = [xml](Get-Content -LiteralPath (Join-Path $repository 'apps/api/Conflumix.Api.csproj') -Raw)
    $secretId = @($project.Project.PropertyGroup.UserSecretsId | Where-Object { $_ })[0]
    $secretFile = Join-Path $env:APPDATA "Microsoft/UserSecrets/$secretId/secrets.json"
    if (Test-Path -LiteralPath $secretFile) {
        try { $secrets = Get-Content -LiteralPath $secretFile -Raw | ConvertFrom-Json }
        catch { throw 'API User Secrets could not be read. Inspect the local configuration privately; its contents have not been logged.' }
        $key = $secrets.'Analytics:ApiKey'
        if (-not $key) { $key = $secrets.Analytics.ApiKey }
    }
}
if ([string]::IsNullOrWhiteSpace($key) -or $key.Length -lt 32) {
    throw 'Configure the existing shared Analytics:ApiKey in API User Secrets (at least 32 characters). Analytics was not started.'
}
if ($env:ANALYTICS_API_KEY -and $env:ANALYTICS_API_KEY -cne $key) {
    throw 'ANALYTICS_API_KEY does not match the API configuration. Resolve the local configuration mismatch before starting analytics.'
}
if ($ValidateOnly) {
    [pscustomobject]@{ PythonAvailable = $true; SharedKeyConfigured = $true; Host = '127.0.0.1'; Port = 8000; Reload = [bool]$Reload }
    return
}
if (Get-NetTCPConnection -LocalPort 8000 -State Listen -ErrorAction SilentlyContinue) {
    throw 'Port 8000 is occupied. Identify and preserve the existing service; do not start a duplicate.'
}
$previousKey = $env:ANALYTICS_API_KEY
$previousEnvironment = $env:CONFLUMIX_ENVIRONMENT
try {
    $env:ANALYTICS_API_KEY = $key
    $env:CONFLUMIX_ENVIRONMENT = 'development'
    $arguments = @('-m', 'uvicorn', 'src.main:app', '--app-dir', (Join-Path $repository 'services/analytics'), '--host', '127.0.0.1', '--port', '8000')
    if ($Reload) { $arguments += @('--reload', '--reload-dir', (Join-Path $repository 'services/analytics/src')) }
    $delay = 1
    while ($true) {
        & $python @arguments
        if ($LASTEXITCODE -eq 0) { break }
        Write-Warning "Analytics exited unexpectedly; restarting in $delay seconds. Stop this command to stop analytics."
        Start-Sleep -Seconds $delay
        if (Get-NetTCPConnection -LocalPort 8000 -State Listen -ErrorAction SilentlyContinue) {
            throw 'Port 8000 is now occupied; restart stopped to preserve its owner.'
        }
        $delay = [Math]::Min(15, $delay * 2)
    }
} finally {
    $env:ANALYTICS_API_KEY = $previousKey
    $env:CONFLUMIX_ENVIRONMENT = $previousEnvironment
}
