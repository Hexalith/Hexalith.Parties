using Hexalith.EventStore.Contracts.Events;
using Hexalith.Parties.Contracts.Events;
using Hexalith.Parties.Contracts.Models;
using Hexalith.Parties.Contracts.ValueObjects;
using Hexalith.Parties.Projections.Handlers;
using Hexalith.Parties.Testing;

using Shouldly;

namespace Hexalith.Parties.Projections.Tests.Handlers;

public class PartyIndexProjectionHandlerTests
{
    private const string PartyId = PartyTestData.DefaultPartyId;

    // --- 5.2: PartyCreated Person ---

    [Fact]
    public void Apply_PartyCreated_Person_CreatesPartyIndexEntryWithDerivedDisplayName()
    {
        PartyCreated @event = new()
        {
            Type = PartyType.Person,
            PersonDetails = PartyTestData.ValidPersonDetails(),
        };

        PartyIndexEntry? result = PartyIndexProjectionHandler.Apply(PartyId, @event, null);

        result.ShouldNotBeNull();
        result.Id.ShouldBe(PartyId);
        result.Type.ShouldBe(PartyType.Person);
        result.IsActive.ShouldBeTrue();
        result.DisplayName.ShouldBe("John Doe");
        result.SortName.ShouldBe("Doe, John");
        result.CreatedAt.ShouldNotBe(default);
        result.LastModifiedAt.ShouldNotBe(default);
    }

    [Fact]
    public void Apply_PartyCreated_PersonWithRedactedNames_DoesNotThrow()
    {
        // Crypto-shredded replay redacts encrypted personal-data leaves to JSON null.
        PartyCreated @event = new()
        {
            Type = PartyType.Person,
            PersonDetails = new PersonDetails { FirstName = null!, LastName = null! },
        };

        PartyIndexEntry? result = PartyIndexProjectionHandler.Apply(PartyId, @event, null);

        result.ShouldNotBeNull();
        result.DisplayName.ShouldBeEmpty();
        result.SortName.ShouldBeEmpty();
    }

    [Fact]
    public void Apply_PartyCreated_WhenStateExists_DoesNotResetIndexEntry()
    {
        PartyIndexEntry state = CreatePersonIndexEntry() with
        {
            DisplayName = "Jane Smith",
        };
        PartyCreated @event = new()
        {
            Type = PartyType.Person,
            PersonDetails = PartyTestData.ValidPersonDetails(),
        };

        PartyIndexEntry? result = PartyIndexProjectionHandler.Apply(PartyId, @event, state);

        result = result.ShouldNotBeNull();
        result.ShouldBe(state);
        result.DisplayName.ShouldBe("Jane Smith");
    }

    // --- 5.3: PartyCreated Organization ---

    [Fact]
    public void Apply_PartyCreated_Organization_CreatesPartyIndexEntryWithLegalName()
    {
        PartyCreated @event = new()
        {
            Type = PartyType.Organization,
            OrganizationDetails = PartyTestData.ValidOrganizationDetails(),
        };

        PartyIndexEntry? result = PartyIndexProjectionHandler.Apply(PartyId, @event, null);

        result.ShouldNotBeNull();
        result.Id.ShouldBe(PartyId);
        result.Type.ShouldBe(PartyType.Organization);
        result.IsActive.ShouldBeTrue();
        result.DisplayName.ShouldBe("Acme Corp");
        result.SortName.ShouldBe("Acme Corp");
        result.CreatedAt.ShouldNotBe(default);
        result.LastModifiedAt.ShouldNotBe(default);
    }

    // --- 5.4: PartyDisplayNameDerived ---

    [Fact]
    public void Apply_PartyDisplayNameDerived_UpdatesDisplayName()
    {
        PartyIndexEntry state = CreatePersonIndexEntry();
        PartyDisplayNameDerived @event = new()
        {
            DisplayName = "Jane Smith",
            SortName = "Smith, Jane",
        };

        PartyIndexEntry? result = PartyIndexProjectionHandler.Apply(PartyId, @event, state);

        result.ShouldNotBeNull();
        result.DisplayName.ShouldBe("Jane Smith");
        result.SortName.ShouldBe("Smith, Jane");
        result.LastModifiedAt.ShouldBeGreaterThan(state.LastModifiedAt);
    }

