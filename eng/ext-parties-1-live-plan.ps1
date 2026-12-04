# Offline B15 planning only. Do not fetch references, resolve credentials, or
# accept a caller's declaration as installation, authorization or evidence.
function Get-ExtPartiesLivePlan([string]$InstalledInputsPath) {
    $required = [ordered]@{
        partiesCommit = 'commit'; eventStoreCommit = 'commit'; platformCommit = 'commit'; agentsCommit = 'commit'
        targetIntegrationDate = 'date'; gatewayUrl = 'httpBase'; tenantA = 'reference'; tenantB = 'reference'
        partiesHostRef = 'reference'; eventStoreHostRef = 'reference'; partiesImageDigest = 'digest'; eventStoreImageDigest = 'digest'
        installManifestDigest = 'digest'; policyProfileDigest = 'digest'; trustAndAclDigest = 'digest'; executionPlanDigest = 'digest'
        registryRef = 'reference'; actorIssuerRef = 'reference'; actorSubjectRef = 'reference'; roleIssuerRef = 'reference'; roleSubjectRef = 'reference'
        provisionerCredentialRef = 'reference'; identityWriterCredentialRef = 'reference'; readerCredentialRef = 'reference'; tenantRoleCredentialRef = 'reference'
        custodyRef = 'reference'; retainedHistoryAdmissionRef = 'reference'; retainedHistoryReaderRef = 'reference'; currentnessAndTimeRef = 'reference'
        persistedObserverRef = 'reference'; observerCredentialRef = 'reference'; identityFixturesRef = 'reference'
        restartTargetRef = 'reference'; restoreTargetRef = 'reference'; restoreCutRef = 'reference'; restoreAuthorizationRef = 'reference'
        failureInjectionTargetRef = 'reference'; failureAuthorizationRef = 'reference'; cleanupAndDisposalRef = 'reference'
    }
    $fixed = [ordered]@{
        recordId = 'EXT-PARTIES-1'; branch = 'B'; policyId = 'party-actor-retention-v1'; purpose = 'party-actor-history-v1'
        retention = '365.00:00:00'; expiryTrigger = 'binding-effective-at'
    }
    $template = [ordered]@{ schemaVersion = 1 }
    foreach ($key in $fixed.Keys) { $template[$key] = $fixed[$key] }
    foreach ($key in $required.Keys) { $template[$key] = $null }

    $inputs = $template
    $invalid = @()
    if ($InstalledInputsPath) {
        try {
            $candidate = Get-Item -LiteralPath $InstalledInputsPath
            if ($candidate.PSIsContainer -or $candidate.Length -gt 64KB) { throw 'Invalid input file.' }
            $parsed = Get-Content -LiteralPath $InstalledInputsPath -Raw | ConvertFrom-Json -AsHashtable -DateKind String
            if ($parsed -isnot [System.Collections.IDictionary]) { throw 'Expected an object.' }
            $inputs = $parsed
        }
        catch { $invalid += 'installedInputsFile' }
    }
    if ($inputs.schemaVersion -isnot [long] -and $inputs.schemaVersion -isnot [int] -or $inputs.schemaVersion -ne 1) { $invalid += 'schemaVersion' }
    if (@($inputs.Keys | Where-Object { $_ -cnotin $template.Keys }).Count) { $invalid += 'unrecognizedField' }
    foreach ($key in $fixed.Keys) {
        if ($inputs[$key] -isnot [string] -or $inputs[$key] -cne $fixed[$key]) { $invalid += $key }
    }
    $missing = @()
    foreach ($key in $required.Keys) {
        $value = $inputs[$key]
        if ($null -eq $value -or ($value -is [string] -and [string]::IsNullOrWhiteSpace($value))) { $missing += $key; continue }
        if ($value -isnot [string] -or $value -cne $value.Trim() -or $value.Length -gt 2048) { $invalid += $key; continue }
        $valid = switch ($required[$key]) {
            commit { $value -cmatch '\A[0-9a-f]{40}\z' -and $value -cne ('0' * 40) }
            digest { $value -cmatch '\Asha256:[0-9a-f]{64}\z' -and $value -cne ('sha256:' + ('0' * 64)) }
            date { $date = [DateOnly]::MinValue; [DateOnly]::TryParseExact($value, 'yyyy-MM-dd', [Globalization.CultureInfo]::InvariantCulture, [Globalization.DateTimeStyles]::None, [ref]$date) }
            httpBase {
                $url = $null
                [Uri]::TryCreate($value, [UriKind]::Absolute, [ref]$url) -and $url.Scheme -in @('http', 'https') -and
                    -not ($url.UserInfo -or $url.Query -or $url.Fragment)
            }
            reference { $value -cnotmatch '[\s\p{C}]' -and $value -notin @('TBD', 'Pending', 'Unknown') }
        }
        if (-not $valid) { $invalid += $key }
    }
    # Reject exact aliases. Separate references alone do not prove separate
    # runtime authority, isolation or an independent observer.
    foreach ($group in @(
        @('tenantA', 'tenantB'), @('partiesHostRef', 'eventStoreHostRef', 'restoreTargetRef'),
        @('provisionerCredentialRef', 'identityWriterCredentialRef', 'readerCredentialRef', 'tenantRoleCredentialRef', 'observerCredentialRef')
    )) {
        $provided = @($group | Where-Object { $_ -notin $missing -and $_ -notin $invalid } | ForEach-Object { $inputs[$_] })
        if ($provided.Count -ne @($provided | Sort-Object -Unique).Count) { $invalid += ($group -join '/') }
    }

    $lanes = @(
        @{ id='P-01'; control='First/concurrent/lost-ack retry and restart'; persisted='One Organization creation and immutable provisioning marker, Party ID and original revision.' }
        @{ id='P-02'; control='Divergent intent, occupied ID and ordinary/composite creation'; persisted='No second marker, overwrite or replacement.' }
        @{ id='P-03'; control='Rejection-only replay then valid authorized creation'; persisted='Rejection is not creation; one original authorized creation.' }
        @{ id='P-04'; control='Wrong service, tenant role, foreign tenant and concurrent scoped calls'; persisted='Independent before/after foreign authoritative state and public output observations.' }
        @{ id='P-05'; control='Unrelated Organization, substituted ID and attempted type change'; persisted='Only the immutable tenant/Party link remains valid; no type conversion.' }
        @{ id='P-06'; control='Missing, ineligible or stale source and qualified outage'; persisted='No eligible result, false freshness or reactivation.' }
        @{ id='P-07'; control='Exact current Human actor versus absence, conflict and mismatch'; persisted='Authoritative actor, binding version, interval and position; no PII in public outputs.' }
        @{ id='P-08'; control='Rebind at T, replay, restart, isolated restore and exclusive E'; persisted='Original half-open intervals, positions and same-actor continuity; independent non-revival and unrelated-live controls.' }
        @{ id='P-09'; control='Gap, overlap, revision conflict, stale authority and foreign history'; persisted='Safe typed results without alternate history or foreign mutation/disclosure.' }
        @{ id='P-10'; control='Same-actor aliases, revocation and unavailable authority through Agents'; persisted='No forbidden approver effect or terminal empty roster/abandonment.' }
    )
    return [ordered]@{
        recordId = 'EXT-PARTIES-1'; mode = 'OfflineLivePlan'; status = if ($missing.Count -or $invalid.Count) { 'InputsIncomplete' } else { 'PreparedNotQualified' }
        authorized = $false; executed = $false; qualified = $false
        missingInputs = $missing; invalidInputs = $invalid; lanes = $lanes
        inputTemplate = $template
    }
}
