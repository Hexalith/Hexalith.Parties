using System.Text.Json;

using FluentValidation;

using Hexalith.EventStore.Contracts.Commands;
using Hexalith.EventStore.Contracts.Events;
using Hexalith.EventStore.Contracts.Identity;
using Hexalith.EventStore.Contracts.Results;
using Hexalith.EventStore.Contracts.Serialization;
using Hexalith.EventStore.DomainService;
using Hexalith.EventStore.Contracts.Security;
using Hexalith.Parties.Contracts;
using Hexalith.Parties.Contracts.Commands;
using Hexalith.Parties.Contracts.Events;
using Hexalith.Parties.Contracts.Security;
using Hexalith.Parties.Contracts.State;
using Hexalith.Parties.Contracts.ValueObjects;
using Hexalith.Parties.Domain;
using Hexalith.Parties.Testing;
using Hexalith.Parties.Validation;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using Shouldly;

namespace Hexalith.Parties.Tests.Domain;

public sealed class BeginPartyErasureValidatorTests
{
    private readonly BeginPartyErasureValidator _validator = new();

    [Fact]
    public async Task ValidateAsync_ValidCommand_PassesAsync()
    {
        var command = new BeginPartyErasure
        {
            PartyId = PartyTestData.DefaultPartyId,
            TenantId = PartyTestData.DefaultTenantId,
            StartedAt = new DateTimeOffset(2026, 12, 26, 12, 0, 0, TimeSpan.Zero),
            ExpectedRequestedAt = new DateTimeOffset(2026, 12, 26, 11, 0, 0, TimeSpan.Zero),
            GracePeriodEndsAt = new DateTimeOffset(2026, 12, 26, 11, 30, 0, TimeSpan.Zero),
        };

        FluentValidation.Results.ValidationResult result = await _validator.ValidateAsync(
            command, TestContext.Current.CancellationToken);

        result.IsValid.ShouldBeTrue();
    }

    [Theory]
    [InlineData("", "tenant-a", true, "PartyId")]
    [InlineData("invalid/party", "tenant-a", true, "PartyId")]
    [InlineData("party-1", "", true, "TenantId")]
    [InlineData("party-1", "tenant-a", false, "StartedAt")]
    public async Task ValidateAsync_InvalidFields_FailExpectedPropertyAsync(
        string partyId,
        string tenantId,
        bool validStartedAt,
        string expectedProperty)
    {
        var command = new BeginPartyErasure
        {
            PartyId = partyId,
            TenantId = tenantId,
            StartedAt = validStartedAt
                ? new DateTimeOffset(2026, 12, 26, 12, 0, 0, TimeSpan.Zero)
                : default,
            ExpectedRequestedAt = new DateTimeOffset(2026, 12, 26, 11, 0, 0, TimeSpan.Zero),
            GracePeriodEndsAt = new DateTimeOffset(2026, 12, 26, 11, 0, 0, TimeSpan.Zero),
        };

        FluentValidation.Results.ValidationResult result = await _validator.ValidateAsync(
            command, TestContext.Current.CancellationToken);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(error => error.PropertyName == expectedProperty);
    }

    [Theory]
    [InlineData(false, "ExpectedRequestedAt")]
    [InlineData(true, "GracePeriodEndsAt")]
    public async Task ValidateAsync_InvalidGraceFence_FailsExpectedPropertyAsync(bool graceBeforeRequest, string expectedProperty)
    {
        DateTimeOffset requestedAt = new(2026, 12, 26, 11, 0, 0, TimeSpan.Zero);
        var command = new BeginPartyErasure
        {
            PartyId = PartyTestData.DefaultPartyId,
            TenantId = PartyTestData.DefaultTenantId,
            StartedAt = new DateTimeOffset(2026, 12, 26, 12, 0, 0, TimeSpan.Zero),
            ExpectedRequestedAt = graceBeforeRequest ? requestedAt : default,
            GracePeriodEndsAt = graceBeforeRequest ? requestedAt.AddSeconds(-1) : requestedAt,
        };

        FluentValidation.Results.ValidationResult result = await _validator.ValidateAsync(
            command, TestContext.Current.CancellationToken);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(error => error.PropertyName == expectedProperty);
    }