    [Fact]
    public void Apply_PartyDisplayNameDerived_WhenValuesUnchanged_ReturnsNull()
    {
        PartyIndexEntry state = CreatePersonIndexEntry();
        PartyDisplayNameDerived @event = new()
        {
            DisplayName = state.DisplayName,
            SortName = state.SortName,
        };

        PartyIndexEntry? result = PartyIndexProjectionHandler.Apply(PartyId, @event, state);

        result.ShouldBeNull();
    }

    // --- 5.5: PartyDeactivated ---

    [Fact]
    public void Apply_PartyDeactivated_SetsIsActiveFalse()
    {
        PartyIndexEntry state = CreatePersonIndexEntry();

        PartyIndexEntry? result = PartyIndexProjectionHandler.Apply(PartyId, new PartyDeactivated(), state);

        result.ShouldNotBeNull();
        result.IsActive.ShouldBeFalse();
        result.LastModifiedAt.ShouldBeGreaterThan(state.LastModifiedAt);
    }

    [Fact]
    public void Apply_PartyDeactivated_WhenAlreadyInactive_ReturnsNull()
    {
        PartyIndexEntry state = CreatePersonIndexEntry() with { IsActive = false };

        PartyIndexEntry? result = PartyIndexProjectionHandler.Apply(PartyId, new PartyDeactivated(), state);

        result.ShouldBeNull();
    }

    // --- 5.6: PartyReactivated ---

    [Fact]
    public void Apply_PartyReactivated_SetsIsActiveTrue()
    {
        PartyIndexEntry state = CreatePersonIndexEntry() with { IsActive = false };

        PartyIndexEntry? result = PartyIndexProjectionHandler.Apply(PartyId, new PartyReactivated(), state);

        result.ShouldNotBeNull();
        result.IsActive.ShouldBeTrue();
        result.LastModifiedAt.ShouldBeGreaterThan(state.LastModifiedAt);
    }

    [Fact]
    public void Apply_PartyReactivated_WhenAlreadyActive_ReturnsNull()
    {
        PartyIndexEntry state = CreatePersonIndexEntry();

        PartyIndexEntry? result = PartyIndexProjectionHandler.Apply(PartyId, new PartyReactivated(), state);

        result.ShouldBeNull();
    }

    // --- 5.7: ContactChannelAdded ---

    [Fact]
    public void Apply_ContactChannelAdded_AddsSearchableEmailAndUpdatesLastModifiedAt()
    {
        PartyIndexEntry state = CreatePersonIndexEntry();
        ContactChannelAdded @event = new()
        {
            ContactChannelId = "cc-1",
            Type = ContactChannelType.Email,
            Value = "john@example.com",
            IsPreferred = true,
        };

        PartyIndexEntry? result = PartyIndexProjectionHandler.Apply(PartyId, @event, state);

        result.ShouldNotBeNull();
        result.Id.ShouldBe(state.Id);
        result.SearchableContactChannels.Count.ShouldBe(1);
        result.SearchableContactChannels[0].Id.ShouldBe("cc-1");
        result.SearchableContactChannels[0].Type.ShouldBe(ContactChannelType.Email);
        result.SearchableContactChannels[0].Value.ShouldBe("john@example.com");
        result.LastModifiedAt.ShouldBeGreaterThan(state.LastModifiedAt);
    }

    [Fact]
    public void Apply_ContactChannelAdded_WhenStableIdAlreadyExistsWithSameValues_ReturnsNull()
    {
        PartyIndexEntry state = CreatePersonIndexEntry() with
        {
            SearchableContactChannels =
            [
                new ContactChannel
                {
                    Id = "cc-1",
                    Type = ContactChannelType.Email,
                    Value = "john@example.com",
                    IsPreferred = true,
                },
            ],
        };
        ContactChannelAdded @event = new()
        {
            ContactChannelId = "cc-1",
            Type = ContactChannelType.Email,
            Value = "john@example.com",
            IsPreferred = true,
        };

        PartyIndexEntry? result = PartyIndexProjectionHandler.Apply(PartyId, @event, state);

        result.ShouldBeNull();
    }

