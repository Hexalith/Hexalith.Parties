using FluentValidation;

using Hexalith.Parties.Contracts.Commands;
using Hexalith.Parties.Contracts.ValueObjects;
using Hexalith.Parties.Domain;

using SemanticId = Hexalith.Parties.Contracts.ValueObjects.PartyIdentifier;

namespace Hexalith.Parties.Validation;

public sealed class CreatePartyCompositeValidator : AbstractValidator<CreatePartyComposite>
{
    public CreatePartyCompositeValidator()
    {
        // Refuse oversized collections before any rule enumerates their items.
        RuleFor(x => x)
            .Must(x => CountSubOperations(x) <= PartyAggregate.GetEffectiveMaxSubOperations())
            .WithMessage(x => $"Total sub-operations ({CountSubOperations(x)}) exceeds maximum ({PartyAggregate.GetEffectiveMaxSubOperations()}).")
            .DependentRules(ValidateWithinOperationLimit);
    }

    private void ValidateWithinOperationLimit()
    {
        RuleFor(x => x)
            .Must(CompositeInputPolicy.HasBoundedFields)
            .WithMessage("Every input string must be at most 512 UTF-16 code units.")
            .WithErrorCode("CompositeStringLength");

        RuleFor(x => x)
            .Must(CompositeInputPolicy.HasBoundedTotal)
            .WithMessage("Combined input strings must be at most 4096 UTF-16 code units.")
            .WithErrorCode("CompositeTotalLength");

        RuleFor(x => x.ContactChannels).NotNull();
        RuleForEach(x => x.ContactChannels).NotNull();

        RuleFor(x => x.Identifiers).NotNull();
        RuleForEach(x => x.Identifiers).NotNull();

        RuleFor(x => x.PartyId)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("PartyId is required.")
            .Must(SemanticId.IsValid)
            .WithMessage("PartyId must be a support-safe identifier.");

        RuleFor(x => x.Type)
            .IsInEnum()
            .NotEqual(PartyType.Unknown)
            .WithMessage("Type must be Person or Organization.");

        When(x => x.Type == PartyType.Person, () =>
        {
            RuleFor(x => x.PersonDetails)
                .NotNull()
                .WithMessage("PersonDetails is required when Type is Person.");
        });

        When(x => x.Type == PartyType.Organization, () =>
        {
            RuleFor(x => x.OrganizationDetails)
                .NotNull()
                .WithMessage("OrganizationDetails is required when Type is Organization.");
        });

        RuleFor(x => x)
            .Must(HaveMatchingChildPartyIds)
            .WithMessage("Child PartyId must match PartyId.");

        RuleForEach(x => x.ContactChannels).ChildRules(channel =>
        {
            channel.RuleFor(c => c.PartyId)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithMessage("PartyId is required.")
                .Must(SemanticId.IsValid)
                .WithMessage("PartyId must be a support-safe identifier.");

            channel.RuleFor(c => c.ContactChannelId)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithMessage("ContactChannelId is required.")
                .Must(SemanticId.IsValid)
                .WithMessage("ContactChannelId must be a support-safe identifier.");

            channel.RuleFor(c => c.Type)
                .IsInEnum()
                .WithMessage("Type must be a valid ContactChannelType.");

            channel.RuleFor(c => c.Value)
                .NotEmpty()
                .WithMessage("Value is required.");
        });

        RuleForEach(x => x.Identifiers).ChildRules(identifier =>
        {
            identifier.RuleFor(i => i.PartyId)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithMessage("PartyId is required.")
                .Must(SemanticId.IsValid)
                .WithMessage("PartyId must be a support-safe identifier.");

            identifier.RuleFor(i => i.IdentifierId)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithMessage("IdentifierId is required.")
                .Must(SemanticId.IsValid)
                .WithMessage("IdentifierId must be a support-safe identifier.");

            identifier.RuleFor(i => i.Type)
                .IsInEnum()
                .WithMessage("Type must be a valid IdentifierType.");

            identifier.RuleFor(i => i.Value)
                .NotEmpty()
                .WithMessage("Value is required.");
        });
    }

    private static long CountSubOperations(CreatePartyComposite command)
        => 1L + (command.ContactChannels?.Count ?? 0) + (command.Identifiers?.Count ?? 0);

    private static bool HaveMatchingChildPartyIds(CreatePartyComposite command)
        => (command.ContactChannels?.All(channel => channel is null || string.Equals(channel.PartyId, command.PartyId, StringComparison.Ordinal)) ?? true)
            && (command.Identifiers?.All(identifier => identifier is null || string.Equals(identifier.PartyId, command.PartyId, StringComparison.Ordinal)) ?? true);
}
