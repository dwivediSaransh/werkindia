#Requires -Version 5.1
<#
.SYNOPSIS
    Self-test for load-tests/search-load-test.ps1 using local loopback fixtures.

.DESCRIPTION
    Starts loopback fixtures and runs the real harness against each:

      healthy    returns valid GraphQL data, and a GraphQL error for the invalid
                 negative-control query.
      redirect   returns 302 on /graphql (to the healthy fixture) and valid data
                 on /, so it proves both the /graphql route and that automatic
                 redirects are disabled.
      failing    returns HTTP 200 with a GraphQL errors array for every request.
      null data  rejects the negative control and returns HTTP 200 with null data
                 for measured requests.

    Assertions:
      1. healthy exits 0, completes exactly Iterations requests, passes the negative
         control, reports wall-clock throughput and only ever calls /graphql.
      2. redirect exits 3 at the negative control, calls /graphql and never /.
      3. failing exits 1 with every measured request counted as graphql-error.
      4. null data fails the measured run with exit 1.
      5. non-loopback targets and URLs with userinfo are refused with exit 2 before
         any request and without writing a report.

    The fixture is a self-contained TCP server compiled with Add-Type, so the test
    needs only PowerShell. It is wired into the Windows backend job in
    .github/workflows/jobleu-verification.yml.

.NOTES
    Story: IW8-280. Exits 0 when every assertion passes, 1 otherwise.
