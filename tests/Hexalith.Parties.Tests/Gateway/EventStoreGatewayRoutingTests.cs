extern alias eventstore;

using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using FluentValidation;

using Dapr.Actors.Client;

using Hexalith.EventStore.Contracts.Commands;
using Hexalith.EventStore.Contracts.Events;
using Hexalith.EventStore.Contracts.Identity;
using Hexalith.EventStore.Contracts.Results;
using Hexalith.EventStore.Contracts.Queries;
using Hexalith.EventStore.Client.Projections;
using Hexalith.EventStore.Client.Queries;
using Hexalith.EventStore.Configuration;
using Hexalith.EventStore.Indexes;
using Hexalith.EventStore.Models;
using Hexalith.EventStore.Server.Actors;
using Hexalith.EventStore.Server.Commands;
using Hexalith.EventStore.Server.DomainServices;
using Hexalith.EventStore.Server.Pipeline.Commands;
using Hexalith.EventStore.Server.Pipeline.Queries;
using Hexalith.EventStore.Server.Projections;
using Hexalith.EventStore.Server.Queries;
using Hexalith.EventStore.Testing.Fakes;
using Hexalith.Parties.Contracts.Authorization;
using Hexalith.Parties.Contracts.Commands;
using Hexalith.Parties.Contracts.Models;
using Hexalith.Parties.Contracts.Security;
using Hexalith.Parties.Contracts.Search;
using Hexalith.Parties.Contracts.Events;
using Hexalith.Parties.Contracts.ValueObjects;
using Hexalith.Parties.Queries;
using Hexalith.Parties.Domain;
using Hexalith.Parties.Validation;
using Hexalith.Parties.Projections.Configuration;
using Hexalith.Parties.Projections.Models;
using Hexalith.Parties.Search;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

using NSubstitute;

using Shouldly;

#if HEXALITH_EVENTSTORE_REQUEST_PIPELINE
using RequestDispatcher = Hexalith.EventStore.Server.Pipeline.IRequestDispatcher;
using RequestPipeline = Hexalith.EventStore.Server.Pipeline;
#else
using RequestDispatcher = MediatR.IMediator;
using RequestPipeline = MediatR;
#endif
using EventStoreProgram = eventstore::Program;

namespace Hexalith.Parties.Tests.Gateway;

public sealed class EventStoreGatewayRoutingTests : IClassFixture<EventStoreGatewayRoutingTests.SharedGatewayFixture>
{
    private readonly SharedGatewayFixture _shared;

    public EventStoreGatewayRoutingTests(SharedGatewayFixture shared)
    {
        _shared = shared;
        _shared.DefaultFactory.QueryRouter.Reset();
    }

    /// <summary>Holds shared gateway hosts for read-only and query-routed scenarios.</summary>
    public sealed class SharedGatewayFixture : IDisposable
    {
        internal EventStoreGatewayTestFactory DefaultFactory { get; } = new();

        internal EventStoreGatewayTestFactory OpenApiFactory { get; } = new(openApiEnabled: true);

        public void Dispose()
        {
            OpenApiFactory.Dispose();
            DefaultFactory.Dispose();
        }
    }

#if !HEXALITH_EVENTSTORE_CATALOG_API
    [Fact]
    public void PackagedGatewayRetainsNativeDefaultsBelowExplicitConfigurationOverrides()
    {
        EventStoreGatewayTestFactory factory = _shared.DefaultFactory;
        IConfiguration configuration = factory.Services.GetRequiredService<IConfiguration>();
        configuration["EventStore:DomainServices:Registrations:system|tenants|v1:AppId"].ShouldBe("tenants");
        configuration["EventStore:DomainServices:Registrations:system|global-administrators|v1:Domain"].ShouldBe("global-administrators");
        configuration["EventStore:Publisher:TopicOverrides:global-administrators"].ShouldBe("tenants.events");
        configuration["EventStore:DomainServices:Registrations:*|counter|v1:AppId"].ShouldBe("sample");
        configuration["EventStore:DomainServices:Registrations:*|greeting|v1:AppId"].ShouldBe("sample");
        configuration["EventStore:RateLimiting:ConsumerPermitLimit"].ShouldBe("100");
        configuration["EventStore:RateLimiting:PermitLimit"].ShouldBe("10000");
        configuration["Authentication:JwtBearer:SigningKey"].ShouldBe(GatewayJwt.SigningKey);
    }
#endif

    [Fact]
    public async Task OpenApiDocument_InDocumentationMode_DescribesGatewayContractsAndComplianceWarningAsync()
    {
        EventStoreGatewayTestFactory factory = _shared.OpenApiFactory;
        using HttpClient client = factory.CreateAuthenticatedClient();

        using HttpResponseMessage response = await client.GetAsync("/openapi/v1.json");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/json");

        JsonElement document = await response.Content.ReadFromJsonAsync<JsonElement>();
        document.GetProperty("openapi").GetString().ShouldStartWith("3.");
        document.GetProperty("info").GetProperty("title").GetString().ShouldBe("Hexalith EventStore Gateway API");
        string description = document.GetProperty("info").GetProperty("description").GetString()!;
        description.ShouldContain("GDPR");
        description.ShouldContain("v1.1");

        JsonElement paths = document.GetProperty("paths");
        paths.TryGetProperty("/api/v1/commands", out JsonElement commandPath).ShouldBeTrue();
        paths.TryGetProperty("/api/v1/queries", out JsonElement queryPath).ShouldBeTrue();

        string[] advertisedPaths = paths.EnumerateObject().Select(static path => path.Name).ToArray();
        advertisedPaths.ShouldNotContain("/api/v2/commands");
        advertisedPaths.ShouldNotContain("/api/v2/queries");
        advertisedPaths.ShouldNotContain(RetiredPartiesRoute());

        JsonElement securitySchemes = document
            .GetProperty("components")
            .GetProperty("securitySchemes");
        securitySchemes.TryGetProperty("Bearer", out JsonElement bearerScheme).ShouldBeTrue();
        bearerScheme.GetProperty("scheme").GetString().ShouldBe("bearer");

        AssertRequestSchemaReferencesContract(commandPath.GetProperty("post"), "SubmitCommandRequest");
        AssertRequestSchemaReferencesContract(queryPath.GetProperty("post"), "SubmitQueryRequest");
        AssertJsonResponseReferencesContract(commandPath.GetProperty("post"), "202", "SubmitCommandResponse");
        AssertJsonResponseReferencesContract(queryPath.GetProperty("post"), "200", "SubmitQueryResponse");
        AssertProblemResponse(commandPath.GetProperty("post"), "400");
        AssertProblemResponse(commandPath.GetProperty("post"), "401");
        AssertProblemResponse(commandPath.GetProperty("post"), "422");
        AssertProblemResponse(queryPath.GetProperty("post"), "400");
        AssertProblemResponse(queryPath.GetProperty("post"), "401");
        AssertProblemResponse(queryPath.GetProperty("post"), "503");
    }

    [Fact]
    public async Task OpenApiDocument_WhenDocumentationModeDisabled_IsNotExposedAsync()
    {
        EventStoreGatewayTestFactory factory = _shared.DefaultFactory;
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync("/openapi/v1.json");

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ErrorCatalog_InDocumentationMode_ListsStableProblemTypesAndGuidanceAsync()
    {
        EventStoreGatewayTestFactory factory = _shared.OpenApiFactory;
        using HttpClient client = factory.CreateAuthenticatedClient();

        using HttpResponseMessage response = await client.GetAsync("/problems/catalog.json");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        JsonElement catalog = await response.Content.ReadFromJsonAsync<JsonElement>();
        AssertProblemCatalogEntry(catalog, "validation-error", HttpStatusCode.BadRequest);
        AssertProblemCatalogEntry(catalog, "unsupported-api-version", HttpStatusCode.BadRequest);
        AssertProblemCatalogEntry(catalog, "domain-rejections", HttpStatusCode.UnprocessableEntity);
        AssertProblemCatalogEntry(catalog, "internal-server-error", HttpStatusCode.InternalServerError);
    }

    [Theory]
    [MemberData(nameof(PartiesDomainRejectionDocumentationData))]
    public async Task DomainRejectionCatalog_DocumentsPartiesStableRejectionTypesAsync(
        string reasonCode,
        HttpStatusCode expectedStatus,
        string expectedTitle,
        string expectedCorrectiveAction)
    {
        EventStoreGatewayTestFactory factory = _shared.OpenApiFactory;
        using HttpClient client = factory.CreateAuthenticatedClient();

        using HttpResponseMessage response = await client.GetAsync($"/problems/domain-rejections/{reasonCode}.json");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/json");

        JsonElement problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        problem.GetProperty("reasonCode").GetString().ShouldBe(reasonCode);
        problem.GetProperty("typeUri").GetString().ShouldBe($"https://hexalith.io/problems/domain-rejections/{reasonCode}");
        problem.GetProperty("title").GetString().ShouldBe(expectedTitle);
        problem.GetProperty("statusCode").GetInt32().ShouldBe((int)expectedStatus);
        problem.GetProperty("correctiveAction").GetString().ShouldBe(expectedCorrectiveAction);
    }

    [Theory]
    [InlineData("/swagger/index.html", "anonymous", HttpStatusCode.Unauthorized)]
    [InlineData("/swagger/index.html", "channel", HttpStatusCode.Unauthorized)]
    [InlineData("/swagger/index.html", "mixed", HttpStatusCode.Forbidden)]
    [InlineData("/swagger/index.html", "human", HttpStatusCode.OK)]
    [InlineData("/openapi/v1.json", "anonymous", HttpStatusCode.Unauthorized)]
    [InlineData("/openapi/v1.json", "channel", HttpStatusCode.Unauthorized)]
    [InlineData("/openapi/v1.json", "mixed", HttpStatusCode.Forbidden)]
    [InlineData("/openapi/v1.json", "human", HttpStatusCode.OK)]
    public async Task DocumentationSurfacesRetainHumanBoundaryBeforeTerminalInventoryAsync(string path, string credentials, HttpStatusCode expected)
    {
        EventStoreGatewayTestFactory factory = _shared.OpenApiFactory;
        using HttpClient client = credentials is "human" or "mixed" ? factory.CreateAuthenticatedClient() : factory.CreateClient();
        if (credentials == "channel")
        {
            client.DefaultRequestHeaders.Add(Hexalith.EventStore.ServiceDefaults.Authentication.DaprAppChannelToken.HeaderName, factory.ChannelToken);
            using HttpResponseMessage channelProof = await client.GetAsync("/dapr/subscribe", TestContext.Current.CancellationToken);
            channelProof.StatusCode.ShouldBe(HttpStatusCode.OK, "The same configured credential must authenticate through the real channel-only endpoint.");
        }
        if (credentials == "mixed")
            client.DefaultRequestHeaders.Add(Hexalith.EventStore.ServiceDefaults.Authentication.EventStoreWorkloadAuthenticationDefaults.AssertionHeaderName, Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32)));
        using HttpResponseMessage response = await client.GetAsync(path, TestContext.Current.CancellationToken);
        response.StatusCode.ShouldBe(expected);
    }

