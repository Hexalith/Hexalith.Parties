using System.Text.Json;

using Hexalith.EventStore.Client.Aggregates;
using Hexalith.EventStore.Client.Attributes;
using Hexalith.EventStore.Contracts.Commands;
using Hexalith.EventStore.Contracts.Events;
using Hexalith.EventStore.Contracts.Results;
using Hexalith.Parties.Contracts.Commands;
using Hexalith.Parties.Contracts.Events;
using Hexalith.Parties.Contracts.Models;
using Hexalith.Parties.Contracts.Results;
using Hexalith.Parties.Contracts.Security;
using Hexalith.Parties.Contracts.State;
using Hexalith.Parties.Contracts.ValueObjects;

using SemanticId = Hexalith.Parties.Contracts.ValueObjects.PartyIdentifier;

namespace Hexalith.Parties.Domain;

[EventStoreDomain("party")]
public sealed partial class PartyAggregate : EventStoreAggregate<PartyState> {
    private const int DefaultMaxSubOperations = 100;

    public static int MaxSubOperations { get; set; } = DefaultMaxSubOperations;

    public static int GetEffectiveMaxSubOperations() => MaxSubOperations <= 0 ? DefaultMaxSubOperations : MaxSubOperations;

    // Legacy typed snapshots predate the explicit creation marker.
    private static bool HasCreationEvidence(PartyState state)
        => state.HasBeenCreated || state.Type != default;

    public static CompositeCommandResult Handle(CreatePartyComposite command, PartyState? state) {
        ArgumentNullException.ThrowIfNull(command);

        if (MaxSubOperations <= 0) {
            MaxSubOperations = DefaultMaxSubOperations;
        }

        // D17: Payload size guard
        int subOps = 1 + command.ContactChannels.Count + command.Identifiers.Count;
        if (subOps > MaxSubOperations) {
            return new CompositeCommandResult(
                [new CompositeOperationConflict { Message = $"Payload size exceeded: {subOps} sub-operations (maximum {MaxSubOperations})." }],
                applied: [],
                skipped: [],
                rejected: [$"Payload size exceeded: {subOps} sub-operations (maximum {MaxSubOperations})."]);
        }

        // PartyId validation
        if (!SemanticId.IsValid(command.PartyId)) {
            return new CompositeCommandResult(
                [new PartyCannotBeCreatedWithInvalidId()],
                applied: [],
                skipped: [],
                rejected: ["Party ID is invalid."]);
        }

        if (AgentPartyIdMapping.IsReserved(command.PartyId) || state?.AgentProvisioning is not null)
        {
            return CompositeConflict("Identity provisioning conflict.");
        }

        // Rejection-only state does not prove creation.
        if (state is not null && HasCreationEvidence(state)) {
            return new CompositeCommandResult(
                events: [],
                applied: [],
                skipped: [],
                rejected: []);
        }

        // Type validation
        if (command.Type == default) {
            return new CompositeCommandResult(
                [new PartyCannotBeCreatedWithoutType()],
                applied: [],
                skipped: [],
                rejected: ["Party type is required."]);
        }

        // PersonDetails/OrganizationDetails validation
        if (command.Type == PartyType.Person && command.PersonDetails is null) {
            return new CompositeCommandResult(
                [new PartyCannotBeCreatedWithoutPersonDetails()],
                applied: [],
                skipped: [],
                rejected: ["Person details are required for person party type."]);
        }

        if (command.Type == PartyType.Organization && command.OrganizationDetails is null) {
            return new CompositeCommandResult(
                [new PartyCannotBeCreatedWithoutOrganizationDetails()],
                applied: [],
                skipped: [],
                rejected: ["Organization details are required for organization party type."]);
        }

        for (int i = 0; i < command.ContactChannels.Count; i++) {
            AddContactChannel? channel = command.ContactChannels[i];
            if (channel is null) {
                return CompositeConflict("Contact channel operation is required.");
            }

            if (ValidateChildPartyId(channel.PartyId, command.PartyId) is { } invalidPartyId) {
                return invalidPartyId;
            }

            if (ValidateSemanticId(channel.ContactChannelId, "Contact channel ID") is { } invalidChannelId) {
                return invalidChannelId;
            }
        }

        for (int i = 0; i < command.Identifiers.Count; i++) {
            AddIdentifier? identifier = command.Identifiers[i];
            if (identifier is null) {
                return CompositeConflict("Identifier operation is required.");
            }

            if (ValidateChildPartyId(identifier.PartyId, command.PartyId) is { } invalidPartyId) {
                return invalidPartyId;
            }

            if (ValidateSemanticId(identifier.IdentifierId, "Identifier ID") is { } invalidIdentifierId) {
                return invalidIdentifierId;
            }
        }

        if (HasCaseOnlyChannelCollision(command.ContactChannels.Select(c => c.ContactChannelId)))
        {
            return CompositeConflict(ChannelIdCollisionMessage);
        }

        // Emit PartyCreated + PartyDisplayNameDerived
        List<IEventPayload> events = [];
        List<string> applied = [];
        List<string> skipped = [];

        PartyCreated created = new() {
            CreatedAt = DateTimeOffset.UtcNow,
            Type = command.Type,
            PersonDetails = command.PersonDetails,
            OrganizationDetails = command.OrganizationDetails,
        };
        events.Add(created);
        applied.Add($"Created {command.Type.ToString().ToLowerInvariant()} party");

        (string displayName, string sortName) = DeriveDisplayName(command.Type, command.PersonDetails, command.OrganizationDetails);

        PartyDisplayNameDerived nameDerived = new() {
            DisplayName = displayName,
            SortName = sortName,
        };
        events.Add(nameDerived);
        applied.Add("Derived display name");

        // Process contact channels with duplicate ID detection
        HashSet<string> seenChannelIds = new(StringComparer.Ordinal);
        for (int i = 0; i < command.ContactChannels.Count; i++) {
            AddContactChannel channel = command.ContactChannels[i];
            if (!seenChannelIds.Add(channel.ContactChannelId)) {
                skipped.Add($"Duplicate contact channel: {channel.ContactChannelId}");
                continue;
            }

            ContactChannelAdded channelAdded = new() {
                ContactChannelId = channel.ContactChannelId,
                Type = channel.Type,
                Value = channel.Value,
                IsPreferred = channel.IsPreferred,
            };
            events.Add(channelAdded);
            applied.Add($"Added contact channel: {channel.ContactChannelId} ({channel.Type})");

            if (channel.IsPreferred) {
                events.Add(new PreferredContactChannelChanged {
                    ContactChannelId = channel.ContactChannelId,
                });
                applied.Add($"Set preferred contact channel: {channel.ContactChannelId}");
            }
        }

        // Process identifiers with duplicate ID detection
        HashSet<string> seenIdentifierIds = new(StringComparer.Ordinal);
        for (int i = 0; i < command.Identifiers.Count; i++) {
            AddIdentifier identifier = command.Identifiers[i];
            if (!seenIdentifierIds.Add(identifier.IdentifierId)) {
                skipped.Add($"Duplicate identifier: {identifier.IdentifierId}");
                continue;
            }

            IdentifierAdded identifierAdded = new() {
                IdentifierId = identifier.IdentifierId,
                Type = identifier.Type,
                Value = identifier.Value,
            };
            events.Add(identifierAdded);
            applied.Add($"Added identifier: {identifier.IdentifierId} ({identifier.Type})");
        }

        PartyDetail? updatedDetail = TryBuildPartyDetail(command.PartyId, null, events);
        return new CompositeCommandResult(events, applied, skipped, [], updatedDetail);
    }

