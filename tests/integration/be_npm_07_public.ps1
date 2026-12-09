param([string]$ApiBase = 'http://localhost:5000')
$ErrorActionPreference = 'Stop'
$root = "$($ApiBase.TrimEnd('/'))/api/trove/discovery"
function Assert($condition, $message) { if (-not $condition) { throw $message } }
function Read([string]$suffix) { Invoke-RestMethod "$root$suffix" }

$first = Read '?page=1&pageSize=5'
$again = Read '?page=1&pageSize=5'
Assert ($first.pageSize -eq 5 -and $first.items.Count -le 5) 'Page-size boundary failed.'
Assert ($first.total -eq $again.total) 'Result count changed during test.'
Assert ((@($first.items.id) -join ',') -eq (@($again.items.id) -join ',')) 'Ordering is not deterministic.'

$all = @()
for ($page = 1; $page -le [Math]::Ceiling($first.total / 5); $page++) {
    $result = Read "?page=$page&pageSize=5"
    $all += @($result.items)
}
Assert ($all.Count -eq $first.total) 'Pagination omitted a result.'
Assert ((@($all.id | Select-Object -Unique)).Count -eq $all.Count) 'Pagination repeated a product.'
$pastEnd = Read '?page=999&pageSize=5'
Assert ($pastEnd.total -eq $first.total -and $pastEnd.items.Count -eq 0) 'Final-page metadata is incorrect.'
$categories = Invoke-RestMethod "$root/categories"
$populatedRoot = @($categories | Where-Object { !$_.parentId -and $_.productCount -gt 0 } | Select-Object -First 1)
if ($populatedRoot.Count) {
    $categoryResult = Read "?category=$([Uri]::EscapeDataString($populatedRoot[0].name))&pageSize=48"
    Assert ($categoryResult.total -eq $populatedRoot[0].productCount) 'Category descendant count differs from filtered results.'
}
$literalPercent = Read '?q=%25'
Assert ($literalPercent.total -lt $first.total) 'Search wildcard was treated as an unrestricted match.'

if ($all.Count -gt 0) {
    $product = $all[0]
    $detail = Invoke-RestMethod "$($ApiBase.TrimEnd('/'))/api/trove/products/$($product.id)"
    Assert ($detail.product.id -eq $product.id) 'Product detail identity differs from browse result.'
    $store = Read "?storeId=$($product.storeId)&pageSize=48"
    Assert (@($store.items | Where-Object storeId -ne $product.storeId).Count -eq 0) 'Store filter leaked another store.'
    if ($product.sectionId) {
        $section = Read "?storeId=$($product.storeId)&sectionId=$($product.sectionId)&pageSize=48"
        Assert (@($section.items | Where-Object sectionId -ne $product.sectionId).Count -eq 0) 'Section filter leaked another section.'
    }
    $needle = [Uri]::EscapeDataString(($product.title -split '\s+')[0])
    $search = Read "?q=$needle"
    Assert (@($search.items.id) -contains $product.id) 'Partial title search missed a published product.'
    $caseSearch = Read "?q=$($needle.ToLowerInvariant())"
    Assert (@($caseSearch.items.id) -contains $product.id) 'Case-insensitive search missed a published product.'
    Assert (-not ($detail.product.PSObject.Properties.Name -contains 'sellerProfileId')) 'Private seller identifier appeared in public detail.'
}

$low = Read '?sort=price-low&pageSize=48'
$high = Read '?sort=price-high&pageSize=48'
$promoted = Read '?promotion=true&pageSize=48'
Assert (@($promoted.items | Where-Object { $_.price -ge $_.originalPrice }).Count -eq 0) 'Promotion filter included a non-discounted price.'
for ($i=1; $i -lt $low.items.Count; $i++) {
    Assert ($low.items[$i-1].price -le $low.items[$i].price) 'Ascending effective-price sort failed.'
    Assert ($high.items[$i-1].price -ge $high.items[$i].price) 'Descending effective-price sort failed.'
}
foreach ($invalid in @('?min=-1','?min=5&max=4','?pageSize=49','?sort=arbitrary','?sectionId=00000000-0000-0000-0000-000000000000')) {
    $response = Invoke-WebRequest "$root$invalid" -SkipHttpErrorCheck
    Assert ($response.StatusCode -eq 400) "Invalid filter accepted: $invalid"
}
$missing = Invoke-WebRequest "$($ApiBase.TrimEnd('/'))/api/trove/products/00000000-0000-0000-0000-000000000000" -SkipHttpErrorCheck
Assert ($missing.StatusCode -eq 404) 'Unknown product did not return 404.'
[pscustomobject]@{ Result='passed'; Published=$first.total; Pages=[Math]::Ceiling($first.total/5); Checked=$all.Count }
