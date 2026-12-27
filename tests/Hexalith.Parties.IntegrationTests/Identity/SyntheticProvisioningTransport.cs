using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Hexalith.EventStore.Contracts.Commands;
using Hexalith.Parties.Contracts;
using Hexalith.Parties.Contracts.Commands;

using Shouldly;

namespace Hexalith.Parties.IntegrationTests.Identity;

/// <summary>Exchanges the public v1 command and acknowledgement entirely in process.</summary>
internal sealed class SyntheticProvisioningTransport(Func<CommandEnvelope, Task<JsonElement?>> deliver) : HttpMessageHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.Method.ShouldBe(HttpMethod.Post);
        request.RequestUri!.AbsolutePath.ShouldBe("/api/v1/commands");
        var submission = (await request.Content!.ReadFromJsonAsync<SubmitCommandRequest>(PartiesJsonOptions.Default, cancellationToken).ConfigureAwait(false))!;
        submission.CommandType.ShouldBe(typeof(ProvisionAgentParty).FullName);
        submission.Domain.ShouldBe("party");
        submission.CorrelationId.ShouldBe(submission.MessageId);
        submission.IdempotencyKey.ShouldBeNull();
        submission.Extensions.ShouldBeNull();
        var command = new CommandEnvelope(submission.MessageId, submission.Tenant, submission.Domain, submission.AggregateId,
            submission.CommandType, JsonSerializer.SerializeToUtf8Bytes(submission.Payload), submission.CorrelationId!,
            null, "pending-admission", []);
        JsonElement? payload = await deliver(command).ConfigureAwait(false);
        return new HttpResponseMessage(HttpStatusCode.Accepted)
        {
            Content = JsonContent.Create(new SubmitCommandResponse(command.CorrelationId, payload, command.MessageId),
                options: PartiesJsonOptions.Default),
        };
    }
}
