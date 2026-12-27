using System.Globalization;

using Bunit;

using Hexalith.Parties.AdminPortal.Components;
using Hexalith.Parties.AdminPortal.Services;
using Hexalith.Parties.AdminPortal.Tests.Services;
using Hexalith.Parties.Client.AdminPortal;
using Hexalith.Parties.Contracts;
using Hexalith.Parties.Contracts.Models;
using Hexalith.Parties.Contracts.Security;
using Hexalith.Parties.Contracts.ValueObjects;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.FluentUI.AspNetCore.Components;

using Shouldly;

namespace Hexalith.Parties.AdminPortal.Tests.Components;

public sealed class ErasureVerificationReportPanelTests : BunitContext
{
    [Fact]
    public void StandaloneErasureStatusPanelKeepsItsPrimarySectionOutsideAccordion()
    {
        Services.AddFluentUIComponents();
        IRenderedComponent<ErasureStatusPanel> cut = Render<ErasureStatusPanel>(parameters => parameters
            .Add(p => p.Labels, new AdminPortalLabels())
            .Add(p => p.Status, null)
            .Add(p => p.Certificate, null));

        cut.FindComponents<FluentAccordionItem>().ShouldBeEmpty();
        cut.Find("section[aria-labelledby^='erasure-status-heading-']").ShouldNotBeNull();
        cut.Find("h4").TextContent.ShouldBe(new AdminPortalLabels().GdprErasureStatus);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("ErasurePending", false)]
    [InlineData("ErasureInProgress", false)]
    [InlineData("KeyDestroyed", false)]
    [InlineData("VerificationInProgress", false)]
    [InlineData("Failed", false)]
    [InlineData("Pending", false)]
    [InlineData("Partial", false)]
    [InlineData("Verified", true)]
    [InlineData("Complete", true)]
    [InlineData("Erased", true)]
    public void VerifiedKeyCertificateRequiresAffirmativeCleanupStatus(string? cleanupStatus, bool confirmed)
    {
        AdminPortalLabels labels = new();
        PartyErasureStatusRecord? status = cleanupStatus is null ? null : new()
        {
            TenantId = "tenant",
            PartyId = "party",
            Status = cleanupStatus,
            UpdatedAt = DateTimeOffset.UnixEpoch.AddYears(60),
        };

        IRenderedComponent<ErasureVerificationReportPanel> cut = Render<ErasureVerificationReportPanel>(parameters => parameters
            .Add(p => p.Certificate, Certificate())
            .Add(p => p.Status, status)
            .Add(p => p.Labels, labels));

        cut.Find("[role='status']").TextContent.ShouldBe(confirmed
            ? labels.GdprVerificationConfirmed : labels.GdprVerificationNeedsAttention);
        cut.FindAll("dt").Single(term => term.TextContent == labels.GdprVerifiedAcrossProjections)
            .NextElementSibling!.TextContent.ShouldBe(confirmed ? labels.Yes : labels.No);
        if (string.IsNullOrWhiteSpace(cleanupStatus))
        {
            cut.Markup.ShouldNotContain(labels.GdprReportTimestamp);
        }
    }

    [Fact]
    public void AdminPortalGdprStateCoordinator_ErasureInProgress_DisablesPartyMutations()
    {
        AdminPortalGdprStateCoordinator.CanMutateParty(AdminPortalGdprOperationState.Ready).ShouldBeTrue();
        AdminPortalGdprStateCoordinator.CanMutateParty(AdminPortalGdprOperationState.ErasurePending).ShouldBeFalse();
        AdminPortalGdprStateCoordinator.CanMutateParty(AdminPortalGdprOperationState.ErasureInProgress).ShouldBeFalse();
        AdminPortalGdprStateCoordinator.CanMutateParty(AdminPortalGdprOperationState.Erased).ShouldBeFalse();
    }

    [Fact]
    public void PartyGdprOperationsPanel_ErasureInProgress_DisablesMutationsWithoutErrorFallback()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddFluentUIComponents();
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueGdprCapability(AdminPortalGdprCapability.Available());
        api.EnqueueErasureStatus(new PartyErasureStatusRecord
        {
            TenantId = "tenant-a",
            PartyId = "party-1",
            Status = nameof(ErasureStatus.ErasureInProgress),
            UpdatedAt = DateTimeOffset.Parse("2026-12-26T12:00:00Z", CultureInfo.InvariantCulture),
        });
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        Services.AddScoped<AdminPortalPartyQueryService>();
        Services.AddScoped<AdminPortalGdprStateCoordinator>();
        Services.AddSingleton(new AdminPortalEventStoreAdminLinks(Options.Create(new PartiesAdminPortalOptions())));
        SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        AdminPortalLabels labels = new();
        PartyDetail party = new()
        {
            Id = "party-1",
            Type = PartyType.Person,
            IsActive = true,
            DisplayName = "Ada Lovelace",
            SortName = "Lovelace, Ada",
            CreatedAt = DateTimeOffset.Parse("2026-12-26T10:00:00Z", CultureInfo.InvariantCulture),
            LastModifiedAt = DateTimeOffset.Parse("2026-12-26T11:00:00Z", CultureInfo.InvariantCulture),
        };