    public static CompositeCommandResult Handle(UpdatePartyComposite command, PartyState? state) {
        ArgumentNullException.ThrowIfNull(command);

        if (MaxSubOperations <= 0) {
            MaxSubOperations = DefaultMaxSubOperations;
        }

        // D17: Payload size guard — count all sub-operation lists
        int subOps = (command.PersonDetails is not null ? 1 : 0)
            + (command.OrganizationDetails is not null ? 1 : 0)
            + command.AddContactChannels.Count
            + command.UpdateContactChannels.Count
            + command.RemoveContactChannelIds.Count
            + command.AddIdentifiers.Count
            + command.RemoveIdentifierIds.Count;

        if (subOps > MaxSubOperations) {
            return new CompositeCommandResult(
                [new CompositeOperationConflict { Message = $"Payload size exceeded: {subOps} sub-operations (maximum {MaxSubOperations})." }],
                applied: [],
                skipped: [],
                rejected: [$"Payload size exceeded: {subOps} sub-operations (maximum {MaxSubOperations})."]);
        }

        if (!SemanticId.IsValid(command.PartyId)) {
            return new CompositeCommandResult(
                [new PartyCannotBeCreatedWithInvalidId()],
                applied: [],
                skipped: [],
                rejected: ["Party ID is invalid."]);
        }

        // A stream containing only rejected commands does not establish a party.
        if (state is null || !HasCreationEvidence(state)) {
            return new CompositeCommandResult(
                [new PartyNotFound { Message = "Party does not exist." }],
                applied: [],
                skipped: [],
                rejected: ["Party does not exist."]);
        }

        // Erasure guard — reject modifications during/after erasure
        if (state.ErasureStatus is not ErasureStatus.Active) {
            string erasureStatus = state.ErasureStatus == ErasureStatus.Erased
                ? ErasureStatus.Erased.ToString()
                : "ErasureInProgress";
            string message = state.ErasureStatus == ErasureStatus.Erased
                ? "Party is erased and no longer inspectable."
                : "Party erasure in progress. No modifications allowed.";

            return new CompositeCommandResult(
                [new PartyErasureInProgress
                {
                    PartyId = command.PartyId,
                    Status = erasureStatus,
                    Message = message,
                }],
                applied: [],
                skipped: [],
                rejected: [message]);
        }

        // Restriction guard — reject modifications during restriction
        if (state.IsRestricted) {
            return new CompositeCommandResult(
                [new PartyProcessingRestricted {
                    PartyId = command.PartyId,
                    TenantId = string.Empty,
                    Message = "Party processing is restricted. No modifications allowed.",
                }],
                applied: [],
                skipped: [],
                rejected: ["Party processing is restricted. No modifications allowed."]);
        }

        // No-op check — all lists empty and no details
        if (subOps == 0) {
            return new CompositeCommandResult(
                events: [],
                applied: [],
                skipped: [],
                rejected: []);
        }

        if (ValidateUpdateCompositeIds(command) is { } invalidIds) {
            return invalidIds;
        }

        // Build lookup structures from state for O(1) lookups
        Dictionary<string, ContactChannel> existingChannelsById = new(StringComparer.Ordinal);
        for (int i = 0; i < state.ContactChannels.Count; i++) {
            existingChannelsById[state.ContactChannels[i].Id] = state.ContactChannels[i];
        }

        HashSet<string> existingIdentifierIds = new(StringComparer.Ordinal);
        for (int i = 0; i < state.Identifiers.Count; i++) {
            existingIdentifierIds.Add(state.Identifiers[i].Id);
        }

        // Conflict detection — channel operations
        HashSet<string> addChannelIds = new(StringComparer.Ordinal);
        for (int i = 0; i < command.AddContactChannels.Count; i++) {
            addChannelIds.Add(command.AddContactChannels[i].ContactChannelId);
        }

        HashSet<string> updateChannelIds = new(StringComparer.Ordinal);
        for (int i = 0; i < command.UpdateContactChannels.Count; i++) {
            updateChannelIds.Add(command.UpdateContactChannels[i].ContactChannelId);
        }

        HashSet<string> removeChannelIds = new(StringComparer.Ordinal);
        List<string> orderedRemoveChannelIds = [];
        List<string> duplicateRemoveChannelIds = [];
        for (int i = 0; i < command.RemoveContactChannelIds.Count; i++) {
            string id = command.RemoveContactChannelIds[i];
            if (removeChannelIds.Add(id)) {
                orderedRemoveChannelIds.Add(id);
            }
            else {
                duplicateRemoveChannelIds.Add(id);
            }
        }

        for (int i = 0; i < command.RemoveContactChannelIds.Count; i++) {
            string id = command.RemoveContactChannelIds[i];
            if (addChannelIds.Contains(id)) {
                return new CompositeCommandResult(
                    [new CompositeOperationConflict { Message = $"Conflicting operations on same channel ID: {id}." }],
                    applied: [],
                    skipped: [],
                    rejected: [$"Conflicting operations on same channel ID: {id}."]);
            }

            if (updateChannelIds.Contains(id)) {
                return new CompositeCommandResult(
                    [new CompositeOperationConflict { Message = $"Conflicting operations on same channel ID: {id}." }],
                    applied: [],
                    skipped: [],
                    rejected: [$"Conflicting operations on same channel ID: {id}."]);
            }
        }

        // Conflict detection — identifier operations
        HashSet<string> addIdentifierIds = new(StringComparer.Ordinal);
        for (int i = 0; i < command.AddIdentifiers.Count; i++) {
            addIdentifierIds.Add(command.AddIdentifiers[i].IdentifierId);
        }

        HashSet<string> removeIdentifierIds = new(StringComparer.Ordinal);
        List<string> orderedRemoveIdentifierIds = [];
        List<string> duplicateRemoveIdentifierIds = [];
        for (int i = 0; i < command.RemoveIdentifierIds.Count; i++) {
            string id = command.RemoveIdentifierIds[i];
            if (removeIdentifierIds.Add(id)) {
                orderedRemoveIdentifierIds.Add(id);
            }
            else {
                duplicateRemoveIdentifierIds.Add(id);
            }

            if (addIdentifierIds.Contains(id)) {
                return new CompositeCommandResult(
                    [new CompositeOperationConflict { Message = $"Conflicting operations on same identifier ID: {id}." }],
                    applied: [],
                    skipped: [],
                    rejected: [$"Conflicting operations on same identifier ID: {id}."]);
            }
        }

        // ID validation — blank IDs in all operation lists
        for (int i = 0; i < command.AddContactChannels.Count; i++) {
            if (string.IsNullOrWhiteSpace(command.AddContactChannels[i].ContactChannelId)) {
                return new CompositeCommandResult(
                    [new CompositeOperationConflict { Message = "Contact channel ID is required." }],
                    applied: [],
                    skipped: [],
                    rejected: ["Contact channel ID is required."]);
            }
        }

        for (int i = 0; i < command.UpdateContactChannels.Count; i++) {
            if (string.IsNullOrWhiteSpace(command.UpdateContactChannels[i].ContactChannelId)) {
                return new CompositeCommandResult(
                    [new CompositeOperationConflict { Message = "Contact channel ID is required." }],
                    applied: [],
                    skipped: [],
                    rejected: ["Contact channel ID is required."]);
            }
        }

        for (int i = 0; i < command.RemoveContactChannelIds.Count; i++) {
            if (string.IsNullOrWhiteSpace(command.RemoveContactChannelIds[i])) {
                return new CompositeCommandResult(
                    [new CompositeOperationConflict { Message = "Contact channel ID is required." }],
                    applied: [],
                    skipped: [],
                    rejected: ["Contact channel ID is required."]);
            }
        }

        for (int i = 0; i < command.AddIdentifiers.Count; i++) {
            if (string.IsNullOrWhiteSpace(command.AddIdentifiers[i].IdentifierId)) {
                return new CompositeCommandResult(
                    [new CompositeOperationConflict { Message = "Identifier ID is required." }],
                    applied: [],
                    skipped: [],
                    rejected: ["Identifier ID is required."]);
            }
        }

        for (int i = 0; i < command.RemoveIdentifierIds.Count; i++) {
            if (string.IsNullOrWhiteSpace(command.RemoveIdentifierIds[i])) {
                return new CompositeCommandResult(
                    [new CompositeOperationConflict { Message = "Identifier ID is required." }],
                    applied: [],
                    skipped: [],
                    rejected: ["Identifier ID is required."]);
            }
        }

        // Validate UpdateContactChannels IDs exist in state (D12 all-or-nothing)
        for (int i = 0; i < command.UpdateContactChannels.Count; i++) {
            if (!existingChannelsById.ContainsKey(command.UpdateContactChannels[i].ContactChannelId)) {
                return new CompositeCommandResult(
                    [new ContactChannelNotFound { Message = "Contact channel not found." }],
                    applied: [],
                    skipped: [],
                    rejected: ["Contact channel not found."]);
            }
        }

        // Validate RemoveContactChannelIds exist in state (D12 all-or-nothing)
        for (int i = 0; i < command.RemoveContactChannelIds.Count; i++) {
            if (!existingChannelsById.ContainsKey(command.RemoveContactChannelIds[i])) {
                return new CompositeCommandResult(
                    [new ContactChannelNotFound { Message = "Contact channel not found." }],
                    applied: [],
                    skipped: [],
                    rejected: ["Contact channel not found."]);
            }
        }

        // Validate RemoveIdentifierIds exist in state (D12 all-or-nothing)
        for (int i = 0; i < command.RemoveIdentifierIds.Count; i++) {
            if (!existingIdentifierIds.Contains(command.RemoveIdentifierIds[i])) {
                return new CompositeCommandResult(
                    [new IdentifierNotFound { Message = "Identifier not found." }],
                    applied: [],
                    skipped: [],
                    rejected: ["Identifier not found."]);
            }
        }

        // PersonDetails type check
        if (command.PersonDetails is not null && state.Type != PartyType.Person) {
            return new CompositeCommandResult(
                [new PartyTypeMismatch { Message = $"Cannot update person details on a {state.Type} party." }],
                applied: [],
                skipped: [],
                rejected: [$"Cannot update person details on a {state.Type} party."]);
        }

        // OrganizationDetails type check
        if (command.OrganizationDetails is not null && state.Type != PartyType.Organization) {
            return new CompositeCommandResult(
                [new PartyTypeMismatch { Message = $"Cannot update organization details on a {state.Type} party." }],
                applied: [],
                skipped: [],
                rejected: [$"Cannot update organization details on a {state.Type} party."]);
        }

        // Only new additions can introduce collisions; exact retries remain skips.
        if (HasCaseOnlyChannelCollision(command.AddContactChannels
                .Where(c => !existingChannelsById.ContainsKey(c.ContactChannelId))
                .Select(c => c.ContactChannelId))
            || command.AddContactChannels.Any(c => !existingChannelsById.ContainsKey(c.ContactChannelId)
                && HasConflictingChannelId(state, c.ContactChannelId))
            || command.UpdateContactChannels.Any(c => HasAmbiguousChannelId(state, c.ContactChannelId)))
        {
            return CompositeConflict(ChannelIdCollisionMessage);
        }

        // Phase 2 — Event emission (all validation passed)
        List<IEventPayload> events = [];
        List<string> applied = [];
        List<string> skipped = [];

        // PersonDetails update
        if (command.PersonDetails is not null) {
            events.Add(new PersonDetailsUpdated { PersonDetails = command.PersonDetails });
            applied.Add("Updated person details");

            (string displayName, string sortName) = DeriveDisplayName(state.Type, command.PersonDetails, null);
            events.Add(new PartyDisplayNameDerived { DisplayName = displayName, SortName = sortName });
            applied.Add("Derived display name");
        }

        // OrganizationDetails update
        if (command.OrganizationDetails is not null) {
            events.Add(new OrganizationDetailsUpdated { OrganizationDetails = command.OrganizationDetails });
            applied.Add("Updated organization details");

            (string displayName, string sortName) = DeriveDisplayName(state.Type, null, command.OrganizationDetails);
            events.Add(new PartyDisplayNameDerived { DisplayName = displayName, SortName = sortName });
            applied.Add("Derived display name");
        }

        // Track the preferences the earlier events in this composite will have applied.
        Dictionary<ContactChannelType, HashSet<string>> preferencesByType = command.UpdateContactChannels.Count == 0
            ? []
            : state.ContactChannels.Where(channel => channel.IsPreferred)
                .GroupBy(channel => channel.Type)
                .ToDictionary(group => group.Key, group => group.Select(channel => channel.Id).ToHashSet(StringComparer.Ordinal));

        // AddContactChannels processing with state-duplicate and payload-duplicate detection
        HashSet<string> seenChannelIds = new(StringComparer.Ordinal);
        for (int i = 0; i < command.AddContactChannels.Count; i++) {
            AddContactChannel channel = command.AddContactChannels[i];
            if (existingChannelsById.ContainsKey(channel.ContactChannelId)) {
                skipped.Add($"Duplicate contact channel: {channel.ContactChannelId}");
                continue;
            }

            if (!seenChannelIds.Add(channel.ContactChannelId)) {
                skipped.Add($"Duplicate contact channel: {channel.ContactChannelId}");
                continue;
            }

            events.Add(new ContactChannelAdded {
                ContactChannelId = channel.ContactChannelId,
                Type = channel.Type,
                Value = channel.Value,
                IsPreferred = channel.IsPreferred,
            });
            applied.Add($"Added contact channel: {channel.ContactChannelId} ({channel.Type})");

            if (channel.IsPreferred) {
                events.Add(new PreferredContactChannelChanged { ContactChannelId = channel.ContactChannelId });
                applied.Add($"Set preferred contact channel: {channel.ContactChannelId}");
                preferencesByType[channel.Type] = new(StringComparer.Ordinal) { channel.ContactChannelId };
            }
        }

        // UpdateContactChannels processing with within-list dedup and preferred channel logic
        HashSet<string> seenUpdateChannelIds = new(StringComparer.Ordinal);
        for (int i = 0; i < command.UpdateContactChannels.Count; i++) {
            UpdateContactChannel channel = command.UpdateContactChannels[i];
            if (!seenUpdateChannelIds.Add(channel.ContactChannelId)) {
                skipped.Add($"Duplicate contact channel update: {channel.ContactChannelId}");
                continue;
            }

            ContactChannel existingChannel = existingChannelsById[channel.ContactChannelId];

            events.Add(new ContactChannelUpdated {
                ContactChannelId = channel.ContactChannelId,
                Type = channel.Type,
                Value = channel.Value,
                IsPreferred = channel.IsPreferred,
            });
            applied.Add($"Updated contact channel: {channel.ContactChannelId}");

            ContactChannelType targetType = channel.Type ?? existingChannel.Type;
            HashSet<string>? sourcePreferences = preferencesByType.GetValueOrDefault(existingChannel.Type);
            bool currentlyPreferred = sourcePreferences?.Contains(channel.ContactChannelId) == true;
            bool selectPreferred = ShouldSelectPreferredChannel(channel.IsPreferred, currentlyPreferred,
                targetType != existingChannel.Type, sourcePreferences is { Count: > 1 });

            if (channel.IsPreferred == false || selectPreferred) {
                sourcePreferences?.Remove(channel.ContactChannelId);
            }

            if (selectPreferred) {
                events.Add(new PreferredContactChannelChanged { ContactChannelId = channel.ContactChannelId });
                applied.Add($"Set preferred contact channel: {channel.ContactChannelId}");
                preferencesByType[targetType] = new(StringComparer.Ordinal) { channel.ContactChannelId };
            }
        }

        // RemoveContactChannelIds processing (using deduplicated order-preserving list from validation)
        for (int i = 0; i < duplicateRemoveChannelIds.Count; i++) {
            skipped.Add($"Duplicate contact channel removal: {duplicateRemoveChannelIds[i]}");
        }

        foreach (string id in orderedRemoveChannelIds) {
            events.Add(new ContactChannelRemoved { ContactChannelId = id });
            applied.Add($"Removed contact channel: {id}");
        }

        // AddIdentifiers processing with state-duplicate and payload-duplicate detection
        HashSet<string> seenIdentifierIds = new(StringComparer.Ordinal);
        for (int i = 0; i < command.AddIdentifiers.Count; i++) {
            AddIdentifier identifier = command.AddIdentifiers[i];
            if (existingIdentifierIds.Contains(identifier.IdentifierId)) {
                skipped.Add($"Duplicate identifier: {identifier.IdentifierId}");
                continue;
            }

            if (!seenIdentifierIds.Add(identifier.IdentifierId)) {
                skipped.Add($"Duplicate identifier: {identifier.IdentifierId}");
                continue;
            }

            events.Add(new IdentifierAdded {
                IdentifierId = identifier.IdentifierId,
                Type = identifier.Type,
                Value = identifier.Value,
            });
            applied.Add($"Added identifier: {identifier.IdentifierId} ({identifier.Type})");
        }

        // RemoveIdentifierIds processing (using deduplicated order-preserving list from validation)
        for (int i = 0; i < duplicateRemoveIdentifierIds.Count; i++) {
            skipped.Add($"Duplicate identifier removal: {duplicateRemoveIdentifierIds[i]}");
        }

        foreach (string id in orderedRemoveIdentifierIds) {
            events.Add(new IdentifierRemoved { IdentifierId = id });
            applied.Add($"Removed identifier: {id}");
        }

        PartyDetail? updatedDetail = TryBuildPartyDetail(command.PartyId, state, events);
        return new CompositeCommandResult(events, applied, skipped, [], updatedDetail);
    }

