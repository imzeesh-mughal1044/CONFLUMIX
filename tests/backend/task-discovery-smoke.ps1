param([string]$Api = 'http://localhost:5000')
$ErrorActionPreference = 'Stop'
function Assert($condition, $message) { if (-not $condition) { throw $message } }
function Read($query) { Invoke-RestMethod "$Api/api/tasks/discovery$query" -TimeoutSec 30 }
function Status($path, $expected) {
    try { $response = Invoke-WebRequest "$Api$path" -UseBasicParsing -TimeoutSec 30; $actual = [int]$response.StatusCode }
    catch { $actual = [int]$_.Exception.Response.StatusCode }
    Assert ($actual -eq $expected) "$path expected $expected, got $actual"
}
$all = Read '?pageSize=48'
Assert ($all.total -ge 3) 'Expected the existing published/historical tasks.'
Assert (@($all.items | Select-Object -ExpandProperty id -Unique).Count -eq $all.items.Count) 'Duplicate task rows.'
Assert (@($all.items | Where-Object { $_.status -eq 'draft' -or $_.isOwner -or $_.canEdit -or $_.canClose }).Count -eq 0) 'Private task or owner actions exposed to guest.'
$search = Read '?q=Website'
Assert (@($search.items | Where-Object id -eq 'd8259d74-df89-4764-bb35-75e852f4744f').Count -eq 1) 'Known website search failed.'
$category = Read '?category=web-development'
Assert ($category.total -ge 1) 'Category filter failed.'
$skills = Read '?skills=web-development'
Assert ($skills.total -ge 1) 'Skill filter failed.'
$allSkills = Read '?skills=web-development,graphic-design'
Assert ($allSkills.total -eq 0) 'Multiple skills must use ALL matching for the current single-skill tasks.'
$range = Read '?minBudget=10000&maxBudget=10000'
Assert (@($range.items | Where-Object budget -ne 10000).Count -eq 0) 'Budget range failed.'
$first = Read '?pageSize=1&page=1'
$second = Read '?pageSize=1&page=2'
Assert ($first.items[0].id -ne $second.items[0].id -and $first.total -eq $second.total) 'Pagination is unstable.'
$open = Read '?status=open'
Assert (@($open.items | Where-Object { -not $_.acceptingProposals }).Count -eq 0) 'Unavailable task appeared open.'
Assert (@($open.items | Where-Object id -eq '34732859-c231-4ee2-a4ff-6d5d7e426873').Count -eq 0) 'Existing closed task appeared open.'
$detail = Invoke-RestMethod "$Api/api/tasks/public/d8259d74-df89-4764-bb35-75e852f4744f"
$slug = Invoke-RestMethod "$Api/api/tasks/public/website-development"
Assert ($detail.id -eq $slug.id) 'Canonical slug/UUID mismatch.'
$json = $detail | ConvertTo-Json -Depth 10
Assert ($json -notmatch 'auth_user_id|owner_user_id|object_path|access_token|"email"|"phone"') 'Private data exposed.'
foreach($query in @('?page=0','?pageSize=49','?status=draft','?minBudget=20&maxBudget=10','?category=does-not-exist','?skills=does-not-exist','?sort=unsafe','?deadline=invalid')) { Status "/api/tasks/discovery$query" 400 }
Status '/api/tasks/public/00000000-0000-0000-0000-000000000000' 404
Status '/api/tasks/mine' 401
Write-Output 'Discovery read-only smoke checks passed: real records, filters, pagination, closure visibility, privacy and guest boundaries.'
