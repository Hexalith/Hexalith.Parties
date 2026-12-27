using Hexalith.EventStore.Contracts.Results;

using Hexalith.Parties.Contracts.Commands;
using Hexalith.Parties.Contracts.Events;
using Hexalith.Parties.Contracts.Results;
using Hexalith.Parties.Contracts.Security;
using Hexalith.Parties.Contracts.State;
using Hexalith.Parties.Domain;
using Hexalith.Parties.Testing;

using Shouldly;

namespace Hexalith.Parties.Server.Tests.Aggregates;

[Collection("Non-parallel")]
public class PartyAggregateErasureTests {
    [Fact]
    public void RejectedCreationCannotStartErasure()
    {
        var state = new PartyState();
        state.Apply(new PartyCommandValidationRejected { CommandType = nameof(CreatePartyComposite), Failures = [] });
        EraseParty erase = PartyTestData.ValidEraseParty();
        PartyAggregate.Handle(erase, state, GdprTestEnvelope.For(nameof(EraseParty)))
            .Events.ShouldHaveSingleItem().ShouldBeOfType<PartyNotFound>();
        PartyAggregate.Handle(new BeginPartyErasure
        {
            PartyId = erase.PartyId, TenantId = erase.TenantId, StartedAt = default,
            ExpectedRequestedAt = default, GracePeriodEndsAt = default,
        }, state).Events.ShouldHaveSingleItem().ShouldBeOfType<PartyNotFound>();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CannotLiftRestrictionDuringErasure(bool started)
    {
        PartyState state = PartyTestData.CreateErasurePendingState();
        const string tenant = "tenant-a";
        const string party = "party-1";
        state.Apply(new ProcessingRestricted { PartyId = party, TenantId = tenant, RestrictedAt = default });
        if (started)
        {
            state.Apply(new PartyErasureStarted { PartyId = party, TenantId = tenant, StartedAt = default });
        }

        PartyAggregate.Handle(new LiftRestriction { PartyId = party, TenantId = tenant }, state,
            GdprTestEnvelope.For(nameof(LiftRestriction))).Events.ShouldHaveSingleItem().ShouldBeOfType<PartyErasureInProgress>();
    }

    [Fact]
    public void Handle_ErasePartyCommand_EmitsErasePartyRequestedEvent() {
        // Arrange
        EraseParty command = PartyTestData.ValidEraseParty();
        PartyState state = PartyTestData.CreatePersonState();

        // Act
        var result = PartyAggregate.Handle(command, state, GdprTestEnvelope.For(nameof(EraseParty)));

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Events.Count.ShouldBe(1);
        var requested = result.Events[0].ShouldBeOfType<ErasePartyRequested>();
        requested.PartyId.ShouldBe(PartyTestData.DefaultPartyId);
        requested.TenantId.ShouldBe(PartyTestData.DefaultTenantId);
        requested.RequestedBy.ShouldBe(GdprTestEnvelope.Subject);
    }

    [Fact]
    public void Handle_ErasePartyCommand_AlreadyErased_ReturnsNoOp() {
        // Arrange
        EraseParty command = PartyTestData.ValidEraseParty();
        PartyState state = PartyTestData.CreateErasedState();

        // Act
        var result = PartyAggregate.Handle(command, state, GdprTestEnvelope.For(nameof(EraseParty)));

        // Assert
        result.IsNoOp.ShouldBeTrue();
    }

    [Fact]
    public void Handle_ErasePartyCommand_ErasurePending_ReturnsNoOp() {
        // Arrange
        EraseParty command = PartyTestData.ValidEraseParty();
        PartyState state = PartyTestData.CreateErasurePendingState();

        // Act
        var result = PartyAggregate.Handle(command, state, GdprTestEnvelope.For(nameof(EraseParty)));

        // Assert
        result.IsNoOp.ShouldBeTrue();
    }

    [Fact]
    public void Handle_ErasePartyCommand_NullState_ReturnsRejection() {
        // Arrange
        EraseParty command = PartyTestData.ValidEraseParty();

        // Act
        var result = PartyAggregate.Handle(command, null, GdprTestEnvelope.For(nameof(EraseParty)));

        // Assert
        result.IsRejection.ShouldBeTrue();
        result.Events[0].ShouldBeOfType<PartyNotFound>();
    }

    [Fact]
    public void Handle_CancelPartyErasure_WhenPending_EmitsCancelledEvent()
    {
        PartyState state = PartyTestData.CreateErasurePendingState();

        DomainResult result = PartyAggregate.Handle(new CancelPartyErasure
        {
            PartyId = PartyTestData.DefaultPartyId,
            TenantId = PartyTestData.DefaultTenantId,
        }, state, GdprTestEnvelope.For(nameof(CancelPartyErasure)));

        result.IsSuccess.ShouldBeTrue();
        PartyErasureCancelled cancelled = result.Events[0].ShouldBeOfType<PartyErasureCancelled>();
        cancelled.PartyId.ShouldBe(PartyTestData.DefaultPartyId);
        cancelled.TenantId.ShouldBe(PartyTestData.DefaultTenantId);
        cancelled.CancelledBy.ShouldBe(GdprTestEnvelope.Subject);
    }

    [Fact]
    public void Handle_CancelPartyErasure_WhenActive_ReturnsNoOp()
    {
        PartyState state = PartyTestData.CreatePersonState();

        DomainResult result = PartyAggregate.Handle(new CancelPartyErasure
        {
            PartyId = PartyTestData.DefaultPartyId,
            TenantId = PartyTestData.DefaultTenantId,
        }, state, GdprTestEnvelope.For(nameof(CancelPartyErasure)));

        result.IsNoOp.ShouldBeTrue();
    }

    [Theory]
    [InlineData(ErasureStatus.ErasureInProgress)]
    [InlineData(ErasureStatus.KeyDestroyed)]
    [InlineData(ErasureStatus.VerificationInProgress)]
    [InlineData(ErasureStatus.Verified)]
    [InlineData(ErasureStatus.Erased)]
    public void Handle_CancelPartyErasure_WhenDeletionStarted_RejectsWithBoundedCopy(ErasureStatus status)
    {
        PartyState state = CreateStateWithErasureStatus(status);

        DomainResult result = PartyAggregate.Handle(new CancelPartyErasure
        {
            PartyId = PartyTestData.DefaultPartyId,
            TenantId = PartyTestData.DefaultTenantId,
        }, state, GdprTestEnvelope.For(nameof(CancelPartyErasure)));

        result.IsRejection.ShouldBeTrue();
        PartyErasureInProgress rejection = result.Events[0].ShouldBeOfType<PartyErasureInProgress>();
        rejection.Message.ShouldBe("Deletion has already begun and cannot be cancelled.");
        string message = rejection.Message.ShouldNotBeNull();
        message.ShouldNotContain("key", Case.Insensitive);
        message.ShouldNotContain("decrypt", Case.Insensitive);
    }

    [Fact]
    public void Apply_PartyErasureCancelled_ResetsStatusToActive()
    {
        PartyState state = PartyTestData.CreateErasurePendingState();

        state.Apply(new PartyErasureCancelled
        {
            PartyId = PartyTestData.DefaultPartyId,
            TenantId = PartyTestData.DefaultTenantId,
            CancelledAt = DateTimeOffset.UtcNow,
            CancelledBy = "consumer",
        });

        state.ErasureStatus.ShouldBe(ErasureStatus.Active);
        state.ErasedAt.ShouldBeNull();
    }

    [Fact]
    public void Handle_AnyCommand_WhenErasurePending_RejectsWithErasureError() {
        // Arrange
        PartyState state = PartyTestData.CreateErasurePendingState();
        DeactivateParty command = PartyTestData.ValidDeactivateParty();

        // Act
        var result = PartyAggregate.Handle(command, state);

        // Assert
        result.IsRejection.ShouldBeTrue();
        PartyErasureInProgress rejection = result.Events[0].ShouldBeOfType<PartyErasureInProgress>();
        rejection.Status.ShouldBe("ErasureInProgress");
        rejection.Message.ShouldBe("Party erasure in progress. No modifications allowed.");
    }

    private static PartyState CreateStateWithErasureStatus(ErasureStatus status)
    {
        PartyState state = PartyTestData.CreateErasurePendingState();
        if (status is ErasureStatus.VerificationInProgress)
        {
            typeof(PartyState).GetProperty(nameof(PartyState.ErasureStatus))!.SetValue(state, status);
            return state;
        }

        if (status is ErasureStatus.ErasurePending)
        {
            return state;
        }

        if (status is ErasureStatus.ErasureInProgress)
        {
            state.Apply(new PartyErasureStarted
            {
                PartyId = PartyTestData.DefaultPartyId,
                TenantId = PartyTestData.DefaultTenantId,
                StartedAt = DateTimeOffset.UtcNow,
            });
            return state;
        }

        state.Apply(new PartyEncryptionKeyDeleted
        {
            PartyId = PartyTestData.DefaultPartyId,
            TenantId = PartyTestData.DefaultTenantId,
            DeletedAt = DateTimeOffset.UtcNow,
        });

        if (status is ErasureStatus.KeyDestroyed)
        {
            return state;
        }

        state.Apply(new ErasureVerified
        {
            PartyId = PartyTestData.DefaultPartyId,
            TenantId = PartyTestData.DefaultTenantId,
            VerifiedAt = DateTimeOffset.UtcNow,
            VerificationReportId = "report-1",
        });

        if (status is ErasureStatus.Verified)
        {
            return state;
        }

        state.Apply(new PartyErased
        {
            PartyId = PartyTestData.DefaultPartyId,
            TenantId = PartyTestData.DefaultTenantId,
            ErasedAt = DateTimeOffset.UtcNow,
            ErasureStatus = ErasureStatus.Erased.ToString(),
            VerificationStatus = ErasureVerificationOverallStatus.Complete.ToString(),
        });

        return state;
    }

    [Fact]
    public void Handle_AnyCommand_WhenErased_RejectsWithErasureError() {
        // Arrange
        PartyState state = PartyTestData.CreateErasedState();
        UpdatePersonDetails command = PartyTestData.ValidUpdatePersonDetails();

        // Act
        var result = PartyAggregate.Handle(command, state);

        // Assert
        result.IsRejection.ShouldBeTrue();
        PartyErasureInProgress rejection = result.Events[0].ShouldBeOfType<PartyErasureInProgress>();
        rejection.Status.ShouldBe("Erased");
        rejection.Message.ShouldBe("Party is erased and no longer inspectable.");
        rejection.Message.ShouldNotBeNull();
        rejection.Message!.ShouldNotContain("key", Case.Insensitive);
        rejection.Message!.ShouldNotContain("decrypt", Case.Insensitive);
    }

    [Fact]
    public void Handle_UpdateComposite_WhenErased_ReturnsStableErasedStatus()
    {
        // Arrange
        PartyState state = PartyTestData.CreateErasedState();
        UpdatePartyComposite command = PartyTestData.ValidUpdatePersonComposite();

        // Act
        CompositeCommandResult result = PartyAggregate.Handle(command, state);

        // Assert
        result.IsRejection.ShouldBeTrue();
        PartyErasureInProgress rejection = result.Events[0].ShouldBeOfType<PartyErasureInProgress>();
        rejection.PartyId.ShouldBe(PartyTestData.DefaultPartyId);
        rejection.Status.ShouldBe("Erased");
        result.Rejected.ShouldBe(["Party is erased and no longer inspectable."]);
    }

    [Fact]
    public void Apply_ErasePartyRequested_SetsErasurePendingStatus() {
        // Arrange
        PartyState state = PartyTestData.CreatePersonState();

        // Act
        state.Apply(new ErasePartyRequested {
            PartyId = PartyTestData.DefaultPartyId,
            TenantId = PartyTestData.DefaultTenantId,
            RequestedAt = DateTimeOffset.UtcNow,
            RequestedBy = "admin",
        });

        // Assert
        state.ErasureStatus.ShouldBe(ErasureStatus.ErasurePending);
    }

    [Fact]
    public void Apply_PartyEncryptionKeyDeleted_SetsKeyDestroyedStatus() {
        // Arrange
        PartyState state = PartyTestData.CreateErasurePendingState();

        // Act
        state.Apply(new PartyEncryptionKeyDeleted {
            PartyId = PartyTestData.DefaultPartyId,
            TenantId = PartyTestData.DefaultTenantId,
            DeletedAt = DateTimeOffset.UtcNow,
        });

        // Assert
        state.ErasureStatus.ShouldBe(ErasureStatus.KeyDestroyed);
    }

    [Fact]
    public void Apply_ErasureVerified_SetsVerifiedStatus() {
        // Arrange
        PartyState state = PartyTestData.CreateErasurePendingState();
        state.Apply(new PartyEncryptionKeyDeleted {
            PartyId = PartyTestData.DefaultPartyId,
            TenantId = PartyTestData.DefaultTenantId,
            DeletedAt = DateTimeOffset.UtcNow,
        });

        // Act
        state.Apply(new ErasureVerified {
            PartyId = PartyTestData.DefaultPartyId,
            TenantId = PartyTestData.DefaultTenantId,
            VerifiedAt = DateTimeOffset.UtcNow,
            VerificationReportId = "report-1",
        });

        // Assert
        state.ErasureStatus.ShouldBe(ErasureStatus.Verified);
    }

    [Fact]
    public void Apply_PartyErased_SetsTerminalErasedState() {
        // Arrange & Act
        PartyState state = PartyTestData.CreateErasedState();

        // Assert
        state.ErasureStatus.ShouldBe(ErasureStatus.Erased);
        state.ErasedAt.ShouldNotBeNull();
    }

    [Fact]
    public void Handle_MarkPartyEncryptionKeyDeleted_WhenPending_EmitsEvent() {
        PartyState state = PartyTestData.CreateErasurePendingState();

        var result = PartyAggregate.Handle(new MarkPartyEncryptionKeyDeleted {
            PartyId = PartyTestData.DefaultPartyId,
            TenantId = PartyTestData.DefaultTenantId,
            DeletedAt = DateTimeOffset.UtcNow,
        }, state);

        result.IsSuccess.ShouldBeTrue();
        result.Events[0].ShouldBeOfType<PartyEncryptionKeyDeleted>();
    }

    [Fact]
    public void Handle_MarkErasureVerified_WhenKeyDestroyed_EmitsEvent() {
        PartyState state = PartyTestData.CreateErasurePendingState();
        state.Apply(new PartyEncryptionKeyDeleted {
            PartyId = PartyTestData.DefaultPartyId,
            TenantId = PartyTestData.DefaultTenantId,
            DeletedAt = DateTimeOffset.UtcNow,
        });

        var result = PartyAggregate.Handle(new MarkErasureVerified {
            PartyId = PartyTestData.DefaultPartyId,
            TenantId = PartyTestData.DefaultTenantId,
            VerifiedAt = DateTimeOffset.UtcNow,
            VerificationReportId = "report-1",
        }, state);

        result.IsSuccess.ShouldBeTrue();
        result.Events[0].ShouldBeOfType<ErasureVerified>();
    }

    [Fact]
    public void Handle_CompletePartyErasure_WhenVerified_EmitsEvent() {
        PartyState state = PartyTestData.CreateErasurePendingState();
        state.Apply(new PartyEncryptionKeyDeleted {
            PartyId = PartyTestData.DefaultPartyId,
            TenantId = PartyTestData.DefaultTenantId,
            DeletedAt = DateTimeOffset.UtcNow,
        });
        state.Apply(new ErasureVerified {
            PartyId = PartyTestData.DefaultPartyId,
            TenantId = PartyTestData.DefaultTenantId,
            VerifiedAt = DateTimeOffset.UtcNow,
            VerificationReportId = "report-1",
        });

        var result = PartyAggregate.Handle(new CompletePartyErasure {
            PartyId = PartyTestData.DefaultPartyId,
            TenantId = PartyTestData.DefaultTenantId,
            ErasedAt = DateTimeOffset.UtcNow,
        }, state);

        result.IsSuccess.ShouldBeTrue();
        result.Events[0].ShouldBeOfType<PartyErased>();
    }

    [Fact]
    public void Handle_AddContactChannel_WhenErasurePending_RejectsWithErasureError() {
        // Arrange
        PartyState state = PartyTestData.CreateErasurePendingState();
        AddContactChannel command = new() {
            PartyId = PartyTestData.DefaultPartyId,
            ContactChannelId = "ch-new",
            Type = Contracts.ValueObjects.ContactChannelType.Email,
            Value = "test@test.com",
        };

        // Act
        var result = PartyAggregate.Handle(command, state);

        // Assert
        result.IsRejection.ShouldBeTrue();
        result.Events[0].ShouldBeOfType<PartyErasureInProgress>();
    }

    [Fact]
    public void Handle_UpdateComposite_WhenErasurePending_RejectsWithErasureError() {
        // Arrange
        PartyState state = PartyTestData.CreateErasurePendingState();
        // Add channels/identifiers to state so the composite has something to update
        UpdatePartyComposite command = new() {
            PartyId = PartyTestData.DefaultPartyId,
            PersonDetails = new Contracts.ValueObjects.PersonDetails { FirstName = "Test", LastName = "Test" },
        };

        // Act
        var result = PartyAggregate.Handle(command, state);

        // Assert
        result.Events[0].ShouldBeOfType<PartyErasureInProgress>();
    }

    [Fact]
    public void Handle_RotatePartyKey_EmitsPartyEncryptionKeyRotatedEvent() {
        // Arrange
        RotatePartyKey command = PartyTestData.ValidRotatePartyKey();
        PartyState state = PartyTestData.CreatePersonState();

        // Act
        var result = PartyAggregate.Handle(command, state);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Events.Count.ShouldBe(1);
        var rotated = result.Events[0].ShouldBeOfType<PartyEncryptionKeyRotated>();
        rotated.PartyId.ShouldBe(PartyTestData.DefaultPartyId);
        rotated.NewKeyVersion.ShouldBe(2);
        rotated.PreviousKeyVersion.ShouldBe(1);
    }

    [Fact]
    public void Handle_RotatePartyKey_NullState_ReturnsRejection() {
        // Arrange
        RotatePartyKey command = PartyTestData.ValidRotatePartyKey();

        // Act
        var result = PartyAggregate.Handle(command, null);

        // Assert
        result.IsRejection.ShouldBeTrue();
        result.Events[0].ShouldBeOfType<PartyNotFound>();
    }

    [Fact]
    public void Handle_RotatePartyKey_WhenErasurePending_RejectsWithErasureError() {
        // Arrange
        RotatePartyKey command = PartyTestData.ValidRotatePartyKey();
        PartyState state = PartyTestData.CreateErasurePendingState();

        // Act
        var result = PartyAggregate.Handle(command, state);

        // Assert
        result.IsRejection.ShouldBeTrue();
        result.Events[0].ShouldBeOfType<PartyErasureInProgress>();
    }

    [Fact]
    public void Handle_BeginPartyErasure_WhenPending_EmitsPartyErasureStartedAndTransitionsToErasureInProgress()
    {
        PartyState state = PartyTestData.CreateErasurePendingState();
        DateTimeOffset startedAt = state.ErasureRequestedAt.ShouldNotBeNull().AddMinutes(1);

        DomainResult result = PartyAggregate.Handle(new BeginPartyErasure
        {
            PartyId = PartyTestData.DefaultPartyId,
            TenantId = PartyTestData.DefaultTenantId,
            StartedAt = startedAt,
            ExpectedRequestedAt = state.ErasureRequestedAt!.Value,
            GracePeriodEndsAt = state.ErasureRequestedAt!.Value,
        }, state);

        result.IsSuccess.ShouldBeTrue();
        PartyErasureStarted started = result.Events.ShouldHaveSingleItem().ShouldBeOfType<PartyErasureStarted>();
        started.PartyId.ShouldBe(PartyTestData.DefaultPartyId);
        started.TenantId.ShouldBe(PartyTestData.DefaultTenantId);
        started.StartedAt.ShouldBe(startedAt);

        state.Apply(started);
        state.ErasureStatus.ShouldBe(ErasureStatus.ErasureInProgress);
        ((int)state.ErasureStatus).ShouldBe(6);
    }

    [Fact]
    public void Handle_BeginPartyErasure_StaleRequestAfterCancelAndReRequest_RejectsMismatchedRequest()
    {
        DateTimeOffset firstRequest = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);
        DateTimeOffset secondRequest = firstRequest.AddMinutes(3);
        PartyState state = PartyTestData.CreatePersonState();
        state.Apply(new ErasePartyRequested
        {
            PartyId = PartyTestData.DefaultPartyId,
            TenantId = PartyTestData.DefaultTenantId,
            RequestedAt = firstRequest,
            RequestedBy = "consumer",
        });
        state.Apply(new PartyErasureCancelled
        {
            PartyId = PartyTestData.DefaultPartyId,
            TenantId = PartyTestData.DefaultTenantId,
            CancelledAt = firstRequest.AddMinutes(1),
            CancelledBy = "consumer",
        });
        state.ErasureRequestedAt.ShouldBeNull();
        state.Apply(new ErasePartyRequested
        {
            PartyId = PartyTestData.DefaultPartyId,
            TenantId = PartyTestData.DefaultTenantId,
            RequestedAt = secondRequest,
            RequestedBy = "consumer",
        });
        state.ErasureRequestedAt.ShouldBe(secondRequest);

        // Worker still holds request #1 from a lagging worklist: its grace window has elapsed, #2's has not.
        DomainResult result = PartyAggregate.Handle(new BeginPartyErasure
        {
            PartyId = PartyTestData.DefaultPartyId,
            TenantId = PartyTestData.DefaultTenantId,
            StartedAt = firstRequest.AddMinutes(5),
            ExpectedRequestedAt = firstRequest,
            GracePeriodEndsAt = firstRequest.AddMinutes(5),
        }, state);

        result.IsRejection.ShouldBeTrue();
        PartyErasureInProgress rejection = result.Events.ShouldHaveSingleItem().ShouldBeOfType<PartyErasureInProgress>();
        rejection.Status.ShouldBe("ErasurePending");
        rejection.Message.ShouldBe("Party erasure request does not match the pending request.");
        state.ErasureStatus.ShouldBe(ErasureStatus.ErasurePending);
    }