    private static CompositeCommandResult? ValidateUpdateCompositeIds(UpdatePartyComposite command) {
        for (int i = 0; i < command.AddContactChannels.Count; i++) {
            AddContactChannel? channel = command.AddContactChannels[i];
            if (channel is null) {
                return CompositeConflict("Contact channel operation is required.");
            }

            if (ValidateChildPartyId(channel.PartyId, command.PartyId) is { } invalidPartyId) {
                return invalidPartyId;
            }

            if (ValidateSemanticId(channel.ContactChannelId, "Contact channel ID") is { } invalidChannelId) {
                return invalidChannelId;
            }
        }

        for (int i = 0; i < command.UpdateContactChannels.Count; i++) {
            UpdateContactChannel? channel = command.UpdateContactChannels[i];
            if (channel is null) {
                return CompositeConflict("Contact channel operation is required.");
            }

            if (ValidateChildPartyId(channel.PartyId, command.PartyId) is { } invalidPartyId) {
                return invalidPartyId;
            }

            if (ValidateSemanticId(channel.ContactChannelId, "Contact channel ID") is { } invalidChannelId) {
                return invalidChannelId;
            }
        }

        for (int i = 0; i < command.RemoveContactChannelIds.Count; i++) {
            if (ValidateSemanticId(command.RemoveContactChannelIds[i], "Contact channel ID") is { } invalidChannelId) {
                return invalidChannelId;
            }
        }

        for (int i = 0; i < command.AddIdentifiers.Count; i++) {
            AddIdentifier? identifier = command.AddIdentifiers[i];
            if (identifier is null) {
                return CompositeConflict("Identifier operation is required.");
            }

            if (ValidateChildPartyId(identifier.PartyId, command.PartyId) is { } invalidPartyId) {
                return invalidPartyId;
            }

            if (ValidateSemanticId(identifier.IdentifierId, "Identifier ID") is { } invalidIdentifierId) {
                return invalidIdentifierId;
            }
        }

        for (int i = 0; i < command.RemoveIdentifierIds.Count; i++) {
            if (ValidateSemanticId(command.RemoveIdentifierIds[i], "Identifier ID") is { } invalidIdentifierId) {
                return invalidIdentifierId;
            }
        }

        return null;
    }

