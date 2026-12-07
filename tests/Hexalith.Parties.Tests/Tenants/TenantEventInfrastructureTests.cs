using System.Text.Json;

using Dapr;

using Hexalith.EventStore.Contracts.Events;
using Hexalith.EventStore.Client.Subscriptions;
using Hexalith.EventStore.DomainService;
using Hexalith.Parties.Authorization;
using Hexalith.Parties.Extensions;
using Hexalith.Tenants.Client.Projections;
using Hexalith.Tenants.Client.Registration;
using Hexalith.Tenants.Contracts.Enums;
using Hexalith.Tenants.Contracts.Events;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using Shouldly;

namespace Hexalith.Parties.Tests.Tenants;

public class TenantEventInfrastructureTests {
    private const string TenantCreatedMessageId = "01HYX7QS3NP8M4KQJR5A7CVWK1";
    private const string TenantMembershipMessageId = "01HYX7QS3NP8M4KQJR5A7CVWK2";
    private const string TenantDisabledMessageId = "01HYX7QS3NP8M4KQJR5A7CVWK3";
    private const string TenantUserRemovedMessageId = "01HYX7QS3NP8M4KQJR5A7CVWK4";
    private const string InvalidPayloadMessageId = "01HYX7QS3NP8M4KQJR5A7CVWK5";
    private const string UnknownEventMessageId = "01HYX7QS3NP8M4KQJR5A7CVWK6";

