#Requires -Version 7.5
$ErrorActionPreference = 'Stop'
$validator = Join-Path $PSScriptRoot 'Test-JobleuReleaseApproval.ps1'
$sourceSha = '0000000000000000000000000000000000000001'
$otherSha = '0000000000000000000000000000000000000002'
$signer = [System.Security.Cryptography.RSA]::Create(2048)
$priorDocument = $env:JOBLEU_APPROVAL_DOCUMENT
$priorSignature = $env:JOBLEU_APPROVAL_SIGNATURE
$priorPublicKey = $env:JOBLEU_APPROVAL_PUBLIC_KEY
$approval = [ordered]@{
    repository = 'dwivediSaransh/werkindia'
    sourceSha = $sourceSha
    target = 'jobleu.com'
    decision = 'GO'
    openSev1 = 0
    openSev2 = 0
    expiresAtUtc = [DateTime]::UtcNow.AddHours(1).ToString('yyyy-MM-ddTHH:mm:ssZ')
    signOffs = @(
        foreach ($role in @('Product', 'Technical', 'SecurityPrivacy', 'QA')) {
            @{ role = $role; receiptId = "fixture-$role" }
        }
    )
}

function Set-SyntheticProof($document) {
    $bytes = [Text.Encoding]::UTF8.GetBytes(($document | ConvertTo-Json -Depth 5 -Compress))
    $env:JOBLEU_APPROVAL_DOCUMENT = [Convert]::ToBase64String($bytes)
    $env:JOBLEU_APPROVAL_SIGNATURE = [Convert]::ToBase64String($signer.SignData(
        $bytes,
        [System.Security.Cryptography.HashAlgorithmName]::SHA256,
        [System.Security.Cryptography.RSASignaturePadding]::Pss
    ))
}

function Assert-Rejected([string]$commit, [string]$expected) {
    try {
        & $validator -SourceSha $commit
    } catch {
        if ($_.Exception.Message -like "*$expected*") { return }
        throw
    }
    throw "Unqualified approval was accepted. Expected: $expected"
}

try {
    $env:JOBLEU_APPROVAL_PUBLIC_KEY = $signer.ExportSubjectPublicKeyInfoPem()
    $env:JOBLEU_APPROVAL_DOCUMENT = ''
    Assert-Rejected $sourceSha 'evidence is missing'

    Set-SyntheticProof $approval
    & $validator -SourceSha $sourceSha
    Assert-Rejected $otherSha 'exact source and target'

    $approval.decision = 'NO_GO'
    $changedBytes = [Text.Encoding]::UTF8.GetBytes(($approval | ConvertTo-Json -Depth 5 -Compress))
    $env:JOBLEU_APPROVAL_DOCUMENT = [Convert]::ToBase64String($changedBytes)
    Assert-Rejected $sourceSha 'signature is invalid'
    Set-SyntheticProof $approval
    Assert-Rejected $sourceSha 'exact source and target'

    $approval.decision = 'GO'
    $approval.openSev2 = 1
    Set-SyntheticProof $approval
    Assert-Rejected $sourceSha 'zero open Sev1 and Sev2'
    $approval.openSev2 = 0
    $approval.signOffs = $approval.signOffs | Where-Object { $_.role -ne 'QA' }
    Set-SyntheticProof $approval
    Assert-Rejected $sourceSha 'receipt for each required role'
} finally {
    $signer.Dispose()
    $env:JOBLEU_APPROVAL_DOCUMENT = $priorDocument
    $env:JOBLEU_APPROVAL_SIGNATURE = $priorSignature
    $env:JOBLEU_APPROVAL_PUBLIC_KEY = $priorPublicKey
}

Write-Output 'Signed approval positive and negative controls passed.'