    private static CompositeCommandResult? ValidateChildPartyId(string? childPartyId, string parentPartyId) {
        if (string.IsNullOrWhiteSpace(childPartyId)) {
            return CompositeConflict("Party ID is required.");
        }

        if (!SemanticId.IsValid(childPartyId)) {
            return CompositeConflict("Party ID is invalid.");
        }

        return string.Equals(childPartyId, parentPartyId, StringComparison.Ordinal)
            ? null
            : CompositeConflict("Child party ID must match composite party ID.");
    }

    private static CompositeCommandResult? ValidateSemanticId(string? value, string label) {
        if (string.IsNullOrWhiteSpace(value)) {
            return CompositeConflict($"{label} is required.");
        }

        return SemanticId.IsValid(value)
            ? null
            : CompositeConflict($"{label} is invalid.");
    }

    private static CompositeCommandResult CompositeConflict(string message)
        => new(
            [new CompositeOperationConflict { Message = message }],
            applied: [],
            skipped: [],
            rejected: [message]);

    private static DomainResult? ValidateStandaloneSemanticId(string? value, string label) {
        if (string.IsNullOrWhiteSpace(value)) {
            return DomainResult.Rejection([new CompositeOperationConflict { Message = $"{label} is required." }]);
        }

        return SemanticId.IsValid(value)
            ? null
            : DomainResult.Rejection([new CompositeOperationConflict { Message = $"{label} is invalid." }]);
    }

    public static DomainResult Handle(CreateParty command, PartyState? state) {
        ArgumentNullException.ThrowIfNull(command);

        if (!SemanticId.IsValid(command.PartyId)) {
            return DomainResult.Rejection([new PartyCannotBeCreatedWithInvalidId()]);
        }

        if (AgentPartyIdMapping.IsReserved(command.PartyId) || state?.AgentProvisioning is not null)
        {
            return DomainResult.Rejection([new CompositeOperationConflict { Message = "Identity provisioning conflict." }]);
        }

        // Explicit evidence preserves legacy creation and rejection-only recovery.
        if (state is not null && HasCreationEvidence(state)) {
            return DomainResult.NoOp();
        }

        // AC#4: Reject if no party type specified (default enum = 0)
        if (command.Type == default) {
            return DomainResult.Rejection([new PartyCannotBeCreatedWithoutType()]);
        }

        if (command.Type == PartyType.Person && command.PersonDetails is null) {
            return DomainResult.Rejection([new PartyCannotBeCreatedWithoutPersonDetails()]);
        }

        if (command.Type == PartyType.Organization && command.OrganizationDetails is null) {
            return DomainResult.Rejection([new PartyCannotBeCreatedWithoutOrganizationDetails()]);
        }

        // AC#1 + AC#2: Emit PartyCreated + PartyDisplayNameDerived
        PartyCreated created = new() {
            CreatedAt = DateTimeOffset.UtcNow,
            Type = command.Type,
            PersonDetails = command.PersonDetails,
            OrganizationDetails = command.OrganizationDetails,
        };

        (string displayName, string sortName) = DeriveDisplayName(command.Type, command.PersonDetails, command.OrganizationDetails);

        PartyDisplayNameDerived nameDerived = new() {
            DisplayName = displayName,
            SortName = sortName,
        };

        return SuccessWithUpdatedPartyDetail(command.PartyId, null, [created, nameDerived]);
    }

    public static DomainResult Handle(UpdatePersonDetails command, PartyState? state) {
        ArgumentNullException.ThrowIfNull(command);

        if (state is null) {
            return DomainResult.Rejection([new PartyNotFound { Message = "Party does not exist." }]);
        }

        DomainResult? erasureRejection = RejectIfErasureInProgress(state);
        if (erasureRejection is not null) {
            return erasureRejection;
        }

        DomainResult? restrictionRejection = RejectIfRestricted(command.PartyId, null, state);
        if (restrictionRejection is not null) {
            return restrictionRejection;
        }

        if (state.Type != PartyType.Person) {
            return DomainResult.Rejection([new PartyTypeMismatch { Message = $"Cannot update person details on a {state.Type} party." }]);
        }

        if (command.PersonDetails is null) {
            return DomainResult.Rejection([new PartyTypeMismatch { Message = "Person details are required." }]);
        }

        PersonDetailsUpdated updated = new() {
            PersonDetails = command.PersonDetails,
        };

        (string displayName, string sortName) = DeriveDisplayName(PartyType.Person, command.PersonDetails, null);

        PartyDisplayNameDerived nameDerived = new() {
            DisplayName = displayName,
            SortName = sortName,
        };

        return SuccessWithUpdatedPartyDetail(command.PartyId, state, [updated, nameDerived]);
    }

    public static DomainResult Handle(UpdateOrganizationDetails command, PartyState? state) {
        ArgumentNullException.ThrowIfNull(command);

        if (state is null) {
            return DomainResult.Rejection([new PartyNotFound { Message = "Party does not exist." }]);
        }

        DomainResult? erasureRejection = RejectIfErasureInProgress(state);
        if (erasureRejection is not null) {
            return erasureRejection;
        }

        DomainResult? restrictionRejection = RejectIfRestricted(command.PartyId, null, state);
        if (restrictionRejection is not null) {
            return restrictionRejection;
        }

        if (state.Type != PartyType.Organization) {
            return DomainResult.Rejection([new PartyTypeMismatch { Message = $"Cannot update organization details on a {state.Type} party." }]);
        }

        if (command.OrganizationDetails is null) {
            return DomainResult.Rejection([new PartyTypeMismatch { Message = "Organization details are required." }]);
        }

        OrganizationDetailsUpdated updated = new() {
            OrganizationDetails = command.OrganizationDetails,
        };

        (string displayName, string sortName) = DeriveDisplayName(PartyType.Organization, null, command.OrganizationDetails);

        PartyDisplayNameDerived nameDerived = new() {
            DisplayName = displayName,
            SortName = sortName,
        };

        return SuccessWithUpdatedPartyDetail(command.PartyId, state, [updated, nameDerived]);
    }

    public static DomainResult Handle(SetIsNaturalPerson command, PartyState? state) {
        ArgumentNullException.ThrowIfNull(command);

        if (state is null) {
            return DomainResult.Rejection([new PartyNotFound { Message = "Party does not exist." }]);
        }

        DomainResult? erasureRejection = RejectIfErasureInProgress(state);
        if (erasureRejection is not null) {
            return erasureRejection;
        }

        DomainResult? restrictionRejection = RejectIfRestricted(command.PartyId, null, state);
        if (restrictionRejection is not null) {
            return restrictionRejection;
        }

        if (state.Type != PartyType.Organization) {
            return DomainResult.Rejection([new PartyTypeMismatch { Message = $"SetIsNaturalPerson only applies to organization parties." }]);
        }

        // Idempotency: no change needed if already at desired value
        if (state.IsNaturalPerson == command.IsNaturalPerson) {
            return DomainResult.NoOp();
        }

        IsNaturalPersonChanged changed = new() {
            IsNaturalPerson = command.IsNaturalPerson,
        };

        return SuccessWithUpdatedPartyDetail(command.PartyId, state, [changed]);
    }