    [Fact]
    public async Task PartyDomainProcessor_DispatchesAndValidatesBeginPartyErasureAsync()
    {
        ServiceCollection services = new();
        services.AddValidatorsFromAssemblyContaining<BeginPartyErasureValidator>();
        using ServiceProvider provider = services.BuildServiceProvider();

        IEventPayloadProtectionService protection = Substitute.For<IEventPayloadProtectionService>();
        var processor = new PartyDomainProcessor(
            protection,
            provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<PartyDomainProcessor>.Instance);

        PartyState pendingState = PartyTestData.CreateErasurePendingState();
        DateTimeOffset requestedAt = pendingState.ErasureRequestedAt.ShouldNotBeNull();
        DateTimeOffset startedAt = requestedAt.AddMinutes(1);
        BeginPartyErasure valid = new()
        {
            PartyId = PartyTestData.DefaultPartyId,
            TenantId = PartyTestData.DefaultTenantId,
            StartedAt = startedAt,
            ExpectedRequestedAt = requestedAt,
            GracePeriodEndsAt = requestedAt,
        };
        var envelope = new CommandEnvelope(
            MessageId: "01HX0000000000000000000001",
            TenantId: PartyTestData.DefaultTenantId,
            Domain: "party",
            AggregateId: PartyTestData.DefaultPartyId,
            CommandType: nameof(BeginPartyErasure),
            Payload: JsonSerializer.SerializeToUtf8Bytes(valid, PartiesJsonOptions.Default),
            CorrelationId: "01HX0000000000000000000001",
            CausationId: null,
            UserId: "parties-erasure-worker",
            Extensions: null);

        protection.UnprotectEventPayloadAsync(Arg.Any<AggregateIdentity>(), Arg.Any<string>(), Arg.Any<byte[]>(),
            Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(call => new PayloadProtectionResult(call.Arg<byte[]>(), "json"));
        var metadata = new EventStorePayloadProtectionMetadata(PayloadProtectionState.Protected,
            EventStorePayloadProtectionMetadata.CurrentMetadataVersion, "parties-aes-gcm-json-fields",
            KeyAlias: null, ContentHint: "application/json",
            new Dictionary<string, string> { ["format"] = "json+pdenc-v1", ["field-envelope"] = "pdenc-v1" });
        EventEnvelope created = PartyDomainProcessorValidationTests.CreateEventEnvelope(envelope, 1, typeof(PartyCreated).FullName!,
            JsonSerializer.SerializeToUtf8Bytes(new PartyCreated
            {
                Type = PartyType.Person, PersonDetails = new PersonDetails { FirstName = "Ada", LastName = "Example" },
            }), "json");
        var history = new DomainServiceCurrentState(null, [
            new EventEnvelope(created.Metadata, created.Payload,
                EventStorePayloadProtectionMetadataCarrier.Write((IReadOnlyDictionary<string, string>?)null, metadata)),
            PartyDomainProcessorValidationTests.CreateEventEnvelope(envelope, 2, typeof(ErasePartyRequested).FullName!,
                JsonSerializer.SerializeToUtf8Bytes(new ErasePartyRequested
                {
                    PartyId = valid.PartyId, TenantId = valid.TenantId, RequestedAt = requestedAt, RequestedBy = "operator",
                }), "json"),
        ], 0, 2);
        DomainResult result = await processor.ProcessAsync(envelope, history, TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        PartyErasureStarted started = result.Events.ShouldHaveSingleItem().ShouldBeOfType<PartyErasureStarted>();
        started.StartedAt.ShouldBe(startedAt);

        // Invalid payload rejects through FluentValidation with PartyCommandValidationRejected
        BeginPartyErasure invalid = valid with { StartedAt = default };
        CommandEnvelope invalidEnvelope = envelope with
        {
            Payload = JsonSerializer.SerializeToUtf8Bytes(invalid, PartiesJsonOptions.Default),
        };
        DomainResult rejected = await processor.ProcessAsync(invalidEnvelope, pendingState, TestContext.Current.CancellationToken);
        rejected.IsRejection.ShouldBeTrue();
        PartyCommandValidationRejected validation = rejected.Events.ShouldHaveSingleItem()
            .ShouldBeOfType<PartyCommandValidationRejected>();
        validation.Failures.ShouldContain(f => f.PropertyName == nameof(BeginPartyErasure.StartedAt));
    }
}
