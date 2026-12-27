using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;

using Hexalith.EventStore.Client.Gateway;
using Hexalith.EventStore.Contracts.Commands;
using Hexalith.EventStore.ServiceDefaults.Authentication;
using Hexalith.Parties.Contracts.Commands;
using Hexalith.Parties.Erasure;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

using NSubstitute;

using Shouldly;

namespace Hexalith.Parties.Tests.Erasure;

public sealed class BoundWorkloadPartyErasureCommandSubmitterTests
{
    private static readonly JsonSerializerOptions s_webJsonOptions = new(JsonSerializerDefaults.Web);

    [Theory]
    [InlineData("domain")]
    [InlineData("message")]
    [InlineData("tenant")]
    [InlineData("party")]
    [InlineData("hung")]
    [InlineData("late")]
    [InlineData("shutdown")]
    public async Task StatusIsBoundToScopeDeadlineAndHostCancellation(string scenario)
    {
        var clock = new ManualTimeProvider(DateTimeOffset.UtcNow);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        string? id = null;
        using var handler = new StubHttpMessageHandler(async (request, ct) =>
        {
            if (request.Method == HttpMethod.Post)
            {
                var body = await request.Content!.ReadFromJsonAsync<BoundWorkloadCommandRequest>(ct).ConfigureAwait(false);
                id = body!.Command.MessageId;
                return JsonResponse(HttpStatusCode.Accepted, new SubmitCommandResponse(id, MessageId: id));
            }

            entered.SetResult();
            if (scenario is "hung" or "shutdown")
            {
                await release.Task.WaitAsync(ct).ConfigureAwait(false);
            }
            else if (scenario == "late")
            {
                clock.Advance(TimeSpan.FromSeconds(6));
            }

            return JsonResponse(HttpStatusCode.OK, new CommandStatusQueryResponse(
                id!, nameof(CommandStatus.Completed), (int)CommandStatus.Completed, MessageId: scenario == "message" ? "other" : id)
            {
                TenantId = scenario == "tenant" ? "other" : "tenant-a",
                Domain = scenario == "domain" ? "other" : "party",
                AggregateId = scenario == "party" ? "party-2" : "party-1",
            });
        });
        var submitter = CreateSubmitter(handler, CreateRsaKeyPair(2048).PrivateKeyPkcs8Base64, clock,
            new RecordingWorkloadAssertionIssuer("jwt"));
        Task<PartyErasureCommandSubmissionResult> pending = submitter.SubmitAndAwaitAsync(
            "tenant-a", "party-1", nameof(BeginPartyErasure), new { }, PartiesErasureWorkerOptions.DefaultPrincipalId, stop.Token);
        await entered.Task.WaitAsync(TestContext.Current.CancellationToken);
        if (scenario == "shutdown")
        {
            stop.Cancel();
            await Should.ThrowAsync<OperationCanceledException>(() => pending);
        }
        else
        {
            if (scenario == "hung")
            {
                clock.Advance(TimeSpan.FromSeconds(5));
            }

            (await pending.WaitAsync(TestContext.Current.CancellationToken)).Outcome.ShouldBe(PartyErasureCommandOutcome.TransientFailure);
        }
    }

    [Fact]
    public async Task SubmitAndAwait_MultiTenant_SignsCommandAndStatusProofsWithUnboundAssertionAndFreshUlidsAsync()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        (string privateKey, string publicKey) = CreateRsaKeyPair(2048);
        DateTimeOffset now = new(2026, 12, 26, 14, 0, 0, TimeSpan.Zero);
        var clock = new ManualTimeProvider(now);
        var issuer = new RecordingWorkloadAssertionIssuer("synthetic-unbound-jwt");
        List<CapturedHttpCall> calls = [];
        int pollCount = 0;