    public static DomainResult Handle(DeactivateParty command, PartyState? state) {
        ArgumentNullException.ThrowIfNull(command);

        if (state is null || !HasCreationEvidence(state)) {
            return DomainResult.Rejection([new PartyNotFound { Message = "Party does not exist." }]);
        }

        DomainResult? erasureRejection = RejectIfErasureInProgress(state);
        if (erasureRejection is not null) {
            return erasureRejection;
        }

        DomainResult? restrictionRejection = RejectIfRestricted(command.PartyId, null, state);
        if (restrictionRejection is not null) {
            return restrictionRejection;
        }

        // AC#6: Idempotent — already deactivated
        if (!state.IsActive) {
            return DomainResult.NoOp();
        }

        return SuccessWithUpdatedPartyDetail(command.PartyId, state, [new PartyDeactivated()]);
    }

    public static DomainResult Handle(ReactivateParty command, PartyState? state) {
        ArgumentNullException.ThrowIfNull(command);

        if (state is null) {
            return DomainResult.Rejection([new PartyNotFound { Message = "Party does not exist." }]);
        }

        DomainResult? erasureRejection = RejectIfErasureInProgress(state);
        if (erasureRejection is not null) {
            return erasureRejection;
        }

        DomainResult? restrictionRejection = RejectIfRestricted(command.PartyId, null, state);
        if (restrictionRejection is not null) {
            return restrictionRejection;
        }

        // Idempotent — already active
        if (state.IsActive) {
            return DomainResult.NoOp();
        }

        return SuccessWithUpdatedPartyDetail(command.PartyId, state, [new PartyReactivated()]);
    }

    public static DomainResult Handle(EraseParty command, PartyState? state, CommandEnvelope envelope) {
        ArgumentNullException.ThrowIfNull(command);
        string actor = GdprActor.Require(envelope);

        if (state is null || !HasCreationEvidence(state))
        {
            return DomainResult.Rejection([new PartyNotFound { Message = "Party does not exist." }]);
        }

        // Idempotent: if already erased, no-op (certificate is retrieved from state store, not aggregate)
        if (state.ErasureStatus == ErasureStatus.Erased) {
            return DomainResult.NoOp();
        }

        // Idempotent: if erasure already in progress, no-op
        if (state.ErasureStatus is ErasureStatus.ErasurePending or ErasureStatus.ErasureInProgress
            or ErasureStatus.KeyDestroyed or ErasureStatus.VerificationInProgress or ErasureStatus.Verified) {
            return DomainResult.NoOp();
        }

        ErasePartyRequested requested = new() {
            PartyId = command.PartyId,
            TenantId = command.TenantId,
            RequestedAt = DateTimeOffset.UtcNow,
            RequestedBy = actor,
        };

        return DomainResult.Success([requested]);
    }

    public static DomainResult Handle(CancelPartyErasure command, PartyState? state, CommandEnvelope envelope) {
        ArgumentNullException.ThrowIfNull(command);
        string actor = GdprActor.Require(envelope);

        if (state is null) {
            return DomainResult.Rejection([new PartyNotFound { Message = "Party does not exist." }]);
        }

        if (state.ErasureStatus is ErasureStatus.Active) {
            return DomainResult.NoOp();
        }

        if (state.ErasureStatus is not ErasureStatus.ErasurePending) {
            return DomainResult.Rejection([new PartyErasureInProgress
            {
                PartyId = command.PartyId,
                TenantId = command.TenantId,
                Status = state.ErasureStatus == ErasureStatus.Erased
                    ? ErasureStatus.Erased.ToString()
                    : "ErasureInProgress",
                Message = "Deletion has already begun and cannot be cancelled.",
            }]);
        }

        return DomainResult.Success([
            new PartyErasureCancelled
            {
                PartyId = command.PartyId,
                TenantId = command.TenantId,
                CancelledAt = DateTimeOffset.UtcNow,
                CancelledBy = actor,
            },
        ]);
    }

    public static DomainResult Handle(BeginPartyErasure command, PartyState? state) {
        ArgumentNullException.ThrowIfNull(command);

        if (state is null || !HasCreationEvidence(state))
        {
            return DomainResult.Rejection([new PartyNotFound { Message = "Party does not exist." }]);
        }

        if (state.ErasureStatus == ErasureStatus.Active) {
            return DomainResult.Rejection([new PartyErasureInProgress
            {
                PartyId = command.PartyId,
                TenantId = command.TenantId,
                Status = ErasureStatus.Active.ToString(),
                Message = "Party erasure is not pending.",
            }]);
        }

        if (state.ErasureStatus is ErasureStatus.ErasureInProgress or ErasureStatus.KeyDestroyed
            or ErasureStatus.VerificationInProgress or ErasureStatus.Verified or ErasureStatus.Erased) {
            return DomainResult.NoOp();
        }

        // Authoritative grace fence: only the active request may start, and only after its grace window.
        // Legacy snapshots restore ErasureRequestedAt as null; only the grace check applies to them.
        if (state.ErasureRequestedAt is { } activeRequestedAt && activeRequestedAt != command.ExpectedRequestedAt) {
            return DomainResult.Rejection([new PartyErasureInProgress
            {
                PartyId = command.PartyId,
                TenantId = command.TenantId,
                Status = ErasureStatus.ErasurePending.ToString(),
                Message = "Party erasure request does not match the pending request.",
            }]);
        }

        if (command.StartedAt < command.GracePeriodEndsAt) {
            return DomainResult.Rejection([new PartyErasureInProgress
            {
                PartyId = command.PartyId,
                TenantId = command.TenantId,
                Status = ErasureStatus.ErasurePending.ToString(),
                Message = "Party erasure grace period has not elapsed.",
            }]);
        }

        return DomainResult.Success([
            new PartyErasureStarted
            {
                PartyId = command.PartyId,
                TenantId = command.TenantId,
                StartedAt = command.StartedAt,
            },
        ]);
    }

    public static DomainResult Handle(MarkPartyEncryptionKeyDeleted command, PartyState? state) {
        ArgumentNullException.ThrowIfNull(command);

        if (state is null) {
            return DomainResult.Rejection([new PartyNotFound { Message = "Party does not exist." }]);
        }

        if (state.ErasureStatus is ErasureStatus.KeyDestroyed or ErasureStatus.Verified or ErasureStatus.Erased) {
            return DomainResult.NoOp();
        }

        if (state.ErasureStatus is not (ErasureStatus.ErasurePending or ErasureStatus.ErasureInProgress)) {
            return DomainResult.Rejection([new PartyErasureInProgress
            {
                PartyId = command.PartyId,
                TenantId = command.TenantId,
                Status = state.ErasureStatus.ToString(),
                Message = $"Cannot mark key deletion while erasure status is '{state.ErasureStatus}'.",
            }]);
        }

        return DomainResult.Success([
            new PartyEncryptionKeyDeleted
            {
                PartyId = command.PartyId,
                TenantId = command.TenantId,
                DeletedAt = command.DeletedAt,
            },
        ]);
    }

    public static DomainResult Handle(MarkErasureVerified command, PartyState? state) {
        ArgumentNullException.ThrowIfNull(command);

        if (state is null) {
            return DomainResult.Rejection([new PartyNotFound { Message = "Party does not exist." }]);
        }

        if (state.ErasureStatus is ErasureStatus.Verified or ErasureStatus.Erased) {
            return DomainResult.NoOp();
        }

        if (state.ErasureStatus != ErasureStatus.KeyDestroyed) {
            return DomainResult.Rejection([new PartyErasureInProgress
            {
                PartyId = command.PartyId,
                TenantId = command.TenantId,
                Status = state.ErasureStatus.ToString(),
                Message = $"Cannot mark erasure verified while erasure status is '{state.ErasureStatus}'.",
            }]);
        }

        return DomainResult.Success([
            new ErasureVerified
            {
                PartyId = command.PartyId,
                TenantId = command.TenantId,
                VerifiedAt = command.VerifiedAt,
                VerificationReportId = command.VerificationReportId,
            },
        ]);
    }

    public static DomainResult Handle(CompletePartyErasure command, PartyState? state) {
        ArgumentNullException.ThrowIfNull(command);

        if (state is null) {
            return DomainResult.Rejection([new PartyNotFound { Message = "Party does not exist." }]);
        }

        if (state.ErasureStatus == ErasureStatus.Erased) {
            return DomainResult.NoOp();
        }

        if (state.ErasureStatus != ErasureStatus.Verified) {
            return DomainResult.Rejection([new PartyErasureInProgress
            {
                PartyId = command.PartyId,
                TenantId = command.TenantId,
                Status = state.ErasureStatus.ToString(),
                Message = $"Cannot complete erasure while erasure status is '{state.ErasureStatus}'.",
            }]);
        }

        return DomainResult.Success([
            new PartyErased
            {
                PartyId = command.PartyId,
                TenantId = command.TenantId,
                ErasedAt = command.ErasedAt,
                ErasureStatus = ErasureStatus.Erased.ToString(),
                VerificationStatus = ErasureVerificationOverallStatus.Complete.ToString(),
            },
        ]);
    }

