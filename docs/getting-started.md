# Getting Started with Hexalith.Parties

This guide starts the eight-server reference environment with the pinned Platform
module tool for readiness checks and source debugging. The command/query, typed
.NET client, UI and MCP walkthroughs then use the retained legacy AppHost and its
authentication setup; those hosts are outside the reference environment.

**Time estimate:** Under 30 minutes from clone to first command/query round-trip.

> **GDPR notice:** The service logs the current MVP GDPR limitation at startup and emits `X-Hexalith-Parties-Mvp-Compliance-Warning` while `Parties:Compliance:GdprFeaturesActive` is not enabled. The MVP is not approved for regulated EU personal data until v1.1 GDPR features are active; do not store regulated personal data in local examples.

---

## Prerequisites

| Tool | Version | Download |
|------|---------|----------|
| .NET SDK | 11.0.101 (pinned in `global.json`) | [dot.net](https://dot.net) |
| .NET / ASP.NET Core | **11.0.0** for the current tools and hosts; retained qualification profiles require their selected runtimes | [dot.net](https://dot.net) |
| Docker Desktop | Latest | [docker.com](https://www.docker.com/) |
| Git | Any recent version | [git-scm.com](https://git-scm.com) |
| `jq` | Latest, optional for Bash examples | [jqlang.org](https://jqlang.org) |

Install Aspire CLI **17.0.2** to match the module tool's catalog. The local tool
manifest pins module tool **6.28.0**. Run `dotnet tool restore` to restore it.
The catalog requires Dapr CLI 1.19.1 and runtime 1.19.3. Verify downloaded archives
against the [pinned toolchain checksums](https://github.com/Hexalith/Hexalith.Builds/blob/50bc1e26ce3771775bb7be1ad49bb38692de382a/Props/dapr-toolchain-sha256.json).
Set `HEXALITH_DAPR_HOME` to an absolute, isolated Dapr home with the CLI at
`tools/dapr` and runtime binaries at `.dapr/bin/{daprd,placement,scheduler}`.

Verify your setup:

```bash
dotnet --version
docker --version
```

Docker Desktop must be running before you start the Aspire host.

---

## Step 1: Deploy Locally

```bash
git clone https://github.com/Hexalith/Hexalith.Parties.git
cd Hexalith.Parties
git submodule update --init references/Hexalith.Platform references/Hexalith.Builds references/Hexalith.Commons references/Hexalith.EventStore references/Hexalith.FrontComposer references/Hexalith.PolymorphicSerializations references/Hexalith.Tenants references/Hexalith.Memories references/Hexalith.McpCli
dotnet tool restore
dotnet tool run hexalith-module -- debug --manifest module/hexalith.module-manifest.v2.json
```

The local tool manifest pins module tool **6.28.0**. The command waits for eight servers: `parties`, `eventstore`, `tenants`,
`tenants-api`, `memories`, `memories-domain-service`, `memories-access-telemetry-clock`, and `memories-access-telemetry`.
It uses only mapped direct projects and Debug assets. Missing selected source fails
with a diagnostic; sibling checkouts and packages are not fallback sources.
Do not initialize references inside those direct references.

The module tool checks the Builds tag in `.github/hexalith-ci.json` against
the committed `references/Hexalith.Builds` revision. That catalog pins the
Aspire CLI and Dapr versions. A successful build alone does not verify startup.
Memories is a required reference service; optional rich Parties search remains disabled.
Stop only this run with `dotnet tool run hexalith-module -- down --manifest module/hexalith.module-manifest.v2.json --run-id <run-id>`.

**Legacy hosting scope:** the retained `Hexalith.Parties.AppHost` command
`aspire run --apphost src/Hexalith.Parties.AppHost` remains available for
existing owner tests and UI/MCP continuity. The legacy Keycloak/admin/UI/MCP/sample
hosts are outside Platform's reference composition and have not been extended or retired.
The remaining browser and MCP walkthroughs describe those legacy surfaces.

### Verify legacy AppHost startup

Run the legacy AppHost in a development account with a private, writable user
profile. Aspire 17 creates its control socket under that profile even when
`ASPIRE_HOME` points elsewhere. On a read-only runner, use a disposable SDK
container or VM with its own writable profile and the local runtime prerequisites.

From the checkout, run `aspire run --apphost src/Hexalith.Parties.AppHost --isolated`.
In a second terminal in the same environment, run the startup check (requires
Bash, jq and curl).

```bash
bash scripts/check-legacy-apphost-startup.sh
```

The check discovers the allocated HTTP ports and requires HTTP 200 from Parties
`/alive` and HTTP 204 from its Dapr sidecar at `/v1.0/healthz`. Stop this launch
with Ctrl+C in the first terminal. Without an active route catalog, the legacy
host can pass the startup check and still return 503 from `/ready`.

Use the eight-server Platform command in Step 1 for readiness. The existing
`verify-public-package-integration` CI job exercises the published configuration
with an authenticated command and checks the persisted events and projection.

EventStore owns public authentication, tenant validation, RBAC, command/query routing, and generic response mapping. Parties owns domain execution and SDK projection/query handlers behind the domain-service host. Do not call Parties internals to manage tenant lifecycle, RBAC, authorization, read models, or domain invocation.

The Parties DAPR sidecar is deny-by-default. Only the `eventstore` app ID may
invoke the exact POST SDK routes (`/process`, `/query`,
`/admin/operational-index-metadata`, `/project`, `/project/v2`,
`/project/v2/reconcile`, `/replay-state`, `/project/rebuild/v1`,
`/project/rebuild/shared/v1`, `/project/rebuild/stage/v1`,
`/project/rebuild/commit/v1`, `/project/rebuild/abort/v1`, and
`/project/rebuild/verify/v1`). These are internal service-invocation endpoints,
not an alternate public API. The `accesscontrol.eventstore-admin.yaml`
component is an explicit exception (`defaultAction: allow`); see
[event-publishing.md](event-publishing.md).

The tool reports readiness after all eight servers pass `/ready` and the
synthetic tenant task succeeds. Use the run ID, readiness result and preserved
diagnostics to assess startup without a browser dashboard. On failure, check
Docker Desktop, the prepared Dapr home and the selected direct references named
by the diagnostic. A partially started graph is not ready.

Memories is required in this reference environment. Parties rich search remains
disabled; `EnableMemoriesSearch` belongs to the retained legacy AppHost and does
not select Platform services. The HTTP resources expose `/ready` for readiness,
`/health` for full health, and `/alive` for liveness. Attach your debugger to the
Parties service child process identified by the tool to inspect the active source.

---

## Step 1b: Container Publication and Runtime Deployment

The historical in-repo Kubernetes walkthrough has been retired. This repository now publishes only the Parties-owned container images to Zot through GitHub Actions:

- `registry.hexalith.com/parties`
- `registry.hexalith.com/parties-mcp`
- `registry.hexalith.com/parties-ui`

Runtime deployment manifests, platform dependencies, Dapr components, ingress, secrets, and promotion policy are owned by the external deployment orchestrator. See [deployment-guide.md](deployment-guide.md) and [ci.md](ci.md).

---

## Step 2: Configure Tenant and Auth

**Legacy walkthrough (the following steps):** stop the tool run with its exact
`down --run-id` command, then start the retained AppHost using the legacy command
in Step 1. The following dashboard ports and Keycloak token examples belong to
that host. The default eight-server tool composition uses per-run development
authentication and starts no `security`, UI, admin or MCP resource; it does not
provide the Keycloak credentials used below.

Provision or use an active Hexalith.Tenants tenant membership before the first Parties call:

1. Create or use an active tenant in Hexalith.Tenants.
2. Add the local user as a tenant member.
3. Assign `TenantContributor` for create/update flows, or `TenantReader` for read/search-only flows.
4. Confirm Parties is subscribed to tenant events through DAPR pub/sub.

Set the EventStore gateway URL and tenant identifier before the first call. Copy the `eventstore` HTTPS port from the Aspire dashboard.

```bash
export EVENTSTORE_URL=https://localhost:<eventstore-port>
export TENANT_ID=tenant-a
```

```powershell
$env:EVENTSTORE_URL = "https://localhost:<eventstore-port>"
$env:TENANT_ID = "tenant-a"
```

Fetch a bearer token from the local Keycloak realm. Replace `<security-port>`, `<client-id>`, and `<client-secret>` with the values shown for the `security` resource in the Aspire dashboard:

```bash
export TOKEN=$(curl -s -X POST \
  "https://localhost:<security-port>/realms/hexalith/protocol/openid-connect/token" \
  -H "Content-Type: application/x-www-form-urlencoded" \
  -d "grant_type=client_credentials" \
  -d "client_id=<client-id>" \
  -d "client_secret=<client-secret>" \
  -d "scope=openid" | jq -r .access_token)
```

```powershell
$tokenResponse = Invoke-RestMethod -Method Post `
  -Uri "https://localhost:<security-port>/realms/hexalith/protocol/openid-connect/token" `
  -ContentType "application/x-www-form-urlencoded" `
  -Body @{
    grant_type    = "client_credentials"
    client_id     = "<client-id>"
    client_secret = "<client-secret>"
    scope         = "openid"
  }
$env:TOKEN = $tokenResponse.access_token
```

If you disable Keycloak for local development, use the repository's symmetric-key development token settings and keep the issuer, audience, tenant claim, and permission claims aligned with EventStore gateway expectations. Verify the environment variables are populated (`echo $EVENTSTORE_URL $TENANT_ID` / `echo $env:EVENTSTORE_URL $env:TENANT_ID`) before running the curl examples in Step 3.

---

## Step 3: First Command

All public write traffic goes through EventStore:

- Method: `POST`
- Route: `/api/v1/commands`
- Domain: `party`
- Command type: concrete Parties contract type, such as `Hexalith.Parties.Contracts.Commands.CreateParty`

**Bash**

The `-w` flag echoes the HTTP status alongside the body so non-JSON error responses are visible. Add `-k` only if the local dev certificate is not trusted (see Troubleshooting below for the recommended `dotnet dev-certs https --trust` fix).

```bash
curl --fail-with-body -sS -w '\n[HTTP %{http_code}]\n' -X POST "$EVENTSTORE_URL/api/v1/commands" \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer $TOKEN" \
  -d '{
    "messageId": "cmd-demo-party-001",
    "tenant": "'"$TENANT_ID"'",
    "domain": "party",
    "aggregateId": "party-demo-001",
    "commandType": "Hexalith.Parties.Contracts.Commands.CreateParty",
    "payload": {
      "partyId": "party-demo-001",
      "type": "Person",
      "personDetails": {
        "firstName": "Demo",
        "lastName": "Contact"
      }
    },
    "correlationId": "cmd-demo-party-001"
  }'
```

**PowerShell**

```powershell
$body = @{
  messageId = "cmd-demo-party-001"
  tenant = $env:TENANT_ID
  domain = "party"
  aggregateId = "party-demo-001"
  commandType = "Hexalith.Parties.Contracts.Commands.CreateParty"
  payload = @{
    partyId = "party-demo-001"
    type = "Person"
    personDetails = @{
      firstName = "Demo"
      lastName = "Contact"
    }
  }
  correlationId = "cmd-demo-party-001"
} | ConvertTo-Json -Depth 8

Invoke-RestMethod -Method Post -Uri "$env:EVENTSTORE_URL/api/v1/commands" `
  -ContentType "application/json" `
  -Headers @{ Authorization = "Bearer $env:TOKEN" } `
  -Body $body
```

Expected result: EventStore accepts the command and returns a correlation id. Command acceptance is not a read-your-write guarantee; projections may need a short moment before query results reflect the event.

The command -> event -> projection flow is: EventStore authenticates and authorizes the request, routes the command envelope to the Parties SDK domain-service host, Parties validates and emits domain events, EventStore persists and publishes those events, and Parties SDK projection handlers update read models that SDK query handlers use. Use the returned correlation id when checking logs or EventStore Admin UI evidence.

---

## Step 4: First Queries

All public read traffic goes through EventStore:

- Method: `POST`
- Route: `/api/v1/queries`
- Domain: `party`

### Get a Party

**Bash**

```bash
curl -s -X POST "$EVENTSTORE_URL/api/v1/queries" \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer $TOKEN" \
  -d '{
    "tenant": "'"$TENANT_ID"'",
    "domain": "party",
    "aggregateId": "party-demo-001",
    "queryType": "PartyDetail",
    "entityId": "party-demo-001"
  }' | jq
```

**PowerShell**

```powershell
$body = @{
  tenant = $env:TENANT_ID
  domain = "party"
  aggregateId = "party-demo-001"
  queryType = "PartyDetail"
  entityId = "party-demo-001"
} | ConvertTo-Json -Depth 6

Invoke-RestMethod -Method Post -Uri "$env:EVENTSTORE_URL/api/v1/queries" `
  -ContentType "application/json" `
  -Headers @{ Authorization = "Bearer $env:TOKEN" } `
  -Body $body
```

### Search Parties

```bash
curl -s -X POST "$EVENTSTORE_URL/api/v1/queries" \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer $TOKEN" \
  -d '{
    "tenant": "'"$TENANT_ID"'",
    "domain": "party",
    "aggregateId": "parties",
    "queryType": "PartySearch",
    "entityId": "parties",
    "payload": {
      "query": "Demo",
      "page": 1,
      "pageSize": 20
    }
  }' | jq
```

### List Parties

```bash
curl -s -X POST "$EVENTSTORE_URL/api/v1/queries" \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer $TOKEN" \
  -d '{
    "tenant": "'"$TENANT_ID"'",
    "domain": "party",
    "aggregateId": "parties",
    "queryType": "PartyIndex",
    "entityId": "parties",
    "payload": {
      "page": 1,
      "pageSize": 20,
      "active": true
    }
  }' | jq
```

### Freshness and Eventual Consistency

Queries read projection state, not the write path directly. Immediately after a successful command, a first query can briefly miss the new party or include freshness metadata showing the projection is rebuilding or stale. Retry with bounded backoff, prefer the `PartyDetail` query for the created party id when checking the first round trip, and use EventStore Admin UI stream evidence when you need to distinguish a rejected command from a delayed projection.

---

## Step 5: Typed .NET Client

For .NET service-to-service integration, prefer the typed client package. It submits the same EventStore command/query envelopes internally.

```bash
dotnet add package Hexalith.Parties.Client
```

```csharp
using Hexalith.Parties.Client.Extensions;
using Hexalith.Parties.Client.Abstractions;
using Hexalith.Parties.Contracts.Commands;
using Hexalith.Parties.Contracts.Models;
using Hexalith.Parties.Contracts.ValueObjects;

builder.Services.AddPartiesClient(builder.Configuration);
```

```json
{
  "Parties": {
    "BaseUrl": "https://localhost:<eventstore-port>",
    "Tenant": "tenant-a"
  }
}
```

`Parties:BaseUrl` is the EventStore gateway base URL. It is not the `parties` domain-service host URL.

```csharp
public sealed class MyService(
    IPartiesCommandClient commands,
    IPartiesQueryClient queries)
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        string correlationId = await commands.CreatePartyAsync(
            new CreateParty
            {
                PartyId = "party-demo-001",
                Type = PartyType.Person,
                PersonDetails = new PersonDetails
                {
                    FirstName = "Demo",
                    LastName = "Contact"
                }
            },
            cancellationToken);

        PartyDetail party = await queries.GetPartyAsync("party-demo-001", cancellationToken);
        PagedResult<PartySearchResult> results = await queries.SearchPartiesAsync("Demo", 1, 20, cancellationToken);
    }
}
```

---

## Step 6: MCP Host

AI assistants connect to the separate `parties-mcp` host, not to `/mcp` on the `parties` domain-service host.

Canonical tools:

- `create_party`
- `get_party`
- `find_parties`
- `update_party`
- `delete_party`

Use the `parties-mcp` endpoint shown in the Aspire dashboard. Replace `<parties-mcp-port>` with the parties-mcp HTTPS port from the Aspire dashboard, `<token>` with the bearer token from Step 2, and `<user-id>` with the authenticated user's identifier.

```json
{
  "mcpServers": {
    "hexalith-parties": {
      "url": "https://localhost:<parties-mcp-port>/mcp",
      "headers": {
        "Authorization": "Bearer <token>",
        "X-Tenant-Id": "tenant-a",
        "X-User-Id": "<user-id>"
      }
    }
  }
}
```

The MCP host forwards tenant, user, and authorization context to the EventStore gateway through the typed Parties client boundary. It does not call the Parties domain-service host, its projection or query handlers, validators, controllers, or DAPR service invocation directly.

---

## Step 7: Event Subscription

Subscriber applications consume EventStore-published DAPR events. The sample app owns its subscription and local read model:

- Subscription route: `/events/parties`
- Example topic: `tenant-a.parties.events`
- DAPR app id: `sample`

EventStore persists party events before publishing them to DAPR pub/sub. If publishing fails after persistence, drain/recovery processing retries the persisted event; a subscriber failure before acknowledgement can therefore result in the same envelope being delivered again. Subscriber code should persist processed event ids or otherwise be idempotent, tolerate duplicate delivery, acknowledge unknown additive event types, and define its own local event envelope type matching only the fields it consumes. Unknown future events should return success unless the subscriber explicitly owns a retryable failure.

---

## Non-.NET Developer Path

Non-.NET consumers can call the EventStore HTTP gateway directly with the command/query shapes above. Keep the same boundary:

| Operation | Method | Gateway route | Domain | Type |
|-----------|--------|---------------|--------|------|
| Submit command | POST | `/api/v1/commands` | `party` | `commandType` names a Parties command contract |
| Submit query | POST | `/api/v1/queries` | `party` | `queryType` is `PartyDetail`, `PartyIndex`, or `PartySearch` |
| Browse streams | Browser | EventStore Admin UI | n/a | Use `eventstore-admin-ui` from Aspire |
| AI tool access | MCP | `parties-mcp /mcp` endpoint | n/a | Use canonical MCP tool names |

---

## Troubleshooting

### SSL/TLS Certificate Problems

Local Aspire-issued dev certificates must be trusted before curl or HttpClient can reach `https://localhost`. Run `dotnet dev-certs https --trust` once per developer machine. On WSL or CI runners without that command, add `-k` (curl) or set `HttpClientHandler.ServerCertificateCustomValidationCallback` to a development-only override.

### HXR012 with multiple Dapr installations

The module runner uses the installation selected by `HEXALITH_DAPR_HOME`.
The `dapr` command on your shell path can report a different runtime. On
Linux, check the isolated installation and select it for just this launch.
Adjust the path if you installed the pinned tools elsewhere.

```bash
dapr_home="$HOME/.hexalith/dapr/cli-1.19.1-runtime-1.19.3"
HOME="$dapr_home" "$dapr_home/tools/dapr" --version
HEXALITH_DAPR_HOME="$dapr_home" dotnet tool run hexalith-module -- debug --manifest module/hexalith.module-manifest.v2.json
```

Expect CLI 1.19.1 and runtime 1.19.3. The [Linux launcher](../scripts/debug-parties-linux.sh)
selects this installation automatically when present.

### HXR025 during parallel builds on Linux

`HXR025` means a resource exited or failed to become healthy in time.
Check the run's `summary.json` for projects with `state=Finished`. When several
projects exit together, check whether the shell's cgroup ran out of tasks.
On cgroup v2, compare the `max` counter in `pids.events` before and after launch.

```bash
group="/sys/fs/cgroup$(awk -F: '$1 == "0" {print $3}' /proc/self/cgroup)"
cat "$group"/pids.{current,max,events}
taskset -pc $$
```

If the counter increases and builds report worker exits or thread creation
failures, use the Linux launcher from the checkout root. It needs a running
systemd user manager, Python 3 and `taskset`.

```bash
bash scripts/debug-parties-linux.sh --output json
```

The launcher runs the Step 1 command in a separate user scope using up to 24
of the caller's CPUs. It prefers Aspire under `~/.hexalith/aspire/17.0.2` and
Dapr under `~/.hexalith/dapr/cli-1.19.1-runtime-1.19.3` when installed there.
Otherwise it keeps the corresponding `PATH` or `HEXALITH_DAPR_HOME` setting.
It installs nothing and leaves the normal readiness checks and deadline in place.

Wait for the runner to report `ready` after the synthetic tenant task. Use the
run ID with the `down` command in Step 1.

If MSBuild reports `MSB3883` with a file in `obj/Debug` held by another process,
check that Platform gives each server its own `project-builds/<resource-id>`
directory in the run workspace. A user scope alone cannot prevent file conflicts.
If all eight servers are healthy but tenant creation fails with `HXR021` and
Dapr cannot locate `AggregateActor`, check that the EventStore sidecar waits
for `/alive` before discovering actors. The Aspire proxy can accept a connection
while the application is still compiling.

### EventStore Gateway Not Ready

For the default tool run, inspect its readiness result and diagnostics for all
eight servers listed in Step 1. For the legacy walkthrough, check the Aspire
dashboard for `eventstore`, `eventstore-admin`, `eventstore-admin-ui`, `parties`,
and `tenants`. Public command/query readiness is EventStore-owned; Parties health
only proves the SDK domain-service host is alive behind the gateway.

### Docker or Submodule Startup Failures

For a default tool-run failure, follow the named resource and cause in its
diagnostics, confirm Docker Desktop is running, and check the direct-reference
command and Dapr prerequisites from Step 1. Keycloak and dashboard failures
belong to the legacy walkthrough. Do not use --recursive for either local path;
leave nested references uninitialized.

### Authentication Errors

`401` responses usually mean the request is missing a valid bearer token, tenant claim, or user identifier. Fix the identity provider or local development token configuration rather than calling Parties internals.

### Authorization Errors

`403` responses mean EventStore or its tenant/RBAC plug-ins rejected the request before Parties domain execution. Verify Hexalith.Tenants lifecycle, membership, and roles. `TenantReader` can read/search, `TenantContributor` can write, and `TenantOwner` can perform administration operations.

### Projection Delay

A command can be accepted before the projection is queryable. Retry with bounded backoff and check projection freshness or EventStore Admin UI stream evidence. Do not bypass EventStore by invoking SDK query/read-model internals directly.

### MVP Compliance Boundary

This MVP is not approved for regulated EU personal data until the production KMS gate is met. `Parties:CryptoShredding:IsEnabled` is already enabled by default, but the current `LocalDevKeyStorageBackend` is in-memory and dev-only; a production KMS or secret-store-backed key provider must replace it before any real EU PII is processed. For evaluation, use synthetic names and non-sensitive contact data only. If sensitive data is accidentally entered in a non-production evaluation environment, stop using that dataset and follow your operator's manual deletion or environment rebuild procedure; do not treat the MVP as an erasure-complete system.

The warning remains non-dismissable in service startup logs and response metadata through `X-Hexalith-Parties-Mvp-Compliance-Warning`. It can only be removed by explicitly setting `Parties:Compliance:GdprFeaturesActive=true` after the v1.1 GDPR feature set is active.

### MCP Unavailable

Verify the `parties-mcp` resource is running and configured with the EventStore gateway base URL. Do not route assistants to `/mcp` on the `parties` domain-service host.

---

## What's Next

- Use the typed .NET client for normal service integration.
- Use `parties-mcp` for AI assistant integration.
- Use EventStore Admin UI for stream/event inspection.
- Review the picker and admin portal docs for UI embedding patterns.
