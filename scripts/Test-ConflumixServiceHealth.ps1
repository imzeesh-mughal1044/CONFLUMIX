param([string]$OutputPath)
$ErrorActionPreference='Stop'
$checks=foreach($target in @('http://localhost:3000','http://localhost:5000/health','http://localhost:5000/health/db','http://localhost:8000/health')){
    $watch=[System.Diagnostics.Stopwatch]::StartNew()
    try{
        $response=Invoke-WebRequest -Uri $target -UseBasicParsing -TimeoutSec 30
        [pscustomobject]@{Url=$target;Status=[int]$response.StatusCode;ElapsedMs=$watch.Elapsed.TotalMilliseconds}
    }catch{
        [pscustomobject]@{Url=$target;Status='Unavailable';Category=$_.Exception.GetType().Name;ElapsedMs=$watch.Elapsed.TotalMilliseconds}
    }finally{$watch.Stop()}
}
$listeners=@(Get-NetTCPConnection -State Listen -LocalPort 3000,5000,8000 -ErrorAction SilentlyContinue|Select-Object LocalPort,OwningProcess)
$resources=@(foreach($processId in @($listeners.OwningProcess|Sort-Object -Unique)){
    $process=Get-Process -Id $processId -ErrorAction SilentlyContinue
    if($process){[pscustomobject]@{ProcessId=$process.Id;Name=$process.ProcessName;WorkingSetBytes=$process.WorkingSet64;CumulativeCpuSeconds=$process.CPU}}
})
$report=[pscustomobject]@{MeasuredUtc=[DateTime]::UtcNow.ToString('o');Checks=@($checks);Listeners=$listeners;ProcessObservations=$resources}
$json=$report|ConvertTo-Json -Depth 5
if($OutputPath){$json|Set-Content -LiteralPath $OutputPath -Encoding UTF8}
$json
if(@($checks|Where-Object Status -ne 200).Count){exit 1}