    public static DomainResult Handle(RotatePartyKey command, PartyState? state) {
        ArgumentNullException.ThrowIfNull(command);

        if (state is null) {
            return DomainResult.Rejection([new PartyNotFound { Message = "Party does not exist." }]);
        }

        DomainResult? erasureRejection = RejectIfErasureInProgress(state);
        if (erasureRejection is not null) {
            return erasureRejection;
        }

        DomainResult? restrictionRejection = RejectIfRestricted(command.PartyId, null, state);
        if (restrictionRejection is not null) {
            return restrictionRejection;
        }

        // Validate version numbers: NewKeyVersion must be > PreviousKeyVersion, both must be > 0
        if (command.NewKeyVersion <= 0) {
            return DomainResult.Rejection([new PartyNotFound { Message = $"Invalid new key version: {command.NewKeyVersion}. Must be greater than 0." }]);
        }

        if (command.PreviousKeyVersion <= 0) {
            return DomainResult.Rejection([new PartyNotFound { Message = $"Invalid previous key version: {command.PreviousKeyVersion}. Must be greater than 0." }]);
        }

        if (command.NewKeyVersion <= command.PreviousKeyVersion) {
            return DomainResult.Rejection([new PartyNotFound { Message = $"New key version ({command.NewKeyVersion}) must be greater than previous version ({command.PreviousKeyVersion})." }]);
        }

        PartyEncryptionKeyRotated rotated = new() {
            PartyId = command.PartyId,
            NewKeyVersion = command.NewKeyVersion,
            PreviousKeyVersion = command.PreviousKeyVersion,
            RotatedAt = DateTimeOffset.UtcNow,
        };

        return DomainResult.Success([rotated]);
    }

    public static DomainResult Handle(AddContactChannel command, PartyState? state) {
        ArgumentNullException.ThrowIfNull(command);

        DomainResult? partyIdRejection = ValidateStandaloneSemanticId(command.PartyId, "Party ID");
        if (partyIdRejection is not null) {
            return partyIdRejection;
        }

        DomainResult? contactChannelIdRejection = ValidateStandaloneSemanticId(command.ContactChannelId, "Contact channel ID");
        if (contactChannelIdRejection is not null) {
            return contactChannelIdRejection;
        }

        if (state is null) {
            return DomainResult.Rejection([new PartyNotFound()]);
        }

        DomainResult? erasureRejection = RejectIfErasureInProgress(state);
        if (erasureRejection is not null) {
            return erasureRejection;
        }

        DomainResult? restrictionRejection = RejectIfRestricted(command.PartyId, null, state);
        if (restrictionRejection is not null) {
            return restrictionRejection;
        }

        // Idempotent: skip if channel already exists (D10 — safe for MCP retries)
        if (state.ContactChannels.Any(c => c.Id == command.ContactChannelId)) {
            return DomainResult.NoOp();
        }

        if (HasConflictingChannelId(state, command.ContactChannelId))
        {
            return DomainResult.Rejection([new CompositeOperationConflict { Message = ChannelIdCollisionMessage }]);
        }

        ContactChannelAdded added = new() {
            ContactChannelId = command.ContactChannelId,
            Type = command.Type,
            Value = command.Value,
            IsPreferred = command.IsPreferred,
        };

        // If marked as preferred, emit PreferredContactChannelChanged to clear others of same type
        if (command.IsPreferred) {
            return SuccessWithUpdatedPartyDetail(command.PartyId, state, [added, new PreferredContactChannelChanged
            {
                ContactChannelId = command.ContactChannelId,
            }]);
        }

        return SuccessWithUpdatedPartyDetail(command.PartyId, state, [added]);
    }

    public static DomainResult Handle(UpdateContactChannel command, PartyState? state) {
        ArgumentNullException.ThrowIfNull(command);

        DomainResult? partyIdRejection = ValidateStandaloneSemanticId(command.PartyId, "Party ID");
        if (partyIdRejection is not null) {
            return partyIdRejection;
        }

        DomainResult? contactChannelIdRejection = ValidateStandaloneSemanticId(command.ContactChannelId, "Contact channel ID");
        if (contactChannelIdRejection is not null) {
            return contactChannelIdRejection;
        }

        if (state is null) {
            return DomainResult.Rejection([new PartyNotFound()]);
        }

        DomainResult? erasureRejection = RejectIfErasureInProgress(state);
        if (erasureRejection is not null) {
            return erasureRejection;
        }

        DomainResult? restrictionRejection = RejectIfRestricted(command.PartyId, null, state);
        if (restrictionRejection is not null) {
            return restrictionRejection;
        }

        // Channel not found check — use FindIndex to avoid exceptions (no LINQ First/Single)
        int channelIdx = -1;
        for (int i = 0; i < state.ContactChannels.Count; i++) {
            if (state.ContactChannels[i].Id == command.ContactChannelId) {
                channelIdx = i;
                break;
            }
        }

        if (channelIdx < 0) {
            return DomainResult.Rejection([new ContactChannelNotFound { Message = "Contact channel not found." }]);
        }

        if (HasAmbiguousChannelId(state, command.ContactChannelId))
        {
            return DomainResult.Rejection([new CompositeOperationConflict { Message = ChannelIdCollisionMessage }]);
        }

        ContactChannelUpdated updated = new() {
            ContactChannelId = command.ContactChannelId,
            Type = command.Type,
            Value = command.Value,
            IsPreferred = command.IsPreferred,
        };

        ContactChannel existingChannel = state.ContactChannels[channelIdx];
        ContactChannelType targetType = command.Type ?? existingChannel.Type;
        bool typeChanged = targetType != existingChannel.Type;
        bool hasPreferredPeer = command.IsPreferred == true && existingChannel.IsPreferred && !typeChanged
            && state.ContactChannels.Any(channel => channel.Type == targetType && channel.IsPreferred && channel.Id != existingChannel.Id);

        if (ShouldSelectPreferredChannel(command.IsPreferred, existingChannel.IsPreferred, typeChanged, hasPreferredPeer)) {
            return SuccessWithUpdatedPartyDetail(command.PartyId, state, [updated, new PreferredContactChannelChanged
            {
                ContactChannelId = command.ContactChannelId,
            }]);
        }

        return SuccessWithUpdatedPartyDetail(command.PartyId, state, [updated]);
    }

    private static bool ShouldSelectPreferredChannel(
        bool? requestedPreference, bool currentlyPreferred, bool typeChanged, bool hasPreferredPeer)
        => (requestedPreference ?? currentlyPreferred)
            && (!currentlyPreferred || typeChanged || (requestedPreference == true && hasPreferredPeer));

    public static DomainResult Handle(RemoveContactChannel command, PartyState? state) {
        ArgumentNullException.ThrowIfNull(command);

        DomainResult? partyIdRejection = ValidateStandaloneSemanticId(command.PartyId, "Party ID");
        if (partyIdRejection is not null) {
            return partyIdRejection;
        }

        DomainResult? contactChannelIdRejection = ValidateStandaloneSemanticId(command.ContactChannelId, "Contact channel ID");
        if (contactChannelIdRejection is not null) {
            return contactChannelIdRejection;
        }

        if (state is null) {
            return DomainResult.Rejection([new PartyNotFound()]);
        }

        DomainResult? erasureRejection = RejectIfErasureInProgress(state);
        if (erasureRejection is not null) {
            return erasureRejection;
        }

        DomainResult? restrictionRejection = RejectIfRestricted(command.PartyId, null, state);
        if (restrictionRejection is not null) {
            return restrictionRejection;
        }

        // Channel not found check
        if (!state.ContactChannels.Any(c => c.Id == command.ContactChannelId)) {
            return DomainResult.Rejection([new ContactChannelNotFound { Message = "Contact channel not found." }]);
        }

        return SuccessWithUpdatedPartyDetail(command.PartyId, state, [new ContactChannelRemoved { ContactChannelId = command.ContactChannelId }]);
    }

    public static DomainResult Handle(AddIdentifier command, PartyState? state) {
        ArgumentNullException.ThrowIfNull(command);

        DomainResult? partyIdRejection = ValidateStandaloneSemanticId(command.PartyId, "Party ID");
        if (partyIdRejection is not null) {
            return partyIdRejection;
        }

        DomainResult? identifierIdRejection = ValidateStandaloneSemanticId(command.IdentifierId, "Identifier ID");
        if (identifierIdRejection is not null) {
            return identifierIdRejection;
        }

        if (state is null) {
            return DomainResult.Rejection([new PartyNotFound()]);
        }

        DomainResult? erasureRejection = RejectIfErasureInProgress(state);
        if (erasureRejection is not null) {
            return erasureRejection;
        }

        DomainResult? restrictionRejection = RejectIfRestricted(command.PartyId, null, state);
        if (restrictionRejection is not null) {
            return restrictionRejection;
        }

        // Idempotent: skip if identifier already exists (D10 — safe for MCP retries)
        if (state.Identifiers.Any(i => i.Id == command.IdentifierId)) {
            return DomainResult.NoOp();
        }

        IdentifierAdded added = new() {
            IdentifierId = command.IdentifierId,
            Type = command.Type,
            Value = command.Value,
        };

        return SuccessWithUpdatedPartyDetail(command.PartyId, state, [added]);
    }