        using var handler = new StubHttpMessageHandler(async (request, ct) =>
        {
            string? body = request.Content is null
                ? null
                : await request.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            string? proof = request.Headers.TryGetValues(BoundWorkloadCommandProof.HeaderName, out IEnumerable<string>? values)
                ? values.SingleOrDefault()
                : null;
            string? assertion = request.Headers.TryGetValues("X-Hexalith-Workload-Assertion", out IEnumerable<string>? assertionValues)
                ? assertionValues.SingleOrDefault()
                : null;
            calls.Add(new CapturedHttpCall(request.Method, request.RequestUri!.PathAndQuery, assertion, proof, body));

            if (request.Method == HttpMethod.Post)
            {
                BoundWorkloadCommandRequest submitted = JsonSerializer.Deserialize<BoundWorkloadCommandRequest>(body!, s_webJsonOptions)!;
                BoundWorkloadCommandProof.Verify(submitted, proof, "parties", publicKey, clock.GetUtcNow()).ShouldBeTrue();
                return JsonResponse(
                    HttpStatusCode.Accepted,
                    new SubmitCommandResponse(submitted.Command.CorrelationId!, ResultPayload: null, MessageId: submitted.Command.MessageId));
            }

            pollCount++;
            string[] segments = request.RequestUri!.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
            string tenant = segments[^2];
            string messageId = segments[^1];
            BoundWorkloadCommandProof.VerifyStatusLookup(tenant, messageId, proof, "parties", publicKey, clock.GetUtcNow()).ShouldBeTrue();

            CommandStatus status = pollCount % 2 == 1 ? CommandStatus.Processing : CommandStatus.Completed;
            return JsonResponse(HttpStatusCode.OK, new CommandStatusQueryResponse(
                messageId,
                status.ToString(),
                (int)status,
                MessageId: messageId)
            {
                TenantId = tenant,
                Domain = "party",
                AggregateId = tenant == "tenant-a" ? "party-1" : "party-2",
                EventCount = 1,
            });
        });

        BoundWorkloadPartyErasureCommandSubmitter submitter = CreateSubmitter(handler, privateKey, clock, issuer);
        submitter.AreCredentialsConfigured.ShouldBeTrue();

        // Advance clock when Task.Delay is awaited for status polling.
        Task<PartyErasureCommandSubmissionResult> firstTask = submitter.SubmitAndAwaitAsync(
            "tenant-a",
            "party-1",
            nameof(BeginPartyErasure),
            new BeginPartyErasure { PartyId = "party-1", TenantId = "tenant-a", StartedAt = now, ExpectedRequestedAt = now, GracePeriodEndsAt = now },
            PartiesErasureWorkerOptions.DefaultPrincipalId,
            token);
        await WaitUntilAsync(() => pollCount >= 1, token);
        clock.Advance(TimeSpan.FromMilliseconds(100));
        PartyErasureCommandSubmissionResult firstResult = await firstTask.ConfigureAwait(true);

        firstResult.Outcome.ShouldBe(PartyErasureCommandOutcome.Completed);
        firstResult.CredentialsUnavailable.ShouldBeFalse();

        Task<PartyErasureCommandSubmissionResult> secondTask = submitter.SubmitAndAwaitAsync(
            "tenant-b",
            "party-2",
            nameof(BeginPartyErasure),
            new BeginPartyErasure { PartyId = "party-2", TenantId = "tenant-b", StartedAt = now, ExpectedRequestedAt = now, GracePeriodEndsAt = now },
            PartiesErasureWorkerOptions.DefaultPrincipalId,
            token);
        await WaitUntilAsync(() => pollCount >= 3, token);
        clock.Advance(TimeSpan.FromMilliseconds(100));
        PartyErasureCommandSubmissionResult secondResult = await secondTask.ConfigureAwait(true);

        secondResult.Outcome.ShouldBe(PartyErasureCommandOutcome.Completed);

        // Every workload assertion request must be UNBOUND (no Bindings).
        issuer.Requests.ShouldNotBeEmpty();
        issuer.Requests.ShouldAllBe(req => req.Audience == "eventstore" && req.Bindings == null);

        // Verify exact bound-workload endpoint paths, workload assertion header, and distinct fresh ULID message IDs.
        CapturedHttpCall[] posts = [.. calls.Where(c => c.Method == HttpMethod.Post)];
        posts.Length.ShouldBe(2);
        posts.ShouldAllBe(p => p.PathAndQuery == "/api/v1/commands/bound/workload" && p.WorkloadAssertion == "synthetic-unbound-jwt");

        BoundWorkloadCommandRequest firstReq = JsonSerializer.Deserialize<BoundWorkloadCommandRequest>(posts[0].Body!, s_webJsonOptions)!;
        BoundWorkloadCommandRequest secondReq = JsonSerializer.Deserialize<BoundWorkloadCommandRequest>(posts[1].Body!, s_webJsonOptions)!;
        firstReq.PrincipalId.ShouldBe(PartiesErasureWorkerOptions.DefaultPrincipalId);
        secondReq.PrincipalId.ShouldBe(PartiesErasureWorkerOptions.DefaultPrincipalId);
        firstReq.Command.Tenant.ShouldBe("tenant-a");
        secondReq.Command.Tenant.ShouldBe("tenant-b");
        firstReq.Command.MessageId.ShouldNotBe(secondReq.Command.MessageId);
        firstReq.Command.MessageId.Length.ShouldBe(26);
        secondReq.Command.MessageId.Length.ShouldBe(26);

