#Requires -Version 5.1
<#
.SYNOPSIS
    Shared jobSearch response classifier and isolated HTTP client for the IW8-280 harness.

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
    $handler.UseProxy = $false
    $client = [System.Net.Http.HttpClient]::new($handler)
    $client.Timeout = [TimeSpan]::FromSeconds($TimeoutSeconds)
    return $client
}

function Get-GraphQLFieldValue {
    param($Object, [string]$Name)

    if ($Object -is [pscustomobject]) {
        $field = $Object.PSObject.Properties[$Name]
        if ($null -ne $field -and $field.Name -ceq $Name) {
            return ,$field.Value
        }
    }
}

function Test-GraphQLString {
    param($Value)

    # ConvertFrom-Json can parse ISO 8601 JSON strings into dates on PowerShell.
    return $Value -is [string] -or $Value -is [datetime] -or $Value -is [datetimeoffset]
}

function Test-JobSearchData {
    param($Data)

    $search = Get-GraphQLFieldValue $Data 'jobSearch'
    $items = Get-GraphQLFieldValue $search 'items'
    $total = Get-GraphQLFieldValue $search 'totalCount'
    $page = Get-GraphQLFieldValue $search 'pageInfo'
    $hasNext = Get-GraphQLFieldValue $page 'hasNextPage'
    if ($items -isnot [array] -or ($total -isnot [int] -and $total -isnot [long]) -or
        $total -lt $items.Count -or $total -gt [int]::MaxValue -or $hasNext -isnot [bool]) {
        return $false
    }

    # endCursor is nullable, but it must be present because the query selects it.
    $cursor = $page.PSObject.Properties['endCursor']
    if ($null -eq $cursor -or $cursor.Name -cne 'endCursor' -or
        ($null -ne $cursor.Value -and -not (Test-GraphQLString $cursor.Value)) -or
        ($hasNext -and [string]::IsNullOrWhiteSpace($cursor.Value))) {
        return $false
    }

    foreach ($item in $items) {
        $id = Get-GraphQLFieldValue $item 'id'
        $jobId = [guid]::Empty
        if ($id -isnot [string] -or -not [guid]::TryParse($id, [ref]$jobId) -or
            -not (Test-GraphQLString (Get-GraphQLFieldValue $item 'title')) -or
            -not (Test-GraphQLString (Get-GraphQLFieldValue $item 'organisationName'))) {
            return $false
        }
    }
    return $true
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
        HasData     = $false
    }

    if ($HttpStatus -ne 200) {
        $result.FailureKind = "http-$HttpStatus"
        return $result
    }

    if ([string]::IsNullOrWhiteSpace($Body) -or -not $Body.TrimStart().StartsWith('{')) {
        $result.FailureKind = 'invalid-json'
        return $result
    }

    try {
        $parsed = $Body | ConvertFrom-Json -ErrorAction Stop
    }
    catch {
        $result.FailureKind = 'invalid-json'
        return $result
    }

    $data = Get-GraphQLFieldValue $parsed 'data'
    $result.HasData = $null -ne $data
    $errorField = $parsed.PSObject.Properties['errors']
    if ($null -ne $errorField) {
        $result.FailureKind = 'invalid-errors'
        if ($errorField.Name -cne 'errors' -or $errorField.Value -isnot [array] -or $errorField.Value.Count -eq 0) {
            return $result
        }
        foreach ($entry in $errorField.Value) {
            $message = Get-GraphQLFieldValue $entry 'message'
            if (-not (Test-GraphQLString $message) -or [string]::IsNullOrWhiteSpace($message)) {
                return $result
            }
        }

        $result.FailureKind = 'graphql-error'
        $result.ErrorCount = $errorField.Value.Count
        return $result
    }

    if ($data -isnot [pscustomobject]) {
        $result.FailureKind = 'missing-data'
        return $result
    }
    if (-not (Test-JobSearchData $data)) {
        $result.FailureKind = 'invalid-search-data'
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
        HasData     = $false
    }

    $request = $null
    $response = $null
    try {
        $request = [System.Net.Http.HttpRequestMessage]::new([System.Net.Http.HttpMethod]::Post, $Endpoint)
        $request.Content = [System.Net.Http.StringContent]::new($Payload, [System.Text.Encoding]::UTF8, 'application/json')
        $response = $Client.SendAsync($request).GetAwaiter().GetResult()
        $result.HttpStatus = [int]$response.StatusCode
        $text = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()

        $classified = Convert-GraphQLResult -HttpStatus $result.HttpStatus -Body $text
        $result.Success = $classified.Success
        $result.FailureKind = $classified.FailureKind
        $result.ErrorCount = $classified.ErrorCount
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
        if ($response) { $response.Dispose() }
        if ($request) { $request.Dispose() }
    }

    return $result
}