    [Fact]
    public void Handle_BeginPartyErasure_LegacySnapshotWithoutRequestedAt_AppliesOnlyGraceCheck()
    {
        // A legacy 21-property snapshot restores ErasurePending with ErasureRequestedAt == null.
        PartyState state = PartyTestData.CreateErasurePendingState();
        typeof(PartyState).GetProperty(nameof(PartyState.ErasureRequestedAt))!.SetValue(state, null);
        DateTimeOffset expectedRequestedAt = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);
        DateTimeOffset graceEnds = expectedRequestedAt.AddMinutes(5);

        DomainResult early = PartyAggregate.Handle(new BeginPartyErasure
        {
            PartyId = PartyTestData.DefaultPartyId,
            TenantId = PartyTestData.DefaultTenantId,
            StartedAt = graceEnds.AddTicks(-1),
            ExpectedRequestedAt = expectedRequestedAt,
            GracePeriodEndsAt = graceEnds,
        }, state);
        early.IsRejection.ShouldBeTrue();
        early.Events.ShouldHaveSingleItem().ShouldBeOfType<PartyErasureInProgress>()
            .Message.ShouldBe("Party erasure grace period has not elapsed.");

        DomainResult onTime = PartyAggregate.Handle(new BeginPartyErasure
        {
            PartyId = PartyTestData.DefaultPartyId,
            TenantId = PartyTestData.DefaultTenantId,
            StartedAt = graceEnds,
            ExpectedRequestedAt = expectedRequestedAt,
            GracePeriodEndsAt = graceEnds,
        }, state);
        onTime.IsSuccess.ShouldBeTrue();
        onTime.Events.ShouldHaveSingleItem().ShouldBeOfType<PartyErasureStarted>();
    }

    [Fact]
    public void Handle_BeginPartyErasure_BeforeGracePeriodEnds_RejectsUntilGraceElapses()
    {
        PartyState state = PartyTestData.CreateErasurePendingState();
        DateTimeOffset requestedAt = state.ErasureRequestedAt.ShouldNotBeNull();
        DateTimeOffset graceEnds = requestedAt.AddMinutes(5);

        DomainResult early = PartyAggregate.Handle(new BeginPartyErasure
        {
            PartyId = PartyTestData.DefaultPartyId,
            TenantId = PartyTestData.DefaultTenantId,
            StartedAt = graceEnds.AddTicks(-1),
            ExpectedRequestedAt = requestedAt,
            GracePeriodEndsAt = graceEnds,
        }, state);

        early.IsRejection.ShouldBeTrue();
        PartyErasureInProgress rejection = early.Events.ShouldHaveSingleItem().ShouldBeOfType<PartyErasureInProgress>();
        rejection.Status.ShouldBe("ErasurePending");
        rejection.Message.ShouldBe("Party erasure grace period has not elapsed.");

        DomainResult onTime = PartyAggregate.Handle(new BeginPartyErasure
        {
            PartyId = PartyTestData.DefaultPartyId,
            TenantId = PartyTestData.DefaultTenantId,
            StartedAt = graceEnds,
            ExpectedRequestedAt = requestedAt,
            GracePeriodEndsAt = graceEnds,
        }, state);

        onTime.IsSuccess.ShouldBeTrue();
        onTime.Events.ShouldHaveSingleItem().ShouldBeOfType<PartyErasureStarted>();
    }

    [Fact]
    public void Handle_BeginPartyErasure_WhenActiveAfterCancel_RejectsNeverNoOp()
    {
        PartyState state = PartyTestData.CreatePersonState();
        state.Apply(new ErasePartyRequested
        {
            PartyId = PartyTestData.DefaultPartyId,
            TenantId = PartyTestData.DefaultTenantId,
            RequestedAt = DateTimeOffset.UtcNow.AddMinutes(-2),
            RequestedBy = "consumer",
        });
        state.Apply(new PartyErasureCancelled
        {
            PartyId = PartyTestData.DefaultPartyId,
            TenantId = PartyTestData.DefaultTenantId,
            CancelledAt = DateTimeOffset.UtcNow.AddMinutes(-1),
            CancelledBy = "consumer",
        });

        DomainResult result = PartyAggregate.Handle(new BeginPartyErasure
        {
            PartyId = PartyTestData.DefaultPartyId,
            TenantId = PartyTestData.DefaultTenantId,
            StartedAt = DateTimeOffset.UtcNow,
            ExpectedRequestedAt = DateTimeOffset.UtcNow.AddMinutes(-2),
            GracePeriodEndsAt = DateTimeOffset.UtcNow.AddMinutes(-2),
        }, state);

        result.IsRejection.ShouldBeTrue();
        result.IsNoOp.ShouldBeFalse();
        PartyErasureInProgress rejection = result.Events.ShouldHaveSingleItem().ShouldBeOfType<PartyErasureInProgress>();
        rejection.PartyId.ShouldBe(PartyTestData.DefaultPartyId);
        rejection.TenantId.ShouldBe(PartyTestData.DefaultTenantId);
        rejection.Status.ShouldBe("Active");
        rejection.Message.ShouldBe("Party erasure is not pending.");
    }

    [Fact]
    public void Handle_BeginPartyErasure_WhenNullState_RejectsWithPartyNotFound()
    {
        DomainResult result = PartyAggregate.Handle(new BeginPartyErasure
        {
            PartyId = PartyTestData.DefaultPartyId,
            TenantId = PartyTestData.DefaultTenantId,
            StartedAt = DateTimeOffset.UtcNow,
            ExpectedRequestedAt = DateTimeOffset.UtcNow,
            GracePeriodEndsAt = DateTimeOffset.UtcNow,
        }, state: null);

        result.IsRejection.ShouldBeTrue();
        result.Events.ShouldHaveSingleItem().ShouldBeOfType<PartyNotFound>();
    }

    [Theory]
    [InlineData(ErasureStatus.ErasureInProgress)]
    [InlineData(ErasureStatus.KeyDestroyed)]
    [InlineData(ErasureStatus.VerificationInProgress)]
    [InlineData(ErasureStatus.Verified)]
    [InlineData(ErasureStatus.Erased)]
    public void Handle_BeginPartyErasure_WhenAlreadyStartedOrBeyond_ReturnsNoOp(ErasureStatus status)
    {
        PartyState state = CreateStateWithErasureStatus(status);

        DomainResult result = PartyAggregate.Handle(new BeginPartyErasure
        {
            PartyId = PartyTestData.DefaultPartyId,
            TenantId = PartyTestData.DefaultTenantId,
            StartedAt = DateTimeOffset.UtcNow,
            ExpectedRequestedAt = DateTimeOffset.UtcNow.AddMinutes(-2),
            GracePeriodEndsAt = DateTimeOffset.UtcNow.AddMinutes(-2),
        }, state);

        result.IsNoOp.ShouldBeTrue();
    }

    [Fact]
    public void Handle_EraseParty_WhenErasureInProgress_ReturnsNoOp()
    {
        PartyState state = CreateStateWithErasureStatus(ErasureStatus.ErasureInProgress);

        DomainResult result = PartyAggregate.Handle(
            PartyTestData.ValidEraseParty(),
            state,
            GdprTestEnvelope.For(nameof(EraseParty)));

        result.IsNoOp.ShouldBeTrue();
    }

    [Fact]
    public void Handle_MarkPartyEncryptionKeyDeleted_WhenErasureInProgress_EmitsEvent()
    {
        PartyState state = CreateStateWithErasureStatus(ErasureStatus.ErasureInProgress);
        DateTimeOffset deletedAt = DateTimeOffset.UtcNow;

        DomainResult result = PartyAggregate.Handle(new MarkPartyEncryptionKeyDeleted
        {
            PartyId = PartyTestData.DefaultPartyId,
            TenantId = PartyTestData.DefaultTenantId,
            DeletedAt = deletedAt,
        }, state);

        result.IsSuccess.ShouldBeTrue();
        PartyEncryptionKeyDeleted deleted = result.Events.ShouldHaveSingleItem().ShouldBeOfType<PartyEncryptionKeyDeleted>();
        deleted.DeletedAt.ShouldBe(deletedAt);
    }

    [Fact]
    public void Handle_WritesAndConsent_WhenErasureInProgress_RejectWithPartyErasureInProgress()
    {
        PartyState state = CreateStateWithErasureStatus(ErasureStatus.ErasureInProgress);

        DomainResult deactivate = PartyAggregate.Handle(PartyTestData.ValidDeactivateParty(), state);
        DomainResult update = PartyAggregate.Handle(PartyTestData.ValidUpdatePersonDetails(), state);
        DomainResult composite = PartyAggregate.Handle(PartyTestData.ValidUpdatePersonComposite(), state);
        DomainResult recordConsent = PartyAggregate.Handle(
            PartyTestData.ValidRecordConsent(),
            state,
            GdprTestEnvelope.For(nameof(RecordConsent)));
        DomainResult revokeConsent = PartyAggregate.Handle(
            PartyTestData.ValidRevokeConsent("ch-email-1:marketing"),
            state,
            GdprTestEnvelope.For(nameof(RevokeConsent)));
        DomainResult restrict = PartyAggregate.Handle(
            PartyTestData.ValidRestrictProcessing(),
            state,
            GdprTestEnvelope.For(nameof(RestrictProcessing)));
        DomainResult rotate = PartyAggregate.Handle(PartyTestData.ValidRotatePartyKey(), state);

        foreach (DomainResult rejected in new[] { deactivate, update, composite, recordConsent, revokeConsent, restrict, rotate })
        {
            rejected.IsRejection.ShouldBeTrue();
            PartyErasureInProgress rejection = rejected.Events.ShouldHaveSingleItem().ShouldBeOfType<PartyErasureInProgress>();
            rejection.Status.ShouldBe("ErasureInProgress");
        }
    }
}
