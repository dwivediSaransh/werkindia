#Requires -Version 7.5
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidatePattern('^[0-9a-f]{40}$', Options = [System.Text.RegularExpressions.RegexOptions]::None)]
    [string]$SourceSha
)

$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($env:JOBLEU_APPROVAL_DOCUMENT) -or
    [string]::IsNullOrWhiteSpace($env:JOBLEU_APPROVAL_SIGNATURE) -or
    [string]::IsNullOrWhiteSpace($env:JOBLEU_APPROVAL_PUBLIC_KEY)) {
    throw 'Signed release approval evidence is missing.'
}

$verificationKey = [System.Security.Cryptography.RSA]::Create()
try {
    $documentBytes = [Convert]::FromBase64String($env:JOBLEU_APPROVAL_DOCUMENT)
    $signature = [Convert]::FromBase64String($env:JOBLEU_APPROVAL_SIGNATURE)
    $verificationKey.ImportFromPem($env:JOBLEU_APPROVAL_PUBLIC_KEY)
    if ($verificationKey.KeySize -lt 2048 -or
        !$verificationKey.VerifyData(
            $documentBytes,
            $signature,
            [System.Security.Cryptography.HashAlgorithmName]::SHA256,
            [System.Security.Cryptography.RSASignaturePadding]::Pss
        )) {
        throw 'The release approval signature is invalid.'
    }
} finally {
    $verificationKey.Dispose()
}

$approval = [Text.Encoding]::UTF8.GetString($documentBytes) |
    ConvertFrom-Json -AsHashtable -DateKind String
if ($approval.repository -cne 'dwivediSaransh/werkindia' -or
    $approval.sourceSha -cne $SourceSha -or
    $approval.target -cne 'jobleu.com' -or
    $approval.decision -cne 'GO') {
    throw 'Release approval must record GO for the exact source and target.'
}

foreach ($severity in @('openSev1', 'openSev2')) {
    if ($approval[$severity] -isnot [long] -or $approval[$severity] -ne 0) {
        throw 'Release approval must record zero open Sev1 and Sev2 defects.'
    }
}

$expiry = [DateTimeOffset]::MinValue
if (![DateTimeOffset]::TryParseExact(
        $approval.expiresAtUtc, 'yyyy-MM-ddTHH:mm:ssZ', [Globalization.CultureInfo]::InvariantCulture,
        [Globalization.DateTimeStyles]::AssumeUniversal, [ref]$expiry
    ) -or $expiry -le [DateTimeOffset]::UtcNow) {
    throw 'Release approval must have a valid future UTC expiry.'
}

$requiredRoles = @('Product', 'Technical', 'SecurityPrivacy', 'QA')
$signOffs = @($approval.signOffs)
if ($signOffs.Count -ne $requiredRoles.Count -or
    (Compare-Object -ReferenceObject $requiredRoles -DifferenceObject @($signOffs.role) -CaseSensitive) -or
    @($signOffs | Where-Object { $_.receiptId -isnot [string] -or [string]::IsNullOrWhiteSpace($_.receiptId) }).Count) {
    throw 'Release approval must reference a sign-off receipt for each required role.'
}

Write-Output "Verified signed approval for Jobleu source $SourceSha."