    public static DomainResult Handle(RemoveIdentifier command, PartyState? state) {
        ArgumentNullException.ThrowIfNull(command);

        DomainResult? partyIdRejection = ValidateStandaloneSemanticId(command.PartyId, "Party ID");
        if (partyIdRejection is not null) {
            return partyIdRejection;
        }

        DomainResult? identifierIdRejection = ValidateStandaloneSemanticId(command.IdentifierId, "Identifier ID");
        if (identifierIdRejection is not null) {
            return identifierIdRejection;
        }

        if (state is null) {
            return DomainResult.Rejection([new PartyNotFound()]);
        }

        DomainResult? erasureRejection = RejectIfErasureInProgress(state);
        if (erasureRejection is not null) {
            return erasureRejection;
        }

        DomainResult? restrictionRejection = RejectIfRestricted(command.PartyId, null, state);
        if (restrictionRejection is not null) {
            return restrictionRejection;
        }

        // Identifier not found check
        if (!state.Identifiers.Any(i => i.Id == command.IdentifierId)) {
            return DomainResult.Rejection([new IdentifierNotFound { Message = "Identifier not found." }]);
        }

        return SuccessWithUpdatedPartyDetail(command.PartyId, state, [new IdentifierRemoved { IdentifierId = command.IdentifierId }]);
    }

    public static DomainResult Handle(RecordConsent command, PartyState? state, CommandEnvelope envelope) {
        ArgumentNullException.ThrowIfNull(command);
        string actor = GdprActor.Require(envelope);

        if (state is null) {
            return DomainResult.Rejection([new PartyNotFound { Message = "Party does not exist." }]);
        }

        DomainResult? erasureRejection = RejectIfErasureInProgress(state);
        if (erasureRejection is not null) {
            return erasureRejection;
        }

        DomainResult? partyIdRejection = ValidateStandaloneSemanticId(command.PartyId, "Party ID");
        if (partyIdRejection is not null) {
            return partyIdRejection;
        }

        if (!ConsentIdentifier.IsValidChannelId(command.ChannelId)) {
            return DomainResult.Rejection([new CompositeOperationConflict { Message = "Channel ID is invalid." }]);
        }

        // NOTE: No restriction check — consent management allowed during restriction (Article 18(3))

        // Validate channel exists
        if (!state.ContactChannels.Any(c => c.Id == command.ChannelId)) {
            return DomainResult.Rejection([new ContactChannelNotFound { Message = "Contact channel not found." }]);
        }

        if (HasAmbiguousChannelId(state, command.ChannelId))
        {
            return DomainResult.Rejection([new CompositeOperationConflict { Message = ChannelIdCollisionMessage }]);
        }

        // Validate purpose format
        string purpose = command.Purpose?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(purpose)) {
            return DomainResult.Rejection([new InvalidConsentPurpose {
                PartyId = command.PartyId,
                TenantId = command.TenantId,
                Purpose = null,
                Message = "Purpose is required.",
            }]);
        }

        if (!ConsentIdentifier.IsValidPurpose(purpose)) {
            string message = purpose.Length > 100
                ? "Purpose must not exceed 100 characters."
                : "Purpose must contain only alphanumeric characters, hyphens, and underscores.";
            return DomainResult.Rejection([new InvalidConsentPurpose {
                PartyId = command.PartyId,
                TenantId = command.TenantId,
                Purpose = null,
                Message = message,
            }]);
        }

        // Deterministic ConsentId for idempotency
        string channelId = command.ChannelId.Trim();
        string consentId = $"{channelId}:{purpose}".ToLowerInvariant();

        // Removed channels and revoked records still reserve their consent ownership.
        if (HasConflictingConsentOwner(state, consentId, channelId))
        {
            return DomainResult.Rejection([new CompositeOperationConflict { Message = ConsentIdCollisionMessage }]);
        }

        // Idempotent: if active consent for same channel+purpose exists, no-op
        if (state.ConsentRecords.Any(c => c.ConsentId == consentId && c.IsActive)) {
            return DomainResult.NoOp();
        }

