<#
.SYNOPSIS
    Bounded-concurrency synthetic GraphQL search load test for an isolated Jobleu target.

.DESCRIPTION
    Replaces the previous sequential loop with a runspace pool so that at most
    -Concurrency requests are in flight. Every response is classified:

      * HTTP non-2xx             -> http-<status>
      * HTTP 200 + GraphQL       -> graphql-error (the old harness counted these as success)
      * HTTP 200 without errors  -> success
      * transport/timeout/JSON   -> transport / timeout / invalid-json

    The negative control sends a deliberately invalid query before the measured
    run. If the target answers it with a valid GraphQL payload, the harness has
    not proven that it rejects failures and exits 3 instead of reporting success.

.PARAMETER BaseUrl
    Target origin. Loopback (localhost/127.0.0.1/::1) is allowed by default.
    Any other host requires -AllowRemoteTarget plus an explicit -AllowHost (or the
    JOBLEU_BENCH_ALLOWED_HOST environment variable), so a typo cannot point the
    harness at production.

.PARAMETER Concurrency
    Maximum number of requests in flight. Enforced by a runspace pool of this size.

.PARAMETER Iterations
    Number of measured synthetic reads.

.PARAMETER Seed
    Seeds the deterministic synthetic query sequence. Same seed, parameters and
    target produce the same workload; latency is a wall-clock measurement.

.PARAMETER ReportPath
    Optional path for the machine-readable JSON report.

.EXAMPLE
    ./load-tests/search-load-test.ps1 -BaseUrl http://localhost:5000 -Concurrency 10 -Iterations 50

.EXAMPLE
    ./load-tests/search-load-test.ps1 -BaseUrl http://127.0.0.1:5000 -Concurrency 20 -Iterations 200 -ReportPath out/report.json

.NOTES
    Story: IW8-280.
    Exit codes: 0 = every measured read succeeded and the negative control behaved;
    1 = measured failures; 2 = target/configuration refused; 3 = negative control
    did not detect a failure.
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
    [string]$ReportPath,
    [switch]$SkipNegativeControl
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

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
    try {
        $uri = New-Object System.Uri($Url)
    }
    catch {
        return $false
    }
    if ($uri.Scheme -ne 'http' -and $uri.Scheme -ne 'https') { return $false }
    if ($uri.UserInfo) { return $false }
    if ([string]::IsNullOrWhiteSpace($uri.Host)) { return $false }

    $hostName = $uri.Host.ToLowerInvariant()
    $loopback = @('localhost', '127.0.0.1', '::1') -contains $hostName
    if ($loopback) { return $true }

    if ($AllowRemote) {
        if ($AllowHostValue) { return ($hostName -eq $AllowHostValue.ToLowerInvariant()) }
        $envAllowed = $env:JOBLEU_BENCH_ALLOWED_HOST
        if ($envAllowed) { return ($hostName -eq $envAllowed.ToLowerInvariant()) }
    }
    return $false
}