    [Fact]
    public void Apply_ContactChannelUpdated_UpdatesSearchableEmailValue()
    {
        PartyIndexEntry state = CreatePersonIndexEntry() with
        {
            SearchableContactChannels =
            [
                new ContactChannel
                {
                    Id = "cc-1",
                    Type = ContactChannelType.Email,
                    Value = "old@example.com",
                    IsPreferred = false,
                },
            ],
        };

        ContactChannelUpdated @event = new()
        {
            ContactChannelId = "cc-1",
            Value = "new@example.com",
            IsPreferred = true,
        };

        PartyIndexEntry? result = PartyIndexProjectionHandler.Apply(PartyId, @event, state);

        result.ShouldNotBeNull();
        result.SearchableContactChannels.Count.ShouldBe(1);
        result.SearchableContactChannels[0].Value.ShouldBe("new@example.com");
        result.SearchableContactChannels[0].IsPreferred.ShouldBeTrue();
    }

    [Fact]
    public void Apply_ContactChannelUpdated_WhenValuesUnchanged_ReturnsNull()
    {
        PartyIndexEntry state = CreatePersonIndexEntry() with
        {
            SearchableContactChannels =
            [
                new ContactChannel
                {
                    Id = "cc-1",
                    Type = ContactChannelType.Email,
                    Value = "old@example.com",
                    IsPreferred = false,
                },
            ],
        };

        ContactChannelUpdated @event = new()
        {
            ContactChannelId = "cc-1",
        };

        PartyIndexEntry? result = PartyIndexProjectionHandler.Apply(PartyId, @event, state);

        result.ShouldBeNull();
    }

    // --- 5.8: ContactChannelRemoved ---

    [Fact]
    public void Apply_ContactChannelRemoved_RemovesSearchableEmail()
    {
        PartyIndexEntry state = CreatePersonIndexEntry() with
        {
            SearchableContactChannels =
            [
                new ContactChannel
                {
                    Id = "cc-1",
                    Type = ContactChannelType.Email,
                    Value = "john@example.com",
                    IsPreferred = true,
                },
            ],
        };
        ContactChannelRemoved @event = new() { ContactChannelId = "cc-1" };

        PartyIndexEntry? result = PartyIndexProjectionHandler.Apply(PartyId, @event, state);

        result.ShouldNotBeNull();
        result.SearchableContactChannels.ShouldBeEmpty();
        result.LastModifiedAt.ShouldBeGreaterThan(state.LastModifiedAt);
    }

    [Fact]
    public void Apply_ContactChannelRemoved_WhenStableIdIsMissing_ReturnsNull()
    {
        PartyIndexEntry state = CreatePersonIndexEntry();
        ContactChannelRemoved @event = new() { ContactChannelId = "missing" };

        PartyIndexEntry? result = PartyIndexProjectionHandler.Apply(PartyId, @event, state);

        result.ShouldBeNull();
    }

    // --- 5.9: IdentifierAdded ---

    [Fact]
    public void Apply_IdentifierAdded_AddsSearchableIdentifierAndUpdatesLastModifiedAt()
    {
        PartyIndexEntry state = CreatePersonIndexEntry();
        IdentifierAdded @event = new()
        {
            IdentifierId = "id-vat-1",
            Type = IdentifierType.VAT,
            Value = "FR12345678901",
        };

        PartyIndexEntry? result = PartyIndexProjectionHandler.Apply(PartyId, @event, state);

        result.ShouldNotBeNull();
        result.SearchableIdentifiers.Count.ShouldBe(1);
        result.SearchableIdentifiers[0].Id.ShouldBe("id-vat-1");
        result.SearchableIdentifiers[0].Value.ShouldBe("FR12345678901");
        result.LastModifiedAt.ShouldBeGreaterThan(state.LastModifiedAt);
    }

