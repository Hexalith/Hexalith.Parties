[CmdletBinding()]
param([Parameter(Mandatory)][string]$ScratchDirectory)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '../../eng/ext-parties-1-live-plan.ps1')
$path = Join-Path $ScratchDirectory 'synthetic-installed-inputs.json'

function Assert-Equal($Actual, $Expected, [string]$Case) {
    if ($Actual -cne $Expected) { throw "Unexpected result: $Case" }
}
function Copy-Inputs($Inputs) {
    $copy = @{}
    foreach ($key in $Inputs.Keys) { $copy[$key] = $Inputs[$key] }
    return $copy
}
function Save-Inputs($Inputs) {
    $Inputs | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $path
}

$empty = Get-ExtPartiesLivePlan ''
Assert-Equal $empty.status 'InputsIncomplete' 'empty plan'
Assert-Equal ($empty.lanes.id -join ',') ((1..10 | ForEach-Object { 'P-{0:D2}' -f $_ }) -join ',') 'complete ordered matrix'
Assert-Equal $empty.invalidInputs.Count 0 'empty template is shape-valid'
$inputs = (Copy-Inputs $empty.inputTemplate)
foreach ($field in $empty.missingInputs) {
    $inputs[$field] = switch -Regex ($field) {
        'Commit$' { 'a' * 40; break }
        'Digest$' { 'sha256:' + ('b' * 64); break }
        '^targetIntegrationDate$' { '2027-01-02'; break }
        '^gatewayUrl$' { 'https://never-contacted.invalid/gateway'; break }
        default { "synthetic-$field" }
    }
}
Save-Inputs $inputs
$complete = Get-ExtPartiesLivePlan $path
Assert-Equal $complete.status 'PreparedNotQualified' 'complete inputs are preparation only'
foreach ($flag in @('authorized', 'executed', 'qualified')) { Assert-Equal $complete[$flag] $false $flag }
if (($complete | ConvertTo-Json -Depth 6) -match 'never-contacted|synthetic-') { throw 'Fixture values leaked into the plan.' }
$loopback = Copy-Inputs $inputs
$loopback.gatewayUrl = 'http://127.0.0.1:1'
Save-Inputs $loopback
Assert-Equal (Get-ExtPartiesLivePlan $path).status 'PreparedNotQualified' 'HTTP shape preserves existing owner transport policy'


foreach ($field in @('custodyRef', 'retainedHistoryAdmissionRef', 'retainedHistoryReaderRef', 'persistedObserverRef',
    'restartTargetRef', 'restoreCutRef', 'restoreAuthorizationRef', 'failureAuthorizationRef')) {
    $changed = (Copy-Inputs $inputs)
    $changed[$field] = $null
    Save-Inputs $changed
    $actual = Get-ExtPartiesLivePlan $path
    Assert-Equal $actual.status 'InputsIncomplete' $field
    Assert-Equal ($actual.missingInputs -join ',') $field "exact missing input $field"
}

foreach ($invalid in @(
    @{ field='tenantB'; value=$inputs.tenantA; issue='tenantA/tenantB' },
    @{ field='observerCredentialRef'; value=$inputs.readerCredentialRef; issue='provisionerCredentialRef/identityWriterCredentialRef/readerCredentialRef/tenantRoleCredentialRef/observerCredentialRef' },
    @{ field='restoreTargetRef'; value=$inputs.partiesHostRef; issue='partiesHostRef/eventStoreHostRef/restoreTargetRef' },
    @{ field='gatewayUrl'; value='https://never-contacted.invalid/?token=do-not-log'; issue='gatewayUrl' },
    @{ field='partiesCommit'; value='main'; issue='partiesCommit' },
    @{ field='eventStoreImageDigest'; value=('sha256:' + ('0' * 64)); issue='eventStoreImageDigest' },
    @{ field='targetIntegrationDate'; value='2027-02-29'; issue='targetIntegrationDate' },
    @{ field='policyId'; value='other-policy'; issue='policyId' },
    @{ field='retention'; value='366.00:00:00'; issue='retention' },
    @{ field='branch'; value='A'; issue='branch' },
    @{ field='authorized'; value=$true; issue='unrecognizedField' },
    @{ field='readerCredentialRef'; value=@('not', 'a', 'reference'); issue='readerCredentialRef' }
)) {
    $changed = (Copy-Inputs $inputs)
    $changed[$invalid.field] = $invalid.value
    Save-Inputs $changed
    $actual = Get-ExtPartiesLivePlan $path
    Assert-Equal $actual.status 'InputsIncomplete' $invalid.field
    Assert-Equal ($actual.invalidInputs -join ',') $invalid.issue "exact invalid input $($invalid.field)"
    Assert-Equal $actual.authorized $false 'no authorization override'
}

Set-Content -LiteralPath $path -Value '{malformed'
Assert-Equal ((Get-ExtPartiesLivePlan $path).invalidInputs -join ',') 'installedInputsFile' 'malformed JSON'
Write-Host 'Offline Live-plan controls passed: matrix completeness, missing and invalid inputs, isolation, and no authorization or evidence promotion.'