function Invoke-GraphQL {
    param(
        [System.Net.Http.HttpClient]$Client,
        [string]$TargetUri,
        [string]$Body,
        [int]$TimeoutSeconds
    )
    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    $result = [pscustomobject]@{
        ElapsedMs   = 0
        HttpStatus  = 0
        Success     = $false
        FailureKind = 'transport'
        ErrorCount  = 0
        ErrorCodes  = @()
        BodyLength  = 0
    }
    try {
        $content = New-Object System.Net.Http.StringContent($Body, [System.Text.Encoding]::UTF8, 'application/json')
        $request = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::Post, $TargetUri)
        $request.Content = $content
        $response = $Client.SendAsync($request).GetAwaiter().GetResult()
        $result.HttpStatus = [int]$response.StatusCode
        $text = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
        $result.BodyLength = $text.Length

        if ([int]$response.StatusCode -ne 200) {
            $result.FailureKind = "http-$($result.HttpStatus)"
        }
        elseif ([string]::IsNullOrWhiteSpace($text)) {
            $result.FailureKind = 'invalid-json'
        }
        else {
            try {
                $parsed = $text | ConvertFrom-Json
            }
            catch {
                $result.FailureKind = 'invalid-json'
                $sw.Stop()
                $result.ElapsedMs = [math]::Round($sw.Elapsed.TotalMilliseconds, 2)
                return $result
            }

            $errorList = @()
            if ($parsed.PSObject.Properties.Name -contains 'errors') {
                $errorList = @($parsed.errors)
            }
            if ($errorList.Count -gt 0) {
                $result.FailureKind = 'graphql-error'
                $result.ErrorCount = $errorList.Count
                $codes = foreach ($error in $errorList) {
                    $code = $null
                    if ($error.PSObject.Properties.Name -contains 'extensions' -and $error.extensions) {
                        $code = $error.extensions.code
                    }
                    if (-not $code -and $error.PSObject.Properties.Name -contains 'path') { $code = 'GRAPHQL_ERROR' }
                    if (-not $code) { $code = 'GRAPHQL_ERROR' }
                    $code
                }
                $result.ErrorCodes = @($codes | Select-Object -Unique)
            }
            else {
                $result.Success = $true
                $result.FailureKind = 'success'
            }
        }
    }
    catch {
        $status = $null
        if ($_.Exception.PSObject.Properties.Name -contains 'Response' -and $_.Exception.Response) {
            $status = [int]$_.Exception.Response.StatusCode
        }
        if ($status) { $result.FailureKind = "http-$status" }
        elseif ($_.Exception.Message -match 'timeout|Operation canceled') { $result.FailureKind = 'timeout' }
        else { $result.FailureKind = 'transport' }
    }
    finally {
        $sw.Stop()
        $result.ElapsedMs = [math]::Round($sw.Elapsed.TotalMilliseconds, 2)
    }
    return $result
}

# ---------------------------------------------------------------- target guard
if (-not (Test-IsolatedTarget -Url $BaseUrl -AllowRemote ([bool]$AllowRemoteTarget) -AllowHostValue $AllowHost)) {
    $parsedHost = 'unknown'
    try { $parsedHost = (New-Object System.Uri($BaseUrl)).Host } catch { }
    Write-Host ''
    Write-Host 'REFUSED: target is not an isolated loopback endpoint.' -ForegroundColor Red
    Write-Host "  Target: $BaseUrl"
    Write-Host "  Host:   $parsedHost"
    Write-Host '  The load harness must not be pointed at production or another shared environment.'
    Write-Host '  To run against an explicitly approved non-loopback host, pass -AllowRemoteTarget -AllowHost <host>'
    Write-Host '  (or set JOBLEU_BENCH_ALLOWED_HOST).'
    Write-Host ''
    exit 2
}

$targetUri = New-Object System.Uri($BaseUrl)
$canonicalTarget = "$($targetUri.Scheme)://$($targetUri.Host)$($targetUri.AbsolutePath)".TrimEnd('/')

$workloadInput = "seed=$Seed;iterations=$Iterations;concurrency=$Concurrency;timeout=$TimeoutSec;query=$(ConvertTo-WorkloadHash $QueryTemplate);terms=$(ConvertTo-WorkloadHash ($Terms -join '|'))"
$workloadHash = ConvertTo-WorkloadHash $workloadInput
$queryHash = ConvertTo-WorkloadHash $QueryTemplate

$poolSize = [Math]::Min($Concurrency, $Iterations)
$chunks = @()
$baseChunk = [Math]::Floor($Iterations / $poolSize)
$remainder = $Iterations % $poolSize
$start = 0
for ($worker = 0; $worker -lt $poolSize; $worker++) {
    $size = $baseChunk
    if ($worker -lt $remainder) { $size++ }
    $chunks +=, [pscustomobject]@{ Start = $start; Count = $size }
    $start += $size
}

