using System.Net.Http.Headers;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;

using Hexalith.Parties.Client;
using Hexalith.Parties.Client.Abstractions;
using Hexalith.Parties.Contracts;
using Hexalith.Parties.Contracts.Commands;
using Hexalith.Parties.Contracts.Queries;
using Microsoft.Extensions.Options;

// Private pipe protocol. Never print diagnostic text or exceptions from the installation.
try
{
    var json = PartiesJsonOptions.Default;
    object Identity(Assembly assembly)
    {
        string path = assembly.Location;
        if (path != Path.Combine(AppContext.BaseDirectory, assembly.GetName().Name + ".dll"))
            throw new InvalidDataException();
        return new { name = assembly.FullName, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))) };
    }

    var loaded = new
    {
        client = Identity(typeof(HttpPartiesIdentityClient).Assembly),
        contracts = Identity(typeof(VerifyPartyCaller).Assembly),
        runtime = Environment.Version.ToString(),
    };
    if (args is ["inspect"])
    {
        Console.WriteLine(JsonSerializer.Serialize(loaded));
        return 0;
    }

    if (args.Length != 0 || !Console.IsInputRedirected || !Console.IsOutputRedirected) return 1;
    using var input = JsonDocument.Parse(await Console.In.ReadLineAsync() ?? "");
    var root = input.RootElement;
    string Get(string name) => root.GetProperty(name).GetString()!;
    if (!JsonElement.DeepEquals(root.GetProperty("loaded"), JsonSerializer.SerializeToElement(loaded))) return 1;
    string tenant = Get("tenant");
    string operation = Get("operation");
    var payload = root.GetProperty("payload");
    T Read<T>() => payload.Deserialize<T>(json)!;
    var origin = new Uri(Get("gateway"));
    if (origin.Scheme != "https" || origin.AbsolutePath != "/" || origin.UserInfo.Length != 0) return 1;
    using var handler = new GatewayTrace(Get("certificate"), operation == "Hint" ? Get("hint") : null,
        root.GetProperty("wireTenant").GetString(), root.GetProperty("wireTarget").GetString());
    using var http = new HttpClient(handler) { BaseAddress = origin, Timeout = TimeSpan.FromSeconds(25) };
    if (Get("credential") == "workload")
        http.DefaultRequestHeaders.Add("X-Hexalith-Workload-Assertion", Get("ticket"));
    else
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Get("ticket"));
    http.DefaultRequestHeaders.Add("X-Qualification-Nonce", Get("nonce"));
    IPartiesIdentityClient client = new HttpPartiesIdentityClient(http);
    object result;
    try
    {
        result = operation switch
        {
            "Provision" => await client.ProvisionAgentPartyAsync(tenant, Read<ProvisionAgentParty>()),
            "Create" => await new HttpPartiesCommandClient(http, Options.Create(new PartiesClientOptions { Tenant = tenant }))
                .CreatePartyAsync(Read<CreateParty>(), CancellationToken.None),
            "Establish" => await client.SubmitCurrentBindingAsync(tenant, Read<EstablishHumanActorBinding>()),
            "Rebind" => await client.SubmitCurrentBindingAsync(tenant, Read<RebindHumanActorBinding>()),
            "Revoke" => await client.SubmitCurrentBindingAsync(tenant, Read<RevokeHumanActorBinding>()),
            "Caller" => await client.VerifyPartyCallerAsync(tenant, Read<VerifyPartyCaller>()),
            "Candidate" or "Hint" => await client.ResolvePredefinedApproverAsync(tenant, Read<ResolvePredefinedApprover>()),
            "History" => await client.ResolveHumanActorBindingAtAsync(tenant, Read<ResolveHumanActorBindingAt>()),
            _ => throw new InvalidDataException(),
        };
    }
    catch (PartiesClientException e) when (e.Status == handler.Status && e.Status is 403 or 409 or 422)
    {
        result = new { outcome = "Rejected" };
    }
    catch (HttpRequestException) when (operation == "Provision" && handler.Status == 0)
    {
        result = new { outcome = "Disconnected" };
    }

    handler.CheckResponse(result, tenant, operation);
    Console.WriteLine(JsonSerializer.Serialize(new { loaded, handler.Delivery, handler.Status, handler.RequestHash, result }, json));
    return 0;
}
catch
{
    return 1;
}