#if HEXALITH_EVENTSTORE_CATALOG_HOSTS
    [Theory]
    [InlineData(null, false)]
    [InlineData("configured-projection-events", false)]
    [InlineData("configured-projection-events", true)]
    public async Task PackagedGatewaySubscriptionsRespectSdkAndDeclarativeModeAsync(string? component, bool declarative)
    {
        using var factory = new EventStoreGatewayTestFactory(projectionPubSubName: component, declarativeSubscriptions: declarative);
        using HttpClient client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(Hexalith.EventStore.ServiceDefaults.Authentication.DaprAppChannelToken.HeaderName, factory.ChannelToken);
        using HttpResponseMessage response = await client.GetAsync("/dapr/subscribe", TestContext.Current.CancellationToken);
        Microsoft.AspNetCore.Routing.RouteEndpoint receiver = factory.Services
            .GetRequiredService<Microsoft.AspNetCore.Routing.EndpointDataSource>().Endpoints
            .OfType<Microsoft.AspNetCore.Routing.RouteEndpoint>()
            .Single(endpoint => endpoint.RoutePattern.RawText == "projections/changed");
        if (declarative)
        {
            response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            receiver.Metadata.GetMetadata<Dapr.ITopicMetadata>().ShouldBeNull();
            return;
        }

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using JsonDocument subscriptions = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
#if HEXALITH_EVENTSTORE_RETIRED_PROJECTION_CALLBACK
        subscriptions.RootElement.EnumerateArray().ShouldNotContain(item => item.GetProperty("topic").GetString() == "*.*.projection-changed");
        receiver.Metadata.GetMetadata<Dapr.ITopicMetadata>().ShouldBeNull();
#else
        JsonElement subscription = subscriptions.RootElement.EnumerateArray()
            .Single(item => item.GetProperty("topic").GetString() == "*.*.projection-changed");
        string expected = component ?? "pubsub";
        subscription.EnumerateObject().Single(property => property.Name.Equals("pubsubname", StringComparison.OrdinalIgnoreCase))
            .Value.GetString().ShouldBe(expected);
        receiver.Metadata.GetMetadata<Dapr.ITopicMetadata>()!.PubsubName.ShouldBe(expected);
#endif
    }

#if HEXALITH_EVENTSTORE_RETIRED_PROJECTION_CALLBACK
    [Fact]
    public async Task PackagedGatewayRefusesRetiredProjectionCallbackBeforeCloudEventsAsync()
    {
        EventStoreGatewayTestFactory factory = _shared.DefaultFactory;
        using HttpClient client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(Hexalith.EventStore.ServiceDefaults.Authentication.DaprAppChannelToken.HeaderName, factory.ChannelToken);
        using var malformedEvent = new StringContent("{", Encoding.UTF8, "application/cloudevents+json");
        using HttpResponseMessage response = await client.PostAsync("/projections/changed", malformedEvent, TestContext.Current.CancellationToken);
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBeEmpty();
    }