Write-Host 'IndiaWorks GraphQL search load test (bounded concurrency)' -ForegroundColor Cyan
Write-Host "  Target:     $canonicalTarget"
Write-Host "  Workload:   $Iterations iterations, concurrency <= $Concurrency, seed $Seed"
Write-Host "  Query hash: $queryHash"
Write-Host "  Run hash:   $workloadHash"
Write-Host ''

# ---------------------------------------------------------------- negative control
$negativeControl = [pscustomobject]@{
    Performed      = $true
    Passed         = $false
    HttpStatus     = 0
    FailureKind    = 'not-run'
    ErrorCount     = 0
    Detail         = 'not-run'
}

if (-not $SkipNegativeControl) {
    $ncClient = New-Object System.Net.Http.HttpClient
    $ncClient.Timeout = [TimeSpan]::FromSeconds($TimeoutSec)
    $ncBody = @{ query = $InvalidQuery; variables = @{ term = '__negative__' } } | ConvertTo-Json -Compress -Depth 4
    $ncResult = Invoke-GraphQL -Client $ncClient -TargetUri $targetUri.AbsoluteUri -Body $ncBody -TimeoutSeconds $TimeoutSec
    $ncClient.Dispose()

    $negativeControl.HttpStatus = $ncResult.HttpStatus
    $negativeControl.FailureKind = $ncResult.FailureKind
    $negativeControl.ErrorCount = $ncResult.ErrorCount
    $negativeControl.Detail = "kind=$($ncResult.FailureKind);status=$($ncResult.HttpStatus);errors=$($ncResult.ErrorCount)"

    if ($ncResult.Success) {
        $negativeControl.Passed = $false
        $negativeControl.Detail = 'invalid query returned a valid GraphQL payload; failure detection is not proven'
        Write-Host 'Negative control: FAIL - the target accepted a deliberately invalid query as valid.' -ForegroundColor Red
    }
    else {
        $negativeControl.Passed = $true
        Write-Host "Negative control: PASS - invalid query rejected as '$($ncResult.FailureKind)' (HTTP $($ncResult.HttpStatus), $($ncResult.ErrorCount) error(s))." -ForegroundColor Green
    }
    Write-Host ''
}

if (-not $SkipNegativeControl -and -not $negativeControl.Passed) {
    if ($ReportPath) {
        $report = [pscustomobject]@{
            story            = 'IW8-280'
            harness          = 'load-tests/search-load-test.ps1'
            generatedAtUtc    = [DateTime]::UtcNow.ToString('o')
            target            = [pscustomobject]@{ baseUrl = $canonicalTarget; isolated = $true }
            workload          = [pscustomobject]@{ iterations = $Iterations; concurrency = $Concurrency; seed = $Seed; timeoutSec = $TimeoutSec; querySha256 = $queryHash; workloadSha256 = $workloadHash }
            negativeControl  = $negativeControl
            summary           = [pscustomobject]@{ iterations = 0; successful = 0; failed = 0 }
            latencyMs         = [pscustomobject]@{ successful = $null; failed = $null }
            throughput        = $null
            failureBreakdown  = @()
            reproducibility   = 'No measured requests were sent; the harness refused to report a passing load result.'
        }
        $report | ConvertTo-Json -Depth 6 | Set-Content -Path $ReportPath -Encoding UTF8
    }
    exit 3
}

