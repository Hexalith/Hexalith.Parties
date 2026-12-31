using System.Text;
using System.Net.Security;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

using Hexalith.Parties.Contracts;

/// <summary>Bind the public client result to one authenticated HTTP exchange.</summary>
internal sealed class GatewayTrace(string certificate, string? hint, string? wireTenant, string? wireTarget) : DelegatingHandler(new HttpClientHandler
{
    AllowAutoRedirect = false,
    UseCookies = false,
    UseProxy = false,
    ServerCertificateCustomValidationCallback = (_, peer, _, errors) =>
        errors == SslPolicyErrors.None && peer?.GetCertHashString(HashAlgorithmName.SHA256).ToLowerInvariant() == certificate,
})
{
    private JsonElement _response;
    private bool _current;
    private bool _captured;
    internal string? Delivery { get; private set; }
    internal string? RequestHash { get; private set; }
    internal int Status { get; private set; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        if (Delivery != null || request.Method != HttpMethod.Post) throw new InvalidDataException();
        var body = JsonNode.Parse(await request.Content!.ReadAsStringAsync(token))!;
        _current = request.Headers.TryGetValues("X-Correlation-ID", out var ids);
        Delivery = _current ? ids!.Single() : body["messageId"]?.GetValue<string>() ?? request.Headers.GetValues("X-Qualification-Nonce").Single();
        if (hint != null || wireTenant != null || wireTarget != null)
        {
            // Exercise the gateway's own scope checks after the client validates its correct original intent.
            if (hint != null) body["payload"]!["actorId"] = hint;
            if (wireTenant != null) body["tenant"] = wireTenant;
            if (wireTarget != null) body["aggregateId"] = wireTarget;
            request.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
        }

        RequestHash = Convert.ToHexStringLower(SHA256.HashData(await request.Content.ReadAsByteArrayAsync(token)));
        var response = await base.SendAsync(request, token);
        Status = (int)response.StatusCode;
        byte[] bytes = await response.Content.ReadAsByteArrayAsync(token);
        if (bytes.Length != 0)
        {
            using var doc = JsonDocument.Parse(bytes, new JsonDocumentOptions { AllowDuplicateProperties = false });
            _response = doc.RootElement.Clone();
        }
        _captured = true;
        return response;
    }

    internal void CheckResponse(object result, string tenant, string operation)
    {
        if (Delivery == null || Status != 0 && !_captured) throw new InvalidDataException();
        if (Status is 403 or 409 or 422)
        {
            if (Status == 403 && _response.ValueKind != JsonValueKind.Undefined
                && (_response.GetProperty("status").GetInt32() != Status
                    || _response.TryGetProperty("tenantId", out var scope) && scope.GetString() != (wireTenant ?? tenant)))
                throw new InvalidDataException();
            if (Status != 403)
            {
                string expected = operation switch
                {
                    "Create" => "CompositeOperationConflict",
                    "Provision" => "AgentPartyProvisioningRejected",
                    _ => "HumanActorBindingRejected",
                };
                if (_response.GetProperty("rejectionType").GetString()?.Split('.').Last() != expected
                    || _response.GetProperty("tenantId").GetString() != tenant
                    || _response.GetProperty("status").GetInt32() != Status) throw new InvalidDataException();
            }
            if (_response.ValueKind != JsonValueKind.Undefined && _response.EnumerateObject().Any(p =>
                p.Name is not ("status" or "title" or "type" or "correlationId" or "detail" or "instance"
                    or "tenantId" or "reasonCode" or "rejectionType" or "correctiveAction") ||
                p.Value.ValueKind is not (JsonValueKind.String or JsonValueKind.Number))) throw new InvalidDataException();
        }
        else if (Status != 0)
        {
            bool history = operation == "History";
            bool current = operation is "Caller" or "Candidate" or "Hint";
            if (_current != current) throw new InvalidDataException();
            JsonElement value;
            if (current || history)
            {
                if (!_response.GetProperty("success").GetBoolean()
                    || current && _response.GetProperty("correlationId").GetString() != Delivery
                    || _response.EnumerateObject().Any(p => p.Name switch
                    {
                        "payload" or "success" or "correlationId" => false,
                        "errorMessage" => p.Value.ValueKind != JsonValueKind.Null,
                        "metadata" => p.Value.ValueKind != JsonValueKind.Null && !(history && SafeHistoryMetadata(p.Value)),
                        _ => true,
                    })) throw new InvalidDataException();
                value = _response.GetProperty("payload");
            }
            else
            {
                if (_response.EnumerateObject().Any(p => p.Name is not ("correlationId" or "messageId" or "resultPayload")
                    && !(p.Name == "resultPayloadOmissionReason" && p.Value.ValueKind == JsonValueKind.Null)))
                    throw new InvalidDataException();
                value = _response.GetProperty("resultPayload");
            }
            if (!JsonElement.DeepEquals(value, JsonSerializer.SerializeToElement(result, result.GetType(), PartiesJsonOptions.Default)))
                throw new InvalidDataException();
        }
    }

    private static bool SafeHistoryMetadata(JsonElement metadata) => metadata.EnumerateObject().All(p => p.Name switch
    {
        "isStale" or "isDegraded" or "isNotModified" => p.Value.ValueKind is JsonValueKind.Null or JsonValueKind.False,
        "provenance" => p.Value.GetString() is "Unknown" or "HandlerComputed",
        "lifecycle" => p.Value.GetString() == "Unknown",
        "servedAt" => p.Value.GetDateTimeOffset().Offset == TimeSpan.Zero,
        "warningCodes" => p.Value.ValueKind == JsonValueKind.Null || p.Value.GetArrayLength() == 0,
        "eTag" or "projectionVersion" or "paging" => p.Value.ValueKind == JsonValueKind.Null,
        _ => false,
    });
}