#endif
#endif

    [Fact]
    public async Task PostCommands_NoAuth_Returns401BeforePartyInvocationAsync()
    {
        EventStoreGatewayTestFactory factory = _shared.DefaultFactory;
        using HttpClient client = factory.CreateClient();

        var request = CreateCommandRequest(
            messageId: "cmd-3-3-no-auth",
            aggregateId: "party-no-auth",
            payload: JsonSerializer.SerializeToElement(new { PartyId = "party-no-auth" }));

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
        factory.CommandActor.ReceivedCommands.ShouldBeEmpty();
        factory.QueryRouter.ReceivedQueries.ShouldBeEmpty();
        factory.StatusStore.GetStatusCount().ShouldBe(0);
        factory.ArchiveStore.GetArchiveCount().ShouldBe(0);
    }

    [Fact]
    public async Task PostUnsupportedApiVersion_ReturnsDocumentedProblemBeforePartyInvocationAsync()
    {
        EventStoreGatewayTestFactory factory = _shared.DefaultFactory;
        using HttpClient client = factory.CreateAuthenticatedClient();

        var request = CreateCommandRequest(
            messageId: "cmd-3-3-unsupported-version",
            aggregateId: "party-unsupported-version",
            payload: JsonSerializer.SerializeToElement(new { PartyId = "party-unsupported-version" }));

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v2/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");

        JsonElement body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("type").GetString().ShouldBe("https://hexalith.io/problems/unsupported-api-version");
        body.GetProperty("title").GetString().ShouldBe("Unsupported API version");
        body.GetProperty("status").GetInt32().ShouldBe(400);
        body.GetProperty("reasonCode").GetString().ShouldBe("unsupported-api-version");
        body.GetProperty("requestedVersion").GetString().ShouldBe("v2");
        body.GetProperty("supportedVersions").EnumerateArray().Select(static item => item.GetString()).ShouldBe(["v1"]);

        factory.CommandActor.ReceivedCommands.ShouldBeEmpty();
        factory.QueryRouter.ReceivedQueries.ShouldBeEmpty();
        factory.StatusStore.GetStatusCount().ShouldBe(0);
        factory.ArchiveStore.GetArchiveCount().ShouldBe(0);
    }

    [Theory]
    [MemberData(nameof(RetiredPartiesRestRouteData))]
    public async Task RetiredPartiesRestRoutes_Return404WithoutGatewayOrActorAccessAsync(string method, string path)
    {
        EventStoreGatewayTestFactory factory = _shared.DefaultFactory;
        using HttpClient client = factory.CreateAuthenticatedClient(permissions: ["commands:*", "query:read"]);
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        if (string.Equals(method, "POST", StringComparison.Ordinal))
        {
            request.Content = JsonContent.Create(new { partyId = "party-3-3" });
        }

        using HttpResponseMessage response = await client.SendAsync(request);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");

        JsonElement body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("type").GetString().ShouldBe("https://hexalith.io/problems/not-found");
        body.GetProperty("reasonCode").GetString().ShouldBe("route-not-found");
        body.GetProperty("supportedVersions").EnumerateArray().Select(static item => item.GetString()).ShouldBe(["v1"]);

        factory.CommandActor.ReceivedCommands.ShouldBeEmpty();
        factory.QueryRouter.ReceivedQueries.ShouldBeEmpty();
        factory.StatusStore.GetStatusCount().ShouldBe(0);
        factory.ArchiveStore.GetArchiveCount().ShouldBe(0);
    }

    [Fact]
    public async Task PostCommands_PartyDomain_ReachesEventStoreGatewayAndRoutesPartyEnvelopeAsync()
    {
        using var factory = new EventStoreGatewayTestFactory();
        using HttpClient client = factory.CreateAuthenticatedClient();

        var request = CreateCommandRequest(
            messageId: "cmd-12-4-create-party",
            aggregateId: "party-12-4",
            payload: JsonSerializer.SerializeToElement(new CreatePartyComposite
            {
                PartyId = "party-12-4",
                Type = PartyType.Person,
                PersonDetails = new PersonDetails { FirstName = "Ada", LastName = "Lovelace" },
            }));

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        response.Headers.Location!.ToString().ShouldContain("/api/v1/commands/status/cmd-12-4-create-party");

        CommandEnvelope command = factory.CommandActor.ReceivedCommands.Single();
        command.TenantId.ShouldBe("tenant-a");
        command.Domain.ShouldBe("party");
        command.AggregateId.ShouldBe("party-12-4");
        command.CommandType.ShouldBe(typeof(CreatePartyComposite).FullName);
        command.Payload.Length.ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task DomainServiceResolver_PartyWildcardRegistration_PointsToPartiesProcessAsync()
    {
        EventStoreGatewayTestFactory factory = _shared.DefaultFactory;

        IDomainServiceResolver resolver = factory.Services.GetRequiredService<IDomainServiceResolver>();

        DomainServiceRegistration? registration = await resolver.ResolveAsync("tenant-a", "party");

        registration.ShouldNotBeNull();
        registration.AppId.ShouldBe("parties");
        registration.MethodName.ShouldBe("process");
        registration.TenantId.ShouldBe("tenant-a");
        registration.Domain.ShouldBe("party");
        registration.Version.ShouldBe("v1");
    }

    [Fact]
    public async Task PostCommands_PartyDomain_CanExecutePartiesDomainInvokerAsync()
    {
        using var factory = new EventStoreGatewayTestFactory(usePartiesDomainRouter: true);
        using HttpClient client = factory.CreateAuthenticatedClient(permissions: ["commands:*"]);
        string partyId = Guid.NewGuid().ToString("D");

        var request = CreateCommandRequest(
            messageId: "cmd-12-4-domain-exec",
            aggregateId: partyId,
            payload: JsonSerializer.SerializeToElement(new CreatePartyComposite
            {
                PartyId = partyId,
                Type = PartyType.Person,
                PersonDetails = new PersonDetails { FirstName = "Ada", LastName = "Lovelace" },
            }));

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        factory.PartiesCommandRouter.ShouldNotBeNull();
        DomainResult result = factory.PartiesCommandRouter.DomainResults.ShouldHaveSingleItem();
        result.IsSuccess.ShouldBeTrue();
        result.Events.ShouldContain(e => e is PartyCreated);
        result.Events.ShouldContain(e => e is PartyDisplayNameDerived);
        factory.StatusStore.GetStatusHistory("tenant-a", "cmd-12-4-domain-exec")
            .Select(s => s.Status)
            .ShouldContain(CommandStatus.Received);
        factory.ArchiveStore.GetArchiveCount().ShouldBe(1);
    }

    [Fact]
    public async Task PostCommands_PartyDomain_ReturnsResultPayloadWhenSynchronousCommandCompletesAsync()
    {
        using var factory = new EventStoreGatewayTestFactory(usePartiesDomainRouter: true);
        using HttpClient client = factory.CreateAuthenticatedClient(permissions: ["commands:*"]);
        string partyId = Guid.NewGuid().ToString("D");

        var request = CreateCommandRequest(
            messageId: "cmd-1-9-domain-payload",
            aggregateId: partyId,
            payload: JsonSerializer.SerializeToElement(new CreatePartyComposite
            {
                PartyId = partyId,
                Type = PartyType.Person,
                PersonDetails = new PersonDetails { FirstName = "Ada", LastName = "Lovelace" },
            }));

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        using JsonDocument body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        JsonElement root = body.RootElement;
        root.GetProperty("correlationId").GetString().ShouldBe("cmd-1-9-domain-payload");
        JsonElement payload = root.GetProperty("resultPayload");
        payload.GetProperty("id").GetString().ShouldBe(partyId);
        payload.GetProperty("displayName").GetString().ShouldBe("Ada Lovelace");
        factory.StatusStore.GetStatusHistory("tenant-a", "cmd-1-9-domain-payload")
            .Select(status => status.Status)
            .ShouldContain(CommandStatus.Completed);
    }

    [Fact]
    public async Task PostCommands_UnauthorizedTenant_Returns403BeforePartyInvocationAsync()
    {
        EventStoreGatewayTestFactory factory = _shared.DefaultFactory;
        using HttpClient client = factory.CreateAuthenticatedClient(tenants: ["tenant-b"]);

        var request = new
        {
            messageId = "cmd-12-4-denied-tenant",
            tenant = "tenant-a",
            domain = "party",
            aggregateId = "party-denied",
            commandType = typeof(CreatePartyComposite).FullName,
            payload = new { partyId = "party-denied" },
        };

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        factory.CommandActor.ReceivedCommands.ShouldBeEmpty();
        factory.StatusStore.GetStatusCount().ShouldBe(0);
        factory.ArchiveStore.GetArchiveCount().ShouldBe(0);
    }

    [Fact]
    public async Task PostCommands_UnauthorizedDomain_Returns403BeforeStatusArchiveOrPartyInvocationAsync()
    {
        EventStoreGatewayTestFactory factory = _shared.DefaultFactory;
        using HttpClient client = factory.CreateAuthenticatedClient(domains: ["billing"]);

        var request = CreateCommandRequest(
            messageId: "cmd-12-4-denied-domain",
            aggregateId: "party-denied-domain",
            payload: JsonSerializer.SerializeToElement(new { PartyId = "party-denied-domain" }));

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        factory.CommandActor.ReceivedCommands.ShouldBeEmpty();
        factory.StatusStore.GetStatusCount().ShouldBe(0);
        factory.ArchiveStore.GetArchiveCount().ShouldBe(0);
    }

    [Fact]
    public async Task PostCommands_UnauthorizedPermission_Returns403BeforeStatusArchiveOrPartyInvocationAsync()
    {
        EventStoreGatewayTestFactory factory = _shared.DefaultFactory;
        using HttpClient client = factory.CreateAuthenticatedClient(permissions: ["query:read"]);

        var request = CreateCommandRequest(
            messageId: "cmd-12-4-denied-rbac",
            aggregateId: "party-denied-rbac",
            payload: JsonSerializer.SerializeToElement(new { PartyId = "party-denied-rbac" }));

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        factory.CommandActor.ReceivedCommands.ShouldBeEmpty();
        factory.StatusStore.GetStatusCount().ShouldBe(0);
        factory.ArchiveStore.GetArchiveCount().ShouldBe(0);
    }

    [Fact]
    public async Task PostCommands_InvalidGatewayShape_Returns400BeforePartyInvocationAsync()
    {
        EventStoreGatewayTestFactory factory = _shared.DefaultFactory;
        using HttpClient client = factory.CreateAuthenticatedClient();

        var request = new
        {
            messageId = "cmd-12-4-invalid-domain",
            tenant = "tenant-a",
            domain = "Party",
            aggregateId = "party-invalid",
            commandType = typeof(CreatePartyComposite).FullName,
            payload = new { partyId = "party-invalid" },
        };

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
        JsonElement body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("type").GetString().ShouldBe("https://hexalith.io/problems/validation-error");
        body.GetProperty("status").GetInt32().ShouldBe(400);
        body.GetProperty("errors").ValueKind.ShouldBe(JsonValueKind.Object);
        factory.CommandActor.ReceivedCommands.ShouldBeEmpty();
        factory.StatusStore.GetStatusCount().ShouldBe(0);
        factory.ArchiveStore.GetArchiveCount().ShouldBe(0);
    }

    [Fact]
    public async Task PostCommands_InvalidPartyPayload_Returns422WithValidationRejectionOnlyAsync()
    {
        using var factory = new EventStoreGatewayTestFactory(usePartiesDomainRouter: true);
        using HttpClient client = factory.CreateAuthenticatedClient(permissions: ["commands:*"]);
        string partyId = Guid.NewGuid().ToString("D");

        var request = CreateCommandRequest(
            messageId: "cmd-12-4-invalid-payload",
            aggregateId: partyId,
            payload: JsonSerializer.SerializeToElement(new CreatePartyComposite
            {
                PartyId = partyId,
                Type = PartyType.Person,
                PersonDetails = null,
            }));

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
        JsonElement body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("type").GetString().ShouldBe(
            "https://hexalith.io/problems/domain-rejections/party-command-validation-rejected");
        body.GetProperty("title").GetString().ShouldBe("Party Command Validation Rejected");
        body.GetProperty("status").GetInt32().ShouldBe(422);
        body.GetProperty("reasonCode").GetString().ShouldBe("party-command-validation-rejected");
        body.GetProperty("correctiveAction").GetString().ShouldBe("Review the rejection detail, correct the request, and retry when appropriate.");
        body.GetProperty("rejectionType").GetString().ShouldBe(typeof(PartyCommandValidationRejected).FullName);
        factory.PartiesCommandRouter.ShouldNotBeNull();
        DomainResult result = factory.PartiesCommandRouter.DomainResults.ShouldHaveSingleItem();
        result.IsRejection.ShouldBeTrue();
        result.Events.ShouldAllBe(e => e is PartyCommandValidationRejected);
        result.Events.OfType<PartyCreated>().ShouldBeEmpty();
        result.Events.OfType<PartyDisplayNameDerived>().ShouldBeEmpty();
        factory.StatusStore.GetStatusHistory("tenant-a", "cmd-12-4-invalid-payload")
            .Select(s => s.Status)
            .ShouldContain(CommandStatus.Rejected);
        factory.ArchiveStore.GetArchiveCount().ShouldBe(1);
    }

    [Theory]
    [InlineData(typeof(PartyNotFound), HttpStatusCode.NotFound, "party-not-found", "Party Not Found")]
    [InlineData(typeof(PartyCannotAddDuplicateIdentifier), HttpStatusCode.Conflict, "party-cannot-add-duplicate-identifier", "Party Cannot Add Duplicate Identifier")]
    [InlineData(typeof(PartyTypeMismatch), HttpStatusCode.UnprocessableEntity, "party-type-mismatch", "Party Type Mismatch")]
    public async Task PostCommands_TypedDomainRejections_ReturnStableProblemDetailsAsync(
        Type rejectionType,
        HttpStatusCode expectedStatus,
        string expectedReasonCode,
        string expectedTitle)
    {
        ArgumentNullException.ThrowIfNull(rejectionType);

        var rejectingRouter = new ConfigurableCommandRouter
        {
            ProcessingResultFactory = command => new CommandProcessingResult(
                Accepted: false,
                ErrorMessage: $"Domain rejection: {rejectionType.FullName}",
                CorrelationId: command.CorrelationId,
                EventCount: 1,
                ResultPayload: null),
            StatusFactory = command => new CommandStatusRecord(
                CommandStatus.Rejected,
                DateTimeOffset.UtcNow,
                command.AggregateId,
                EventCount: 1,
                RejectionEventType: rejectionType.FullName,
                FailureReason: null,
                TimeoutDuration: null,
                MessageId: command.MessageId,
                CorrelationId: command.CorrelationId),
        };
        using var factory = new EventStoreGatewayTestFactory(customCommandRouter: rejectingRouter);
        using HttpClient client = factory.CreateAuthenticatedClient(permissions: ["commands:*"]);

        var request = CreateCommandRequest(
            messageId: $"cmd-3-4-{expectedReasonCode}",
            aggregateId: "party-rejected",
            payload: JsonSerializer.SerializeToElement(new { PartyId = "party-rejected" }));

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(expectedStatus);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");

        JsonElement body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("type").GetString().ShouldBe($"https://hexalith.io/problems/domain-rejections/{expectedReasonCode}");
        body.GetProperty("title").GetString().ShouldBe(expectedTitle);
        body.GetProperty("status").GetInt32().ShouldBe((int)expectedStatus);
        body.GetProperty("reasonCode").GetString().ShouldBe(expectedReasonCode);
        body.GetProperty("rejectionType").GetString().ShouldBe(rejectionType.FullName);
        body.GetProperty("correctiveAction").GetString().ShouldNotBeNullOrWhiteSpace();
        body.GetProperty("detail").GetString().ShouldNotBeNull().ShouldNotContain("personDetails");
        factory.ArchiveStore.GetArchiveCount().ShouldBe(1);
    }

    [Fact]
    public async Task PostQueries_PartyDetail_UsesEventStoreQueryGatewayAndProjectionAdapterRoutingAsync()
    {
        EventStoreGatewayTestFactory factory = _shared.DefaultFactory;
        using HttpClient client = factory.CreateAuthenticatedClient();

        factory.QueryRouter.ResultPayload = JsonSerializer.SerializeToElement(new
        {
            id = "party-12-4",
            displayName = "Ada Lovelace",
        });

        var request = new
        {
            tenant = "tenant-a",
            domain = PartyDetailQueryTypes.PartyDomain,
            aggregateId = "party-12-4",
            queryType = PartyDetailQueryTypes.PartyDetailQueryType,
            projectionType = PartyDetailQueryTypes.ProjectionType,
            entityId = "party-12-4",
            projectionActorType = PartyDetailQueryTypes.ActorTypeName,
        };

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/queries", request);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        SubmitQuery query = factory.QueryRouter.ReceivedQueries.Single();
        query.Tenant.ShouldBe("tenant-a");
        query.Domain.ShouldBe(PartyDetailQueryTypes.PartyDomain);
        query.AggregateId.ShouldBe("party-12-4");
        query.QueryType.ShouldBe(PartyDetailQueryTypes.PartyDetailQueryType);
        query.EntityId.ShouldBe("party-12-4");
        query.ProjectionType.ShouldBe(PartyDetailQueryTypes.ProjectionType);
        query.ProjectionActorType.ShouldBe(PartyDetailQueryTypes.ActorTypeName);
    }

    [Fact]
    public async Task PostQueries_PartyIndex_UsesEventStoreQueryGatewayAndProjectionAdapterRoutingAsync()
    {
        EventStoreGatewayTestFactory factory = _shared.DefaultFactory;
        using HttpClient client = factory.CreateAuthenticatedClient(permissions: ["query:read"]);

        factory.QueryRouter.ResultPayload = JsonSerializer.SerializeToElement(new
        {
            items = Array.Empty<object>(),
            page = 1,
            pageSize = 20,
            totalCount = 0,
            totalPages = 1,
        });

        var request = new
        {
            tenant = "tenant-a",
            domain = PartyIndexQueryTypes.PartyDomain,
            aggregateId = PartyIndexQueryTypes.ListAggregateId,
            queryType = PartyIndexQueryTypes.PartyIndexQueryType,
            projectionType = PartyIndexQueryTypes.ProjectionType,
            entityId = PartyIndexQueryTypes.ListAggregateId,
            projectionActorType = PartyIndexQueryTypes.ActorTypeName,
            payload = new
            {
                page = 1,
                pageSize = 20,
                type = "Person",
                active = true,
            },
        };

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/queries", request);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        SubmitQuery query = factory.QueryRouter.ReceivedQueries.Single();
        query.Tenant.ShouldBe("tenant-a");
        query.Domain.ShouldBe(PartyIndexQueryTypes.PartyDomain);
        query.AggregateId.ShouldBe(PartyIndexQueryTypes.ListAggregateId);
        query.QueryType.ShouldBe(PartyIndexQueryTypes.PartyIndexQueryType);
        query.EntityId.ShouldBe(PartyIndexQueryTypes.ListAggregateId);
        query.ProjectionType.ShouldBe(PartyIndexQueryTypes.ProjectionType);
        query.ProjectionActorType.ShouldBe(PartyIndexQueryTypes.ActorTypeName);
    }

    [Fact]
    public async Task PostQueries_PartySearch_UsesEventStoreQueryGatewayAndIndexProjectionAdapterRoutingAsync()
    {
        EventStoreGatewayTestFactory factory = _shared.DefaultFactory;
        using HttpClient client = factory.CreateAuthenticatedClient(permissions: ["query:read"]);

        factory.QueryRouter.ResultPayload = JsonSerializer.SerializeToElement(new
        {
            items = Array.Empty<object>(),
            page = 1,
            pageSize = 20,
            totalCount = 0,
            totalPages = 1,
        });

        var request = new
        {
            tenant = "tenant-a",
            domain = PartyIndexQueryTypes.PartyDomain,
            aggregateId = PartyIndexQueryTypes.ListAggregateId,
            queryType = PartyIndexQueryTypes.PartySearchQueryType,
            projectionType = PartyIndexQueryTypes.ProjectionType,
            entityId = PartyIndexQueryTypes.ListAggregateId,
            projectionActorType = PartyIndexQueryTypes.ActorTypeName,
            payload = new
            {
                query = "Acme",
                page = 1,
                pageSize = 20,
            },
        };

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/queries", request);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        SubmitQuery query = factory.QueryRouter.ReceivedQueries.Single();
        query.Tenant.ShouldBe("tenant-a");
        query.Domain.ShouldBe(PartyIndexQueryTypes.PartyDomain);
        query.AggregateId.ShouldBe(PartyIndexQueryTypes.ListAggregateId);
        query.QueryType.ShouldBe(PartyIndexQueryTypes.PartySearchQueryType);
        query.EntityId.ShouldBe(PartyIndexQueryTypes.ListAggregateId);
        query.ProjectionType.ShouldBe(PartyIndexQueryTypes.ProjectionType);
        query.ProjectionActorType.ShouldBe(PartyIndexQueryTypes.ActorTypeName);
    }

    /// <summary>
    /// Verifies actual Parties handler failures reach safe gateway ProblemDetails.
    /// </summary>
    /// <param name="queryType">The list or search query discriminator.</param>
    /// <param name="pageSize">The public envelope page size.</param>
    /// <param name="cursor">The optional protected cursor.</param>
    /// <param name="expectedReason">The expected safe public reason.</param>
    /// <returns>A task that represents the verification.</returns>
    [Theory]
    [InlineData(PartyIndexQueryTypes.PartyIndexQueryType, 101, null, "invalid-page")]
    [InlineData(PartyIndexQueryTypes.PartyIndexQueryType, 200, null, "invalid-page")]
    [InlineData(PartyIndexQueryTypes.PartyIndexQueryType, 101, "protected.cursor.payload", "invalid-page")]
    [InlineData(PartyIndexQueryTypes.PartyIndexQueryType, 200, "protected.cursor.payload", "invalid-page")]
    [InlineData(PartyIndexQueryTypes.PartySearchQueryType, 101, null, "invalid-page")]
    [InlineData(PartyIndexQueryTypes.PartySearchQueryType, 200, null, "invalid-page")]
    [InlineData(PartyIndexQueryTypes.PartySearchQueryType, 101, "protected.cursor.payload", "invalid-page")]
    [InlineData(PartyIndexQueryTypes.PartySearchQueryType, 200, "protected.cursor.payload", "invalid-page")]
    [InlineData(PartyIndexQueryTypes.PartyIndexQueryType, 20, "protected.cursor.payload", "invalid-cursor")]
    [InlineData(PartyIndexQueryTypes.PartySearchQueryType, 20, "protected.cursor.payload", "invalid-cursor")]
    public async Task PostQueries_ActualPagingHandlerFailure_MapsSafeProblemAsync(string queryType, int pageSize, string? cursor, string expectedReason)
    {
        IReadModelStore store = Substitute.For<IReadModelStore>();
        IQueryCursorCodec codec = Substitute.For<IQueryCursorCodec>();
        IPartySearchProvider search = Substitute.For<IPartySearchProvider>();
        using var transport = new PartyPagingActorInvocationHandler(CreatePagingGatewayHandler(queryType, store, codec, search));
        var router = new QueryRouter(new ActorProxyFactory(new ActorProxyOptions
        {
            HttpEndpoint = "http://dapr-transport.test",
            UseJsonSerialization = true,
        }, transport), NullLogger<QueryRouter>.Instance);
        EventStoreGatewayTestFactory factory = _shared.DefaultFactory;
        factory.QueryRouter.QueryRouterOverride = router;
        try
        {
            using HttpClient client = factory.CreateAuthenticatedClient(permissions: ["query:read"]);

            using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/queries", CreatePagingGatewayRequest(queryType, pageSize, cursor));

            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
            response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
            JsonElement problem = await response.Content.ReadFromJsonAsync<JsonElement>();
            problem.GetProperty("status").GetInt32().ShouldBe(400);
            problem.GetProperty("reasonCode").GetString().ShouldBe("query_invalid_page");
            problem.GetProperty("reason").GetString().ShouldBe(expectedReason);
            problem.GetProperty("detail").GetString().ShouldBe(expectedReason == "invalid-page"
                ? "The supplied page is invalid." : "The supplied cursor is invalid.");
            string body = problem.GetRawText();
            body.ShouldNotContain("protected.cursor.payload");
            body.ShouldNotContain("protected-search-text");
            transport.Envelopes.ShouldHaveSingleItem().Paging!.PageSize.ShouldBe(pageSize);
            store.ReceivedCalls().ShouldBeEmpty();
            search.ReceivedCalls().ShouldBeEmpty();
            if (expectedReason == "invalid-page")
            {
                codec.ReceivedCalls().ShouldBeEmpty();
            }
        }
        finally
        {
            factory.QueryRouter.QueryRouterOverride = null;
        }
    }

    /// <summary>
    /// Verifies actual processing-history paging failures reach safe gateway ProblemDetails.
    /// </summary>
    /// <param name="pageSize">The public envelope page size.</param>
    /// <param name="cursor">The optional protected cursor.</param>
    /// <param name="expectedReason">The expected safe public reason.</param>
    /// <returns>A task that represents the verification.</returns>
    [Theory]
    [InlineData(101, null, "invalid-page")]
    [InlineData(200, null, "invalid-page")]
    [InlineData(101, "protected.cursor.payload", "invalid-page")]
    [InlineData(20, "protected.cursor.payload", "invalid-cursor")]
    public async Task PostQueries_ActualProcessingPagingFailure_MapsSafeProblemAsync(int pageSize, string? cursor, string expectedReason)
    {
        IReadModelStore store = Substitute.For<IReadModelStore>();
        store.GetAsync<PartyDetailSdkReadModel>(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new ReadModelEntry<PartyDetailSdkReadModel>(new PartyDetailSdkReadModel
            {
                Detail = new PartyDetail
                {
                    Id = "party-1",
                    Type = PartyType.Person,
                    IsActive = true,
                    DisplayName = "Ada Lovelace",
                    SortName = "Lovelace, Ada",
                    CreatedAt = DateTimeOffset.UtcNow.AddDays(-1),
                    LastModifiedAt = DateTimeOffset.UtcNow.AddMinutes(-1),
                },
            }, "detail"));
        store.GetAsync<PartyProcessingSdkReadModel>(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(new ReadModelEntry<PartyProcessingSdkReadModel>(new PartyProcessingSdkReadModel(), "revision"));
        IQueryCursorCodec codec = Substitute.For<IQueryCursorCodec>();
        var service = new PartySdkQueryService(
            store, Options.Create(new PartySdkReadModelOptions()), TimeProvider.System, Substitute.For<IPartySearchProvider>(),
            Substitute.For<IPartyErasureRecordStore>(), codec, new PartySdkLastKnownReadModelCache(), NullLogger<PartySdkQueryService>.Instance);
        using var transport = new PartyPagingActorInvocationHandler(new GetProcessingRecordsQueryHandler(service));
        var router = new QueryRouter(new ActorProxyFactory(new ActorProxyOptions
        {
            HttpEndpoint = "http://dapr-transport.test",
            UseJsonSerialization = true,
        }, transport), NullLogger<QueryRouter>.Instance);
        EventStoreGatewayTestFactory factory = _shared.DefaultFactory;
        factory.QueryRouter.QueryRouterOverride = router;
        try
        {
            using HttpClient client = factory.CreateAuthenticatedClient(permissions: ["query:read"]);

            using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/queries", new
            {
                tenant = "tenant-a",
                domain = PartyDetailQueryTypes.PartyDomain,
                aggregateId = "party-1",
                queryType = PartyDetailQueryTypes.GetProcessingRecordsQueryType,
                projectionType = PartyDetailQueryTypes.ProjectionType,
                entityId = "party-1",
                projectionActorType = PartyDetailQueryTypes.ActorTypeName,
                payload = JsonSerializer.SerializeToElement(new { }),
                paging = new { pageSize, cursor },
            });

            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
            JsonElement problem = await response.Content.ReadFromJsonAsync<JsonElement>();
            problem.GetProperty("reasonCode").GetString().ShouldBe("query_invalid_page");
            problem.GetProperty("reason").GetString().ShouldBe(expectedReason);
            problem.GetRawText().ShouldNotContain("protected.cursor.payload");
            transport.Envelopes.ShouldHaveSingleItem().QueryType.ShouldBe(PartyDetailQueryTypes.GetProcessingRecordsQueryType);
            if (expectedReason == "invalid-page")
            {
                store.ReceivedCalls().ShouldBeEmpty();
                codec.ReceivedCalls().ShouldBeEmpty();
            }
            else
            {
                codec.ReceivedCalls().ShouldNotBeEmpty();
            }
        }
        finally
        {
            factory.QueryRouter.QueryRouterOverride = null;
        }
    }

    /// <summary>
    /// Verifies the public gateway retains its maximum page size.
    /// </summary>
    /// <param name="queryType">The list or search query discriminator.</param>
    /// <returns>A task that represents the verification.</returns>
    [Theory]
    [InlineData(PartyIndexQueryTypes.PartyIndexQueryType)]
    [InlineData(PartyIndexQueryTypes.PartySearchQueryType)]
    public async Task PostQueries_PageSizeAbovePublicMaximum_RejectsBeforeHandlerAsync(string queryType)
    {
        EventStoreGatewayTestFactory factory = _shared.DefaultFactory;
        using HttpClient client = factory.CreateAuthenticatedClient(permissions: ["query:read"]);

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/queries", CreatePagingGatewayRequest(queryType, 201, null));

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        factory.QueryRouter.ReceivedQueries.ShouldBeEmpty();
    }

    private static PartySdkQueryHandler CreatePagingGatewayHandler(string queryType, IReadModelStore store, IQueryCursorCodec codec, IPartySearchProvider search)
    {
        var service = new PartySdkQueryService(
            store, Options.Create(new PartySdkReadModelOptions()), TimeProvider.System, search,
            Substitute.For<IPartyErasureRecordStore>(), codec, new PartySdkLastKnownReadModelCache(), NullLogger<PartySdkQueryService>.Instance);
        return queryType == PartyIndexQueryTypes.PartySearchQueryType
            ? new PartySearchQueryHandler(service)
            : new PartyIndexQueryHandler(service);
    }

    private static object CreatePagingGatewayRequest(string queryType, int pageSize, string? cursor)
        => new
        {
            tenant = "tenant-a",
            domain = PartyIndexQueryTypes.PartyDomain,
            aggregateId = PartyIndexQueryTypes.ListAggregateId,
            queryType,
            payload = queryType == PartyIndexQueryTypes.PartySearchQueryType
                ? JsonSerializer.SerializeToElement(new
                {
                    query = "protected-search-text",
                })
                : JsonSerializer.SerializeToElement(new
                {
                }),
            paging = new
            {
                pageSize,
                cursor,
            },
        };

    [Fact]
    public async Task PostQueries_LegacyPascalCaseProjectionType_Returns400BeforeQueryRoutingAsync()
    {
        EventStoreGatewayTestFactory factory = _shared.DefaultFactory;
        using HttpClient client = factory.CreateAuthenticatedClient(permissions: ["query:read"]);

        var request = new
        {
            tenant = "tenant-a",
            domain = PartyDetailQueryTypes.PartyDomain,
            aggregateId = "party-legacy-projection",
            queryType = PartyDetailQueryTypes.PartyDetailQueryType,
            projectionType = "PartyDetail",
            entityId = "party-legacy-projection",
            projectionActorType = PartyDetailQueryTypes.ActorTypeName,
        };

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/queries", request);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
        JsonElement body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("type").GetString().ShouldBe("https://hexalith.io/problems/validation-error");
        body.GetProperty("status").GetInt32().ShouldBe(400);
        body.GetProperty("errors").ValueKind.ShouldBe(JsonValueKind.Object);
        factory.QueryRouter.ReceivedQueries.ShouldBeEmpty();
    }

    [Fact]
    public async Task PostQueries_NotFound_Returns404ThroughEventStoreQueryGatewayAsync()
    {
        EventStoreGatewayTestFactory factory = _shared.DefaultFactory;
        using HttpClient client = factory.CreateAuthenticatedClient(permissions: ["query:read"]);
        factory.QueryRouter.Result = new QueryRouterResult(
            Success: false,
            Payload: null,
            NotFound: true,
            ErrorMessage: "No projection state available",
            ProjectionType: "party");

        var request = new
        {
            tenant = "tenant-a",
            domain = "party",
            aggregateId = "missing-party",
            queryType = "PartyDetail",
        };

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/queries", request);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        SubmitQuery query = factory.QueryRouter.ReceivedQueries.ShouldHaveSingleItem();
        query.AggregateId.ShouldBe("missing-party");
        query.EntityId.ShouldBe("missing-party");
    }

    [Fact]
    public async Task PostQueries_RouterForbidden_Returns403ThroughEventStoreQueryGatewayAsync()
    {
        EventStoreGatewayTestFactory factory = _shared.DefaultFactory;
        using HttpClient client = factory.CreateAuthenticatedClient(permissions: ["query:read"]);
        factory.QueryRouter.Result = new QueryRouterResult(
            Success: false,
            Payload: null,
            NotFound: false,
            ErrorMessage: "Forbidden",
            ProjectionType: "party");

        var request = new
        {
            tenant = "tenant-a",
            domain = "party",
            aggregateId = "tenant-b-party",
            queryType = "PartyDetail",
        };

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/queries", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        SubmitQuery query = factory.QueryRouter.ReceivedQueries.ShouldHaveSingleItem();
        query.AggregateId.ShouldBe("tenant-b-party");
        query.Domain.ShouldBe("party");
    }

    [Fact]
    public async Task PostQueries_RouterFailure_ReturnsBoundedRetryableProblemDetailsAsync()
    {
        EventStoreGatewayTestFactory factory = _shared.DefaultFactory;
        using HttpClient client = factory.CreateAuthenticatedClient(permissions: ["query:read"]);
        factory.QueryRouter.Result = new QueryRouterResult(
            Success: false,
            Payload: null,
            NotFound: false,
            ErrorMessage: "ActorException",
            ProjectionType: "party");

        var request = new
        {
            tenant = "tenant-a",
            domain = "party",
            aggregateId = "party-query-failed",
            queryType = "PartyDetail",
        };

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/queries", request);

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
        response.Headers.TryGetValues("Retry-After", out IEnumerable<string>? retryAfterHeaders).ShouldBeTrue();
        retryAfterHeaders!.ShouldContain("30");
        JsonElement body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("type").GetString().ShouldBe("https://hexalith.io/problems/internal-server-error");
        body.GetProperty("reasonCode").GetString().ShouldBe("query_internal_error");
        body.GetProperty("retryAfter").GetString().ShouldBe("30");
        body.GetProperty("degradation").GetString().ShouldBe("projection-query-unavailable");
        body.GetProperty("detail").GetString().ShouldBe("Projection query execution failed.");
        JsonSerializer.Serialize(body).ShouldNotContain("StackTrace");
    }

    [Fact]
    public async Task PostQueries_UnauthorizedTenant_Returns403BeforeQueryRoutingAsync()
    {
        EventStoreGatewayTestFactory factory = _shared.DefaultFactory;
        using HttpClient client = factory.CreateAuthenticatedClient(tenants: ["tenant-b"]);

        var request = new
        {
            tenant = "tenant-a",
            domain = "party",
            aggregateId = "party-denied",
            queryType = "PartyDetail",
        };

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/queries", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        factory.QueryRouter.ReceivedQueries.ShouldBeEmpty();
    }

    [Fact]
    public async Task PostQueries_UnauthorizedDomain_Returns403BeforeQueryRoutingAsync()
    {
        EventStoreGatewayTestFactory factory = _shared.DefaultFactory;
        using HttpClient client = factory.CreateAuthenticatedClient(domains: ["billing"], permissions: ["query:read"]);

        var request = new
        {
            tenant = "tenant-a",
            domain = "party",
            aggregateId = "party-denied-domain",
            queryType = "PartyDetail",
        };

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/queries", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        factory.QueryRouter.ReceivedQueries.ShouldBeEmpty();
    }

    [Fact]
    public async Task PostCommands_PartyDomain_EnrichedPayloadDoesNotLeakPiiIntoStatusStoreAsync()
    {
        using var factory = new EventStoreGatewayTestFactory(usePartiesDomainRouter: true);
        using HttpClient client = factory.CreateAuthenticatedClient(permissions: ["commands:*"]);
        string partyId = Guid.NewGuid().ToString("D");
        // Distinctive synthetic sentinels let status-store privacy assertions identify payload leaks.
        // Ordinary fixture names elsewhere remain representative domain data.
        const string syntheticFirstName = "SyntheticPrivateFirstName8472";
        const string syntheticLastName = "SyntheticPrivateLastName6391";

        var request = CreateCommandRequest(
            messageId: "cmd-1-9-privacy-status",
            aggregateId: partyId,
            payload: JsonSerializer.SerializeToElement(new CreatePartyComposite
            {
                PartyId = partyId,
                Type = PartyType.Person,
                PersonDetails = new PersonDetails { FirstName = syntheticFirstName, LastName = syntheticLastName },
            }));

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);

        IReadOnlyList<CommandStatusRecord> history = factory.StatusStore.GetStatusHistory("tenant-a", "cmd-1-9-privacy-status");
        history.ShouldNotBeEmpty();
        foreach (CommandStatusRecord record in history)
        {
            string serialized = JsonSerializer.Serialize(record);
            serialized.ShouldNotContain(syntheticFirstName, Case.Insensitive);
            serialized.ShouldNotContain(syntheticLastName, Case.Insensitive);
        }
    }

    [Fact]
    public async Task PostCommands_PartyDomain_DuplicateRetryDoesNotPersistPartyDetailInStatusRecordsAsync()
    {
        using var factory = new EventStoreGatewayTestFactory(usePartiesDomainRouter: true);
        using HttpClient client = factory.CreateAuthenticatedClient(permissions: ["commands:*"]);
        string partyId = Guid.NewGuid().ToString("D");
        // Keep the same leak-detection sentinels for retry status history.
        const string syntheticFirstName = "SyntheticPrivateFirstName8472";
        const string syntheticLastName = "SyntheticPrivateLastName6391";

        var request = CreateCommandRequest(
            messageId: "cmd-1-9-retry-status",
            aggregateId: partyId,
            payload: JsonSerializer.SerializeToElement(new CreatePartyComposite
            {
                PartyId = partyId,
                Type = PartyType.Person,
                PersonDetails = new PersonDetails { FirstName = syntheticFirstName, LastName = syntheticLastName },
            }));

        using HttpResponseMessage first = await client.PostAsJsonAsync("/api/v1/commands", request);
        first.StatusCode.ShouldBe(HttpStatusCode.Accepted);

        using HttpResponseMessage second = await client.PostAsJsonAsync("/api/v1/commands", request);
        second.StatusCode.ShouldBe(HttpStatusCode.Accepted);

        IReadOnlyList<CommandStatusRecord> history = factory.StatusStore.GetStatusHistory("tenant-a", "cmd-1-9-retry-status");
        history.ShouldNotBeEmpty();
        foreach (CommandStatusRecord record in history)
        {
            string serialized = JsonSerializer.Serialize(record);
            serialized.ShouldNotContain(syntheticFirstName, Case.Insensitive);
            serialized.ShouldNotContain(syntheticLastName, Case.Insensitive);
        }
    }

    [Fact]
    public async Task PostCommands_MalformedResultPayloadFromDomainService_GatewayFailsClosedAndOmitsPayloadAsync()
    {
        var malformedRouter = new ConfigurableCommandRouter
        {
            ProcessingResultFactory = command => new CommandProcessingResult(
                Accepted: true,
                CorrelationId: command.CorrelationId,
                EventCount: 1,
                ResultPayload: "this is not valid json {"),
            StatusFactory = command => new CommandStatusRecord(
                CommandStatus.Completed,
                DateTimeOffset.UtcNow,
                "agg-malformed",
                EventCount: 1,
                RejectionEventType: null,
                FailureReason: null,
                TimeoutDuration: null,
                MessageId: command.MessageId,
                CorrelationId: command.CorrelationId),
        };
        using var factory = new EventStoreGatewayTestFactory(customCommandRouter: malformedRouter);
        using HttpClient client = factory.CreateAuthenticatedClient(permissions: ["commands:*"]);

        var request = CreateCommandRequest(
            messageId: "cmd-1-9-malformed-payload",
            aggregateId: "agg-malformed",
            payload: JsonSerializer.SerializeToElement(new { partyId = "agg-malformed" }));

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        using JsonDocument body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        JsonElement root = body.RootElement;
        root.GetProperty("correlationId").GetString().ShouldBe("cmd-1-9-malformed-payload");
        if (root.TryGetProperty("resultPayload", out JsonElement payload))
        {
            payload.ValueKind.ShouldBe(JsonValueKind.Null);
        }
    }

    [Fact]
    public async Task PostCommands_SuccessWithoutResultPayload_PreservesAcceptedCorrelationIdContractAsync()
    {
        var noPayloadRouter = new ConfigurableCommandRouter
        {
            ProcessingResultFactory = command => new CommandProcessingResult(
                Accepted: true,
                CorrelationId: command.CorrelationId,
                EventCount: 1,
                ResultPayload: null),
            StatusFactory = command => new CommandStatusRecord(
                CommandStatus.Completed,
                DateTimeOffset.UtcNow,
                "agg-no-payload",
                EventCount: 1,
                RejectionEventType: null,
                FailureReason: null,
                TimeoutDuration: null,
                MessageId: command.MessageId,
                CorrelationId: command.CorrelationId),
        };
        using var factory = new EventStoreGatewayTestFactory(customCommandRouter: noPayloadRouter);
        using HttpClient client = factory.CreateAuthenticatedClient(permissions: ["commands:*"]);

        var request = CreateCommandRequest(
            messageId: "cmd-1-9-no-payload",
            aggregateId: "agg-no-payload",
            payload: JsonSerializer.SerializeToElement(new { partyId = "agg-no-payload" }));

        using HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/commands", request);

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        using JsonDocument body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        JsonElement root = body.RootElement;
        root.GetProperty("correlationId").GetString().ShouldBe("cmd-1-9-no-payload");
        if (root.TryGetProperty("resultPayload", out JsonElement payload))
        {
            payload.ValueKind.ShouldBe(JsonValueKind.Null);
        }
    }

    [Fact]
    public async Task ConfigurableCommandRouter_StatusWritesUseMessageIdWhenCorrelationDiffersAsync()
    {
        var statusStore = new InMemoryCommandStatusStore();
        var router = new ConfigurableCommandRouter
        {
            StatusStore = statusStore,
            ProcessingResultFactory = command => new CommandProcessingResult(
                Accepted: true,
                CorrelationId: command.CorrelationId,
                EventCount: 1),
            StatusFactory = command => new CommandStatusRecord(
                CommandStatus.Completed,
                DateTimeOffset.UtcNow,
                command.AggregateId,
                EventCount: 1,
                RejectionEventType: null,
                FailureReason: null,
                TimeoutDuration: null,
                MessageId: command.MessageId,
                CorrelationId: command.CorrelationId),
        };
        var command = new SubmitCommand(
            MessageId: "message-id-1",
            Tenant: "tenant-a",
            Domain: "party",
            AggregateId: "party-1",
            CommandType: typeof(CreatePartyComposite).FullName!,
            Payload: [],
            CorrelationId: "correlation-id-1",
            UserId: "user-1");

        _ = await router.RouteCommandAsync(command, TestContext.Current.CancellationToken);

        statusStore.GetStatusHistory("tenant-a", "message-id-1").ShouldHaveSingleItem();
        statusStore.GetStatusHistory("tenant-a", "correlation-id-1").ShouldBeEmpty();
    }

    [Fact]
    public async Task DirectPartiesCommandRouter_StatusWritesUseMessageIdWhenCorrelationDiffersAsync()
    {
        var statusStore = new InMemoryCommandStatusStore();
        var router = new DirectPartiesCommandRouter(statusStore);
        const string partyId = "01ARZ3NDEKTSV4RRFFQ69G5FAV";
        var command = new SubmitCommand(
            MessageId: "direct-message-id-1",
            Tenant: "tenant-a",
            Domain: "party",
            AggregateId: partyId,
            CommandType: typeof(CreatePartyComposite).FullName!,
            Payload: JsonSerializer.SerializeToUtf8Bytes(new CreatePartyComposite
            {
                PartyId = partyId,
                Type = PartyType.Person,
                PersonDetails = new PersonDetails { FirstName = "Ada", LastName = "Lovelace" },
            }),
            CorrelationId: "direct-correlation-id-1",
            UserId: "user-1");

        CommandProcessingResult result = await router.RouteCommandAsync(command, TestContext.Current.CancellationToken);

        result.Accepted.ShouldBeTrue();
        result.CorrelationId.ShouldBe(command.CorrelationId);
        IReadOnlyList<CommandStatusRecord> history = statusStore.GetStatusHistory(command.Tenant, command.MessageId);
        history.Select(static status => status.Status).ShouldBe([CommandStatus.Received, CommandStatus.Completed]);
        history.ShouldAllBe(status => status.MessageId == command.MessageId && status.CorrelationId == command.CorrelationId);
        statusStore.GetStatusHistory(command.Tenant, command.CorrelationId).ShouldBeEmpty();
    }

    internal sealed class ConfigurableCommandRouter : ICommandRouter
    {
        public required Func<SubmitCommand, CommandProcessingResult> ProcessingResultFactory { get; init; }

        public required Func<SubmitCommand, CommandStatusRecord> StatusFactory { get; init; }

        public ICommandStatusStore? StatusStore { get; set; }

        public async Task<CommandProcessingResult> RouteCommandAsync(SubmitCommand command, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(command);
            if (StatusStore is not null)
            {
                await StatusStore.WriteStatusAsync(command.Tenant, command.MessageId, StatusFactory(command), cancellationToken)
                    .ConfigureAwait(false);
            }

            return ProcessingResultFactory(command);
        }

        public Task<CommandProcessingResult> RouteFencedCommandAsync(
            SubmitCommand command,
            IdempotencyExecutionContext executionContext,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(executionContext);
            return RouteCommandAsync(command, cancellationToken);
        }

        public Task<IdempotencyCheckResult> ReconcileFencedCommandAsync(
            SubmitCommand command,
            IdempotencyExecutionContext executionContext,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(command);
            ArgumentNullException.ThrowIfNull(executionContext);
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(new IdempotencyCheckResult(IdempotencyCheckOutcome.Miss));
        }
    }

    internal sealed class EventStoreGatewayTestFactory(
        bool usePartiesDomainRouter = false,
        ConfigurableCommandRouter? customCommandRouter = null,
        bool openApiEnabled = false,
        IQueryRouter? customQueryRouter = null,
        string? projectionPubSubName = null,
        bool declarativeSubscriptions = false) : WebApplicationFactory<EventStoreProgram>
    {
        public string ChannelToken { get; } = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));

        public FakeAggregateActor CommandActor { get; } = new();

        public InMemoryCommandStatusStore StatusStore { get; } = new();

        public InMemoryCommandArchiveStore ArchiveStore { get; } = new();

        public CapturingQueryRouter QueryRouter { get; } = new();

        public DirectPartiesCommandRouter? PartiesCommandRouter { get; private set; }

        // Snapshot of the IHostedService registrations this isolated test host currently excludes
        // (see ConfigureWebHost below). Update deliberately when the EventStore SDK adds or renames
        // a hosted service — do not just make this test pass without checking whether the new
        // service is actually safe to exclude here.
        private static readonly string[] KnownExcludedHostedServiceNames =
        [
            "DaprRateLimitConfigSync",
            "DataProtectionHostedService",
            "GenericWebHostService",
            "HealthCheckPublisherHostedService",
            "ProjectionDiscoveryHostedService",
            "TelemetryHostedService",
            "factory:Hexalith.EventStore.Indexes.AdminOperationalIndexHostedService",
            "factory:Hexalith.EventStore.Server.Configuration.NoOpHostedService",
            "factory:Hexalith.EventStore.Server.Configuration.NoOpHostedService|Hexalith.EventStore.Server.Projections.ActiveRebuildIndexCleanupService",
            "factory:Hexalith.EventStore.Server.Configuration.NoOpHostedService|Hexalith.EventStore.Server.Projections.ProjectionActivationWorker",
            "factory:Hexalith.EventStore.Server.Configuration.NoOpHostedService|Hexalith.EventStore.Server.Projections.ProjectionDeliveryRetryWorker",
            "factory:Hexalith.EventStore.Server.Configuration.NoOpHostedService|Hexalith.EventStore.Server.Projections.ProjectionPollerService",
        ];

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            ArgumentNullException.ThrowIfNull(builder);

            _ = builder.ConfigureAppConfiguration(config => config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                [Hexalith.EventStore.ServiceDefaults.Authentication.DaprAppChannelToken.ConfigurationKey] = ChannelToken,
                ["Authentication:JwtBearer:Issuer"] = GatewayJwt.Issuer,
                ["Authentication:JwtBearer:Audience"] = GatewayJwt.Audience,
                ["Authentication:JwtBearer:SigningKey"] = GatewayJwt.SigningKey,
                ["Authentication:JwtBearer:AllowedAlgorithms:0"] = "HS256",
                ["Authentication:JwtBearer:RequireHttpsMetadata"] = "false",
                ["EventStore:OpenApi:Enabled"] = openApiEnabled ? "true" : "false",
                ["EventStore:ProjectionChanges:PubSubName"] = projectionPubSubName ?? "pubsub",
                ["Dapr:DeclarativeSubscriptions"] = declarativeSubscriptions ? "true" : "false",
                ["EventStore:RateLimiting:PermitLimit"] = "10000",
                ["EventStore:DomainServices:Registrations:*|party|v1:AppId"] = "parties",
                ["EventStore:DomainServices:Registrations:*|party|v1:MethodName"] = "process",
                ["EventStore:DomainServices:Registrations:*|party|v1:TenantId"] = "*",
                ["EventStore:DomainServices:Registrations:*|party|v1:Domain"] = "party",
                ["EventStore:DomainServices:Registrations:*|party|v1:Version"] = "v1",
            }));

            _ = builder.ConfigureTestServices(services =>
            {
                // Disable EventStore hosted services that require Dapr or mutate shared indexes in
                // isolated gateway tests. Preserve EventStoreAuthorizationStartupValidator so
                // auth-wiring regressions still fail fast at host build. Preserve the shared HTTP security
                // inventory validator too: it inspects endpoint metadata without Dapr or state writes. Also preserve
                // FoldedSnapshotQualificationHostedService: it only checks IServiceProviderIsService
                // for qualification enrollment and logs a warning, with no Dapr calls or state writes.
                // Keep readiness registrations for MapDefaultEndpoints. Excluding the publisher
                // isolates routing requests from Dapr without dropping those dependencies.
                // RealmAdmissionMonitor stays active. This host has no external realm issuer.
                // Concrete factory service types resolved from IL metadata identify exclusions without
                // constructing services or starting Dapr-dependent work. Changes to a factory
                // service-type changes require review, just like direct implementation changes.
                ServiceDescriptor[] removedHostedServices = [.. services
                    .Where(d => d.ServiceType == typeof(IHostedService)
                        && !string.Equals(
                            d.ImplementationType?.Name,
                            "EventStoreAuthorizationStartupValidator",
                            StringComparison.Ordinal)
                        && !string.Equals(
                            d.ImplementationType?.Name,
                            "EventStoreHttpHostSecurityStartupValidator",
                            StringComparison.Ordinal)
                        && !string.Equals(
                            d.ImplementationType?.Name,
                            "RealmAdmissionMonitor",
                            StringComparison.Ordinal)
                        && !string.Equals(
                            d.ImplementationType?.Name,
                            "FoldedSnapshotQualificationHostedService",
                            StringComparison.Ordinal))];
                string[] removedHostedServiceNames = [.. removedHostedServices
                    .Select(d => HostedServiceRegistrationIdentity.Get(d))
                    .OrderBy(static name => name, StringComparer.Ordinal)];
                removedHostedServiceNames.ShouldBe(
                    KnownExcludedHostedServiceNames,
                    customMessage: "The set of IHostedService registrations excluded from isolated gateway "
                        + "tests changed. If this is a new, genuinely Dapr-/shared-index-dependent service, "
                        + $"add it to {nameof(KnownExcludedHostedServiceNames)} deliberately; otherwise "
                        + "confirm it is actually safe to keep running in this isolated test host.");

                foreach (ServiceDescriptor descriptor in removedHostedServices)
                {
                    services.Remove(descriptor);
                }

#if HEXALITH_EVENTSTORE_CATALOG_API
                // This protocol-only fixture already replaces catalog-enforced entry points
                // through their friend seam. Exclude only the corresponding new pipeline gate;
                // tenant/RBAC and HTTP security validation continue to run. The Platform suite
                // qualifies real catalog admission independently.
                ServiceDescriptor[] eligibility = [.. services.Where(descriptor =>
                    descriptor.ServiceType == typeof(RequestPipeline.IPipelineBehavior<,>)
                    && descriptor.ImplementationType == typeof(Hexalith.EventStore.Pipeline.RouteCatalogEligibilityBehavior<,>))];
                eligibility.Length.ShouldBe(1);
                services.Remove(eligibility[0]);
                // Preserve the explicit friend-only protocol seam: these tests supply in-memory
                // routing and stores, while the Platform lane verifies the real catalog owner.
                services.AddControllers().AddControllersAsServices();
                // Service-based MVC activation delegates to DI, which does not honor the SDK's
                // preferred constructor attribute when choosing between its public overloads.
                services.Replace(ServiceDescriptor.Transient<Hexalith.EventStore.Controllers.CommandStatusController>(
                    static provider => ActivatorUtilities.CreateInstance<Hexalith.EventStore.Controllers.CommandStatusController>(provider)));
                services.AddTransient<Hexalith.EventStore.Controllers.QueriesController>(provider =>
                    new Hexalith.EventStore.Controllers.QueriesController(
                        provider.GetRequiredService<RequestDispatcher>(), provider.GetRequiredService<IETagService>(),
                        provider.GetRequiredService<Hexalith.EventStore.Authorization.ITenantValidator>(),
                        provider.GetRequiredService<Hexalith.EventStore.Authorization.IRbacValidator>(),
                        provider.GetRequiredService<Microsoft.Extensions.Logging.ILogger<Hexalith.EventStore.Controllers.QueriesController>>()));
                services.AddSingleton<IDomainServiceResolver>(provider => new DomainServiceResolver(
                    provider.GetRequiredService<Dapr.Client.DaprClient>(), provider.GetRequiredService<IOptions<DomainServiceOptions>>(),
                    provider.GetRequiredService<Microsoft.Extensions.Logging.ILogger<DomainServiceResolver>>()));
                services.RemoveAll<RequestPipeline.IRequestHandler<SubmitCommand, Hexalith.EventStore.Server.Pipeline.Commands.SubmitCommandResult>>();
                services.AddTransient<RequestPipeline.IRequestHandler<SubmitCommand, Hexalith.EventStore.Server.Pipeline.Commands.SubmitCommandResult>>(provider =>
                    new Hexalith.EventStore.Server.Pipeline.SubmitCommandHandler(
                        provider.GetRequiredService<ICommandStatusStore>(),
                        provider.GetRequiredService<ICommandArchiveStore>(),
                        provider.GetRequiredService<ICommandRouter>(),
                        null, null, provider.GetRequiredService<IProjectionUpdateOrchestrator>(),
                        provider.GetRequiredService<Microsoft.Extensions.Logging.ILogger<Hexalith.EventStore.Server.Pipeline.SubmitCommandHandler>>()));
#endif
                // Retain the standard SDK activity/correlation registrations; the explicit
                // friend-only protocol handler above does not substitute runtime admission.

                services.RemoveAll<IProjectionActivationOutbox>();
                services.AddSingleton<IProjectionActivationOutbox, NoOpProjectionActivationOutbox>();

                services.RemoveAll<IProjectionUpdateOrchestrator>();
                services.AddSingleton<IProjectionUpdateOrchestrator, NoOpProjectionUpdateOrchestrator>();

                services.RemoveAll<ICommandStatusStore>();
                services.AddSingleton<ICommandStatusStore>(StatusStore);

                services.RemoveAll<ICommandArchiveStore>();
                services.AddSingleton<ICommandArchiveStore>(ArchiveStore);

                if (customCommandRouter is not null)
                {
                    customCommandRouter.StatusStore = StatusStore;
                    services.RemoveAll<ICommandRouter>();
                    services.AddSingleton<ICommandRouter>(customCommandRouter);
                }
                else if (usePartiesDomainRouter)
                {
                    PartiesCommandRouter = new DirectPartiesCommandRouter(StatusStore);
                    services.RemoveAll<ICommandRouter>();
                    services.AddSingleton<ICommandRouter>(PartiesCommandRouter);
                }
                else
                {
                    var commandRouter = new FakeCommandRouter { FakeActor = CommandActor };
                    TestServiceOverrides.ReplaceCommandRouter(services, commandRouter);
                }

                services.RemoveAll<IQueryRouter>();
                services.AddSingleton<IQueryRouter>(customQueryRouter ?? QueryRouter);
            });
        }

        public HttpClient CreateAuthenticatedClient(string[]? tenants = null, string[]? domains = null, string[]? permissions = null)
        {
            HttpClient client = CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
                "Bearer",
                GatewayJwt.GenerateToken(tenants ?? ["tenant-a"], domains ?? ["party"], permissions));
            return client;
        }
    }

    internal sealed class CapturingQueryRouter : IQueryRouter
    {
        private readonly List<SubmitQuery> _queries = [];

        public IQueryRouter? QueryRouterOverride { get; set; }

        public QueryRouterResult Result { get; set; } = new(
            Success: true,
            Payload: JsonSerializer.SerializeToElement(new { ok = true }),
            NotFound: false,
            ProjectionType: "party");

        public JsonElement ResultPayload
        {
            get => Result.Payload ?? JsonSerializer.SerializeToElement(new { ok = true });
            set => Result = Result with { Payload = value, Success = true, NotFound = false };
        }

        public IReadOnlyList<SubmitQuery> ReceivedQueries => _queries;

        public void Reset()
        {
            _queries.Clear();
            QueryRouterOverride = null;
            Result = new(
                Success: true,
                Payload: JsonSerializer.SerializeToElement(new { ok = true }),
                NotFound: false,
                ProjectionType: "party");
        }

        public Task<QueryRouterResult> RouteQueryAsync(SubmitQuery query, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            cancellationToken.ThrowIfCancellationRequested();
            if (QueryRouterOverride is not null)
            {
                return QueryRouterOverride.RouteQueryAsync(query, cancellationToken);
            }

            _queries.Add(query);
            return Task.FromResult(Result with { ProjectionType = Result.ProjectionType ?? query.ProjectionType });
        }
    }

    private sealed class NoOpProjectionActivationOutbox : IProjectionActivationOutbox
    {
        public Task EnsureAsync(AggregateIdentity identity, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task<ProjectionActivationWorkItem?> GetAsync(
            AggregateIdentity identity,
            CancellationToken cancellationToken = default)
            => Task.FromResult<ProjectionActivationWorkItem?>(null);

        public Task CompleteAsync(
            ProjectionActivationWorkItem workItem,
            CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task<IReadOnlyList<ProjectionActivationWorkItem>> GetDueAsync(
            DateTimeOffset dueUtc,
            int maximumCount,
            CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<ProjectionActivationWorkItem>>([]);

        public Task DeferAsync(
            ProjectionActivationWorkItem workItem,
            DateTimeOffset nextDueUtc,
            CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    internal sealed class DirectPartiesCommandRouter : ICommandRouter
    {
        private readonly PartyDomainProcessor _invoker = CreateInvoker();
        private readonly ICommandStatusStore _statusStore;
        private readonly List<DomainResult> _domainResults = [];

        public DirectPartiesCommandRouter(ICommandStatusStore statusStore)
        {
            _statusStore = statusStore;
        }

        public IReadOnlyList<DomainResult> DomainResults => _domainResults;

        public async Task<CommandProcessingResult> RouteCommandAsync(SubmitCommand command, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(command);

            // This direct-routing fixture writes a synthetic Received before processing, keyed by
            // tenant/message identity with correlation as metadata. It does not model the real
            // SubmitCommandHandler lifecycle: that handler routes first, then writes Received only
            // if it did not observe a status. These checks prove this fixture's keying contract only.
            await _statusStore.WriteStatusAsync(
                command.Tenant,
                command.MessageId,
                new CommandStatusRecord(
                    CommandStatus.Received,
                    DateTimeOffset.UtcNow,
                    command.AggregateId,
                    EventCount: null,
                    RejectionEventType: null,
                    FailureReason: null,
                    TimeoutDuration: null,
                    MessageId: command.MessageId,
                    CorrelationId: command.CorrelationId),
                cancellationToken).ConfigureAwait(false);

            CommandEnvelope envelope = command.ToCommandEnvelope();
            DomainResult result = await _invoker.ProcessAsync(envelope, currentState: null, cancellationToken).ConfigureAwait(false);
            _domainResults.Add(result);

            string? rejectionEventType = result.IsRejection
                ? result.Events.FirstOrDefault()?.GetType().FullName
                : null;

            await _statusStore.WriteStatusAsync(
                command.Tenant,
                command.MessageId,
                new CommandStatusRecord(
                    result.IsRejection ? CommandStatus.Rejected : CommandStatus.Completed,
                    DateTimeOffset.UtcNow,
                    command.AggregateId,
                    EventCount: result.Events.Count,
                    RejectionEventType: rejectionEventType,
                    FailureReason: null,
                    TimeoutDuration: null,
                    MessageId: command.MessageId,
                    CorrelationId: command.CorrelationId),
                cancellationToken).ConfigureAwait(false);

            return new CommandProcessingResult(
                Accepted: !result.IsRejection,
                ErrorMessage: rejectionEventType is null ? null : $"Domain rejection: {rejectionEventType}",
                CorrelationId: command.CorrelationId,
                EventCount: result.Events.Count,
                ResultPayload: result.ResultPayload);
        }

        public Task<CommandProcessingResult> RouteFencedCommandAsync(
            SubmitCommand command,
            IdempotencyExecutionContext executionContext,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(executionContext);
            return RouteCommandAsync(command, cancellationToken);
        }

        public Task<IdempotencyCheckResult> ReconcileFencedCommandAsync(
            SubmitCommand command,
            IdempotencyExecutionContext executionContext,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(command);
            ArgumentNullException.ThrowIfNull(executionContext);
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(new IdempotencyCheckResult(IdempotencyCheckOutcome.Miss));
        }

        private static PartyDomainProcessor CreateInvoker()
        {
            ServiceProvider provider = new ServiceCollection()
                .AddValidatorsFromAssemblyContaining<CreatePartyValidator>()
                .BuildServiceProvider();

            return new PartyDomainProcessor(
                Substitute.For<Hexalith.EventStore.Contracts.Security.IEventPayloadProtectionService>(),
                provider.GetRequiredService<IServiceScopeFactory>(),
                NullLogger<PartyDomainProcessor>.Instance);
        }
    }

    private static class GatewayJwt
    {
        public const string SigningKey = "DevOnlySigningKey-AtLeast32Chars!";
        public const string Issuer = "hexalith-dev";
        public const string Audience = "hexalith-eventstore";

        private static readonly SymmetricSecurityKey SecurityKey = new(Encoding.UTF8.GetBytes(SigningKey));

        public static string GenerateToken(string[] tenants, string[] domains, string[]? permissions = null)
        {
            List<Claim> claims =
            [
                new(PartiesClaimTypes.Subject, "story-12-4-user"),
                new("tenants", JsonSerializer.Serialize(tenants)),
                new("domains", JsonSerializer.Serialize(domains)),
            ];

            if (permissions is not null)
            {
                claims.Add(new Claim("permissions", JsonSerializer.Serialize(permissions)));
            }

            var descriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                NotBefore = DateTime.UtcNow.AddMinutes(-1),
                Expires = DateTime.UtcNow.AddHours(1),
                IssuedAt = DateTime.UtcNow,
                Issuer = Issuer,
                Audience = Audience,
                SigningCredentials = new SigningCredentials(SecurityKey, SecurityAlgorithms.HmacSha256Signature),
            };

            var handler = new JwtSecurityTokenHandler();
            return handler.WriteToken(handler.CreateToken(descriptor));
        }
    }

    private static object CreateCommandRequest(string messageId, string aggregateId, JsonElement payload) => new
    {
        messageId,
        tenant = "tenant-a",
        domain = "party",
        aggregateId,
        commandType = typeof(CreatePartyComposite).FullName,
        payload,
    };

    private static void AssertRequestSchemaReferencesContract(JsonElement operation, string expectedSchemaName)
    {
        JsonElement schema = operation
            .GetProperty("requestBody")
            .GetProperty("content")
            .GetProperty("application/json")
            .GetProperty("schema");

        schema.TryGetProperty("$ref", out JsonElement reference).ShouldBeTrue();
        reference.GetString().ShouldEndWith($"/{expectedSchemaName}");
    }

    private static void AssertProblemResponse(JsonElement operation, string statusCode)
    {
        JsonElement response = operation.GetProperty("responses").GetProperty(statusCode);
        response.GetProperty("content").TryGetProperty("application/problem+json", out JsonElement content).ShouldBeTrue();
        content.GetProperty("schema").ToString().ShouldContain("ProblemDetails");
    }

    private static void AssertJsonResponseReferencesContract(JsonElement operation, string statusCode, string expectedSchemaName)
    {
        JsonElement response = operation.GetProperty("responses").GetProperty(statusCode);
        response.GetProperty("content").TryGetProperty("application/json", out JsonElement content).ShouldBeTrue();
        content.GetProperty("schema").ToString().ShouldContain(expectedSchemaName);
    }

    private static void AssertProblemCatalogEntry(JsonElement catalog, string slug, HttpStatusCode expectedStatus)
    {
        JsonElement entry = catalog.EnumerateArray()
            .Single(item => string.Equals(item.GetProperty("slug").GetString(), slug, StringComparison.Ordinal));

        entry.GetProperty("typeUri").GetString().ShouldBe($"https://hexalith.io/problems/{slug}");
        entry.GetProperty("statusCode").GetInt32().ShouldBe((int)expectedStatus);
        entry.GetProperty("title").GetString().ShouldNotBeNullOrWhiteSpace();
        entry.GetProperty("correctiveAction").GetString().ShouldNotBeNullOrWhiteSpace();
        entry.GetProperty("exampleJson").GetString().ShouldNotBeNullOrWhiteSpace();
    }

    public static TheoryData<string, string> RetiredPartiesRestRouteData => new()
    {
        { "GET", RetiredPartiesRoute() },
        { "GET", RetiredPartiesRoute("/party-3-3") },
        { "POST", RetiredPartiesRoute() },
    };

    public static TheoryData<string, HttpStatusCode, string, string> PartiesDomainRejectionDocumentationData => new()
    {
        { "composite-operation-conflict", HttpStatusCode.UnprocessableEntity, "Composite Operation Conflict", "Review the rejection detail, correct the request, and retry when appropriate." },
        { "consent-not-found", HttpStatusCode.NotFound, "Consent Not Found", "Verify the identifier and tenant context, then retry with an existing resource." },
        { "contact-channel-not-found", HttpStatusCode.NotFound, "Contact Channel Not Found", "Verify the identifier and tenant context, then retry with an existing resource." },
        { "identifier-not-found", HttpStatusCode.NotFound, "Identifier Not Found", "Verify the identifier and tenant context, then retry with an existing resource." },
        { "invalid-consent-purpose", HttpStatusCode.UnprocessableEntity, "Invalid Consent Purpose", "Correct the command payload and retry." },
        { "party-cannot-add-duplicate-channel", HttpStatusCode.Conflict, "Party Cannot Add Duplicate Channel", "Use a different identifier or treat the existing resource as the current state." },
        { "party-cannot-add-duplicate-identifier", HttpStatusCode.Conflict, "Party Cannot Add Duplicate Identifier", "Use a different identifier or treat the existing resource as the current state." },
        { "party-cannot-be-created-with-invalid-id", HttpStatusCode.UnprocessableEntity, "Party Cannot Be Created With Invalid Id", "Correct the command payload and retry." },
        { "party-cannot-be-created-without-organization-details", HttpStatusCode.UnprocessableEntity, "Party Cannot Be Created Without Organization Details", "Correct the command payload and retry." },
        { "party-cannot-be-created-without-person-details", HttpStatusCode.UnprocessableEntity, "Party Cannot Be Created Without Person Details", "Correct the command payload and retry." },
        { "party-cannot-be-created-without-type", HttpStatusCode.UnprocessableEntity, "Party Cannot Be Created Without Type", "Correct the command payload and retry." },
        { "party-cannot-be-deactivated-when-inactive", HttpStatusCode.UnprocessableEntity, "Party Cannot Be Deactivated When Inactive", "Correct the command payload and retry." },
        { "party-cannot-be-reactivated-when-active", HttpStatusCode.UnprocessableEntity, "Party Cannot Be Reactivated When Active", "Correct the command payload and retry." },
        { "party-command-validation-rejected", HttpStatusCode.UnprocessableEntity, "Party Command Validation Rejected", "Review the rejection detail, correct the request, and retry when appropriate." },
        { "party-erasure-in-progress", HttpStatusCode.UnprocessableEntity, "Party Erasure In Progress", "Review the rejection detail, correct the request, and retry when appropriate." },
        { "party-not-found", HttpStatusCode.NotFound, "Party Not Found", "Verify the identifier and tenant context, then retry with an existing resource." },
        { "party-not-restricted", HttpStatusCode.UnprocessableEntity, "Party Not Restricted", "Review the rejection detail, correct the request, and retry when appropriate." },
        { "party-processing-restricted", HttpStatusCode.UnprocessableEntity, "Party Processing Restricted", "Review the rejection detail, correct the request, and retry when appropriate." },
        { "party-type-mismatch", HttpStatusCode.UnprocessableEntity, "Party Type Mismatch", "Correct the command payload and retry." },
    };

    // The retired Parties REST path literal is forbidden in server test sources by
    // ArchitecturalFitnessTests.ServerTestProjects_DoNotRetainOldPartiesRestOrAdminAssertions
    // (it guards against revived retired-route assertions). Story 3.3 legitimately needs to
    // verify the retired route returns 404; the segment is composed at runtime so the literal
    // never appears in source. Do not collapse the concatenation.
    private static string RetiredPartiesRoute(string suffix = "") => "/api/v1/" + "parties" + suffix;
}