    [Fact]
    public void Apply_IdentifierAdded_WhenStableIdAlreadyExistsWithSameValues_ReturnsNull()
    {
        PartyIndexEntry state = CreatePersonIndexEntry() with
        {
            SearchableIdentifiers =
            [
                new PartyIdentifier
                {
                    Id = "id-vat-1",
                    Type = IdentifierType.VAT,
                    Value = "FR12345678901",
                },
            ],
        };
        IdentifierAdded @event = new()
        {
            IdentifierId = "id-vat-1",
            Type = IdentifierType.VAT,
            Value = "FR12345678901",
        };

        PartyIndexEntry? result = PartyIndexProjectionHandler.Apply(PartyId, @event, state);

        result.ShouldBeNull();
    }

    // --- 5.10: IdentifierRemoved ---

    [Fact]
    public void Apply_IdentifierRemoved_RemovesSearchableIdentifier()
    {
        PartyIndexEntry state = CreatePersonIndexEntry() with
        {
            SearchableIdentifiers =
            [
                new PartyIdentifier
                {
                    Id = "id-vat-1",
                    Type = IdentifierType.VAT,
                    Value = "FR12345678901",
                },
            ],
        };
        IdentifierRemoved @event = new() { IdentifierId = "id-vat-1" };

        PartyIndexEntry? result = PartyIndexProjectionHandler.Apply(PartyId, @event, state);

        result.ShouldNotBeNull();
        result.SearchableIdentifiers.ShouldBeEmpty();
        result.LastModifiedAt.ShouldBeGreaterThan(state.LastModifiedAt);
    }

    [Fact]
    public void Apply_IdentifierRemoved_WhenStableIdIsMissing_ReturnsNull()
    {
        PartyIndexEntry state = CreatePersonIndexEntry();
        IdentifierRemoved @event = new() { IdentifierId = "missing" };

        PartyIndexEntry? result = PartyIndexProjectionHandler.Apply(PartyId, @event, state);

        result.ShouldBeNull();
    }

    // --- 5.11: Unrecognized event ---

    [Fact]
    public void Apply_UnrecognizedEvent_ReturnsNull()
    {
        PartyIndexEntry state = CreatePersonIndexEntry();

        PartyIndexEntry? result = PartyIndexProjectionHandler.Apply(PartyId, new UnrecognizedEvent(), state);

        result.ShouldBeNull();
    }

    [Fact]
    public void Apply_RejectionEvent_ReturnsNull()
    {
        PartyIndexEntry state = CreatePersonIndexEntry();

        PartyIndexEntry? result = PartyIndexProjectionHandler.Apply(PartyId, new PartyCannotAddDuplicateChannel(), state);

        result.ShouldBeNull();
    }

    // --- 5.12: Null state + non-PartyCreated ---

    [Fact]
    public void Apply_NullState_NonCreatedEvent_ReturnsNull()
    {
        PartyIndexEntry? result = PartyIndexProjectionHandler.Apply(PartyId, new PartyDeactivated(), null);

        result.ShouldBeNull();
    }

    [Fact]
    public void Apply_NullState_PartyDisplayNameDerived_ReturnsNull()
    {
        PartyDisplayNameDerived @event = new()
        {
            DisplayName = "Test",
            SortName = "Test",
        };

        PartyIndexEntry? result = PartyIndexProjectionHandler.Apply(PartyId, @event, null);

        result.ShouldBeNull();
    }

    [Fact]
    public void Apply_NullState_ContactChannelAdded_ReturnsNull()
    {
        ContactChannelAdded @event = new()
        {
            ContactChannelId = "cc-1",
            Type = ContactChannelType.Email,
            Value = "test@example.com",
            IsPreferred = false,
        };

        PartyIndexEntry? result = PartyIndexProjectionHandler.Apply(PartyId, @event, null);

        result.ShouldBeNull();
    }

    // --- 5.13: Multi-event sequence ---

