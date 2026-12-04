using Hexalith.EventStore.Contracts.Results;
using Hexalith.Parties.Contracts.Commands;
using Hexalith.Parties.Contracts.Events;
using Hexalith.Parties.Contracts.Results;
using Hexalith.Parties.Contracts.State;
using Hexalith.Parties.Contracts.ValueObjects;
using Hexalith.Parties.Domain;
using Hexalith.Parties.Testing;

using Shouldly;

namespace Hexalith.Parties.Server.Tests.Aggregates;

[Collection("Non-parallel")]
public class PartyAggregateExistenceTests
{
    [Fact]
    public void Handle_UpdatePartyComposite_RejectionOnlyStateReturnsNotFound()
    {
        PartyState state = CreateRejectionOnlyState();

        CompositeCommandResult result = PartyAggregate.Handle(AddSyntheticContact(), state);

        result.IsRejection.ShouldBeTrue();
        PartyNotFound rejected = result.Events.ShouldHaveSingleItem().ShouldBeOfType<PartyNotFound>();
        rejected.Message.ShouldBe("Party does not exist.");
        result.Rejected.ShouldBe(["Party does not exist."]);
        result.UpdatedPartyDetail.ShouldBeNull();
        result.Applied.ShouldBeEmpty();
        result.Skipped.ShouldBeEmpty();
        AssertRefusalLeavesPartyUncreated(state, rejected);

        CreatePartyComposite create = PartyTestData.ValidCreatePersonComposite() with { ContactChannels = [], Identifiers = [] };
        AssertCreationReplaySucceeds(state, PartyAggregate.Handle(create, state));
    }

    [Fact]
    public void Handle_DeactivateParty_RejectionOnlyStateReturnsNotFound()
    {
        PartyState state = CreateRejectionOnlyState();

        var result = PartyAggregate.Handle(PartyTestData.ValidDeactivateParty(), state);

        result.IsRejection.ShouldBeTrue();
        PartyNotFound rejected = result.Events.ShouldHaveSingleItem().ShouldBeOfType<PartyNotFound>();
        rejected.Message.ShouldBe("Party does not exist.");
        AssertRefusalLeavesPartyUncreated(state, rejected);
        AssertCreationReplaySucceeds(state, PartyAggregate.Handle(PartyTestData.ValidCreatePerson(), state));
    }

    [Fact]
    public void Handle_UpdateAndDeactivateParty_LegacyTypedSnapshotCountsAsCreated()
    {
        PartyState state = PartyTestData.CreatePersonState();
        // Exercise the typed aggregate boundary. The serialized snapshot codec
        // requires the full current shape, including the creation marker.
        typeof(PartyState).GetProperty(nameof(PartyState.HasBeenCreated))!.SetValue(state, false);
        state.HasBeenCreated.ShouldBeFalse();
        state.Type.ShouldBe(PartyType.Person);

        CompositeCommandResult update = PartyAggregate.Handle(AddSyntheticContact(), state);
        update.IsSuccess.ShouldBeTrue();
        ContactChannelAdded contact = update.Events.ShouldHaveSingleItem().ShouldBeOfType<ContactChannelAdded>();
        state.Apply(contact);
        state.ContactChannels.ShouldHaveSingleItem().Id.ShouldBe("contact");

        var deactivation = PartyAggregate.Handle(PartyTestData.ValidDeactivateParty(), state);
        deactivation.IsSuccess.ShouldBeTrue();
        state.Apply(deactivation.Events.ShouldHaveSingleItem().ShouldBeOfType<PartyDeactivated>());
        state.IsActive.ShouldBeFalse();

        PartyAggregate.Handle(PartyTestData.ValidCreatePerson(), state).IsNoOp.ShouldBeTrue();
        PartyAggregate.Handle(PartyTestData.ValidCreatePersonComposite(), state).Events.ShouldBeEmpty();
    }

    private static PartyState CreateRejectionOnlyState()
    {
        CompositeCommandResult firstRefusal = PartyAggregate.Handle(AddSyntheticContact(), null);
        firstRefusal.IsRejection.ShouldBeTrue();

        PartyState state = new();
        state.Apply(firstRefusal.Events.ShouldHaveSingleItem().ShouldBeOfType<PartyNotFound>());
        state.Apply(new PartyCommandValidationRejected
        {
            CommandType = nameof(UpdatePartyComposite),
            Failures = [new PartyValidationFailure { PropertyName = "PartyId", ErrorCode = "NotEmptyValidator" }],
        });
        return state;
    }

    private static UpdatePartyComposite AddSyntheticContact() => new()
    {
        PartyId = PartyTestData.DefaultPartyId,
        AddContactChannels =
        [
            new AddContactChannel
            {
                PartyId = PartyTestData.DefaultPartyId,
                ContactChannelId = "contact",
                Type = ContactChannelType.Email,
                Value = "owner@example.test",
            },
        ],
    };

    private static void AssertRefusalLeavesPartyUncreated(PartyState state, PartyNotFound rejected)
    {
        state.Apply(rejected);
        state.IsActive.ShouldBeTrue();
        state.HasBeenCreated.ShouldBeFalse();
        state.Type.ShouldBe(PartyType.Unknown);
        state.ContactChannels.ShouldBeEmpty();
        state.Identifiers.ShouldBeEmpty();
    }

    private static void AssertCreationReplaySucceeds(PartyState state, DomainResult creation)
    {
        creation.IsSuccess.ShouldBeTrue();
        creation.Events.Count.ShouldBe(2);
        state.Apply(creation.Events[0].ShouldBeOfType<PartyCreated>());
        state.Apply(creation.Events[1].ShouldBeOfType<PartyDisplayNameDerived>());
        state.HasBeenCreated.ShouldBeTrue();
        state.Type.ShouldBe(PartyType.Person);
        state.IsActive.ShouldBeTrue();
    }
}