#>
[CmdletBinding()]
param(
    [string]$HarnessPath,
    [int]$Iterations = 12,
    [int]$Concurrency = 4
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if (-not $HarnessPath) { $HarnessPath = Join-Path $PSScriptRoot 'search-load-test.ps1' }
if (-not (Test-Path -LiteralPath $HarnessPath)) { throw "Harness not found: $HarnessPath" }

Add-Type -TypeDefinition @'
using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

public sealed class FixtureServer : IDisposable
{
    private readonly TcpListener _listener;
    private readonly CancellationTokenSource _cts = new CancellationTokenSource();
    private readonly int _mode;
    private readonly int _healthyPort;
    private Task _loop;
    private int _graphqlRequests;
    private int _rootRequests;
    private int _redirected;

    public FixtureServer(int mode, int healthyPort)
    {
        _mode = mode;
        _healthyPort = healthyPort;
        _listener = new TcpListener(IPAddress.Loopback, 0);
        _listener.Start();
        Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
    }

    public int Port { get; private set; }
    public int GraphqlRequests { get { return Interlocked.CompareExchange(ref _graphqlRequests, 0, 0); } }
    public int RootRequests { get { return Interlocked.CompareExchange(ref _rootRequests, 0, 0); } }
    public int Redirected { get { return Interlocked.CompareExchange(ref _redirected, 0, 0); } }

    public void Start()
    {
        _loop = Task.Run(() => Loop(_cts.Token));
    }

    public void Stop()
    {
        try { _cts.Cancel(); } catch { }
        try { _listener.Stop(); } catch { }
        try { if (_loop != null) _loop.Wait(2000); } catch { }
    }

    public void Dispose()
    {
        Stop();
        try { _listener.Stop(); } catch { }
    }

    private void Loop(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            TcpClient client = null;
            try
            {
                client = _listener.AcceptTcpClient();
                Handle(client);
            }
            catch (SocketException) { }
            catch (ObjectDisposedException) { }
            catch (IOException) { }
            finally
            {
                if (client != null) client.Close();
            }
        }
    }

    private void Handle(TcpClient client)
    {
        NetworkStream stream = client.GetStream();
        string request = ReadRequest(stream);
        if (request == null) return;

        int headerEnd = request.IndexOf("\r\n\r\n", StringComparison.Ordinal);
        string head = headerEnd >= 0 ? request.Substring(0, headerEnd) : request;
        string[] lines = head.Split(new[] { "\r\n" }, StringSplitOptions.None);
        string requestLine = lines.Length > 0 ? lines[0] : "";
        string[] parts = requestLine.Split(' ');
        string path = parts.Length > 1 ? parts[1] : "/";
        string body = headerEnd >= 0 ? request.Substring(headerEnd + 4) : "";

        if (path.Equals("/graphql", StringComparison.Ordinal))
        {
            Interlocked.Increment(ref _graphqlRequests);
        }
        else
        {
            Interlocked.Increment(ref _rootRequests);
        }

        if (_mode == 1 && path.Equals("/graphql", StringComparison.Ordinal))
        {
            Interlocked.Increment(ref _redirected);
            WriteResponse(stream, 302, "Found", "", "http://127.0.0.1:" + _healthyPort + "/graphql");
            return;
        }

        if (_mode == 2)
        {
            WriteResponse(stream, 200, "OK",
                "{\"errors\":[{\"message\":\"synthetic failure\",\"extensions\":{\"code\":\"INTERNAL\"}}]}", "");
            return;
        }

        if (body.IndexOf("first: -1", StringComparison.Ordinal) >= 0 ||
            body.IndexOf("__negative__", StringComparison.Ordinal) >= 0)
        {
            WriteResponse(stream, 200, "OK",
                "{\"errors\":[{\"message\":\"synthetic negative control\",\"extensions\":{\"code\":\"BAD_USER_INPUT\"}}]}", "");
            return;
        }

        if (_mode == 3)
        {
            WriteResponse(stream, 200, "OK", "{\"data\":null}", "");
            return;
        }

        WriteResponse(stream, 200, "OK",
            "{\"data\":{\"jobSearch\":{\"items\":[],\"totalCount\":0,\"pageInfo\":{\"hasNextPage\":false,\"endCursor\":null}}}}", "");
    }

    private static void WriteResponse(NetworkStream stream, int status, string reason, string body, string location)
    {
        byte[] bodyBytes = Encoding.UTF8.GetBytes(body);
        StringBuilder sb = new StringBuilder();
        sb.Append("HTTP/1.1 ").Append(status).Append(' ').Append(reason).Append("\r\n");
        sb.Append("Content-Type: application/json\r\n");
        if (!string.IsNullOrEmpty(location)) sb.Append("Location: ").Append(location).Append("\r\n");
        sb.Append("Content-Length: ").Append(bodyBytes.Length).Append("\r\n");
        sb.Append("Connection: close\r\n\r\n");
        byte[] head = Encoding.ASCII.GetBytes(sb.ToString());
        stream.Write(head, 0, head.Length);
        if (bodyBytes.Length > 0) stream.Write(bodyBytes, 0, bodyBytes.Length);
        stream.Flush();
    }

    private static string ReadRequest(NetworkStream stream)
    {
        byte[] data = new byte[16384];
        int total = 0;
        int headerEnd = -1;
        while (headerEnd < 0)
        {
            if (total >= data.Length) throw new IOException("request too large");
            int n = stream.Read(data, total, data.Length - total);
            if (n <= 0) return null;
            total += n;
            string soFar = Encoding.ASCII.GetString(data, 0, total);
            headerEnd = soFar.IndexOf("\r\n\r\n", StringComparison.Ordinal);
        }

        int contentLength = 0;
        string headers = Encoding.ASCII.GetString(data, 0, headerEnd + 4);
        foreach (string line in headers.Split(new[] { "\r\n" }, StringSplitOptions.None))
        {
            if (line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))
            {
                int parsed;
                if (int.TryParse(line.Substring("Content-Length:".Length).Trim(), out parsed)) contentLength = parsed;
            }
        }

        int bodyLength = total - (headerEnd + 4);
        while (bodyLength < contentLength)
        {
            if (total >= data.Length) Array.Resize(ref data, data.Length * 2);
            int n = stream.Read(data, total, data.Length - total);
            if (n <= 0) break;
            total += n;
            bodyLength = total - (headerEnd + 4);
        }

        return Encoding.UTF8.GetString(data, 0, total);
    }
}
'@

$script:failures = New-Object 'System.Collections.Generic.List[string]'

function Assert-Equal {
    param($Expected, $Actual, $Name)
    if ($Expected -ne $Actual) { $script:failures.Add("$Name`: expected $Expected, got $Actual") }
}

function Assert-True {
    param($Condition, $Name)
    if (-not $Condition) { $script:failures.Add($Name) }
}

function Start-Fixture {
    param([int]$Mode, [int]$HealthyPort)
    $server = New-Object FixtureServer($Mode, $HealthyPort)
    $server.Start()
    return $server
}

