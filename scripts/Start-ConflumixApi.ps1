param(
    [ValidateRange(1, 10)][int]$MaximumPoolSize = 4,
    [switch]$ValidateOnly,
    [switch]$Foreground,
    [switch]$TransactionPoolDiagnostic,
    [switch]$PauseScheduledMatching
)
$ErrorActionPreference = 'Stop'
$repository = Split-Path -Parent $PSScriptRoot
Import-Module (Join-Path $PSScriptRoot 'Conflumix.Database.psm1') -Force
$projectFile = Join-Path $repository 'apps/api/Conflumix.Api.csproj'
$project = [xml](Get-Content -LiteralPath $projectFile -Raw)
$secretId = @($project.Project.PropertyGroup.UserSecretsId | Where-Object { $_ })[0]
$secretFile = Join-Path $env:APPDATA "Microsoft/UserSecrets/$secretId/secrets.json"
$secrets = Get-Content -LiteralPath $secretFile -Raw | ConvertFrom-Json
$stored = $secrets.'ConnectionStrings:Conflumix'
if (-not $stored) { $stored = $secrets.ConnectionStrings.Conflumix }
if (-not $stored) { throw 'The existing application connection is not configured.' }
$runtime = New-ConflumixDatabaseConnection -ConnectionString $stored -MaximumPoolSize $MaximumPoolSize -TransactionPoolDiagnostic:$TransactionPoolDiagnostic
if ($ValidateOnly) { $runtime.Settings | ConvertTo-Json; return }
if (Get-NetTCPConnection -LocalPort 5000 -State Listen -ErrorAction SilentlyContinue) {
    throw 'Port 5000 is occupied. Inspect and preserve the existing service.'
}
$logs = Join-Path $repository '.tmp/connectivity-stabilization'
New-Item -ItemType Directory -Path $logs -Force | Out-Null
$previousConnection = $env:ConnectionStrings__Conflumix
$previousEnvironment = $env:ASPNETCORE_ENVIRONMENT
$previousMatchingSchedule = $env:Haven__Matching__ScheduledEnabled
try {
    $env:ConnectionStrings__Conflumix = $runtime.ConnectionString
    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    if ($PauseScheduledMatching) { $env:Haven__Matching__ScheduledEnabled = 'false' }
    if ($Foreground) {
        # Keep concurrently's process lifetime/cancellation behavior intact.
        & dotnet run --project $projectFile --no-launch-profile --urls http://localhost:5000
        exit $LASTEXITCODE
    }
    $process = Start-Process dotnet -ArgumentList @('run', '--project', 'apps/api/Conflumix.Api.csproj', '--no-launch-profile', '--urls', 'http://localhost:5000') -WorkingDirectory $repository -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $logs 'api.log') -RedirectStandardError (Join-Path $logs 'api-error.log')
} finally {
    $env:ConnectionStrings__Conflumix = $previousConnection
    $env:ASPNETCORE_ENVIRONMENT = $previousEnvironment
    $env:Haven__Matching__ScheduledEnabled = $previousMatchingSchedule
}
$manifest = [pscustomobject]@{ Launcher = $process.Id; Settings = $runtime.Settings }
$manifest | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $logs 'api-runtime.json')
$manifest
