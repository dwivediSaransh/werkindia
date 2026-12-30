#Requires -Version 7.4
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidatePattern('^[a-f0-9]{40}$')]
    [string]$SourceSha,

    [Parameter(Mandatory)]
    [string]$OutputDirectory
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true

$root = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
$output = [IO.Path]::GetFullPath($OutputDirectory)
$workspacePrefix = $root.TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
if ($output -eq $root -or $output.StartsWith($workspacePrefix, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'The release output must be outside the source checkout.'
}
if (Test-Path -LiteralPath $output) {
    throw 'The output directory already exists. Use a new directory for each build.'
}

Push-Location -LiteralPath $root
try {
    if ((git rev-parse HEAD) -ne $SourceSha -or (git status --porcelain --untracked-files=all)) {
        throw 'Packaging requires a clean checkout of the supplied source commit.'
    }

    $stage = Join-Path $output 'stage'
    $release = Join-Path $output 'release'
    $sourceArchive = Join-Path $output 'source.tar'
    $api = 'src/backend/IndiaWorks.Api/IndiaWorks.Api.csproj'
    $infrastructure = 'src/backend/IndiaWorks.Infrastructure/IndiaWorks.Infrastructure.csproj'
    $worker = 'src/backend/IndiaWorks.Workers/IndiaWorks.Workers.csproj'
    $web = 'src/web'
    New-Item -ItemType Directory -Path $stage | Out-Null
    git archive --format=tar "--output=$sourceArchive" $SourceSha

    dotnet restore IndiaWorks.slnx
    dotnet publish $api --configuration Release --no-restore --no-self-contained --output (Join-Path $stage 'api')
    dotnet publish $worker --configuration Release --no-restore --no-self-contained --output (Join-Path $stage 'worker')
    foreach ($component in @('api', 'worker')) {
        $developmentSettings = Join-Path $stage "$component/appsettings.Development.json"
        if (Test-Path -LiteralPath $developmentSettings) {
            Remove-Item -LiteralPath $developmentSettings
        }
    }

    $efVersion = ([xml](Get-Content -LiteralPath 'Directory.Packages.props' -Raw)).Project.ItemGroup.PackageVersion |
        Where-Object Include -eq 'Microsoft.EntityFrameworkCore.Design' |
        Select-Object -ExpandProperty Version
    $tools = Join-Path $output 'tools'
    dotnet tool install dotnet-ef --version $efVersion --tool-path $tools
    $migrationFile = Join-Path $stage 'migrate.sql'
    $originalConnection = $env:ConnectionStrings__IndiaWorksDb
    try {
        # Script generation needs design-time configuration. It never connects to this endpoint.
        $env:ConnectionStrings__IndiaWorksDb = 'Server=127.0.0.1,1;Database=IndiaWorksDesignTime;Integrated Security=True'
        $migrationArguments = @(
            'migrations', 'script', '--idempotent', '--no-build', '--configuration', 'Release',
            '--project', $infrastructure, '--startup-project', $api, '--output', $migrationFile
        )
        $ef = Join-Path $tools $(if ($IsWindows) { 'dotnet-ef.exe' } else { 'dotnet-ef' })
        & $ef migrations has-pending-model-changes --no-build --configuration Release --project $infrastructure --startup-project $api
        & $ef @migrationArguments
        $previous = @(Get-ChildItem -LiteralPath 'src/backend/IndiaWorks.Infrastructure' -Recurse -File -Filter '*.Designer.cs' |
            Where-Object Name -match '^\d{14}_' | ForEach-Object { $_.Name -replace '\.Designer\.cs$' } |
            Sort-Object)
        if ($previous.Count -lt 2) { throw 'Cannot resolve the preceding EF migration for upgrade rehearsal.' }
        $baseline = $previous[-2]
        & $ef migrations script 0 $baseline --idempotent --no-build --configuration Release --project $infrastructure --startup-project $api --output (Join-Path $output 'baseline.sql')
    }
    finally {
        $env:ConnectionStrings__IndiaWorksDb = $originalConnection
    }

    npm --prefix $web ci --no-audit --no-fund
    npm --prefix $web run build
    if ((git rev-parse HEAD) -ne $SourceSha -or (git status --porcelain --untracked-files=all)) {
        throw 'The source checkout changed during packaging.'
    }
    Copy-Item -LiteralPath "$web/dist/indiaworks-web" -Destination (Join-Path $stage 'web') -Recurse
    foreach ($file in @('api/IndiaWorks.Api.dll', 'worker/IndiaWorks.Workers.dll', 'web/server/server.mjs', 'migrate.sql')) {
        if ((Get-Item -LiteralPath (Join-Path $stage $file)).Length -le 0) {
            throw "The release component $file is empty."
        }
    }
    if (-not (Test-Path -LiteralPath (Join-Path $stage 'web/browser') -PathType Container)) {
        throw 'The Angular build is missing its browser files.'
    }

    New-Item -ItemType Directory -Path $release | Out-Null
    $archive = Join-Path $release 'jobleu.zip'
    [IO.Compression.ZipFile]::CreateFromDirectory($stage, $archive, [IO.Compression.CompressionLevel]::Optimal, $false)
    [ordered]@{
        SchemaVersion = 1
        Repository = 'dwivediSaransh/werkindia'
        Commit = $SourceSha
        SourceRef = $env:GITHUB_REF
        ProducerRunId = $env:GITHUB_RUN_ID
        ProducerAttempt = $env:GITHUB_RUN_ATTEMPT
        DotNetSdk = (dotnet --version)
        NodeVersion = (node --version)
        EfToolsVersion = $efVersion
        SourceArchiveSha256 = (Get-FileHash -Algorithm SHA256 -LiteralPath $sourceArchive).Hash
        NodeLockSha256 = (Get-FileHash -Algorithm SHA256 -LiteralPath "$web/package-lock.json").Hash
        MigrationSha256 = (Get-FileHash -Algorithm SHA256 -LiteralPath $migrationFile).Hash
        RehearsalBaseline = $baseline
        RehearsalBaselineSha256 = (Get-FileHash -Algorithm SHA256 -LiteralPath (Join-Path $output 'baseline.sql')).Hash
        ArchiveSha256 = (Get-FileHash -Algorithm SHA256 -LiteralPath $archive).Hash
        ProductionQualified = $false
    } | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $release 'provenance.json') -Encoding utf8
}
finally {
    Pop-Location
}
