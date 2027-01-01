#Requires -Version 5.1
<#
.SYNOPSIS
    Shared GraphQL response classifier and isolated HTTP client for the IW8-280 harness.

.DESCRIPTION
    One implementation used by both the negative control and the measured workers, so a
    redirect, transport failure, timeout or HTTP 200 GraphQL errors array cannot be
    classified differently depending on which path sent the request.

    The client disables automatic redirects. A 3xx therefore surfaces as http-<status>
    instead of being silently followed to another origin.
#>

function New-IsolatedHttpClient {
    param([int]$TimeoutSeconds = 10)

    $handler = [System.Net.Http.HttpClientHandler]::new()
    $handler.AllowAutoRedirect = $false
    $client = [System.Net.Http.HttpClient]::new($handler)
    $client.Timeout = [TimeSpan]::FromSeconds($TimeoutSeconds)
    return $client
}

function Convert-GraphQLResult {
    param(
        [int]$HttpStatus,
        [string]$Body
    )

    $result = [pscustomobject]@{
        HttpStatus  = $HttpStatus
        Success     = $false
        FailureKind = 'transport'
        ErrorCount  = 0
        ErrorCodes  = @()
        HasData     = $false
    }

    if ($HttpStatus -ne 200) {
        $result.FailureKind = "http-$HttpStatus"
        return $result
    }

    if ([string]::IsNullOrWhiteSpace($Body)) {
        $result.FailureKind = 'invalid-json'
        return $result
    }

    try {
        $parsed = $Body | ConvertFrom-Json
    }
    catch {
        $result.FailureKind = 'invalid-json'
        return $result
    }

    $errors = @()
    if (($parsed.PSObject.Properties.Name -contains 'errors') -and ($null -ne $parsed.errors)) {
        $errors = @($parsed.errors)
    }

    if ($errors.Count -gt 0) {
        $result.FailureKind = 'graphql-error'
        $result.ErrorCount = $errors.Count
        $codes = foreach ($error in $errors) {
            $code = $null
            if (($error.PSObject.Properties.Name -contains 'extensions') -and $error.extensions) {
                $code = $error.extensions.code
            }
            if (-not $code) { $code = 'GRAPHQL_ERROR' }
            $code
        }
        $result.ErrorCodes = @($codes | Select-Object -Unique)
        $result.HasData = (($parsed.PSObject.Properties.Name -contains 'data') -and ($null -ne $parsed.data))
        return $result
    }

    if (-not ($parsed.PSObject.Properties.Name -contains 'data')) {
        $result.FailureKind = 'invalid-json'
        return $result
    }

    $result.Success = $true
    $result.FailureKind = 'success'
    return $result
}

function Invoke-GraphQLRequest {
    param(
        [System.Net.Http.HttpClient]$Client,
        [string]$Endpoint,
        [string]$Payload
    )

    $stopwatch = [System.Diagnostics.Stopwatch]::StartNew()
    $result = [pscustomobject]@{
        ElapsedMs   = 0
        HttpStatus  = 0
        Success     = $false
        FailureKind = 'transport'
        ErrorCount  = 0
        ErrorCodes  = @()
        HasData     = $false
    }

    try {
        $content = [System.Net.Http.StringContent]::new($Payload, [System.Text.Encoding]::UTF8, 'application/json')
        $request = [System.Net.Http.HttpRequestMessage]::new([System.Net.Http.HttpMethod]::Post, $Endpoint)
        $request.Content = $content
        $response = $Client.SendAsync($request).GetAwaiter().GetResult()
        $result.HttpStatus = [int]$response.StatusCode
        $text = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()

        $classified = Convert-GraphQLResult -HttpStatus $result.HttpStatus -Body $text
        $result.Success = $classified.Success
        $result.FailureKind = $classified.FailureKind
        $result.ErrorCount = $classified.ErrorCount
        $result.ErrorCodes = $classified.ErrorCodes
        $result.HasData = $classified.HasData
    }
    catch {
        $status = $null
        if (($_.Exception.PSObject.Properties.Name -contains 'Response') -and $_.Exception.Response) {
            $status = [int]$_.Exception.Response.StatusCode
        }
        if ($status) {
            $result.FailureKind = "http-$status"
        }
        elseif ($_.Exception.Message -match 'timeout|Operation canceled') {
            $result.FailureKind = 'timeout'
        }
        else {
            $result.FailureKind = 'transport'
        }
    }
    finally {
        $stopwatch.Stop()
        $result.ElapsedMs = [math]::Round($stopwatch.Elapsed.TotalMilliseconds, 2)
    }

    return $result
}