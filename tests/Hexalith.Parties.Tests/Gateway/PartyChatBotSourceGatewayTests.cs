using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;

using Hexalith.EventStore.Client.Gateway;
using Hexalith.EventStore.Contracts.Streams;
using Hexalith.EventStore.ServiceDefaults.Authentication;
using Hexalith.Parties.Authorization;

using Microsoft.Extensions.Configuration;

using NSubstitute;

using Shouldly;

namespace Hexalith.Parties.Tests.Gateway;

public sealed class PartyChatBotSourceGatewayTests
{
    [Fact]
    public async Task ShouldSendAnEventStoreProofForTheExactPartyBesideTheWorkloadAssertion()
    {
        using RSA rsa = RSA.Create(2048);
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Authentication:BoundStreamRead:PrivateKey"] = Convert.ToBase64String(rsa.ExportPkcs8PrivateKey()),
        }).Build();
        DateTimeOffset now = DateTimeOffset.UtcNow;
        TimeProvider clock = Substitute.For<TimeProvider>();
        clock.GetUtcNow().Returns(now);
        IWorkloadAssertionIssuer issuer = Substitute.For<IWorkloadAssertionIssuer>();
        issuer.IssueAsync(new WorkloadAssertionRequest("eventstore", "eventstore:stream-read"), Arg.Any<CancellationToken>())
            .Returns("test-assertion");
        var request = new StreamReadRequest("tenant-alpha", "party", "actor-alpha");
        using var handler = new StreamHandler();
        using var http = new HttpClient(handler) { BaseAddress = new Uri("http://localhost/") };
        var gateway = new PartyChatBotSourceGateway(http, issuer, configuration, clock);

        _ = await gateway.ReadStreamAsync(request, TestContext.Current.CancellationToken);

        string publicKey = Convert.ToBase64String(rsa.ExportSubjectPublicKeyInfo());
        BoundStreamReadProof.Verify(handler.Proof, request, "parties", publicKey, now).ShouldBeTrue();
        BoundStreamReadProof.Verify(handler.Proof, request with { AggregateId = "other" }, "parties", publicKey, now).ShouldBeFalse();
    }

    private sealed class StreamHandler : HttpMessageHandler
    {
        public string? Proof { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage message, CancellationToken cancellationToken)
        {
            message.Headers.GetValues(EventStoreWorkloadAuthenticationDefaults.AssertionHeaderName).Single().ShouldBe("test-assertion");
            Proof = message.Headers.GetValues(BoundStreamReadProof.HeaderName).Single();
            StreamReadRequest request = (await message.Content!.ReadFromJsonAsync<StreamReadRequest>(cancellationToken).ConfigureAwait(false)).ShouldNotBeNull();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new StreamReadPage(request.Tenant, request.Domain, request.AggregateId, [],
                    new StreamReadMetadata(0, null, null, 0, 0, false, null))),
            };
        }
    }
}
