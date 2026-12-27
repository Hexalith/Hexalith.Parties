using FluentValidation;

using Hexalith.Parties.Contracts.Commands;

using SemanticId = Hexalith.Parties.Contracts.ValueObjects.PartyIdentifier;

namespace Hexalith.Parties.Validation;

public sealed class BeginPartyErasureValidator : AbstractValidator<BeginPartyErasure>
{
    public BeginPartyErasureValidator()
    {
        RuleFor(x => x.PartyId)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("PartyId is required.")
            .Must(SemanticId.IsValid)
            .WithMessage("PartyId must be a support-safe identifier.");

        RuleFor(x => x.TenantId)
            .NotEmpty()
            .WithMessage("TenantId is required.");

        RuleFor(x => x.StartedAt)
            .NotEqual(default(DateTimeOffset))
            .WithMessage("StartedAt is required.");

        RuleFor(x => x.ExpectedRequestedAt)
            .NotEqual(default(DateTimeOffset))
            .WithMessage("ExpectedRequestedAt is required.");

        RuleFor(x => x.GracePeriodEndsAt)
            .GreaterThanOrEqualTo(x => x.ExpectedRequestedAt)
            .WithMessage("GracePeriodEndsAt must not precede ExpectedRequestedAt.");
    }
}
