param(
    [string]$ApiBaseUrl = 'http://localhost:5000',
    [string]$AnalyticsBaseUrl = 'http://127.0.0.1:8000'
)
$ErrorActionPreference = 'Stop'
$api = $ApiBaseUrl.TrimEnd('/')
$analytics = $AnalyticsBaseUrl.TrimEnd('/')
function Test-HttpStatus([string]$Url, [int]$Expected, [string]$Method = 'GET', [string]$Body = '') {
    try {
        $arguments = @{ Uri=$Url; Method=$Method; UseBasicParsing=$true; TimeoutSec=30 }
        if ($Method -eq 'POST') { $arguments.ContentType='application/json'; $arguments.Body=$Body }
        $response = Invoke-WebRequest @arguments
        $actual = [int]$response.StatusCode
    } catch {
        if ($null -eq $_.Exception.Response) { throw }
        $actual = [int]$_.Exception.Response.StatusCode
    }
    if ($actual -ne $Expected) { throw "HTTP $actual, expected $Expected for $Method $Url" }
    Write-Output "PASS $Method $Url -> $actual"
}
Test-HttpStatus "$api/health" 200
Test-HttpStatus "$api/health/db" 200
foreach ($path in @('/api/tasks/categories','/api/tasks/skills','/api/tasks/discovery','/api/tasks/discovery/references','/api/tasks/discovery/analytics')) {
    Test-HttpStatus "$api$path" 200
}
$missing = '00000000-0000-0000-0000-000000000000'
foreach ($path in @('/api/auth/me','/api/tasks/mine','/api/tasks/mine/analytics','/api/tasks/proposals',"/api/tasks/$missing/proposals", "/api/tasks/$missing/workroom", "/api/tasks/$missing/workroom/attachments", "/api/tasks/$missing/workroom/activity", '/api/tasks/analytics/marketplace','/api/tasks/analytics/proposals')) {
    Test-HttpStatus "$api$path" 401
}
foreach ($operation in @('start','note','submit','revision','complete','cancel','review')) {
    Test-HttpStatus "$api/api/tasks/$missing/workroom/$operation" 401 'POST' '{}'
}
Test-HttpStatus "$analytics/health" 200
foreach ($path in @('/forge/publisher-summary','/forge/discovery-summary','/forge/insights')) {
    Test-HttpStatus "$analytics$path" 200 'POST' '{"tasks":[]}'
}
Test-HttpStatus "$analytics/forge/proposal-summary" 200 'POST' '{"proposals":[]}'
Write-Output 'Read-only smoke checks completed. Authenticated lifecycle writes and cross-account isolation require separate acceptance tests.'