function Invoke-Harness {
    param(
        [string]$BaseUrl,
        [string]$ReportPath,
        [ref]$CapturedOutput
    )
    if (Test-Path -LiteralPath $ReportPath) { Remove-Item -LiteralPath $ReportPath -Force }
    $arguments = @(
        '-NoProfile', '-File', $HarnessPath,
        '-BaseUrl', $BaseUrl,
        '-Concurrency', "$Concurrency",
        '-Iterations', "$Iterations",
        '-ReportPath', $ReportPath
    )
    $output = & $script:pwshExe @arguments
    $exitCode = [int]$LASTEXITCODE
    $output | Out-Host
    if ($PSBoundParameters.ContainsKey('CapturedOutput')) {
        $CapturedOutput.Value = @($output)
    }
    return $exitCode
}

function Read-Report {
    param([string]$Path)
    if (-not (Test-Path -LiteralPath $Path)) { return $null }
    return Get-Content -LiteralPath $Path -Raw | ConvertFrom-Json
}

$script:pwshExe = (Get-Command pwsh -ErrorAction SilentlyContinue).Source
if (-not $script:pwshExe) { $script:pwshExe = (Get-Command powershell -ErrorAction SilentlyContinue).Source }
if (-not $script:pwshExe) { throw 'No PowerShell host found to run the harness.' }

