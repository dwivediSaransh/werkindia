#Requires -Version 7.4
[CmdletBinding(DefaultParameterSetName = 'WindowsLocalDB')]
param(
    [Parameter(Mandatory)]
    [string]$OutputDirectory,
    [switch]$DiagnosticOnly,
    [Parameter(Mandatory, ParameterSetName = 'Docker')][switch]$DockerSandbox,
    [Parameter(Mandatory, ParameterSetName = 'WindowsRuntime')][switch]$WindowsRuntimeOnly,
    [Parameter(ParameterSetName = 'WindowsRuntime')]
    [Parameter(ParameterSetName = 'WindowsLocalDB')]
    [string]$DotNetExecutable = 'dotnet'
)

$ErrorActionPreference = 'Stop'
$release = Join-Path $OutputDirectory 'release'
$receipt = Get-Content -LiteralPath (Join-Path $release 'provenance.json') -Raw | ConvertFrom-Json
$zipPath = Join-Path $release 'jobleu.zip'
if ((Get-FileHash -LiteralPath $zipPath).Hash -ine $receipt.ArchiveSha256) {
    throw 'The packaged archive does not match its provenance.'
}
if (-not $DockerSandbox) {
    $runtimeProof = @(& (Join-Path $PSScriptRoot 'Test-JobleuWindowsRuntime.ps1') -Archive $zipPath -DotNetExecutable $DotNetExecutable)
    if ($WindowsRuntimeOnly) {
        [ordered]@{
            Commit = $receipt.Commit
            ArchiveSha256 = $receipt.ArchiveSha256
            Target = 'WindowsRuntimePreflight'
            Frameworks = $runtimeProof
        } | ConvertTo-Json -Depth 4
        return
    }
}
$sql = Join-Path $OutputDirectory 'stage/migrate.sql'
if ((Get-FileHash -LiteralPath $sql).Hash -ine $receipt.MigrationSha256) {
    throw 'The migration script does not match its provenance.'
}
if ($DockerSandbox) {
    $proof = & (Join-Path $PSScriptRoot 'release-sandbox/Invoke-Rehearsal.ps1') -OutputDirectory $OutputDirectory -Provenance $receipt
    if ($DiagnosticOnly) {
        $proof | ConvertTo-Json -Compress
    } else {
        $proof | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $release 'migration-rehearsal.json') -Encoding utf8
    }
    return
}
$zip = [IO.Compression.ZipFile]::OpenRead($zipPath)
try {
    $entry = $zip.GetEntry('migrate.sql')
    if ($null -eq $entry) { throw 'The bundle has no migration script.' }
    $bytes = $entry.Open()
    try {
        $packagedHash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes))
        if ($packagedHash -ine $receipt.MigrationSha256) { throw 'The rehearsed script differs from the packaged script.' }
    } finally { $bytes.Dispose() }
} finally { $zip.Dispose() }

$database = 'JobleuRelease_' + [Guid]::NewGuid().ToString('N')
$instance = '(localdb)\MSSQLLocalDB'
sqllocaldb start MSSQLLocalDB
if ($LASTEXITCODE -ne 0) { throw 'Cannot start the isolated SQL Server LocalDB instance.' }

function Invoke-LocalSql([string]$catalog, [string[]]$arguments) {
    $lines = & sqlcmd -S $instance -d $catalog -E -C -b -I @arguments
    if ($LASTEXITCODE -ne 0) { throw 'The isolated Jobleu migration rehearsal failed.' }
    $lines
}

$historyQuery = 'SET NOCOUNT ON; SELECT MigrationId FROM dbo.__EFMigrationsHistory ORDER BY MigrationId;'
Invoke-LocalSql 'master' @('-Q', "CREATE DATABASE [$database]") | Out-Null
try {
    Invoke-LocalSql $database @('-i', $sql) | Out-Null
    $first = @(Invoke-LocalSql $database @('-Q', $historyQuery, '-h', '-1', '-W') |
        Where-Object { $_ -match '^\d{14}_' })
    Invoke-LocalSql $database @('-i', $sql) | Out-Null
    $second = @(Invoke-LocalSql $database @('-Q', $historyQuery, '-h', '-1', '-W') |
        Where-Object { $_ -match '^\d{14}_' })
    if ($first.Count -eq 0 -or (Compare-Object -ReferenceObject $first -DifferenceObject $second)) {
        throw 'Applying the migration twice changed or failed to establish the migration history.'
    }
    $proof = [ordered]@{
        Commit = $receipt.Commit
        ArchiveSha256 = $receipt.ArchiveSha256
        MigrationSha256 = $receipt.MigrationSha256
        Target = 'DisposableWindowsLocalDB'
        WindowsRuntime = $runtimeProof
        AppliedMigrations = $first.Count
        SecondApplyUnchanged = $true
    }
} finally {
    Invoke-LocalSql 'master' @('-Q', "ALTER DATABASE [$database] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$database];") |
        Out-Null
}
if ($DiagnosticOnly) {
    $proof | ConvertTo-Json -Depth 4 -Compress
} else {
    $proof | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $release 'migration-rehearsal.json') -Encoding utf8
}
