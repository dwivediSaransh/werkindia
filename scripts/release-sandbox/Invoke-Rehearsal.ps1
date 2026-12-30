#Requires -Version 7.4
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$OutputDirectory,
    [Parameter(Mandatory)][object]$Provenance
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false
$output = (Resolve-Path -LiteralPath $OutputDirectory).Path
$payload = Join-Path $output 'sandbox-payload'
$archive = Join-Path $output 'release/jobleu.zip'
$baseline = Join-Path $output 'baseline.sql'
if (Test-Path -LiteralPath $payload) { throw 'Use a fresh sandbox payload directory.' }
if ((Get-FileHash -LiteralPath $baseline).Hash -ine $Provenance.RehearsalBaselineSha256) {
    throw 'The upgrade baseline does not match its build provenance.'
}
[IO.Compression.ZipFile]::ExtractToDirectory($archive, $payload)
if ((Get-FileHash -LiteralPath (Join-Path $payload 'migrate.sql')).Hash -ine $Provenance.MigrationSha256) {
    throw 'The extracted migration does not match its build provenance.'
}

$project = 'jobleu-rehearsal-' + [Guid]::NewGuid().ToString('N')
$compose = @('compose', '--progress', 'quiet', '--project-name', $project, '--file', (Join-Path $PSScriptRoot 'compose.yml'))
$recipientHashes = @('candidate@jobleu.example.invalid', 'employer@jobleu.example.invalid') | ForEach-Object {
    [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData([Text.Encoding]::UTF8.GetBytes($_)))
}
$sandboxVariables = @{
    JOBLEU_SANDBOX_PAYLOAD = $payload.Replace('\', '/')
    JOBLEU_SANDBOX_BASELINE = $baseline.Replace('\', '/')
    JOBLEU_SANDBOX_SQL_PASSWORD = 'Rehearsal!8a' + [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(24))
    JOBLEU_SANDBOX_JWT_KEY = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
    JOBLEU_SANDBOX_RECIPIENT_HASHES = $recipientHashes -join ','
}
$originalVariables = @{}

function Invoke-Sandbox([string[]]$Arguments) {
    & docker @compose @Arguments
    if ($LASTEXITCODE -ne 0) { throw "Docker rehearsal failed during $($Arguments[0])." }
}

function Invoke-SandboxSql([string]$Database, [string[]]$Arguments) {
    $invokeSql = 'SQLCMDPASSWORD="$MSSQL_SA_PASSWORD" exec /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -I "$@"'
    $lines = & docker @compose exec -T sql sh -c $invokeSql sandbox-sql -d $Database @Arguments
    if ($LASTEXITCODE -ne 0) { throw "SQL rehearsal failed for $Database." }
    $lines
}

function Read-MigrationHistory([string]$Database) {
    Invoke-SandboxSql $Database @('-Q', 'SET NOCOUNT ON; SELECT MigrationId FROM dbo.__EFMigrationsHistory ORDER BY MigrationId;', '-h', '-1', '-W') |
        Where-Object { $_ -match '^\d{14}_' }
}

function Assert-Marker([string]$Database) {
    $count = @(Invoke-SandboxSql $Database @('-Q', "SET NOCOUNT ON; SELECT COUNT(*) FROM dbo.JobleuRehearsalMarker WHERE Marker='preserve';", '-h', '-1', '-W'))
    if ($count.Count -ne 1 -or $count[0].Trim() -ne '1') { throw 'The synthetic upgrade marker was lost or duplicated.' }
}

foreach ($name in $sandboxVariables.Keys) {
    $originalVariables[$name] = [Environment]::GetEnvironmentVariable($name)
    [Environment]::SetEnvironmentVariable($name, $sandboxVariables[$name])
}
$passed = $false
try {
    Invoke-Sandbox @('up', '--detach', 'sql') | Out-Null
    $sqlReady = $false
    for ($attempt = 0; $attempt -lt 30 -and -not $sqlReady; $attempt++) {
        try {
            Invoke-SandboxSql 'master' @('-l', '2', '-Q', 'SELECT 1;') 2>$null | Out-Null
            $sqlReady = $true
        } catch {
            Start-Sleep -Seconds 2
        }
    }
    if (-not $sqlReady) { throw 'Disposable SQL Server did not become ready.' }

    Invoke-SandboxSql 'master' @('-Q', 'CREATE DATABASE [JobleuFresh];') | Out-Null
    Invoke-SandboxSql 'JobleuFresh' @('-i', '/migrate.sql') | Out-Null
    $fresh = @(Read-MigrationHistory 'JobleuFresh')
    Invoke-SandboxSql 'JobleuFresh' @('-i', '/migrate.sql') | Out-Null
    if ($fresh.Count -lt 2 -or ($fresh -join ',') -cne (@(Read-MigrationHistory 'JobleuFresh') -join ',')) {
        throw 'Applying the packaged migration twice changed or failed to establish the fresh migration history.'
    }

    Invoke-SandboxSql 'master' @('-Q', 'CREATE DATABASE [JobleuUpgrade];') | Out-Null
    Invoke-SandboxSql 'JobleuUpgrade' @('-i', '/baseline.sql') | Out-Null
    $previous = @(Read-MigrationHistory 'JobleuUpgrade')
    if ($previous.Count -ne ($fresh.Count - 1) -or $previous[-1] -cne $Provenance.RehearsalBaseline -or
        ($previous -join ',') -cne ($fresh[0..($fresh.Count - 2)] -join ',')) {
        throw 'The previous migration baseline differs from the full migration chain.'
    }
    Invoke-SandboxSql 'JobleuUpgrade' @('-Q', "CREATE TABLE dbo.JobleuRehearsalMarker (Marker varchar(32) NOT NULL PRIMARY KEY); INSERT dbo.JobleuRehearsalMarker VALUES ('preserve');") | Out-Null
    Invoke-SandboxSql 'master' @('-Q', @'
BACKUP DATABASE [JobleuUpgrade] TO DISK='/var/opt/mssql/jobleu-rehearsal.bak' WITH COPY_ONLY, CHECKSUM;
RESTORE VERIFYONLY FROM DISK='/var/opt/mssql/jobleu-rehearsal.bak' WITH CHECKSUM;
'@) | Out-Null
    Invoke-SandboxSql 'JobleuUpgrade' @('-i', '/migrate.sql') | Out-Null
    if ((@(Read-MigrationHistory 'JobleuUpgrade') -join ',') -cne ($fresh -join ',')) {
        throw 'Upgrade did not converge on the fresh database migration history.'
    }
    Assert-Marker 'JobleuUpgrade'
    Invoke-SandboxSql 'master' @('-Q', @'
RESTORE DATABASE [JobleuRestore] FROM DISK='/var/opt/mssql/jobleu-rehearsal.bak'
WITH CHECKSUM, MOVE 'JobleuUpgrade' TO '/var/opt/mssql/data/JobleuRestore.mdf',
MOVE 'JobleuUpgrade_log' TO '/var/opt/mssql/data/JobleuRestore_log.ldf';
'@) | Out-Null
    if ((@(Read-MigrationHistory 'JobleuRestore') -join ',') -cne ($previous -join ',')) {
        throw 'Restore did not recover the recorded migration baseline.'
    }
    Assert-Marker 'JobleuRestore'

    Invoke-Sandbox @('run', '--rm', '--no-deps', 'api', 'dotnet', 'IndiaWorks.Api.dll', '--IndiaWorks:SeedReferenceData=true') | Out-Null
    Invoke-Sandbox @('up', '--detach', 'api', 'web', 'worker', 'gateway') | Out-Null
    Invoke-Sandbox @('run', '--rm', '--no-deps', '-T', 'probe') | Write-Host
    $worker = @(Invoke-Sandbox @('logs', '--no-color', 'worker'))
    if (-not ($worker -match 'IndiaWorks worker heartbeat') -or -not (Invoke-Sandbox @('ps', '--status', 'running', '--services', 'worker'))) {
        throw 'The packaged worker did not stay running and emit its startup heartbeat.'
    }
    $passed = $true
    [ordered]@{
        Commit = $Provenance.Commit
        ArchiveSha256 = $Provenance.ArchiveSha256
        MigrationSha256 = $Provenance.MigrationSha256
        Target = 'DockerSandbox'
        AppliedMigrations = $fresh.Count
        SecondApplyUnchanged = $true
        UpgradeBaseline = $previous[-1]
        RestoredMigrations = $previous.Count
        BackupChecksumVerified = $true
        SyntheticMarkerPreserved = $true
        RuntimeSmokePassed = $true
        CandidateAndEmployerSessionVerified = $true
        EmployerDraftAndTenantIsolationVerified = $true
    }
} finally {
    try {
        & docker @compose down --volumes --remove-orphans | Out-Null
        if ($LASTEXITCODE -ne 0 -and $passed) { throw 'Could not tear down the isolated Docker rehearsal.' }
    } finally {
        foreach ($name in $originalVariables.Keys) {
            [Environment]::SetEnvironmentVariable($name, $originalVariables[$name])
        }
    }
}
