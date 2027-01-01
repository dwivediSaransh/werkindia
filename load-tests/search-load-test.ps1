#Requires -Version 5.1
<#
.SYNOPSIS
    Bounded-concurrency synthetic GraphQL search load test for an isolated Jobleu target.

.DESCRIPTION
    Replaces the previous sequential loop with a runspace pool so that at most
    -Concurrency requests are in flight. Every response is classified by the shared
    helper GraphQL-Response.ps1:

      * HTTP non-2xx              -> http-<status>
      * HTTP 200 + GraphQL errors -> graphql-error (never counted as success)
      * HTTP 200 without errors   -> success (requires the selected jobSearch fields)
      * malformed response        -> invalid-errors, missing-data or invalid-search-data
      * transport/timeout/JSON    -> transport / timeout / invalid-json

    Automatic redirects and proxies are disabled. The GraphQL endpoint is constructed once from
    the target origin/path, and the negative control and every measured request use
    the same client configuration and classifier.

    The negative control sends a deliberately invalid query before the measured run.
    It must produce an HTTP 200 GraphQL response with at least one error and no data.
    Any other outcome (transport, HTTP error, valid data) exits 3 because failure
    detection would not be proven.

    Throughput uses elapsed wall time across the whole measured batch, not the slowest
    single request. The harness refuses to report a passing result when the completed
    request count differs from the requested count (exit 4).

.PARAMETER BaseUrl
    Target origin or path prefix. Loopback is allowed by default; any other host
    requires -AllowRemoteTarget plus -AllowHost (or JOBLEU_BENCH_ALLOWED_HOST).
    The GraphQL path (/graphql) is appended once.

.PARAMETER Concurrency
    Maximum requests in flight, enforced by a runspace pool of this size.

.PARAMETER Iterations
    Number of measured synthetic reads.

.PARAMETER TimeoutSec
    Per-request HTTP timeout in seconds.

.PARAMETER Seed
    Seeds the deterministic synthetic query sequence.

.PARAMETER AllowHost
    Explicit non-loopback host permitted with -AllowRemoteTarget.

.PARAMETER ReportPath
    Optional path for the machine-readable JSON report.

.NOTES
    Story: IW8-280.
    Exit codes:
      0 = all measured reads succeeded and the negative control proved rejection
      1 = measured failures
      2 = target/configuration refused before any request
      3 = negative control did not prove GraphQL rejection
      4 = incomplete/inconsistent measured set (zero or wrong request count)
