# IndiaWorks GraphQL Search Load Test Script
param(
    [string]$BaseUrl = "http://localhost:5000",
    [int]$Concurrency = 10,
    [int]$Iterations = 50
)

Write-Host "Running IndiaWorks Search Load Test against $BaseUrl (Concurrency: $Concurrency, Iterations: $Iterations)..." -ForegroundColor Cyan

$query = @"
query SearchJobs {
    jobSearch(input: { query: "Software", first: 10 }) {
        items { id title organisationName }
        totalCount
        pageInfo { hasNextPage endCursor }
    }
}
"@

$body = @{ query = $query } | ConvertTo-Json

$successCount = 0
$failureCount = 0
$totalDuration = 0

for ($i = 0; $i -lt $Iterations; $i++) {
    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    try {
        $response = Invoke-RestMethod -Uri "$BaseUrl/graphql" -Method Post -Body $body -ContentType "application/json" -TimeoutSec 10
        $sw.Stop()
        $successCount++
        $totalDuration += $sw.ElapsedMilliseconds
    } catch {
        $sw.Stop()
        $failureCount++
    }
}

$avgMs = if ($successCount -gt 0) { [math]::Round($totalDuration / $successCount, 2) } else { 0 }
Write-Host "Load test completed: Success=$successCount, Failed=$failureCount, AvgLatency=${avgMs}ms" -ForegroundColor Green