        return DomainResult.Success([new ConsentRecorded {
            PartyId = command.PartyId,
            TenantId = command.TenantId,
            ConsentId = consentId,
            ChannelId = channelId,
            Purpose = purpose.ToLowerInvariant(),
            LawfulBasis = command.LawfulBasis,
            GrantedAt = DateTimeOffset.UtcNow,
            GrantedBy = actor,
            Source = NormalizeMetadata(command.Source),
        }]);
    }

    public static DomainResult Handle(RevokeConsent command, PartyState? state, CommandEnvelope envelope) {
        ArgumentNullException.ThrowIfNull(command);
        string actor = GdprActor.Require(envelope);

        if (state is null) {
            return DomainResult.Rejection([new PartyNotFound { Message = "Party does not exist." }]);
        }

        DomainResult? erasureRejection = RejectIfErasureInProgress(state);
        if (erasureRejection is not null) {
            return erasureRejection;
        }

        DomainResult? partyIdRejection = ValidateStandaloneSemanticId(command.PartyId, "Party ID");
        if (partyIdRejection is not null) {
            return partyIdRejection;
        }

        if (!ConsentIdentifier.IsValidConsentId(command.ConsentId)) {
            return DomainResult.Rejection([new CompositeOperationConflict { Message = "Consent ID is invalid." }]);
        }

        // NOTE: No restriction check — consent management allowed during restriction (Article 18(3))

        // Find consent by ID
        ConsentRecord? consent = null;
        for (int i = 0; i < state.ConsentRecords.Count; i++) {
            if (string.Equals(state.ConsentRecords[i].ConsentId, command.ConsentId, StringComparison.Ordinal)) {
                consent = state.ConsentRecords[i];
                break;
            }
        }

        if (consent is null) {
            return DomainResult.Rejection([new ConsentNotFound {
                PartyId = command.PartyId,
                TenantId = command.TenantId,
                ConsentId = command.ConsentId,
                Message = "Consent not found.",
            }]);
        }

        if (HasConflictingConsentOwner(state, command.ConsentId, consent.ChannelId))
        {
            return DomainResult.Rejection([new CompositeOperationConflict { Message = ConsentIdCollisionMessage }]);
        }

        // Idempotent only when every historical row is already revoked.
        if (!state.ConsentRecords.Any(c => c.ConsentId == command.ConsentId && c.IsActive)) {
            return DomainResult.NoOp();
        }

        return DomainResult.Success([new ConsentRevoked {
            PartyId = command.PartyId,
            TenantId = command.TenantId,
            ConsentId = command.ConsentId,
            RevokedAt = DateTimeOffset.UtcNow,
            RevokedBy = actor,
            Reason = NormalizeOptionalMetadata(command.Reason),
            Source = NormalizeMetadata(command.Source),
        }]);
    }

    public static DomainResult Handle(RestrictProcessing command, PartyState? state, CommandEnvelope envelope) {
        ArgumentNullException.ThrowIfNull(command);
        string actor = GdprActor.Require(envelope);

        if (state is null) {
            return DomainResult.Rejection([new PartyNotFound { Message = "Party does not exist." }]);
        }

        DomainResult? erasureRejection = RejectIfErasureInProgress(state);
        if (erasureRejection is not null) {
            return erasureRejection;
        }

        // Idempotent: already restricted
        if (state.IsRestricted) {
            return DomainResult.NoOp();
        }

        return DomainResult.Success([new ProcessingRestricted {
            PartyId = command.PartyId,
            TenantId = command.TenantId,
            RestrictedAt = DateTimeOffset.UtcNow,
            Reason = NormalizeOptionalMetadata(command.Reason),
            RestrictedBy = actor,
            CorrelationId = NormalizeMetadata(command.CorrelationId),
        }]);
    }

    public static DomainResult Handle(LiftRestriction command, PartyState? state, CommandEnvelope envelope) {
        ArgumentNullException.ThrowIfNull(command);
        string actor = GdprActor.Require(envelope);

        if (state is null) {
            return DomainResult.Rejection([new PartyNotFound { Message = "Party does not exist." }]);
        }

        if (RejectIfErasureInProgress(state) is { } rejection)
        {
            return rejection;
        }

        // Not restricted → reject
        if (!state.IsRestricted) {
            return DomainResult.Rejection([new PartyNotRestricted {
                PartyId = command.PartyId,
                TenantId = command.TenantId,
                Message = "Party is not currently restricted.",
            }]);
        }

        return DomainResult.Success([new RestrictionLifted {
            PartyId = command.PartyId,
            TenantId = command.TenantId,
            LiftedAt = DateTimeOffset.UtcNow,
            LiftedBy = actor,
            CorrelationId = NormalizeMetadata(command.CorrelationId),
        }]);
    }

    private static DomainResult? RejectIfRestricted(string partyId, string? tenantId, PartyState state) {
        if (state.IsRestricted) {
            return DomainResult.Rejection([new PartyProcessingRestricted
            {
                PartyId = partyId,
                TenantId = tenantId ?? string.Empty,
                Message = "Party processing is restricted. No modifications allowed.",
            }]);
        }

        return null;
    }

    private static DomainResult? RejectIfErasureInProgress(PartyState? state) {
        if (state is null) {
            return null;
        }

        if (state.ErasureStatus is ErasureStatus.ErasurePending or ErasureStatus.ErasureInProgress
            or ErasureStatus.KeyDestroyed or ErasureStatus.VerificationInProgress
            or ErasureStatus.Verified or ErasureStatus.Erased) {
            string erasureStatus = state.ErasureStatus == ErasureStatus.Erased
                ? ErasureStatus.Erased.ToString()
                : "ErasureInProgress";
            string message = state.ErasureStatus == ErasureStatus.Erased
                ? "Party is erased and no longer inspectable."
                : "Party erasure in progress. No modifications allowed.";

            return DomainResult.Rejection([new PartyErasureInProgress
            {
                Status = erasureStatus,
                Message = message,
            }]);
        }

        return null;
    }

    private static (string DisplayName, string SortName) DeriveDisplayName(
        PartyType type,
        PersonDetails? person,
        OrganizationDetails? organization) {
        return type switch {
            PartyType.Person when person is not null => DerivePersonNames(person),
            PartyType.Organization when organization is not null =>
                (organization.LegalName, organization.LegalName),
            _ => throw new InvalidOperationException($"Unsupported party type: {type}"),
        };
    }

    // Mirrors PartyIndexProjectionHandler.DeriveSortName: trim inputs and fall back to
    // displayName when first or last name is empty, so projection no-op idempotency holds.
    private static (string DisplayName, string SortName) DerivePersonNames(PersonDetails person) {
        string firstName = person.FirstName?.Trim() ?? string.Empty;
        string lastName = person.LastName?.Trim() ?? string.Empty;
        string displayName = string.Join(' ', new[] { firstName, lastName }).Trim();
        string sortName = !string.IsNullOrEmpty(lastName) && !string.IsNullOrEmpty(firstName)
            ? $"{lastName}, {firstName}"
            : (string.IsNullOrWhiteSpace(displayName) ? string.Empty : displayName);
        return (displayName, sortName);
    }

    private static string NormalizeMetadata(string? value)
        => string.IsNullOrWhiteSpace(value) ? "unspecified" : value.Trim();

    private static string? NormalizeOptionalMetadata(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static DomainResult SuccessWithUpdatedPartyDetail(
        string partyId,
        PartyState? state,
        IReadOnlyList<IEventPayload> events)
    {
        PartyDetail? detail = TryBuildPartyDetail(partyId, state, events);
        return detail is null
            ? DomainResult.Success(events)
            : new PartyCommandResult(events, detail);
    }

    private static PartyDetail? TryBuildPartyDetail(
        string partyId,
        PartyState? state,
        IReadOnlyList<IEventPayload> events)
    {
        try
        {
            return BuildPartyDetailFromState(partyId, state, events);
        }
        catch (Exception ex) when (ex is InvalidOperationException or JsonException or NotSupportedException)
        {
            // Fail closed: aggregate produced events but a trustworthy final-state detail
            // cannot be assembled (missing invariants, serialization failure, or unsupported
            // converter shape). Caller falls back to a non-enriched success outcome.
            return null;
        }
    }

    // Erasure / restriction / consent fields are sourced from current state even when this turn's
    // events do not touch them: PartyDetail is the authoritative client-facing shape, and returning
    // stale "false/empty" defaults would diverge from PartyState.Apply semantics. LastModifiedAt and
    // CreatedAt (when state is null on create) use result-assembly wall clock — same limitation as
    // documented for CreatedAt in story 1.9 completion notes.
    private static PartyDetail BuildPartyDetailFromState(
        string partyId,
        PartyState? state,
        IReadOnlyList<IEventPayload> events) {
        PartyType? type = state?.Type;
        string displayName = state?.DisplayName ?? string.Empty;
        string sortName = state?.SortName ?? string.Empty;
        PersonDetails? person = state?.Person;
        OrganizationDetails? org = state?.Organization;
        bool isActive = state?.IsActive ?? true;
        bool isRestricted = state?.IsRestricted ?? false;
        DateTimeOffset? restrictedAt = state?.RestrictedAt;
        bool isErased = state?.ErasureStatus is ErasureStatus.Erased;
        DateTimeOffset? erasedAt = state?.ErasedAt;
        List<ContactChannel> channels = state is null ? [] : [.. state.ContactChannels];
        List<PartyIdentifier> identifiers = state is null ? [] : [.. state.Identifiers];
        List<ConsentRecord> consentRecords = state is null ? [] : [.. state.ConsentRecords];
        DateTimeOffset createdAt = state?.CreatedAt ?? DateTimeOffset.UtcNow;

        foreach (IEventPayload evt in events) {
            switch (evt) {
                case PartyCreated e:
                    type = e.Type;
                    person = e.PersonDetails;
                    org = e.OrganizationDetails;
                    break;
                case PersonDetailsUpdated e:
                    person = e.PersonDetails;
                    break;
                case OrganizationDetailsUpdated e:
                    org = e.OrganizationDetails;
                    break;
                case PartyDisplayNameDerived e:
                    displayName = e.DisplayName;
                    sortName = e.SortName;
                    break;
                case ContactChannelAdded e:
                    channels.Add(new ContactChannel { Id = e.ContactChannelId, Type = e.Type, Value = e.Value, IsPreferred = e.IsPreferred });
                    break;
                case ContactChannelUpdated e: {
                        int idx = channels.FindIndex(c => c.Id == e.ContactChannelId);
                        if (idx >= 0) {
                            ContactChannel existing = channels[idx];
                            channels[idx] = existing with {
                                Type = e.Type ?? existing.Type,
                                Value = e.Value ?? existing.Value,
                                IsPreferred = e.IsPreferred ?? existing.IsPreferred,
                            };
                        }

                        break;
                    }

                case ContactChannelRemoved e:
                    channels.RemoveAll(c => c.Id == e.ContactChannelId);
                    break;
                case PreferredContactChannelChanged e: {
                        int targetIdx = channels.FindIndex(c => c.Id == e.ContactChannelId);
                        if (targetIdx >= 0) {
                            ContactChannelType targetType = channels[targetIdx].Type;
                            for (int i = 0; i < channels.Count; i++) {
                                if (channels[i].Type == targetType) {
                                    channels[i] = channels[i] with { IsPreferred = channels[i].Id == e.ContactChannelId };
                                }
                            }
                        }

                        break;
                    }

                case IdentifierAdded e:
                    identifiers.Add(new PartyIdentifier { Id = e.IdentifierId, Type = e.Type, Value = e.Value });
                    break;
                case IdentifierRemoved e:
                    identifiers.RemoveAll(i => i.Id == e.IdentifierId);
                    break;
                case IsNaturalPersonChanged e when org is not null:
                    org = org with { IsNaturalPerson = e.IsNaturalPerson };
                    break;
                case PartyDeactivated:
                    isActive = false;
                    break;
                case PartyReactivated:
                    isActive = true;
                    break;
            }
        }

        if (type is null || string.IsNullOrWhiteSpace(displayName) || string.IsNullOrWhiteSpace(sortName)) {
            throw new InvalidOperationException("Cannot build a trustworthy party detail from the supplied state and events.");
        }

        return new PartyDetail {
            Id = partyId,
            Type = type.Value,
            IsActive = isActive,
            DisplayName = displayName,
            SortName = sortName,
            PersonDetails = person,
            OrganizationDetails = org,
            ContactChannels = channels,
            Identifiers = identifiers,
            ConsentRecords = consentRecords,
            CreatedAt = createdAt,
            LastModifiedAt = DateTimeOffset.UtcNow,
            IsRestricted = isRestricted,
            RestrictedAt = restrictedAt,
            IsErased = isErased,
            ErasedAt = erasedAt,
        };
    }
}