        IRenderedComponent<PartyGdprOperationsPanel> cut = Render<PartyGdprOperationsPanel>(parameters => parameters
            .Add(p => p.Party, party)
            .Add(p => p.Labels, labels)
            .Add(p => p.TenantContextSignature, "tenant-a"));

        api.ErasureStatusRequests.ShouldBe(["party-1"]);

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain(nameof(ErasureStatus.ErasureInProgress));
            cut.FindAll("fluent-button")
                .Single(b => b.TextContent.Contains(labels.RequestErasure, StringComparison.Ordinal))
                .HasAttribute("disabled").ShouldBeTrue();
            cut.FindAll("fluent-button")
                .Single(b => b.TextContent.Contains(labels.RestrictProcessing, StringComparison.Ordinal))
                .HasAttribute("disabled").ShouldBeTrue();
            cut.Find("[data-gdpr-operation-announcement]").TextContent.Trim().ShouldBeEmpty();
        });

        api.EnqueueGdprCapability(AdminPortalGdprCapability.Available());
        api.EnqueueErasureStatus(new PartyErasureStatusRecord
        {
            TenantId = "tenant-a", PartyId = "party-2", Status = "ErasureInProgress", UpdatedAt = DateTimeOffset.UtcNow,
        });
        cut.Render(parameters => parameters.Add(p => p.Party, party with { Id = "party-2" }));
        cut.WaitForAssertion(() =>
        {
            api.ErasureStatusRequests.ShouldBe(["party-1", "party-2"]);
            cut.FindAll("fluent-button").Single(b => b.TextContent.Contains(labels.RequestErasure, StringComparison.Ordinal))
                .HasAttribute("disabled").ShouldBeTrue();
        });

        api.EnqueueGdprCapability(AdminPortalGdprCapability.Available());
        api.EnqueueErasureStatus(new PartyErasureStatusRecord
        {
            TenantId = "tenant-b", PartyId = "other", Status = "Active", UpdatedAt = DateTimeOffset.UtcNow,
        });
        cut.Render(parameters => parameters.Add(p => p.TenantContextSignature, "tenant-b"));
        cut.WaitForAssertion(() =>
        {
            api.ErasureStatusRequests.ShouldBe(["party-1", "party-2", "party-2"]);
            cut.FindAll("fluent-button").Single(b => b.TextContent.Contains(labels.RequestErasure, StringComparison.Ordinal))
                .HasAttribute("disabled").ShouldBeTrue();
            cut.FindAll("fluent-button").Single(b => b.TextContent.Contains(labels.GdprRefreshStatus, StringComparison.Ordinal))
                .HasAttribute("disabled").ShouldBeFalse();
        });

        api.EnqueueErasureStatus(new PartyErasureStatusRecord
        {
            TenantId = "tenant-b", PartyId = "party-2", Status = null!, UpdatedAt = DateTimeOffset.UtcNow,
        });
        cut.FindAll("fluent-button").Single(b => b.TextContent.Contains(labels.GdprRefreshStatus, StringComparison.Ordinal)).Click();
        cut.WaitForAssertion(() =>
        {
            api.ErasureStatusRequests.Count.ShouldBe(4);
            cut.FindAll("fluent-button").Single(b => b.TextContent.Contains(labels.RequestErasure, StringComparison.Ordinal))
                .HasAttribute("disabled").ShouldBeTrue();
        });
    }

    [Fact]
    public void ReportTimestampComesFromCleanupStatusRatherThanOriginalKeyCertificate()
    {
        AdminPortalLabels labels = new();
        DateTimeOffset cleanupAt = DateTimeOffset.UnixEpoch.AddYears(60);
        PartyErasureStatusRecord status = new()
        {
            TenantId = "tenant",
            PartyId = "party",
            Status = "Complete",
            UpdatedAt = cleanupAt,
        };

        IRenderedComponent<ErasureVerificationReportPanel> cut = Render<ErasureVerificationReportPanel>(parameters => parameters
            .Add(p => p.Certificate, Certificate())
            .Add(p => p.Status, status)
            .Add(p => p.Labels, labels));

        string displayed = cut.FindAll("dt").Single(term => term.TextContent == labels.GdprReportTimestamp)
            .NextElementSibling!.TextContent;
        displayed.ShouldBe(PartyDisplayFormat.FormatDate(cleanupAt, CultureInfo.CurrentCulture, PartyDisplayFormat.CompactDateFormat));
        displayed.ShouldNotBe(PartyDisplayFormat.FormatDate(Certificate().Timestamp, CultureInfo.CurrentCulture, PartyDisplayFormat.CompactDateFormat));
    }

    private static ErasureCertificate Certificate() => new()
    {
        TenantId = "tenant",
        PartyId = "party",
        Timestamp = DateTimeOffset.UnixEpoch,
        KeyVersionsDestroyed = [1],
        VerificationStatus = ErasureVerificationStatus.Verified,
    };
}
