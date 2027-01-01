#Requires -Version 7.4
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Archive,
    [Parameter(Mandatory)][string]$DotNetExecutable
)

$ErrorActionPreference = 'Stop'
if (-not $IsWindows) { throw 'Windows runtime preflight must run on the Windows target.' }
foreach ($name in @('DOTNET_ROLL_FORWARD', 'DOTNET_ROLL_FORWARD_ON_NO_CANDIDATE_FX', 'DOTNET_ROLL_FORWARD_TO_PRERELEASE')) {
    if ([Environment]::GetEnvironmentVariable($name)) { throw "Windows runtime preflight does not support $name overrides." }
}

$dotnet = (Get-Command -Name $DotNetExecutable -CommandType Application -ErrorAction Stop).Source
Add-Type -AssemblyName System.Reflection.Metadata
$stream = [IO.File]::OpenRead($dotnet)
try {
    $pe = [System.Reflection.PortableExecutable.PEReader]::new($stream)
    try {
        if ($pe.PEHeaders.CoffHeader.Machine -ne 'Amd64') { throw 'The .NET service launcher must be Windows x64.' }
    } finally { $pe.Dispose() }
} finally { $stream.Dispose() }

$runtimeList = & $dotnet --list-runtimes
if ($LASTEXITCODE -ne 0) { throw 'Could not enumerate runtimes in the selected .NET service launcher.' }
$installed = @{}
foreach ($line in $runtimeList) {
    if ($line -match '^(\S+) (\d+\.\d+\.\d+) \[.+\]$') {
        $name = $Matches[1]
        $installed[$name] += @([version]$Matches[2])
    }
}

$requiredFrameworks = [ordered]@{
    'api/IndiaWorks.Api.runtimeconfig.json' = @('Microsoft.NETCore.App', 'Microsoft.AspNetCore.App')
    'worker/IndiaWorks.Workers.runtimeconfig.json' = @('Microsoft.NETCore.App')
}
$zip = [IO.Compression.ZipFile]::OpenRead($Archive)
try {
    foreach ($path in $requiredFrameworks.Keys) {
        $entries = @($zip.Entries | Where-Object FullName -ieq $path)
        if ($entries.Count -ne 1 -or $entries[0].FullName -cne $path) {
            throw "Expected one runtime configuration at $path in the release archive."
        }
        $reader = [IO.StreamReader]::new($entries[0].Open())
        try { $options = ($reader.ReadToEnd() | ConvertFrom-Json -AsHashtable -ErrorAction Stop).runtimeOptions }
        finally { $reader.Dispose() }

        if ($null -eq $options -or $options.Contains('includedFrameworks') -or $options.Contains('rollForwardOnNoCandidateFx') -or
            ($options.Contains('rollForward') -and $options.rollForward -notin @('Minor', 'LatestPatch', 'Disable')) -or
            ($options.Contains('applyPatches') -and $options.applyPatches -isnot [bool]) -or
            ($options.Contains('framework') -eq $options.Contains('frameworks'))) {
            throw "Unsupported framework-dependent runtime configuration at $path."
        }
        $frameworks = if ($options.Contains('framework')) { @($options.framework) } else { @($options.frameworks) }
        $names = @($frameworks | ForEach-Object { $_.name })
        foreach ($name in $requiredFrameworks[$path]) {
            if (@($names | Where-Object { $_ -ceq $name }).Count -ne 1) {
                throw "Expected one $name framework requirement at $path."
            }
        }
        foreach ($framework in $frameworks) {
            if ($framework.name -cnotmatch '^[A-Za-z][A-Za-z0-9.]*$' -or $framework.version -notmatch '^\d+\.\d+\.\d+$' -or
                $framework.Contains('rollForward') -or $framework.Contains('applyPatches') -or $framework.Contains('rollForwardOnNoCandidateFx')) {
                throw "Unsupported framework requirement at $path."
            }
            $required = [version]$framework.version
            $exact = $options.rollForward -eq 'Disable' -or $options.applyPatches -eq $false
            $matched = $installed[$framework.name] | Where-Object {
                $_.Major -eq $required.Major -and $_.Minor -eq $required.Minor -and
                    ($_ -eq $required -or (-not $exact -and $_ -gt $required))
            } | Sort-Object -Descending | Select-Object -First 1
            if ($null -eq $matched) {
                throw "Windows x64 .NET launcher lacks a compatible $($framework.name) $required runtime for $path."
            }
            [ordered]@{ Component = $path; Framework = $framework.name; Required = "$required"; Installed = "$matched" }
        }
    }
} finally { $zip.Dispose() }