#>
[CmdletBinding()]
param(
    [string]$BaseUrl = 'http://localhost:5000',
    [ValidateRange(1, 64)][int]$Concurrency = 10,
    [ValidateRange(1, 1000000)][int]$Iterations = 50,
    [ValidateRange(1, 300)][int]$TimeoutSec = 10,
    [int]$Seed = 20270101,
    [switch]$AllowRemoteTarget,
    [string]$AllowHost,
    [string]$ReportPath
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$helperPath = Join-Path $PSScriptRoot 'GraphQL-Response.ps1'
if (-not (Test-Path -LiteralPath $helperPath)) {
    Write-Host "REFUSED: shared classifier not found: $helperPath" -ForegroundColor Red
    exit 2
}
. $helperPath

$QueryTemplate = 'query SearchJobs($term: String!) { jobSearch(input: { query: $term, first: 5 }) { items { id title organisationName } totalCount pageInfo { hasNextPage endCursor } } }'
$InvalidQuery = 'query SearchJobs { jobSearch(input: { query: "", first: -1 }) { totalCount } }'

$Terms = @(
    'Electrician', 'Welder', 'Driver', 'Coder', 'Nurse', 'Accountant',
    'Chef', 'Teacher', 'Engineer', 'Analyst', 'Technician', 'Seller',
    'Helper', 'Driver Helper', 'Data Entry', 'Security Guard', 'Cleaner', 'Store Keeper'
)

function ConvertTo-WorkloadHash {
    param([string]$Text)
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try {
        $bytes = [System.Text.Encoding]::UTF8.GetBytes($Text)
        return ([System.BitConverter]::ToString($sha.ComputeHash($bytes)) -replace '-', '').ToLowerInvariant()
    }
    finally {
        $sha.Dispose()
    }
}

function Test-IsolatedTarget {
    param(
        [string]$Url,
        [bool]$AllowRemote,
        [string]$AllowHostValue
    )

    try { $uri = [System.Uri]::new($Url) } catch { return $false }
    if ($uri.Scheme -ne 'http' -and $uri.Scheme -ne 'https') { return $false }
    if ($uri.UserInfo) { return $false }
    if ([string]::IsNullOrWhiteSpace($uri.Host)) { return $false }

    $hostName = $uri.Host.TrimStart('[').TrimEnd(']').ToLowerInvariant()
    $loopback = @('localhost', '127.0.0.1', '::1') -contains $hostName
    if ($loopback) { return $true }

    if ($AllowRemote) {
        $allowedHost = $null
        if ($AllowHostValue) { $allowedHost = $AllowHostValue }
        elseif ($env:JOBLEU_BENCH_ALLOWED_HOST) { $allowedHost = $env:JOBLEU_BENCH_ALLOWED_HOST }
        if ($allowedHost) {
            return ($hostName -eq $allowedHost.TrimStart('[').TrimEnd(']').ToLowerInvariant())
        }
    }
    return $false
}

function New-Report {
    param(
        [string]$Endpoint,
        [string]$Origin,
        [int]$Iterations,
        [int]$Concurrency,
        [int]$Seed,
        [int]$TimeoutSec,
        [string]$QueryHash,
        [string]$WorkloadHash,
        $NegativeControl,
        $Summary,
        $Latency,
        $Throughput,
        $FailureBreakdown,
        $ConcurrencyInfo,
        [string]$ReproNote
    )

    [pscustomobject]@{
        story            = 'IW8-280'
        harness          = 'load-tests/search-load-test.ps1'
        generatedAtUtc   = [DateTime]::UtcNow.ToString('o')
        target           = [pscustomobject]@{
            origin          = $Origin
            graphqlEndpoint = $Endpoint
            isolated        = $true
        }
        workload         = [pscustomobject]@{
            iterations     = $Iterations
            concurrency    = $Concurrency
            seed           = $Seed
            timeoutSec     = $TimeoutSec
            querySha256    = $QueryHash
            workloadSha256 = $WorkloadHash
        }
        negativeControl  = $NegativeControl
        summary          = $Summary
        latencyMs        = $Latency
        throughput       = $Throughput
        failureBreakdown = $FailureBreakdown
        concurrency      = $ConcurrencyInfo
        reproducibility  = [pscustomobject]@{
            seed = $Seed
            note = $ReproNote
        }
    }
}

# ---------------------------------------------------------------- target guard
if (-not (Test-IsolatedTarget -Url $BaseUrl -AllowRemote ([bool]$AllowRemoteTarget) -AllowHostValue $AllowHost)) {
    $parsedHost = 'unknown'
    try { $parsedHost = ([System.Uri]::new($BaseUrl)).Host } catch { }
    Write-Host ''
    Write-Host 'REFUSED: target is not an isolated loopback endpoint.' -ForegroundColor Red
    Write-Host '  Target: <redacted>'
    Write-Host "  Host:   $parsedHost"
    Write-Host '  The load harness must not be pointed at production or another shared environment.'
    Write-Host '  To run against an explicitly approved non-loopback host, pass -AllowRemoteTarget -AllowHost <host>'
    Write-Host '  (or set JOBLEU_BENCH_ALLOWED_HOST).'
    Write-Host ''
    exit 2
}

$baseUri = [System.Uri]::new($BaseUrl)
$originPath = $baseUri.GetLeftPart([System.UriPartial]::Path).TrimEnd('/')
if ([string]::IsNullOrEmpty($originPath)) {
    $originPath = "$($baseUri.Scheme)://$($baseUri.Authority)"
}
if ($originPath.EndsWith('/graphql', [System.StringComparison]::OrdinalIgnoreCase)) {
    $graphqlEndpoint = $originPath
}
else {
    $graphqlEndpoint = "$originPath/graphql"
}
$origin = "$($baseUri.Scheme)://$($baseUri.Authority)"

$queryHash = ConvertTo-WorkloadHash $QueryTemplate
$workloadHash = ConvertTo-WorkloadHash "endpoint=$graphqlEndpoint;seed=$Seed;iterations=$Iterations;concurrency=$Concurrency;timeout=$TimeoutSec;query=$queryHash;terms=$(ConvertTo-WorkloadHash ($Terms -join '|'))"

Write-Host 'IndiaWorks GraphQL search load test (bounded concurrency)' -ForegroundColor Cyan
Write-Host "  Target:     $origin"
Write-Host "  Endpoint:   $graphqlEndpoint"
Write-Host "  Workload:   $Iterations iterations, concurrency <= $Concurrency, seed $Seed"
Write-Host "  Query hash: $queryHash"
Write-Host "  Run hash:   $workloadHash"
Write-Host ''

# ---------------------------------------------------------------- negative control
$negativeControl = [pscustomobject]@{
    Performed   = $true
    Passed      = $false
    HttpStatus  = 0
    FailureKind = 'not-run'
    ErrorCount  = 0
    HasData     = $false
    Detail      = 'not-run'
}

$ncClient = New-IsolatedHttpClient -TimeoutSeconds $TimeoutSec
try {
    $ncBody = @{ query = $InvalidQuery; variables = @{ term = '__negative__' } } | ConvertTo-Json -Compress -Depth 4
    $ncResult = Invoke-GraphQLRequest -Client $ncClient -Endpoint $graphqlEndpoint -Payload $ncBody
}
finally {
    $ncClient.Dispose()
}

$negativeControl.HttpStatus = $ncResult.HttpStatus
$negativeControl.FailureKind = $ncResult.FailureKind
$negativeControl.ErrorCount = $ncResult.ErrorCount
$negativeControl.HasData = $ncResult.HasData
$negativeControl.Detail = "kind=$($ncResult.FailureKind);status=$($ncResult.HttpStatus);errors=$($ncResult.ErrorCount);data=$($ncResult.HasData)"
$negativeControl.Passed = ($ncResult.HttpStatus -eq 200 -and
    $ncResult.FailureKind -eq 'graphql-error' -and
    $ncResult.ErrorCount -gt 0 -and
    -not $ncResult.HasData)

if ($negativeControl.Passed) {
    Write-Host "Negative control: PASS - invalid query rejected as '$($ncResult.FailureKind)' (HTTP $($ncResult.HttpStatus), $($ncResult.ErrorCount) error(s), no data)." -ForegroundColor Green
}
else {
    Write-Host 'Negative control: FAIL - the target did not reject the invalid query with a GraphQL error and no data.' -ForegroundColor Red
    Write-Host "  Observed: kind=$($ncResult.FailureKind);status=$($ncResult.HttpStatus);errors=$($ncResult.ErrorCount);data=$($ncResult.HasData)"
}
Write-Host ''

if (-not $negativeControl.Passed) {
    $zeroSummary = [pscustomobject]@{
        iterations      = 0
        successful      = 0
        failed          = 0
        incomplete      = $true
        graphqlErrors   = 0
        httpErrors      = 0
        timeouts        = 0
        transportErrors = 0
    }
    $zeroConcurrency = [pscustomobject]@{
        requested    = $Concurrency
        ceiling      = $Concurrency
        poolSize     = 0
        workers      = 0
        completed    = 0
        expected     = $Iterations
        verification = 'Not run: the negative control did not prove GraphQL rejection, so no measured requests were sent.'
    }
    $report = New-Report `
        -Endpoint $graphqlEndpoint `
        -Origin $origin `
        -Iterations $Iterations `
        -Concurrency $Concurrency `
        -Seed $Seed `
        -TimeoutSec $TimeoutSec `
        -QueryHash $queryHash `
        -WorkloadHash $workloadHash `
        -NegativeControl $negativeControl `
        -Summary $zeroSummary `
        -Latency $null `
        -Throughput $null `
        -FailureBreakdown @() `
        -ConcurrencyInfo $zeroConcurrency `
        -ReproNote 'No measured requests were sent; the harness refused to report a passing load result.'

    if ($ReportPath) {
        $report | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $ReportPath -Encoding UTF8
    }
    exit 3
}

# ---------------------------------------------------------------- measured run
$poolSize = [Math]::Min($Concurrency, $Iterations)
$chunks = @()
$baseChunk = [Math]::Floor($Iterations / $poolSize)
$remainder = $Iterations % $poolSize
$start = 0
for ($worker = 0; $worker -lt $poolSize; $worker++) {
    $size = $baseChunk
    if ($worker -lt $remainder) { $size++ }
    $chunks += ,[pscustomobject]@{ Start = $start; Count = $size }
    $start += $size
}

$workerSource = {
    param($Endpoint, $SeedValue, $Start, $Count, $TimeoutSeconds, $TermList, $QueryText, $ClassifierPath)
    . $ClassifierPath
    $client = New-IsolatedHttpClient -TimeoutSeconds $TimeoutSeconds
    $results = New-Object 'System.Collections.Generic.List[object]'
    try {
        for ($offset = 0; $offset -lt $Count; $offset++) {
            $index = $Start + $offset
            $termIndex = ($index * 7 + $SeedValue) % $TermList.Count
            $term = $TermList[$termIndex]
            $payload = @{ query = $QueryText; variables = @{ term = $term } } | ConvertTo-Json -Compress -Depth 4
            $results.Add((Invoke-GraphQLRequest -Client $client -Endpoint $Endpoint -Payload $payload))
        }
    }
    finally {
        $client.Dispose()
    }
    foreach ($item in $results) { $item }
}

$all = @()
$fatal = $null
$runStopwatch = [System.Diagnostics.Stopwatch]::StartNew()
$pool = $null
$instances = @()
$handles = @()
try {
    $pool = [System.Management.Automation.Runspaces.RunspaceFactory]::CreateRunspacePool(1, $poolSize)
    $pool.Open()
    foreach ($chunk in $chunks) {
        $ps = [System.Management.Automation.PowerShell]::Create()
        $ps.RunspacePool = $pool
        [void]$ps.AddScript($workerSource).AddArgument($graphqlEndpoint).AddArgument($Seed).AddArgument($chunk.Start).AddArgument($chunk.Count).AddArgument($TimeoutSec).AddArgument($Terms).AddArgument($QueryTemplate).AddArgument($helperPath)
        $instances += $ps
        $handles += $ps.BeginInvoke()
    }
    for ($i = 0; $i -lt $instances.Count; $i++) {
        $output = $instances[$i].EndInvoke($handles[$i])
        if ($output -and $output.Count -gt 0) { $all += $output }
        $instances[$i].Dispose()
    }
    $all = @($all)
}
catch {
    $fatal = $_
}
finally {
    foreach ($instance in $instances) { $instance.Dispose() }
    if ($pool) { $pool.Close() }
    $runStopwatch.Stop()
}

$wallSeconds = [math]::Round($runStopwatch.Elapsed.TotalSeconds, 3)

if ($fatal) {
    $failureBreakdown = @([pscustomobject]@{ kind = 'harness-error'; count = 1 })
    $summary = [pscustomobject]@{
        iterations      = $all.Count
        successful      = 0
        failed          = $all.Count
        incomplete      = $true
        graphqlErrors   = 0
        httpErrors      = 0
        timeouts        = 0
        transportErrors = 0
    }
    $concurrencyInfo = [pscustomobject]@{
        requested    = $Concurrency
        ceiling      = $Concurrency
        poolSize     = $poolSize
        workers      = $chunks.Count
        completed    = $all.Count
        expected     = $Iterations
        verification = "HARNESS ERROR: $([string]$fatal.Exception.Message)"
    }
    $report = New-Report `
        -Endpoint $graphqlEndpoint `
        -Origin $origin `
        -Iterations $Iterations `
        -Concurrency $Concurrency `
        -Seed $Seed `
        -TimeoutSec $TimeoutSec `
        -QueryHash $queryHash `
        -WorkloadHash $workloadHash `
        -NegativeControl $negativeControl `
        -Summary $summary `
        -Latency $null `
        -Throughput $null `
        -FailureBreakdown $failureBreakdown `
        -ConcurrencyInfo $concurrencyInfo `
        -ReproNote 'The measured run stopped with a harness error before the batch completed.'

    if ($ReportPath) {
        $report | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $ReportPath -Encoding UTF8
    }
    Write-Host "Load test INCOMPLETE: harness error: $($fatal.Exception.Message)" -ForegroundColor Red
    exit 4
}

$successful = @($all | Where-Object { $_.Success })
$failed = @($all | Where-Object { -not $_.Success })
$successfulLatencies = @($successful | ForEach-Object { [double]$_.ElapsedMs })
$failedLatencies = @($failed | ForEach-Object { [double]$_.ElapsedMs })

$failureBreakdown = @()
if ($failed.Count -gt 0) {
    $failureBreakdown = @($failed | Group-Object FailureKind | ForEach-Object {
        [pscustomobject]@{ kind = $_.Name; count = $_.Count }
    } | Sort-Object count -Descending)
}

$graphqlErrorCount = 0
foreach ($failure in @($failed | Where-Object { $_.FailureKind -eq 'graphql-error' })) {
    $graphqlErrorCount += [int]$failure.ErrorCount
}

$summary = [pscustomobject]@{
    iterations      = $all.Count
    successful      = $successful.Count
    failed          = $failed.Count
    incomplete      = ($all.Count -ne $Iterations)
    graphqlErrors   = $graphqlErrorCount
    httpErrors      = (@($failed | Where-Object { $_.FailureKind -like 'http-*' } | Measure-Object).Count)
    timeouts        = (@($failed | Where-Object { $_.FailureKind -eq 'timeout' } | Measure-Object).Count)
    transportErrors = (@($failed | Where-Object { $_.FailureKind -in @('transport', 'invalid-json') } | Measure-Object).Count)
}

function Get-Percentile {
    param([double[]]$Values, [double]$Percentile)
    if (-not $Values -or $Values.Count -eq 0) { return $null }
    $sorted = @($Values | Sort-Object)
    $rank = [int][Math]::Ceiling(($Percentile / 100.0) * $sorted.Count)
    if ($rank -lt 1) { $rank = 1 }
    if ($rank -gt $sorted.Count) { $rank = $sorted.Count }
    return [math]::Round($sorted[$rank - 1], 2)
}

function Get-LatencyStats {
    param([double[]]$Values)
    if (-not $Values -or $Values.Count -eq 0) {
        return [pscustomobject]@{ count = 0; min = $null; avg = $null; p50 = $null; p95 = $null; max = $null }
    }
    $avg = [math]::Round((($Values | Measure-Object -Average).Average), 2)
    return [pscustomobject]@{
        count = $Values.Count
        min   = [math]::Round(($Values | Measure-Object -Minimum).Minimum, 2)
        avg   = $avg
        p50   = (Get-Percentile -Values $Values -Percentile 50)
        p95   = (Get-Percentile -Values $Values -Percentile 95)
        max   = [math]::Round(($Values | Measure-Object -Maximum).Maximum, 2)
    }
}

$throughput = [pscustomobject]@{
    wallClockSeconds           = $wallSeconds
    completedRequests          = $all.Count
    expectedRequests           = $Iterations
    requestsPerSecond          = if ($wallSeconds -gt 0) { [math]::Round($all.Count / $wallSeconds, 2) } else { $null }
    successfulPerSecond        = if ($wallSeconds -gt 0) { [math]::Round($successful.Count / $wallSeconds, 2) } else { $null }
    slowestSuccessfulRequestMs = if ($successful.Count -gt 0) { [math]::Round(($successful | Measure-Object -Property ElapsedMs -Maximum).Maximum, 2) } else { $null }
    note                       = 'requestsPerSecond uses elapsed wall time across the whole measured batch; slowestSuccessfulRequestMs is diagnostic only and is not the throughput denominator.'
}

$concurrencyInfo = [pscustomobject]@{
    requested    = $Concurrency
    ceiling      = $Concurrency
    poolSize     = $poolSize
    workers      = $chunks.Count
    completed    = $all.Count
    expected     = $Iterations
    verification = if ($all.Count -eq $Iterations -and $poolSize -eq [Math]::Min($Concurrency, $Iterations)) {
        'completed count equals the request count and pool size equals min(requested, iterations); each worker processes its chunk sequentially, so at most poolSize requests are in flight.'
    }
    else {
        'INCOMPLETE: completed count does not equal the request count.'
    }
}

$report = New-Report `
    -Endpoint $graphqlEndpoint `
    -Origin $origin `
    -Iterations $Iterations `
    -Concurrency $Concurrency `
    -Seed $Seed `
    -TimeoutSec $TimeoutSec `
    -QueryHash $queryHash `
    -WorkloadHash $workloadHash `
    -NegativeControl $negativeControl `
    -Summary $summary `
    -Latency ([pscustomobject]@{
        successful = (Get-LatencyStats -Values $successfulLatencies)
        failed     = (Get-LatencyStats -Values $failedLatencies)
    }) `
    -Throughput $throughput `
    -FailureBreakdown $failureBreakdown `
    -ConcurrencyInfo $concurrencyInfo `
    -ReproNote 'Same seed, parameters and target reproduce the identical request sequence. Latency percentiles are wall-clock measurements and vary with host load; rerun to compare.'

if ($ReportPath) {
    $report | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $ReportPath -Encoding UTF8
}

$avgSuccessful = if ($successful.Count -gt 0) { [math]::Round((($successfulLatencies | Measure-Object -Average).Average), 2) } else { 0 }
$p50 = if ($successful.Count -gt 0) { Get-Percentile -Values $successfulLatencies -Percentile 50 } else { 0 }
$p95 = if ($successful.Count -gt 0) { Get-Percentile -Values $successfulLatencies -Percentile 95 } else { 0 }
$maxSuccessful = if ($successful.Count -gt 0) { [math]::Round(($successfulLatencies | Measure-Object -Maximum).Maximum, 2) } else { 0 }

Write-Host ("Load test completed: Success={0}, Failed={1}, GraphQLErrors={2}, AvgLatency={3}ms, P50={4}ms, P95={5}ms, Max={6}ms, WallSeconds={7}, Rps={8}" -f `
    $summary.successful, $summary.failed, $summary.graphqlErrors, $avgSuccessful, $p50, $p95, $maxSuccessful, $wallSeconds, $throughput.requestsPerSecond) -ForegroundColor Green

if ($failureBreakdown.Count -gt 0) {
    Write-Host 'Failure breakdown:' -ForegroundColor Yellow
    foreach ($entry in $failureBreakdown) {
        Write-Host ("  {0}: {1}" -f $entry.kind, $entry.count)
    }
}

if ($summary.incomplete) {
    Write-Host "Load test INCOMPLETE: completed $($summary.iterations) of $Iterations requests; refusing to report a passing result." -ForegroundColor Red
    exit 4
}
if ($failed.Count -gt 0) {
    Write-Host 'Load test FAILED: measured requests were rejected.' -ForegroundColor Red
    exit 1
}

Write-Host 'Load test PASSED: all measured reads returned valid GraphQL payloads and the negative control proved rejection.' -ForegroundColor Green
exit 0