        CapturedHttpCall[] gets = [.. calls.Where(c => c.Method == HttpMethod.Get)];
        gets.Length.ShouldBe(4);
        gets[0].PathAndQuery.ShouldBe($"/api/v1/commands/status/workload/tenant-a/{firstReq.Command.MessageId}");
        gets[2].PathAndQuery.ShouldBe($"/api/v1/commands/status/workload/tenant-b/{secondReq.Command.MessageId}");
    }

    [Fact]
    public async Task SubmitAndAwait_MapsRejectedPublishFailedTimedOutAndHttpFailuresCorrectlyAsync()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        (string privateKey, _) = CreateRsaKeyPair(2048);
        DateTimeOffset now = new(2026, 12, 26, 14, 0, 0, TimeSpan.Zero);
        var clock = new ManualTimeProvider(now);
        var issuer = new RecordingWorkloadAssertionIssuer("jwt-token");

        // 1. Domain Rejection -> Rejected with RejectionEventType.
        string? rejectedMessageId = null;
        using (var rejectedHandler = new StubHttpMessageHandler(async (request, ct) =>
        {
            if (request.Method == HttpMethod.Post)
            {
                string body = await request.Content!.ReadAsStringAsync(ct).ConfigureAwait(false);
                BoundWorkloadCommandRequest submitted = JsonSerializer.Deserialize<BoundWorkloadCommandRequest>(body, s_webJsonOptions)!;
                rejectedMessageId = submitted.Command.MessageId;
                return JsonResponse(
                    HttpStatusCode.Accepted,
                    new SubmitCommandResponse(submitted.Command.CorrelationId!, ResultPayload: null, MessageId: submitted.Command.MessageId));
            }

            return JsonResponse(HttpStatusCode.OK, new CommandStatusQueryResponse(
                rejectedMessageId!,
                nameof(CommandStatus.Rejected),
                (int)CommandStatus.Rejected,
                RejectionEventType: "PartyErasureInProgress",
                MessageId: rejectedMessageId)
            {
                TenantId = "tenant-a",
                AggregateId = "party-1",
            });
        }))
        {
            BoundWorkloadPartyErasureCommandSubmitter submitter = CreateSubmitter(rejectedHandler, privateKey, clock, issuer);
            PartyErasureCommandSubmissionResult result = await submitter.SubmitAndAwaitAsync(
                "tenant-a", "party-1", nameof(BeginPartyErasure),
                new BeginPartyErasure { PartyId = "party-1", TenantId = "tenant-a", StartedAt = now, ExpectedRequestedAt = now, GracePeriodEndsAt = now },
                PartiesErasureWorkerOptions.DefaultPrincipalId, token);
            result.Outcome.ShouldBe(PartyErasureCommandOutcome.Rejected);
            result.RejectionEventType.ShouldBe("PartyErasureInProgress");
            result.CredentialsUnavailable.ShouldBeFalse();
        }

        // 2. HTTP 401 / 403 / 503 -> TransientFailure with CredentialsUnavailable = true (health Degraded);
        //    PublishFailed / TimedOut -> TransientFailure (CredentialsUnavailable = false).
        foreach (HttpStatusCode errorCode in new[] { HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden, HttpStatusCode.ServiceUnavailable })
        {
            using var errorHandler = new StubHttpMessageHandler((_, _) =>
                Task.FromResult(new HttpResponseMessage(errorCode)));
            BoundWorkloadPartyErasureCommandSubmitter submitter = CreateSubmitter(errorHandler, privateKey, clock, issuer);
            PartyErasureCommandSubmissionResult result = await submitter.SubmitAndAwaitAsync(
                "tenant-a", "party-1", nameof(BeginPartyErasure),
                new BeginPartyErasure { PartyId = "party-1", TenantId = "tenant-a", StartedAt = now, ExpectedRequestedAt = now, GracePeriodEndsAt = now },
                PartiesErasureWorkerOptions.DefaultPrincipalId, token);
            result.Outcome.ShouldBe(PartyErasureCommandOutcome.TransientFailure);
            result.CredentialsUnavailable.ShouldBeTrue();
        }

        foreach (CommandStatus failureStatus in new[] { CommandStatus.PublishFailed, CommandStatus.TimedOut })
        {
            string? failureMessageId = null;
            using var statusHandler = new StubHttpMessageHandler(async (request, ct) =>
            {
                if (request.Method == HttpMethod.Post)
                {
                    string body = await request.Content!.ReadAsStringAsync(ct).ConfigureAwait(false);
                    BoundWorkloadCommandRequest submitted = JsonSerializer.Deserialize<BoundWorkloadCommandRequest>(body, s_webJsonOptions)!;
                    failureMessageId = submitted.Command.MessageId;
                    return JsonResponse(
                        HttpStatusCode.Accepted,
                        new SubmitCommandResponse(submitted.Command.CorrelationId!, ResultPayload: null, MessageId: submitted.Command.MessageId));
                }

                return JsonResponse(HttpStatusCode.OK, new CommandStatusQueryResponse(
                    failureMessageId!,
                    failureStatus.ToString(),
                    (int)failureStatus,
                    MessageId: failureMessageId)
                {
                    TenantId = "tenant-a",
                    AggregateId = "party-1",
                });
            });
            BoundWorkloadPartyErasureCommandSubmitter submitter = CreateSubmitter(statusHandler, privateKey, clock, issuer);
            PartyErasureCommandSubmissionResult result = await submitter.SubmitAndAwaitAsync(
                "tenant-a", "party-1", nameof(BeginPartyErasure),
                new BeginPartyErasure { PartyId = "party-1", TenantId = "tenant-a", StartedAt = now, ExpectedRequestedAt = now, GracePeriodEndsAt = now },
                PartiesErasureWorkerOptions.DefaultPrincipalId, token);
            result.Outcome.ShouldBe(PartyErasureCommandOutcome.TransientFailure);
            result.CredentialsUnavailable.ShouldBeFalse();
        }
    }

    [Fact]
    public async Task SubmitAndAwait_MissingInvalidKeyOrIssuer_FailsClosedWithCredentialsUnavailableAsync()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        DateTimeOffset now = new(2026, 12, 26, 14, 0, 0, TimeSpan.Zero);
        var clock = new ManualTimeProvider(now);
        (string validKey, _) = CreateRsaKeyPair(2048);
        (string weakKey, _) = CreateRsaKeyPair(1024);
        using var unusedHandler = new StubHttpMessageHandler((_, _) => throw new InvalidOperationException("HTTP must not be called without valid credentials."));
        var validIssuer = new RecordingWorkloadAssertionIssuer("jwt");
        var nullIssuer = new RecordingWorkloadAssertionIssuer(null);

        BeginPartyErasure payload = new() { PartyId = "party-1", TenantId = "tenant-a", StartedAt = now, ExpectedRequestedAt = now, GracePeriodEndsAt = now };

        // Missing private key
        BoundWorkloadPartyErasureCommandSubmitter missingKey = CreateSubmitter(unusedHandler, null, clock, validIssuer);
        missingKey.AreCredentialsConfigured.ShouldBeFalse();
        (await missingKey.SubmitAndAwaitAsync("tenant-a", "party-1", nameof(BeginPartyErasure), payload, PartiesErasureWorkerOptions.DefaultPrincipalId, token))
            .ShouldBe(new PartyErasureCommandSubmissionResult(PartyErasureCommandOutcome.TransientFailure, CredentialsUnavailable: true));

        // Malformed private key
        BoundWorkloadPartyErasureCommandSubmitter malformedKey = CreateSubmitter(unusedHandler, "not-valid-base64!!!", clock, validIssuer);
        malformedKey.AreCredentialsConfigured.ShouldBeFalse();
        (await malformedKey.SubmitAndAwaitAsync("tenant-a", "party-1", nameof(BeginPartyErasure), payload, PartiesErasureWorkerOptions.DefaultPrincipalId, token))
            .CredentialsUnavailable.ShouldBeTrue();

        // Weak (<2048-bit) RSA key
        BoundWorkloadPartyErasureCommandSubmitter weakSubmitter = CreateSubmitter(unusedHandler, weakKey, clock, validIssuer);
        weakSubmitter.AreCredentialsConfigured.ShouldBeFalse();
        (await weakSubmitter.SubmitAndAwaitAsync("tenant-a", "party-1", nameof(BeginPartyErasure), payload, PartiesErasureWorkerOptions.DefaultPrincipalId, token))
            .CredentialsUnavailable.ShouldBeTrue();

        // Missing IWorkloadAssertionIssuer
        BoundWorkloadPartyErasureCommandSubmitter missingIssuer = CreateSubmitter(unusedHandler, validKey, clock, issuer: null);
        missingIssuer.AreCredentialsConfigured.ShouldBeFalse();
        (await missingIssuer.SubmitAndAwaitAsync("tenant-a", "party-1", nameof(BeginPartyErasure), payload, PartiesErasureWorkerOptions.DefaultPrincipalId, token))
            .CredentialsUnavailable.ShouldBeTrue();

        // Issuer returns null token -> fails closed with CredentialsUnavailable = true
        BoundWorkloadPartyErasureCommandSubmitter nullTokenSubmitter = CreateSubmitter(unusedHandler, validKey, clock, nullIssuer);
        PartyErasureCommandSubmissionResult nullTokenResult = await nullTokenSubmitter.SubmitAndAwaitAsync(
            "tenant-a", "party-1", nameof(BeginPartyErasure), payload, PartiesErasureWorkerOptions.DefaultPrincipalId, token);
        nullTokenResult.Outcome.ShouldBe(PartyErasureCommandOutcome.TransientFailure);
        nullTokenResult.CredentialsUnavailable.ShouldBeTrue();
    }

    private static BoundWorkloadPartyErasureCommandSubmitter CreateSubmitter(
        HttpMessageHandler handler,
        string? privateKey,
        TimeProvider clock,
        IWorkloadAssertionIssuer? issuer)
    {
        Dictionary<string, string?> configValues = new(StringComparer.Ordinal)
        {
            ["Authentication:WorkloadIssuer:Workload"] = "parties",
            ["Authentication:Workload:EventStoreAudience"] = "eventstore",
        };
        if (privateKey is not null)
        {
            configValues["Authentication:BoundStreamRead:PrivateKey"] = privateKey;
        }

        IConfiguration config = new ConfigurationBuilder()
            .AddInMemoryCollection(configValues)
            .Build();

        IHttpClientFactory clientFactory = Substitute.For<IHttpClientFactory>();
        clientFactory.CreateClient(BoundWorkloadPartyErasureCommandSubmitter.HttpClientName)
            .Returns(_ => new HttpClient(handler, disposeHandler: false) { BaseAddress = new Uri("http://localhost:3500") });

        IOptionsMonitor<PartiesErasureWorkerOptions> options = Substitute.For<IOptionsMonitor<PartiesErasureWorkerOptions>>();
        options.CurrentValue.Returns(new PartiesErasureWorkerOptions
        {
            CommandStatusPollInterval = TimeSpan.FromMilliseconds(100),
            CommandStatusTimeout = TimeSpan.FromSeconds(5),
        });

        return new BoundWorkloadPartyErasureCommandSubmitter(clientFactory, config, clock, options, issuer);
    }

    private static (string PrivateKeyPkcs8Base64, string PublicKeySpkiBase64) CreateRsaKeyPair(int keySizeBits)
    {
        using RSA rsa = RSA.Create(keySizeBits);
        return (
            Convert.ToBase64String(rsa.ExportPkcs8PrivateKey()),
            Convert.ToBase64String(rsa.ExportSubjectPublicKeyInfo()));
    }

    private static HttpResponseMessage JsonResponse<T>(HttpStatusCode statusCode, T payload)
        => new(statusCode)
        {
            Content = JsonContent.Create(payload, options: s_webJsonOptions),
        };

    private static async Task WaitUntilAsync(Func<bool> predicate, CancellationToken token)
    {
        for (int attempt = 0; attempt < 200; attempt++)
        {
            if (predicate())
            {
                return;
            }

            await Task.Delay(5, token).ConfigureAwait(false);
        }

        predicate().ShouldBeTrue("Timed out waiting for async poll turn.");
    }

    private sealed record CapturedHttpCall(
        HttpMethod Method,
        string PathAndQuery,
        string? WorkloadAssertion,
        string? Proof,
        string? Body);

    private sealed class RecordingWorkloadAssertionIssuer(string? token) : IWorkloadAssertionIssuer
    {
        public bool CanBindResources => true;

        public List<WorkloadAssertionRequest> Requests { get; } = [];

        public ValueTask<string?> IssueAsync(WorkloadAssertionRequest request, CancellationToken cancellationToken = default)
        {
            Requests.Add(request);
            return ValueTask.FromResult(token);
        }
    }

    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => handler(request, cancellationToken);
    }
}
