#Requires -Version 7.4
[CmdletBinding()]
param(
    [string]$ApiOutput = (Join-Path $PSScriptRoot '../src/backend/IndiaWorks.Api/bin/Release/net11.0'),
    [string]$WorkerOutput = (Join-Path $PSScriptRoot '../src/backend/IndiaWorks.Workers/bin/Release/net11.0')
)

$ErrorActionPreference = 'Stop'
$rehearsal = Join-Path $PSScriptRoot 'Invoke-JobleuMigrationRehearsal.ps1'
$apiConfig = Get-Content -LiteralPath (Join-Path $ApiOutput 'IndiaWorks.Api.runtimeconfig.json') -Raw
$workerConfig = Get-Content -LiteralPath (Join-Path $WorkerOutput 'IndiaWorks.Workers.runtimeconfig.json') -Raw
# The rehearsal must work without prepared SQL files or installed application services.
$scratch = New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) "jobleu-runtime-review-$([Guid]::NewGuid().ToString('N'))")
$release = New-Item -ItemType Directory -Path (Join-Path $scratch.FullName 'release')
$archivePath = Join-Path $release.FullName 'jobleu.zip'
$receiptPath = Join-Path $release.FullName 'provenance.json'

function Write-FixtureArchive([string]$ApiConfig) {
    if (Test-Path -LiteralPath $archivePath) { Remove-Item -LiteralPath $archivePath }
    $zip = [IO.Compression.ZipFile]::Open($archivePath, [IO.Compression.ZipArchiveMode]::Create)
    try {
        $components = @{
            'api/IndiaWorks.Api.runtimeconfig.json' = $ApiConfig
            'worker/IndiaWorks.Workers.runtimeconfig.json' = $workerConfig
        }
        foreach ($name in $components.Keys) {
            $writer = [IO.StreamWriter]::new($zip.CreateEntry($name).Open())
            try { $writer.Write($components[$name]) } finally { $writer.Dispose() }
        }
    } finally { $zip.Dispose() }
    @{
        Commit = '0000000000000000000000000000000000000001'
        ArchiveSha256 = (Get-FileHash -LiteralPath $archivePath).Hash
    } | ConvertTo-Json | Set-Content -LiteralPath $receiptPath
}

function Assert-Rejected([string]$Message, [switch]$BeforeSql) {
    $arguments = @{ OutputDirectory = $scratch.FullName }
    if (-not $BeforeSql) { $arguments.WindowsRuntimeOnly = $true }
    try {
        & $rehearsal @arguments | Out-Null
    } catch {
        if ($_.Exception.Message -like "*$Message*") { return }
        throw
    }
    throw "Expected Windows runtime rehearsal to reject: $Message"
}

try {
    Write-FixtureArchive $apiConfig
    $proof = & $rehearsal -OutputDirectory $scratch.FullName -WindowsRuntimeOnly | ConvertFrom-Json
    if ($proof.Target -ne 'WindowsRuntimePreflight' -or $proof.Frameworks.Count -ne 3 -or
        $proof.ArchiveSha256 -ne (Get-FileHash -LiteralPath $archivePath).Hash) {
        throw 'Expected the Windows host to verify both applications and bind the result to the archive.'
    }
    $receipt = Get-Content -LiteralPath $receiptPath -Raw | ConvertFrom-Json -AsHashtable
    $receipt.ArchiveSha256 = '0' * 64
    $receipt | ConvertTo-Json | Set-Content -LiteralPath $receiptPath
    Assert-Rejected 'archive does not match its provenance'

    $incompatible = $apiConfig | ConvertFrom-Json -AsHashtable
    ($incompatible.runtimeOptions.frameworks | Where-Object name -eq 'Microsoft.AspNetCore.App').version = '99.0.0'
    Write-FixtureArchive ($incompatible | ConvertTo-Json -Depth 6)
    Assert-Rejected 'lacks a compatible Microsoft.AspNetCore.App 99.0.0'
    Assert-Rejected 'lacks a compatible Microsoft.AspNetCore.App 99.0.0' -BeforeSql

    $incompatible.runtimeOptions.frameworks = @($incompatible.runtimeOptions.frameworks | Where-Object name -ne 'Microsoft.AspNetCore.App')
    Write-FixtureArchive ($incompatible | ConvertTo-Json -Depth 6)
    Assert-Rejected 'Expected one Microsoft.AspNetCore.App framework requirement'
    Write-Output 'Passed Windows runtime tests for the built components, provenance, incompatible and missing runtimes, and SQL ordering.'
} finally {
    Remove-Item -LiteralPath @($archivePath, $receiptPath) -ErrorAction SilentlyContinue
    [IO.Directory]::Delete($release.FullName)
    [IO.Directory]::Delete($scratch.FullName)
}
