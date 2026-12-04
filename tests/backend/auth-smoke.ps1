param(
  [string]$BaseUrl = "http://localhost:5000",
  [string]$Token = $env:CONFLUMIX_TEST_TOKEN
)

$ErrorActionPreference = "Stop"

function Assert-Status {
  param(
    [string]$Url,
    [int]$ExpectedStatus,
    [hashtable]$Headers = @{}
  )

  try {
    $response = Invoke-WebRequest -Uri $Url -Headers $Headers -Method Get -ErrorAction Stop
    [int]$status = $response.StatusCode
  }
  catch {
    if ($null -eq $_.Exception.Response) {
      throw
    }
    [int]$status = $_.Exception.Response.StatusCode
  }

  if ($status -ne $ExpectedStatus) {
    throw "Expected $ExpectedStatus from $Url but received $status."
  }

  return $status
}

Assert-Status "$BaseUrl/health" 200 | Out-Null
Write-Host "PASS: process health"

try {
  $databaseHealth = Invoke-RestMethod -Uri "$BaseUrl/health/db" -Method Get
  if ($databaseHealth.status -ne "ok" -or -not $databaseHealth.database) {
    throw "Database health response did not report a usable database."
  }
  Write-Host "PASS: database health"
}
catch {
  throw "Database health failed. /health alone does not establish database connectivity. $($_.Exception.Message)"
}

Assert-Status "$BaseUrl/api/auth/me" 401 | Out-Null
Write-Host "PASS: missing token rejected"

Assert-Status "$BaseUrl/api/auth/me" 401 @{ Authorization = "Bearer invalid-token" } | Out-Null
Write-Host "PASS: invalid token rejected"

if ([string]::IsNullOrWhiteSpace($Token)) {
  Write-Host "SKIP: valid token test requires CONFLUMIX_TEST_TOKEN or -Token"
  exit 0
}

$profile = Invoke-RestMethod -Uri "$BaseUrl/api/auth/me" -Headers @{ Authorization = "Bearer $Token" } -Method Get
if ([string]::IsNullOrWhiteSpace($profile.email) -or [string]::IsNullOrWhiteSpace($profile.status)) {
  throw "Valid token response did not contain account email and status."
}
if ($null -eq $profile.sellerAccess -or $profile.sellerAccess.hasSellerWorkspace -isnot [bool]) {
  throw "Valid token response did not contain trusted seller access state."
}

Write-Host "PASS: valid token synchronized profile ($($profile.email), $($profile.status))"

$secondProfile = Invoke-RestMethod -Uri "$BaseUrl/api/auth/me" -Headers @{ Authorization = "Bearer $Token" } -Method Get
if ($secondProfile.accountId -ne $profile.accountId -or $secondProfile.authUserId -ne $profile.authUserId) {
  throw "Repeated profile synchronization returned a different account identity."
}

Write-Host "PASS: repeated profile synchronization is idempotent"