# ---------------------------------------------------------------- measured run
$workerSource = {
    param($TargetUri, $SeedValue, $Start, $Count, $TimeoutSeconds, $TermList, $QueryText)

    function Invoke-Request {
        param($HttpClient, [string]$Uri, [string]$Payload, [int]$Timeout)
        $stopwatch = [System.Diagnostics.Stopwatch]::StartNew()
        $result = [pscustomobject]@{
            ElapsedMs   = 0
            HttpStatus  = 0
            Success     = $false
            FailureKind = 'transport'
            ErrorCount  = 0
            ErrorCodes  = @()
        }
        try {
            $content = New-Object System.Net.Http.StringContent($Payload, [System.Text.Encoding]::UTF8, 'application/json')
            $request = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::Post, $Uri)
            $request.Content = $content
            $response = $HttpClient.SendAsync($request).GetAwaiter().GetResult()
            $result.HttpStatus = [int]$response.StatusCode
            $text = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
            if ([int]$response.StatusCode -ne 200) {
                $result.FailureKind = "http-$($result.HttpStatus)"
            }
            elseif ([string]::IsNullOrWhiteSpace($text)) {
                $result.FailureKind = 'invalid-json'
            }
            else {
                try {
                    $parsed = $text | ConvertFrom-Json
                }
                catch {
                    $result.FailureKind = 'invalid-json'
                    $stopwatch.Stop()
                    $result.ElapsedMs = [math]::Round($stopwatch.Elapsed.TotalMilliseconds, 2)
                    return $result
                }
                $errorList = @()
                if ($parsed.PSObject.Properties.Name -contains 'errors') { $errorList = @($parsed.errors) }
                if ($errorList.Count -gt 0) {
                    $result.FailureKind = 'graphql-error'
                    $result.ErrorCount = $errorList.Count
                    $codes = foreach ($error in $errorList) {
                        $code = $null
                        if ($error.PSObject.Properties.Name -contains 'extensions' -and $error.extensions) { $code = $error.extensions.code }
                        if (-not $code) { $code = 'GRAPHQL_ERROR' }
                        $code
                    }
                    $result.ErrorCodes = @($codes | Select-Object -Unique)
                }
                else {
                    $result.Success = $true
                    $result.FailureKind = 'success'
                }
            }
        }
        catch {
            $status = $null
            if ($_.Exception.PSObject.Properties.Name -contains 'Response' -and $_.Exception.Response) {
                $status = [int]$_.Exception.Response.StatusCode
            }
            if ($status) { $result.FailureKind = "http-$status" }
            elseif ($_.Exception.Message -match 'timeout|Operation canceled') { $result.FailureKind = 'timeout' }
            else { $result.FailureKind = 'transport' }
        }
        finally {
            $stopwatch.Stop()
            $result.ElapsedMs = [math]::Round($stopwatch.Elapsed.TotalMilliseconds, 2)
        }
        return $result
    }

    $client = New-Object System.Net.Http.HttpClient
    $client.Timeout = [TimeSpan]::FromSeconds($TimeoutSeconds)
    $results = New-Object 'System.Collections.Generic.List[object]'
    try {
        for ($offset = 0; $offset -lt $Count; $offset++) {
            $index = $Start + $offset
            $termIndex = ($index * 7 + $SeedValue) % $TermList.Count
            $term = $TermList[$termIndex]
            $payload = @{ query = $QueryText; variables = @{ term = $term } } | ConvertTo-Json -Compress -Depth 4
            $results.Add((Invoke-Request -HttpClient $client -Uri $TargetUri -Payload $payload -Timeout $TimeoutSeconds))
        }
    }
    finally {
        $client.Dispose()
    }
    $results
}

$pool = [System.Management.Automation.Runspaces.RunspaceFactory]::CreateRunspacePool(1, $poolSize)
$pool.Open()

$instances = @()
$handles = @()
try {
    foreach ($chunk in $chunks) {
        $ps = [System.Management.Automation.PowerShell]::Create()
        $ps.RunspacePool = $pool
        [void]$ps.AddScript($workerSource).AddArgument($targetUri.AbsoluteUri).AddArgument($Seed).AddArgument($chunk.Start).AddArgument($chunk.Count).AddArgument($TimeoutSec).AddArgument($Terms).AddArgument($QueryTemplate)
        $instances += $ps
        $handles += $ps.BeginInvoke()
    }
}
catch {
    $pool.Close()
    throw
}

$all = @()
try {
    for ($i = 0; $i -lt $instances.Count; $i++) {
        $output = $instances[$i].EndInvoke($handles[$i])
        if ($output -and $output.Count -gt 0) { $all += $output }
        $instances[$i].Dispose()
    }
}
finally {
    foreach ($instance in $instances) { $instance.Dispose() }
    $pool.Close()
}
$all = @($all)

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