$temp = Join-Path $env:TEMP ("iw8-280-selftest-" + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $temp -Force | Out-Null

$healthy = $null
$redirect = $null
$failing = $null
$nullData = $null

try {
    $healthy = Start-Fixture -Mode 0 -HealthyPort 0
    $redirect = Start-Fixture -Mode 1 -HealthyPort $healthy.Port
    $failing = Start-Fixture -Mode 2 -HealthyPort 0
    $nullData = Start-Fixture -Mode 3 -HealthyPort 0

    # 1. Healthy target: pass, exact request count, /graphql only, wall-clock throughput.
    $positiveReport = Join-Path $temp 'positive.json'
    $code = Invoke-Harness -BaseUrl "http://127.0.0.1:$($healthy.Port)" -ReportPath $positiveReport
    $positive = Read-Report -Path $positiveReport
    Assert-Equal 0 $code 'healthy exit code'
    if ($positive) {
        Assert-Equal $Iterations $positive.summary.successful 'healthy successful count'
        Assert-Equal 0 $positive.summary.failed 'healthy failed count'
        Assert-Equal $Iterations $positive.summary.iterations 'healthy completed count'
        Assert-True ($positive.negativeControl.Passed -eq $true) 'healthy negative control passed'
        Assert-Equal $Iterations $positive.throughput.completedRequests 'healthy completed requests'
        Assert-Equal $Iterations $positive.workload.iterations 'healthy workload iterations'
        Assert-True ([double]$positive.throughput.wallClockSeconds -gt 0) 'healthy wall clock'
        Assert-True ([double]$positive.throughput.requestsPerSecond -gt 0) 'healthy throughput'
        Assert-True ($positive.target.graphqlEndpoint -eq "http://127.0.0.1:$($healthy.Port)/graphql") 'healthy graphql endpoint'
        Assert-Equal ($Iterations + 1) $healthy.GraphqlRequests 'healthy request count (negative control + measured)'
        Assert-Equal 0 $healthy.RootRequests 'healthy never called /'
        Assert-Equal 0 $redirect.GraphqlRequests 'redirect untouched by healthy run'
    }
    else {
        $script:failures.Add('healthy: no report written')
    }

    # 2. Redirect target: the negative control must reject the 302 and the harness must
    #    stay on /graphql rather than following the redirect or calling /.
    $redirectReport = Join-Path $temp 'redirect.json'
    $code = Invoke-Harness -BaseUrl "http://127.0.0.1:$($redirect.Port)" -ReportPath $redirectReport
    $redirectJson = Read-Report -Path $redirectReport
    Assert-Equal 3 $code 'redirect exit code (negative control rejected 302)'
    if ($redirectJson) {
        Assert-True ($redirectJson.negativeControl.FailureKind -eq 'http-302') 'redirect negative control kind'
        Assert-Equal 0 $redirectJson.summary.successful 'redirect no successful measured reads'
    }
    else {
        $script:failures.Add('redirect: no report written')
    }
    Assert-True ($redirect.GraphqlRequests -ge 1) 'redirect called /graphql'
    Assert-Equal 0 $redirect.RootRequests 'redirect never called /'
    Assert-Equal $redirect.GraphqlRequests $redirect.Redirected 'redirect every /graphql returned 302'

    # 3. GraphQL errors on HTTP 200 must fail the measured run, not count as success.
    $failingReport = Join-Path $temp 'failing.json'
    $code = Invoke-Harness -BaseUrl "http://127.0.0.1:$($failing.Port)" -ReportPath $failingReport
    $failingJson = Read-Report -Path $failingReport
    Assert-Equal 1 $code 'failing exit code'
    if ($failingJson) {
        Assert-Equal 0 $failingJson.summary.successful 'failing successful count'
        Assert-Equal $Iterations $failingJson.summary.failed 'failing failed count'
        $graphqlFailures = @($failingJson.failureBreakdown | Where-Object { $_.kind -eq 'graphql-error' })
        Assert-Equal 1 $graphqlFailures.Count 'failing graphql-error breakdown present'
        if ($graphqlFailures.Count -eq 1) {
            Assert-Equal $Iterations $graphqlFailures[0].count 'failing graphql-error count'
        }
        Assert-True ($failingJson.negativeControl.Passed -eq $true) 'failing negative control passed'
    }
    else {
        $script:failures.Add('failing: no report written')
    }
    Assert-Equal ($Iterations + 1) $failing.GraphqlRequests 'failing request count (negative control + measured)'

    $nullReport = Join-Path $temp 'null-data.json'
    $code = Invoke-Harness -BaseUrl "http://127.0.0.1:$($nullData.Port)" -ReportPath $nullReport
    $nullJson = Read-Report -Path $nullReport
    Assert-Equal 1 $code 'null data exit code'
    if ($nullJson) {
        Assert-Equal 0 $nullJson.summary.successful 'null data no successful measured reads'
        Assert-Equal $Iterations $nullJson.summary.failed 'null data failed count'
    }
    else {
        $script:failures.Add('null data: no report written')
    }

    # 5. Isolated target protection: non-loopback and userinfo URLs are refused before
    #    any request and produce no report.
    $refusedReport = Join-Path $temp 'refused.json'
    $code = Invoke-Harness -BaseUrl 'http://192.0.2.1:5000' -ReportPath $refusedReport
    Assert-Equal 2 $code 'non-loopback target refused'
    Assert-True (-not (Test-Path -LiteralPath $refusedReport)) 'non-loopback refusal wrote no report'

    $userInfoReport = Join-Path $temp 'userinfo.json'
    $sentinel = [guid]::NewGuid().ToString('N')
    $credentialUrl = "http://user$sentinel:pass$sentinel@127.0.0.1:$($healthy.Port)/graphql?token=$sentinel"
    $refusalOutput = $null
    $code = Invoke-Harness -BaseUrl $credentialUrl -ReportPath $userInfoReport -CapturedOutput ([ref]$refusalOutput)
    Assert-Equal 2 $code 'credential-URL target refused'
    Assert-True (-not (Test-Path -LiteralPath $userInfoReport)) 'credential-URL refusal wrote no report'
    $refusalText = ($refusalOutput -join "`n")
    Assert-True ($refusalText.Length -gt 0) 'credential-URL refusal produced captured output'
    Assert-True ($refusalText -notmatch [regex]::Escape("user$sentinel")) 'credential-URL refusal omitted userinfo sentinel'
    Assert-True ($refusalText -notmatch [regex]::Escape("pass$sentinel")) 'credential-URL refusal omitted password sentinel'
    Assert-True ($refusalText -notmatch [regex]::Escape("token=$sentinel")) 'credential-URL refusal omitted query sentinel'
}
finally {
    if ($healthy) { $healthy.Dispose() }
    if ($redirect) { $redirect.Dispose() }
    if ($failing) { $failing.Dispose() }
    if ($nullData) { $nullData.Dispose() }
    foreach ($name in @('positive.json', 'redirect.json', 'failing.json', 'null-data.json', 'refused.json', 'userinfo.json')) {
        $reportPath = Join-Path $temp $name
        if (Test-Path -LiteralPath $reportPath -PathType Leaf) { Remove-Item -LiteralPath $reportPath }
    }
    [IO.Directory]::Delete($temp)
}

if ($script:failures.Count -gt 0) {
    Write-Host 'SELF-TEST FAIL' -ForegroundColor Red
    foreach ($failure in $script:failures) { Write-Host "  - $failure" }
    exit 1
}

Write-Host ("SELF-TEST PASS: healthy={0} requests, redirect=302 rejected, GraphQL errors and null data rejected, isolated=refused" -f $Iterations) -ForegroundColor Green
exit 0
