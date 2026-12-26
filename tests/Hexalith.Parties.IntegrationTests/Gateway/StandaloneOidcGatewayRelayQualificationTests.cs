using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

using Hexalith.Commons.UniqueIds;
using Hexalith.EventStore.Contracts.Identity;
using Hexalith.EventStore.Server.Events;
using Hexalith.Parties.Client;
using Hexalith.Parties.Contracts;
using Hexalith.Parties.Contracts.Commands;
using Hexalith.Parties.Contracts.Events;
using Hexalith.Parties.Contracts.Models;
using Hexalith.Parties.Contracts.ValueObjects;
using Hexalith.Parties.IntegrationTests.HealthChecks;

using Microsoft.Extensions.Options;

using Shouldly;

namespace Hexalith.Parties.IntegrationTests.Gateway;

/// <summary>Live two-user Keycloak OIDC + real EventStore gateway qualification for standalone Parties UI (Story #3).</summary>
[Trait("Category", "E2E")]
[Trait("Tier", "3")]
[Collection("Non-parallel")]
public sealed class StandaloneOidcGatewayRelayQualificationTests
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>Qualifies REQ-01 through REQ-08 live across two OIDC consumers, standalone Parties UI, and the real EventStore gateway.</summary>
    [Fact]
    public async Task LiveTwoUserOidcAndGateway_QualifiesIsolationUpdatesGdprDegradedHeadersExpiryAndContainmentAsync()
    {
        if (!string.Equals(Environment.GetEnvironmentVariable("PARTIES_LIVE_OIDC_RELAY_QUALIFICATION"), "true", StringComparison.OrdinalIgnoreCase))
        {
            Assert.Skip("Set PARTIES_LIVE_OIDC_RELAY_QUALIFICATION=true to run live two-user Keycloak OIDC + gateway qualification.");
        }

        CancellationToken ct = TestContext.Current.CancellationToken;
        string repositoryRoot = FindRepositoryRoot();
        string uiAssembly = Path.Combine(repositoryRoot, "src", "Hexalith.Parties.UI", "bin", "Release", "net11.0", "Hexalith.Parties.UI.dll");
        File.Exists(uiAssembly).ShouldBeTrue($"Prepared Release UI host is missing: {uiAssembly}. Run scripts/prepare-aspire-runtime-hosts.sh first.");
        string scriptPath = Path.Combine(repositoryRoot, "tests", "Hexalith.Parties.IntegrationTests", "Gateway", "standalone-oidc-relay-qualification.mjs");
        File.Exists(scriptPath).ShouldBeTrue($"Missing Playwright qualification script: {scriptPath}.");

        string partyIdA = UniqueIdHelper.GenerateSortableUniqueStringId();
        string partyIdB = UniqueIdHelper.GenerateSortableUniqueStringId();
        string tenantId = PartiesTenantBootstrapHost.TenantId;
        int uiPort = ReserveLoopbackPort();
        Uri uiOrigin = new($"http://127.0.0.1:{uiPort}");

        string workDir = Path.Combine(Path.GetTempPath(), $"parties-story3-qual-{Guid.NewGuid():N}");
        Directory.CreateDirectory(workDir);
        string uiLogPath = Path.Combine(workDir, "parties-ui.log");
        string reportPath = Path.Combine(workDir, "playwright-report.json");
        string configPath = Path.Combine(workDir, "playwright-config.json");

        try
        {
            KeycloakQualificationRealm keycloak = await KeycloakQualificationRealm.StartAsync(
                repositoryRoot, tenantId, uiOrigin, partyIdA, partyIdB, ct).ConfigureAwait(true);
            await using var keycloakLifetime = keycloak.ConfigureAwait(true);

            // Fail-fast check: verify real Keycloak RS256 tokens carry expected claims before starting Aspire.
            string adminSeedToken = await keycloak.RequestDirectGrantAccessTokenAsync("admin-seed", "admin-seed-pass", ct).ConfigureAwait(true);
            string consumerADirectToken = await keycloak.RequestDirectGrantAccessTokenAsync("consumer-a", "consumer-a-pass", ct).ConfigureAwait(true);

            PartiesAspireTopologyFixture fixture = new(
                completeMtlsProfile: true,
                isolatedIdentities: true,
                oidcAuthority: keycloak.Authority,
                adminTokenProvider: token => keycloak.RequestDirectGrantAccessTokenAsync("admin-seed", "admin-seed-pass", token),
                extraTenantMembers:
                [
                    KeycloakQualificationRealm.AdminSeedSubject,
                    KeycloakQualificationRealm.ConsumerASubject,
                    KeycloakQualificationRealm.ConsumerBSubject,
                ]);
            await using var fixtureLifetime = fixture.ConfigureAwait(true);
            await fixture.InitializeAsync(ct).ConfigureAwait(true);
            fixture.IsAvailable.ShouldBeTrue(fixture.UnavailableReason);

            Uri gatewayBaseUri = fixture.EventStoreClient.BaseAddress
                ?? throw new InvalidOperationException("Real EventStore gateway base address is unavailable.");

            // Seed two synthetic Consumer Person parties (with email channels so /me/consent switches are interactive).
            await SeedPartyAsync(gatewayBaseUri, adminSeedToken, tenantId, partyIdA, "Alice", "Alpha", "alice.alpha@synthetic.example", ct).ConfigureAwait(true);
            await SeedPartyAsync(gatewayBaseUri, adminSeedToken, tenantId, partyIdB, "Bob", "Beta", "bob.beta@synthetic.example", ct).ConfigureAwait(true);

            // Direct real-gateway authorization controls: anonymous 401, forged symmetric HS256 401, and cross-tenant 403.
            await AssertDirectGatewayDenialsAsync(gatewayBaseUri, consumerADirectToken, partyIdA, ct).ConfigureAwait(true);

            ObservingGatewayProxy proxy = ObservingGatewayProxy.Start(gatewayBaseUri);
            await using var proxyLifetime = proxy.ConfigureAwait(true);

            // Direct REQ-08 check: real RS256-authenticated client query receives X-Service-Degraded and X-Stale-Data-Age headers alongside payload.
            proxy.SetDegradedHeaders("42");
            try
            {
                using HttpClient adminProxyHttp = new() { BaseAddress = proxy.ProxyBaseUri, Timeout = TimeSpan.FromSeconds(30) };
                adminProxyHttp.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminSeedToken);
                HttpPartiesQueryClient queryClient = new(adminProxyHttp, Options.Create(new PartiesClientOptions { Tenant = tenantId }));
                PagedResult<PartyIndexEntry> page = await queryClient
                    .ListPartiesAsync(1, 20, null, null, null, null, null, null, ct)
                    .ConfigureAwait(true);
                page.Items.Select(item => item.Id).ShouldContain(partyIdA);
                page.Items.Select(item => item.Id).ShouldContain(partyIdB);
                GatewayTrafficRecord degradedRecord = proxy.SnapshotTraffic().Last();
                degradedRecord.Algorithm.ShouldBe("RS256");
                degradedRecord.StatusCode.ShouldBe(200);
                degradedRecord.ResponseServiceDegraded.ShouldBe("true");
                degradedRecord.ResponseStaleDataAge.ShouldBe("42");
            }
            finally
            {
                proxy.SetDegradedHeaders(null);
            }

            // Launch the REAL unmodified standalone Hexalith.Parties.UI Release binary.
            using Process uiProcess = StartStandaloneUi(
                repositoryRoot,
                uiAssembly,
                uiOrigin,
                keycloak.Authority,
                proxy.ProxyBaseUri,
                tenantId,
                new Uri(gatewayBaseUri, "hubs/projection-changes"),
                uiLogPath);
            try
            {
                await WaitForUiHealthAsync(uiOrigin, uiProcess, uiLogPath, ct).ConfigureAwait(true);

                await File.WriteAllTextAsync(configPath, JsonSerializer.Serialize(new
                {
                    repositoryRoot,
                    uiBaseUrl = uiOrigin.GetLeftPart(UriPartial.Authority),
                    keycloakBaseUrl = keycloak.BaseUri.GetLeftPart(UriPartial.Authority),
                    proxyControlUrl = proxy.ControlBaseUri.AbsoluteUri,
                    tenantId,
                    partyIdA,
                    partyIdB,
                    consumerASubject = KeycloakQualificationRealm.ConsumerASubject,
                    consumerBSubject = KeycloakQualificationRealm.ConsumerBSubject,
                    reportPath,
                }, SerializerOptions), ct).ConfigureAwait(true);

                (int exitCode, string stdout, string stderr) = await RunNodeScriptAsync(scriptPath, configPath, repositoryRoot, ct).ConfigureAwait(true);
                if (exitCode != 0)
                {
                    StopProcess(uiProcess);
                    string uiLogTail = File.Exists(uiLogPath) ? await File.ReadAllTextAsync(uiLogPath, ct).ConfigureAwait(true) : string.Empty;
                    if (uiLogTail.Length > 4000)
                    {
                        uiLogTail = uiLogTail[^4000..];
                    }

                    exitCode.ShouldBe(0, $"Playwright qualification script failed.\nSTDOUT:\n{stdout}\nSTDERR:\n{stderr}\nUI LOG TAIL:\n{uiLogTail}");
                }

                // Direct Redis/EventStore persistence & attribution verification for Party A and Party B.
                AggregateIdentity identityA = new(tenantId, "party", partyIdA);
                AggregateIdentity identityB = new(tenantId, "party", partyIdB);
                (AggregateMetadata metaA, EventEnvelope[] eventsA) = await fixture.ReadStoredStreamAsync(identityA, ct).ConfigureAwait(true);
                (AggregateMetadata metaB, EventEnvelope[] eventsB) = await fixture.ReadStoredStreamAsync(identityB, ct).ConfigureAwait(true);
                metaA.CurrentSequence.ShouldBe(eventsA.LongLength);
                metaB.CurrentSequence.ShouldBe(eventsB.LongLength);

                // Verify User A persisted update + GDPR events (ConsentRecorded, ErasePartyRequested, PartyErasureCancelled) attributed to consumer-a sub.
                eventsA.Where(e => e.EventTypeName == typeof(PersonDetailsUpdated).FullName)
                    .ShouldContain(e => e.UserId == KeycloakQualificationRealm.ConsumerASubject
                        && JsonSerializer.Deserialize<PersonDetailsUpdated>(e.Payload, SerializerOptions)!.PersonDetails.FirstName == "Alice-Live");
                eventsA.Where(e => e.EventTypeName == typeof(ConsentRecorded).FullName)
                    .ShouldContain(e => e.UserId == KeycloakQualificationRealm.ConsumerASubject);
                eventsA.Where(e => e.EventTypeName == typeof(ErasePartyRequested).FullName)
                    .ShouldContain(e => e.UserId == KeycloakQualificationRealm.ConsumerASubject);
                eventsA.Where(e => e.EventTypeName == typeof(PartyErasureCancelled).FullName)
                    .ShouldContain(e => e.UserId == KeycloakQualificationRealm.ConsumerASubject);
                eventsA.ShouldNotContain(e => e.UserId == KeycloakQualificationRealm.ConsumerBSubject);

                // Verify User B persisted update attributed to consumer-b sub, zero GDPR events, and zero expired mutation!
                EventEnvelope[] updatesB = eventsB.Where(e => e.EventTypeName == typeof(PersonDetailsUpdated).FullName).ToArray();
                updatesB.Length.ShouldBe(1);
                updatesB[0].UserId.ShouldBe(KeycloakQualificationRealm.ConsumerBSubject);
                PersonDetailsUpdated updatedB = JsonSerializer.Deserialize<PersonDetailsUpdated>(updatesB[0].Payload, SerializerOptions)!;
                updatedB.PersonDetails.FirstName.ShouldBe("Bob-Live");
                updatedB.PersonDetails.LastName.ShouldBe("Beta-Verified");
                eventsB.ShouldNotContain(e => e.UserId == KeycloakQualificationRealm.ConsumerASubject);
                eventsB.ShouldNotContain(e => e.EventTypeName == typeof(ConsentRecorded).FullName || e.EventTypeName == typeof(ErasePartyRequested).FullName);

                // Verify direct gateway readback confirms User B stayed unmutated after expired write attempt.
                string freshAdminToken = await keycloak.RequestDirectGrantAccessTokenAsync("admin-seed", "admin-seed-pass", ct).ConfigureAwait(true);
                using HttpClient verifyGateway = new() { BaseAddress = gatewayBaseUri, Timeout = TimeSpan.FromSeconds(30) };
                verifyGateway.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", freshAdminToken);
                HttpPartiesQueryClient verifyQueries = new(verifyGateway, Options.Create(new PartiesClientOptions { Tenant = tenantId }));
                PartyDetail finalA = await verifyQueries.GetPartyAsync(partyIdA, ct).ConfigureAwait(true);
                PartyDetail finalB = await verifyQueries.GetPartyAsync(partyIdB, ct).ConfigureAwait(true);
                finalA.PersonDetails!.FirstName.ShouldBe("Alice-Live");
                finalA.PersonDetails.LastName.ShouldBe("Alpha-Verified");
                finalB.PersonDetails!.FirstName.ShouldBe("Bob-Live");
                finalB.PersonDetails.LastName.ShouldBe("Beta-Verified");

                // Stop standalone UI cleanly so its log file is completely flushed before REQ-07 no-leak audit.
                StopProcess(uiProcess);

                // REQ-07: Scan browser cookies, HTML, headers, WebSocket frames, browser storage, and UI logs for ZERO token leaks.
                string[] observedTokens = proxy.SnapshotObservedBearerTokens();
                observedTokens.Length.ShouldBeGreaterThanOrEqualTo(4);
                string playwrightReport = await File.ReadAllTextAsync(reportPath, ct).ConfigureAwait(true);
                string uiLogs = await File.ReadAllTextAsync(uiLogPath, ct).ConfigureAwait(true);
                AssertNoTokenLeaks(observedTokens, playwrightReport, "browser cookies/responses/WebSockets/storage");
                AssertNoTokenLeaks(observedTokens, uiLogs, "standalone Hexalith.Parties.UI stdout/stderr logs");

                GatewayTrafficRecord[] allTraffic = proxy.SnapshotTraffic();
                Console.WriteLine($"LIVE QUALIFICATION PASSED: totalProxyRequests={allTraffic.Length}; uniqueBearerTokens={observedTokens.Length}; partyAEvents={eventsA.Length}; partyBEvents={eventsB.Length}; uiLogBytes={uiLogs.Length}; reportBytes={playwrightReport.Length}");
                Console.WriteLine("PHASES: " + stdout.Trim());
            }
            finally
            {
                StopProcess(uiProcess);
            }
        }
        finally
        {
            try
            {
                if (Directory.Exists(workDir))
                {
                    Directory.Delete(workDir, recursive: true);
                }
            }
            catch
            {
            }
        }
    }

    private static async Task SeedPartyAsync(
        Uri gatewayBaseUri,
        string bearerToken,
        string tenantId,
        string partyId,
        string firstName,
        string lastName,
        string email,
        CancellationToken ct)
    {
        using HttpClient client = new() { BaseAddress = gatewayBaseUri, Timeout = TimeSpan.FromSeconds(60) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
        string commandId = UniqueIdHelper.GenerateSortableUniqueStringId();
        CreatePartyComposite command = new()
        {
            PartyId = partyId,
            Type = PartyType.Person,
            PersonDetails = new PersonDetails { FirstName = firstName, LastName = lastName },
            ContactChannels =
            [
                new AddContactChannel
                {
                    PartyId = partyId,
                    ContactChannelId = UniqueIdHelper.GenerateSortableUniqueStringId(),
                    Type = ContactChannelType.Email,
                    Value = email,
                    IsPreferred = true,
                },
            ],
        };
        using HttpResponseMessage submit = await client.PostAsJsonAsync("/api/v1/commands", new
        {
            messageId = commandId,
            correlationId = commandId,
            tenant = tenantId,
            domain = "party",
            aggregateId = partyId,
            commandType = typeof(CreatePartyComposite).FullName,
            payload = command,
        }, SerializerOptions, ct).ConfigureAwait(false);
        submit.StatusCode.ShouldBe(HttpStatusCode.Accepted, await submit.Content.ReadAsStringAsync(ct).ConfigureAwait(false));

        PartyDetail detail = await EventStoreGatewayE2ETests.PollProjectionAsync(client, partyId, firstName, ct).ConfigureAwait(false);
        detail.PersonDetails!.FirstName.ShouldBe(firstName);
        detail.PersonDetails.LastName.ShouldBe(lastName);
        detail.ContactChannels.Count.ShouldBe(1);
    }

    private static async Task AssertDirectGatewayDenialsAsync(Uri gatewayBaseUri, string consumerAToken, string partyIdA, CancellationToken ct)
    {
        using HttpClient anonymous = new() { BaseAddress = gatewayBaseUri, Timeout = TimeSpan.FromSeconds(30) };
        using HttpResponseMessage anonQuery = await anonymous.PostAsJsonAsync("/api/v1/queries", new
        {
            tenant = PartiesTenantBootstrapHost.TenantId,
            domain = "party",
            aggregateId = partyIdA,
            queryType = "PartyDetail",
            projectionType = PartyProjectionNames.Detail,
            entityId = partyIdA,
            payload = new { partyId = partyIdA },
        }, SerializerOptions, ct).ConfigureAwait(false);
        anonQuery.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        using HttpClient forgedSymmetric = new() { BaseAddress = gatewayBaseUri, Timeout = TimeSpan.FromSeconds(30) };
        string symmetricToken = PartiesAspireTopologyFixture.CreateAdministratorToken();
        forgedSymmetric.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", symmetricToken);
        using HttpResponseMessage hs256Query = await forgedSymmetric.PostAsJsonAsync("/api/v1/queries", new
        {
            tenant = PartiesTenantBootstrapHost.TenantId,
            domain = "party",
            aggregateId = partyIdA,
            queryType = "PartyDetail",
            projectionType = PartyProjectionNames.Detail,
            entityId = partyIdA,
            payload = new { partyId = partyIdA },
        }, SerializerOptions, ct).ConfigureAwait(false);
        hs256Query.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        using HttpClient crossTenant = new() { BaseAddress = gatewayBaseUri, Timeout = TimeSpan.FromSeconds(30) };
        crossTenant.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", consumerAToken);
        using HttpResponseMessage foreignQuery = await crossTenant.PostAsJsonAsync("/api/v1/queries", new
        {
            tenant = "foreign-denied-tenant",
            domain = "party",
            aggregateId = partyIdA,
            queryType = "PartyDetail",
            projectionType = PartyProjectionNames.Detail,
            entityId = partyIdA,
            payload = new { partyId = partyIdA },
        }, SerializerOptions, ct).ConfigureAwait(false);
        foreignQuery.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    private static Process StartStandaloneUi(
        string repositoryRoot,
        string uiAssembly,
        Uri uiOrigin,
        string oidcAuthority,
        Uri proxyBaseUri,
        string tenantId,
        Uri signalRHubUri,
        string logPath)
    {
        ProcessStartInfo startInfo = new("dotnet")
        {
            WorkingDirectory = Path.Combine(repositoryRoot, "src", "Hexalith.Parties.UI"),
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        startInfo.ArgumentList.Add("exec");
        startInfo.ArgumentList.Add(uiAssembly);
        startInfo.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        startInfo.Environment["DOTNET_ENVIRONMENT"] = "Development";
        startInfo.Environment["ASPNETCORE_URLS"] = uiOrigin.GetLeftPart(UriPartial.Authority);
        startInfo.Environment["Authentication__OpenIdConnect__Authority"] = oidcAuthority;
        startInfo.Environment["Authentication__OpenIdConnect__ClientId"] = KeycloakQualificationRealm.UiClientId;
        startInfo.Environment["Authentication__OpenIdConnect__ClientSecret"] = KeycloakQualificationRealm.UiClientSecret;
        startInfo.Environment["Parties__BaseUrl"] = proxyBaseUri.AbsoluteUri;
        startInfo.Environment["Parties__Tenant"] = tenantId;
        startInfo.Environment["EventStore__SignalR__HubUrl"] = signalRHubUri.AbsoluteUri;
        startInfo.Environment["Parties__ConsumerPortal__PrivacyContactUrl"] = "https://privacy.synthetic.example/objection";

        Process process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Failed to start standalone Hexalith.Parties.UI host.");
        object logLock = new();
        File.WriteAllText(logPath, string.Empty, Encoding.UTF8);
        process.OutputDataReceived += (_, args) =>
        {
            if (args.Data is not null)
            {
                lock (logLock)
                {
                    File.AppendAllText(logPath, args.Data + Environment.NewLine, Encoding.UTF8);
                }
            }
        };
        process.ErrorDataReceived += (_, args) =>
        {
            if (args.Data is not null)
            {
                lock (logLock)
                {
                    File.AppendAllText(logPath, "[ERR] " + args.Data + Environment.NewLine, Encoding.UTF8);
                }
            }
        };
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        return process;
    }

    private static async Task WaitForUiHealthAsync(Uri uiOrigin, Process uiProcess, string logPath, CancellationToken ct)
    {
        using HttpClient client = new() { BaseAddress = uiOrigin, Timeout = TimeSpan.FromSeconds(5) };
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(60));
        while (true)
        {
            if (uiProcess.HasExited)
            {
                string log = File.Exists(logPath) ? await File.ReadAllTextAsync(logPath, ct).ConfigureAwait(false) : string.Empty;
                throw new InvalidOperationException($"Standalone Hexalith.Parties.UI exited prematurely with code {uiProcess.ExitCode}.\n{log}");
            }

            try
            {
                using HttpResponseMessage response = await client.GetAsync("/health", timeout.Token).ConfigureAwait(false);
                if (response.IsSuccessStatusCode)
                {
                    return;
                }
            }
            catch (HttpRequestException)
            {
            }

            await Task.Delay(TimeSpan.FromMilliseconds(500), timeout.Token).ConfigureAwait(false);
        }
    }

    private static async Task<(int ExitCode, string Stdout, string Stderr)> RunNodeScriptAsync(
        string scriptPath,
        string configPath,
        string workingDirectory,
        CancellationToken ct)
    {
        ProcessStartInfo startInfo = new("node")
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        startInfo.ArgumentList.Add(scriptPath);
        startInfo.ArgumentList.Add(configPath);
        using Process process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("Failed to start node Playwright runner.");
        Task<string> stdoutTask = process.StandardOutput.ReadToEndAsync(ct);
        Task<string> stderrTask = process.StandardError.ReadToEndAsync(ct);
        await process.WaitForExitAsync(ct).ConfigureAwait(false);
        return (process.ExitCode, await stdoutTask.ConfigureAwait(false), await stderrTask.ConfigureAwait(false));
    }

    private static void AssertNoTokenLeaks(string[] observedTokens, string corpus, string surfaceName)
    {
        corpus.ShouldNotContain("Authorization: Bearer", Case.Insensitive, $"Raw Authorization header leaked in {surfaceName}.");
        foreach (string token in observedTokens)
        {
            corpus.ShouldNotContain(token, Case.Sensitive, $"Raw JWT bearer token leaked in {surfaceName}.");
            string[] parts = token.Split('.');
            if (parts.Length == 3 && parts[2].Length >= 24)
            {
                corpus.ShouldNotContain(parts[2], Case.Sensitive, $"JWT signature segment leaked in {surfaceName}.");
            }
        }
    }

    private static void StopProcess(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                process.WaitForExit(5000);
            }
        }
        catch
        {
        }
    }

    private static string FindRepositoryRoot()
    {
        foreach (string candidate in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
        {
            DirectoryInfo? dir = new(candidate);
            while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Hexalith.Parties.slnx")))
            {
                dir = dir.Parent;
            }

            if (dir is not null)
            {
                return dir.FullName;
            }
        }

        throw new DirectoryNotFoundException("Could not locate Hexalith.Parties repository root.");
    }

    private static int ReserveLoopbackPort()
    {
        using TcpListener listener = new(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