    [Fact]
    public void Apply_MultiEventSequence_ProducesCorrectFinalState()
    {
        // PartyCreated
        PartyCreated created = new()
        {
            Type = PartyType.Person,
            PersonDetails = PartyTestData.ValidPersonDetails(),
        };
        PartyIndexEntry? state = PartyIndexProjectionHandler.Apply(PartyId, created, null);
        state.ShouldNotBeNull();
        state.DisplayName.ShouldBe("John Doe");
        state.IsActive.ShouldBeTrue();

        // PartyDisplayNameDerived
        PartyDisplayNameDerived displayName = new()
        {
            DisplayName = "Johnathan Doe",
            SortName = "Doe, Johnathan",
        };
        state = PartyIndexProjectionHandler.Apply(PartyId, displayName, state);
        state.ShouldNotBeNull();
        state.DisplayName.ShouldBe("Johnathan Doe");

        // ContactChannelAdded x2
        ContactChannelAdded email = new()
        {
            ContactChannelId = "cc-email",
            Type = ContactChannelType.Email,
            Value = "john@example.com",
            IsPreferred = true,
        };
        state = PartyIndexProjectionHandler.Apply(PartyId, email, state);
        state.ShouldNotBeNull();
        state.DisplayName.ShouldBe("Johnathan Doe");
        state.SearchableContactChannels.Count.ShouldBe(1);

        ContactChannelAdded phone = new()
        {
            ContactChannelId = "cc-phone",
            Type = ContactChannelType.Phone,
            Value = "+33123456789",
        };
        state = PartyIndexProjectionHandler.Apply(PartyId, phone, state);
        state.ShouldNotBeNull();
        state.DisplayName.ShouldBe("Johnathan Doe");
        state.SearchableContactChannels.Count.ShouldBe(2);

        // IdentifierAdded
        IdentifierAdded vat = new()
        {
            IdentifierId = "id-vat",
            Type = IdentifierType.VAT,
            Value = "FR12345678901",
        };
        state = PartyIndexProjectionHandler.Apply(PartyId, vat, state);
        state.ShouldNotBeNull();
        state.DisplayName.ShouldBe("Johnathan Doe");
        state.SearchableIdentifiers.Count.ShouldBe(1);

        // PartyDeactivated
        state = PartyIndexProjectionHandler.Apply(PartyId, new PartyDeactivated(), state);
        state.ShouldNotBeNull();

        // Verify final state
        state.Id.ShouldBe(PartyId);
        state.Type.ShouldBe(PartyType.Person);
        state.IsActive.ShouldBeFalse();
        state.DisplayName.ShouldBe("Johnathan Doe");
        state.CreatedAt.ShouldNotBe(default);
        state.LastModifiedAt.ShouldNotBe(default);
        state.LastModifiedAt.ShouldBeGreaterThan(state.CreatedAt);
    }

    // --- Erasure tests ---

    [Fact]
    public void ApplyErasure_WithExistingEntry_ReturnsNull()
    {
        PartyIndexEntry state = CreatePersonIndexEntry();

        PartyIndexEntry? result = PartyIndexProjectionHandler.ApplyErasure(PartyId, state);

        result.ShouldBeNull();
    }

    [Fact]
    public void ApplyErasure_NullState_ReturnsNull()
    {
        PartyIndexEntry? result = PartyIndexProjectionHandler.ApplyErasure(PartyId, null);

        result.ShouldBeNull();
    }

    // --- Helper methods ---

    private static PartyIndexEntry CreatePersonIndexEntry()
    {
        return new PartyIndexEntry
        {
            Id = PartyId,
            Type = PartyType.Person,
            IsActive = true,
            DisplayName = "John Doe",
            SortName = "Doe, John",
            SearchableContactChannels = [],
            SearchableIdentifiers = [],
            CreatedAt = DateTimeOffset.UtcNow.AddMinutes(-5),
            LastModifiedAt = DateTimeOffset.UtcNow.AddMinutes(-5),
        };
    }

    private sealed record UnrecognizedEvent : IEventPayload;
}