$summary = [pscustomobject]@{
    iterations      = $all.Count
    successful      = $successful.Count
    failed          = $failed.Count
    graphqlErrors   = [int](@($failed | Where-Object { $_.FailureKind -eq 'graphql-error' } | Measure-Object -Property ErrorCount -Sum).Sum)
    httpErrors      = (@($failed | Where-Object { $_.FailureKind -like 'http-*' } | Measure-Object).Count)
    timeouts        = (@($failed | Where-Object { $_.FailureKind -eq 'timeout' } | Measure-Object).Count)
    transportErrors = (@($failed | Where-Object { $_.FailureKind -in @('transport', 'invalid-json') } | Measure-Object).Count)
}

$throughput = $null
if ($successful.Count -gt 0) {
    $slowest = ($successful | Measure-Object -Property ElapsedMs -Maximum).Maximum / 1000.0
    if ($slowest -gt 0) { $throughput = [math]::Round($successful.Count / $slowest, 2) }
}

$report = [pscustomobject]@{
    story           = 'IW8-280'
    harness         = 'load-tests/search-load-test.ps1'
    generatedAtUtc  = [DateTime]::UtcNow.ToString('o')
    target          = [pscustomobject]@{ baseUrl = $canonicalTarget; isolated = $true }
    workload        = [pscustomobject]@{
        iterations     = $Iterations
        concurrency    = $Concurrency
        seed           = $Seed
        timeoutSec     = $TimeoutSec
        querySha256    = $queryHash
        workloadSha256 = $workloadHash
    }
    negativeControl = $negativeControl
    summary         = $summary
    latencyMs       = [pscustomobject]@{
        successful = (Get-LatencyStats -Values $successfulLatencies)
        failed     = (Get-LatencyStats -Values $failedLatencies)
    }
    throughput      = [pscustomobject]@{
        successfulPerSecondBestEffort = $throughput
        note = 'Best-effort: successful requests divided by the slowest successful request; wall-clock pool time is the authoritative ceiling.'
    }
    failureBreakdown = $failureBreakdown
    reproducibility = [pscustomobject]@{
        seed = $Seed
        note = 'Same seed, parameters and target reproduce the identical request sequence. Latency percentiles are wall-clock measurements and vary with host load; rerun to compare.'
    }
}

if ($ReportPath) {
    $report | ConvertTo-Json -Depth 6 | Set-Content -Path $ReportPath -Encoding UTF8
}

$avgSuccessful = if ($successful.Count -gt 0) { [math]::Round((($successfulLatencies | Measure-Object -Average).Average), 2) } else { 0 }
$p50 = if ($successful.Count -gt 0) { Get-Percentile -Values $successfulLatencies -Percentile 50 } else { 0 }
$p95 = if ($successful.Count -gt 0) { Get-Percentile -Values $successfulLatencies -Percentile 95 } else { 0 }
$maxSuccessful = if ($successful.Count -gt 0) { ($successfulLatencies | Measure-Object -Maximum).Maximum } else { 0 }

Write-Host ("Load test completed: Success={0}, Failed={1}, GraphQLErrors={2}, AvgLatency={3}ms, P50={4}ms, P95={5}ms, Max={6}ms" -f `
    $summary.successful, $summary.failed, $summary.graphqlErrors, $avgSuccessful, $p50, $p95, $maxSuccessful) -ForegroundColor Green

if ($failureBreakdown.Count -gt 0) {
    Write-Host 'Failure breakdown:' -ForegroundColor Yellow
    foreach ($entry in $failureBreakdown) {
        Write-Host ("  {0}: {1}" -f $entry.kind, $entry.count)
    }
}

if ($failed.Count -gt 0) {
    Write-Host 'Load test FAILED: measured requests were rejected.' -ForegroundColor Red
    exit 1
}

Write-Host 'Load test PASSED: all measured reads returned valid GraphQL payloads.' -ForegroundColor Green
exit 0