    [Fact]
    public void AddPartiesRegistersTenantsProjectionPipelineAndAccessService() {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Tenants:PubSubName"] = "pubsub",
                ["Tenants:TopicName"] = "system.tenants.events",
            })
            .Build();
        ServiceCollection services = new();
        services.AddLogging();
        services.AddSingleton(configuration);

        services.AddParties(configuration);

        using ServiceProvider provider = services.BuildServiceProvider();
        provider.GetRequiredService<ITenantProjectionStore>().ShouldNotBeNull();
        provider.GetRequiredService<EventStoreDomainEventProcessor>().ShouldNotBeNull();
        provider.GetRequiredService<ITenantAccessService>().ShouldNotBeNull();
        EventStoreDomainEventsOptions options = provider.GetRequiredService<IOptions<EventStoreDomainEventsOptions>>().Value;
        options.PubSubName.ShouldBe("pubsub");
        options.TopicName.ShouldBe("system.tenants.events");
        options.SubscriptionRoute.ShouldBe(TenantServiceCollectionExtensions.SubscriptionRoute);
        options.PayloadAggregateIdPropertyName.ShouldBe("TenantId");
    }

    [Fact]
    public async Task TenantEventProcessorAppliesSupportedEventsAndDeduplicatesByMessageId() {
        ServiceCollection services = new();
        services.AddLogging();
        services.AddHexalithTenants();
        using ServiceProvider provider = services.BuildServiceProvider();
        EventStoreDomainEventProcessor processor = provider.GetRequiredService<EventStoreDomainEventProcessor>();

        (await processor.ProcessAsync(Envelope(TenantCreatedMessageId, new TenantCreated("tenant-1", "Tenant One", null, DateTimeOffset.UtcNow))))
            .ShouldBe(EventStoreDomainEventProcessingResult.Processed);
        (await processor.ProcessAsync(Envelope(TenantMembershipMessageId, new UserAddedToTenant("tenant-1", "user-1", TenantRole.TenantContributor))))
            .ShouldBe(EventStoreDomainEventProcessingResult.Processed);
        (await processor.ProcessAsync(Envelope(TenantMembershipMessageId, new UserAddedToTenant("tenant-1", "user-1", TenantRole.TenantContributor))))
            .ShouldBe(EventStoreDomainEventProcessingResult.Duplicate);
        (await processor.ProcessAsync(Envelope(TenantMembershipMessageId, new UserAddedToTenant("tenant-1", "user-1", TenantRole.TenantReader))))
            .ShouldBe(EventStoreDomainEventProcessingResult.RetryableContentConflict);
        (await processor.ProcessAsync(Envelope(TenantDisabledMessageId, new TenantDisabled("tenant-1", DateTimeOffset.UtcNow))))
            .ShouldBe(EventStoreDomainEventProcessingResult.Processed);

        TenantLocalState state = (await provider.GetRequiredService<ITenantProjectionStore>().GetAsync("tenant-1"))!;
        state.Status.ShouldBe(TenantStatus.Disabled);
        state.Members["user-1"].ShouldBe(TenantRole.TenantContributor);
    }

    [Fact]
    public async Task TenantEventProcessorRemovesUsersAndRetriesMalformedPayloadWithoutPoisoningMessageId() {
        ServiceCollection services = new();
        services.AddLogging();
        services.AddHexalithTenants();
        using ServiceProvider provider = services.BuildServiceProvider();
        EventStoreDomainEventProcessor processor = provider.GetRequiredService<EventStoreDomainEventProcessor>();

        _ = await processor.ProcessAsync(Envelope(TenantCreatedMessageId, new TenantCreated("tenant-1", "Tenant One", null, DateTimeOffset.UtcNow)));
        _ = await processor.ProcessAsync(Envelope(TenantMembershipMessageId, new UserAddedToTenant("tenant-1", "user-1", TenantRole.TenantOwner)));
        (await processor.ProcessAsync(Envelope(TenantUserRemovedMessageId, new UserRemovedFromTenant("tenant-1", "user-1"))))
            .ShouldBe(EventStoreDomainEventProcessingResult.Processed);
        (await processor.ProcessAsync(new EventStoreDomainEventEnvelope(
            InvalidPayloadMessageId,
            "tenant-1",
            "system",
            typeof(TenantCreated).FullName!,
            4,
            DateTimeOffset.UtcNow,
            "correlation-1",
            "json",
            "{ not-json"u8.ToArray())))
            .ShouldBe(EventStoreDomainEventProcessingResult.RetryableCapabilityMismatch);
        EventStoreDomainEventEnvelope corrected = Envelope(InvalidPayloadMessageId,
            new TenantDisabled("tenant-1", DateTimeOffset.UtcNow));
        (await processor.ProcessAsync(corrected))
            .ShouldBe(EventStoreDomainEventProcessingResult.Processed);
        (await processor.ProcessAsync(corrected))
            .ShouldBe(EventStoreDomainEventProcessingResult.Duplicate);
        (await processor.ProcessAsync(Envelope(UnknownEventMessageId, "Hexalith.Tenants.Contracts.Events.DoesNotExist", "{}"u8.ToArray())))
            .ShouldBe(EventStoreDomainEventProcessingResult.SkippedUnknownEventType);

        TenantLocalState state = (await provider.GetRequiredService<ITenantProjectionStore>().GetAsync("tenant-1"))!;
        state.Members.ContainsKey("user-1").ShouldBeFalse();
        state.Status.ShouldBe(TenantStatus.Disabled);
    }

    [Fact]
    public async Task MapTenantEventSubscriptionMapsConfiguredRouteAndTopicMetadata() {
        // Pin ContentRootPath and EnvironmentName so the test does not pick up
        // ambient appsettings.json or ASPNETCORE_* env vars from the CI host.
        WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            Args = [],
            ContentRootPath = AppContext.BaseDirectory,
            EnvironmentName = "Test",
        });
        builder.Services.AddLogging();
        builder.Services.AddHexalithTenants(options =>
        {
            options.PubSubName = "pubsub";
            options.TopicName = "system.tenants.events";
        });

        await using WebApplication app = builder.Build();
        app.MapSubscribeHandler();
        app.MapEventStoreDomainEvents();

        RouteEndpoint endpoint = ((IEndpointRouteBuilder)app)
            .DataSources
            .SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>()
            .Single(e => e.RoutePattern.RawText == "/tenants/events");

        ITopicMetadata topic = endpoint.Metadata.GetMetadata<ITopicMetadata>()!;
        topic.ShouldNotBeNull();
        topic.PubsubName.ShouldBe("pubsub");
        topic.Name.ShouldBe("system.tenants.events");
    }

    [Fact]
    public async Task ProcessorRestartReprocessesSameMessageIdAgainstSharedStore() {
        // Documents the in-memory dedup limitation: deduplication is per-processor instance.
        // After a restart (new EventStoreDomainEventProcessor), the same MessageId is processed again
        // unless a durable deduplication store is configured.
        InMemoryTenantProjectionStore store = new();
        ServiceCollection services = new();
        services.AddLogging();
        services.AddSingleton<ITenantProjectionStore>(store);
        services.AddHexalithTenants();
        using ServiceProvider provider = services.BuildServiceProvider();

        DateTimeOffset createdAt = DateTimeOffset.UtcNow;
        EventStoreDomainEventProcessor first = provider.GetRequiredService<EventStoreDomainEventProcessor>();
        (await first.ProcessAsync(Envelope(TenantCreatedMessageId, new TenantCreated("tenant-1", "Tenant One", null, createdAt))))
            .ShouldBe(EventStoreDomainEventProcessingResult.Processed);
        (await first.ProcessAsync(Envelope(TenantCreatedMessageId, new TenantCreated("tenant-1", "Tenant One", null, createdAt))))
            .ShouldBe(EventStoreDomainEventProcessingResult.Duplicate);
        (await first.ProcessAsync(Envelope(TenantCreatedMessageId, new TenantCreated("tenant-1", "Tenant One", null, createdAt.AddSeconds(1)))))
            .ShouldBe(EventStoreDomainEventProcessingResult.RetryableContentConflict);

        EventStoreDomainEventProcessor restarted = new(
            provider.GetRequiredService<IServiceScopeFactory>(),
            BuildTenantEventTypeRegistry(),
            provider.GetRequiredService<ILogger<EventStoreDomainEventProcessor>>(),
            provider.GetRequiredService<IOptions<EventStoreDomainEventsOptions>>().Value.PayloadAggregateIdPropertyName);
        (await restarted.ProcessAsync(Envelope(TenantCreatedMessageId, new TenantCreated("tenant-1", "Tenant One", null, createdAt))))
            .ShouldBe(EventStoreDomainEventProcessingResult.Processed);
    }

    private static IReadOnlyDictionary<string, Type> BuildTenantEventTypeRegistry()
        => typeof(TenantCreated).Assembly
            .GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IEventPayload).IsAssignableFrom(t))
            .ToDictionary(t => t.FullName!, t => t, StringComparer.Ordinal);

    private static readonly DateTimeOffset FixedEnvelopeTimestamp = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static EventStoreDomainEventEnvelope Envelope<TEvent>(string messageId, TEvent @event)
        => Envelope(messageId, typeof(TEvent).FullName!, JsonSerializer.SerializeToUtf8Bytes(@event));

    private static EventStoreDomainEventEnvelope Envelope(string messageId, string eventTypeName, byte[] payload)
        => new(
            messageId,
            "tenant-1",
            "system",
            eventTypeName,
            1,
            FixedEnvelopeTimestamp,
            "correlation-1",
            "json",
            payload);
}
