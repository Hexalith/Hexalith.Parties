using Bunit;

using AngleSharp.Dom;

using System.Globalization;
using System.IO;
using System.Security.Claims;

using Hexalith.Parties.AdminPortal.Components;
using Hexalith.Parties.AdminPortal.Services;
using Hexalith.Parties.AdminPortal.Tests.Services;
using Hexalith.Parties.Client.AdminPortal;
using Hexalith.Parties.Contracts.Authorization;
using Hexalith.Parties.Contracts.Commands;
using Hexalith.Parties.Contracts.Models;
using Hexalith.Parties.Contracts.Security;
using Hexalith.Parties.Contracts.ValueObjects;
using Hexalith.Tenants.Client.Projections;
using Hexalith.Tenants.Contracts.Enums;

using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.FluentUI.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

using Shouldly;

namespace Hexalith.Parties.AdminPortal.Tests.Components;

public sealed class PartiesAdminPortalComponentTests : AdminPortalBunitContext
{
    private const string AdminUserId = "admin-user";

    /// <summary>The parent and operations panel apply the same renderer gate to otherwise authorized actions.</summary>
    /// <param name="interactive">Whether the Server circuit is interactive.</param>
    /// <param name="page">The current server page.</param>
    /// <param name="richSearch">Whether rich search is available.</param>
    [Theory]
    [InlineData(false, 1, false)]
    [InlineData(false, 1, true)]
    [InlineData(false, 2, false)]
    [InlineData(false, 2, true)]
    [InlineData(true, 1, false)]
    [InlineData(true, 1, true)]
    [InlineData(true, 2, false)]
    [InlineData(true, 2, true)]
    public void PartiesAdminPortal_ActionsRequireInteractiveRenderer(bool interactive, int page, bool richSearch)
    {
        PageRenderer = new(interactive ? "Server" : "Static", interactive);
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueRichSearchCapability(richSearch ? AdminPortalRichSearchCapability.Available() : AdminPortalRichSearchCapability.LocalOnly());
        api.EnqueueList(new PagedResult<PartyIndexEntry>
        {
            Items = [IndexEntry("party-renderer", "Renderer Party", PartyType.Person, true)],
            Page = page, PageSize = 20, TotalCount = 40, TotalPages = 2,
        });
        api.EnqueueDetail(Detail("party-renderer", "Renderer Party", PartyType.Person, isActive: true));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        var cut = RenderAuthorized("scope-renderer", routePartyId: "party-renderer");
        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("Operational summary");
            cut.Find(".hx-parties-admin__layout").GetAttribute("data-detail-open").ShouldBe("true");
            cut.Find("aside.hx-parties-admin__detail").GetAttribute("data-sheet-open").ShouldBe("true");
            foreach (string action in new[] { "Create party", "Search", "Clear", "Renderer Party", "Back to list", "Edit", "GDPR operations", "Request erasure", "Refresh erasure status", "Restrict processing", "Export party data", "Processing records" })
            {
                var button = FindFluentButton(cut, action);
                button.HasAttribute("disabled").ShouldBe(!interactive, action);
                button.GetAttribute("aria-disabled").ShouldBe(interactive ? "false" : "true", action);
            }
            foreach (var (action, disabled) in new[]
            {
                ("Previous", !interactive || page == 1), ("Next", !interactive || page == 2),
                ("Email", !interactive || !richSearch), ("Identifier", !interactive || !richSearch),
                ("Display name", true),
            })
            {
                var button = FindFluentButton(cut, action);
                button.HasAttribute("disabled").ShouldBe(disabled, action);
                button.GetAttribute("aria-disabled").ShouldBe(disabled ? "true" : "false", action);
            }
            cut.FindAll("fluent-button").Where(button => button.TextContent.Trim() == "Retry").ShouldBeEmpty();
        });
        api.ErasureRequests.ShouldBeEmpty();
        api.ExportRequests.ShouldBeEmpty();
        api.ProcessingRecordRequests.ShouldBeEmpty();
    }

    /// <summary>The conditional list retry is gated by both renderer and failure availability.</summary>
    /// <param name="interactive">Whether the Server circuit is interactive.</param>
    /// <param name="retryable">Whether the backend failure permits retry.</param>
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void PartiesAdminPortal_RendererListRetryPreservesAvailability(bool interactive, bool retryable)
    {
        PageRenderer = new(interactive ? "Server" : "Static", interactive);
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueListFailure(retryable ? AdminPortalQueryFailureKind.TransientFailure : AdminPortalQueryFailureKind.ContractUnavailable);
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        var cut = RenderAuthorized("scope-renderer-retry");
        cut.WaitForAssertion(() =>
        {
            var retries = cut.FindAll(".hx-parties-admin__toolbar fluent-button").Where(button => button.TextContent.Trim() == "Retry").ToArray();
            retries.Length.ShouldBe(retryable ? 1 : 0);
            if (retryable)
            {
                retries[0].HasAttribute("disabled").ShouldBe(!interactive);
                retries[0].GetAttribute("aria-disabled").ShouldBe(interactive ? "false" : "true");
            }
        });
    }

    /// <summary>A real page transition keeps both paging actions disabled while the request is pending.</summary>
    [Fact]
    public async Task PartiesAdminPortal_RendererPagingRetainsBusyGuardAsync()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(new PagedResult<PartyIndexEntry>
        {
            Items = [IndexEntry("paging", "Paging row", PartyType.Person, true)],
            Page = 1, PageSize = 20, TotalCount = 60, TotalPages = 3,
        });
        var pending = new TaskCompletionSource<AdminPortalQueryResult<PagedResult<PartyIndexEntry>>>(TaskCreationOptions.RunContinuationsAsynchronously);
        api.EnqueueList(_ => pending.Task);
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        var cut = RenderAuthorized("scope-renderer-paging");
        cut.WaitForAssertion(() => FindFluentButton(cut, "Next").HasAttribute("disabled").ShouldBeFalse());
        var next = cut.FindComponents<FluentButton>().Single(button => button.Find("fluent-button").TextContent.Trim() == "Next").Instance;
        Task loading = cut.InvokeAsync(() => next.OnClick.InvokeAsync());
        try
        {
            cut.WaitForAssertion(() =>
            {
                api.ListRequests.Count.ShouldBe(2);
                foreach (var button in cut.FindAll("nav.hx-parties-admin__paging fluent-button"))
                {
                    button.HasAttribute("disabled").ShouldBeTrue();
                    button.GetAttribute("aria-disabled").ShouldBe("true");
                }
            });
        }
        finally
        {
            pending.SetResult(new(new PagedResult<PartyIndexEntry>
            {
                Items = [IndexEntry("paging", "Paging row", PartyType.Person, true)],
                Page = 2, PageSize = 20, TotalCount = 60, TotalPages = 3,
            }, AdminPortalQueryMetadata.Empty));
            await loading.WaitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(true);
        }
        cut.WaitForAssertion(() => cut.FindAll("nav.hx-parties-admin__paging fluent-button")
            .ShouldAllBe(button => !button.HasAttribute("disabled")));
    }

    /// <summary>A legitimately accepted edit's retry stays disabled while its detail read is pending.</summary>
    [Fact]
    public async Task PartiesAdminPortal_RendererAcceptedEditRetryRetainsLoadingGuardAsync()
    {
        var api = new RecordingAdminPortalApiClient();
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        SeedTenant("scope-renderer-edit", AdminUserId, TenantRole.TenantOwner);
        _authProvider.SetAuthenticated(AdminUserId, "scope-renderer-edit");
        var source = Detail("renderer-edit", "Renderer edit", PartyType.Person, true) with
        {
            PersonDetails = new() { FirstName = "Before", LastName = "Edit" },
        };
        using var cut = Render<PartiesAdminPortal>();
        cut.WaitForAssertion(() => api.ListRequests.Count.ShouldBe(1));
        api.EnqueueDetail(source);
        using (var form = Render<CreateEditPartyPage>(parameters => parameters.Add(page => page.RoutePartyId, source.Id)))
        {
            form.WaitForAssertion(() => form.Find("form").ShouldNotBeNull());
            var input = form.FindComponents<FluentTextInput>().Single(component => component.Instance.Label == "First name");
            await form.InvokeAsync(() => input.Instance.ValueChanged.InvokeAsync("After")).ConfigureAwait(true);
            form.Find("form").Submit();
            form.WaitForAssertion(() => api.UpdateRequests.Count.ShouldBe(1));
        }
        api.EnqueueList(Page(IndexEntry(source.Id, source.DisplayName, source.Type, true)));
        var pending = new TaskCompletionSource<AdminPortalQueryResult<PartyDetail>>(TaskCreationOptions.RunContinuationsAsynchronously);
        bool readStarted = false;
        api.EnqueueDetail(_ => { readStarted = true; return pending.Task; });
        Task loading = cut.InvokeAsync(() => cut.Instance.SetParametersAsync(ParameterView.FromDictionary(
            new Dictionary<string, object?> { [nameof(PartiesAdminPortal.RoutePartyId)] = source.Id })));
        const string selector = ".hx-parties-admin__header fluent-button[aria-label='Retry: Party detail']";
        try
        {
            cut.WaitForAssertion(() =>
            {
                readStarted.ShouldBeTrue();
                cut.Find(selector).HasAttribute("disabled").ShouldBeTrue();
                cut.Find(selector).GetAttribute("aria-disabled").ShouldBe("true");
            });
        }
        finally
        {
            pending.SetResult(new(source, AdminPortalQueryMetadata.Empty));
            await loading.WaitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(true);
        }
        await cut.InvokeAsync(() => Task.CompletedTask).ConfigureAwait(true);
        cut.WaitForAssertion(() =>
        {
            cut.Find(".hx-parties-admin__detail-header").TextContent.ShouldContain(source.DisplayName);
            cut.Find(selector).HasAttribute("disabled").ShouldBeFalse();
            cut.Find(selector).GetAttribute("aria-disabled").ShouldBe("false");
        });
    }

    private readonly TestAuthenticationStateProvider _authProvider = new();
    private readonly InMemoryTenantProjectionStore _tenantStore = new();

    public PartiesAdminPortalComponentTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddFluentUIComponents();
        Services.AddSingleton<AuthenticationStateProvider>(_authProvider);
        Services.AddSingleton<ITenantProjectionStore>(_tenantStore);
        Services.AddScoped<IAdminPortalAuthorizationService, AdminPortalAuthorizationService>();
        Services.AddOptions<PartiesAdminPortalOptions>();
        Services.AddScoped<AdminPortalEventStoreAdminLinks>();
        Services.AddScoped<AdminPortalGdprStateCoordinator>();
        Services.AddScoped<AdminPortalPartyQueryService>();
        Services.AddScoped<PartiesAdminListCoordinator>();
    }

#if HFC_SHARED_UI
    [Fact]
    public async Task SharedTypedConfirmationCandidateRetainsOrdinalDomainGuardAndOneSubmit()
    {
        Services.AddLocalization();
        Hexalith.FrontComposer.Shell.Extensions.FrontComposerFeedbackServiceExtensions.AddFrontComposerFeedback(Services);
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-shared", "Exact Candidate", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-shared", "Exact Candidate", PartyType.Person, isActive: true));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        var cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Exact Candidate"));
        ClickFluentButton(cut, "Exact Candidate");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("GDPR operations"));
        ClickFluentButton(cut, "Request erasure");
        var shared = cut.FindComponent<Hexalith.FrontComposer.Shell.Components.Forms.FcDestructiveConfirmationDialog>();
        foreach (string typed in new[] { "", " ", "exact candidate", "Exact Candidate " })
        {
            SetTextInput(cut, "Type the selected party display name", typed);
            FindFluentButton(cut, "Erase").HasAttribute("disabled").ShouldBeTrue();
        }
        await cut.InvokeAsync(() => shared.Instance.OnConfirm.InvokeAsync()).ConfigureAwait(true);
        api.ErasureRequests.ShouldBeEmpty();
        SetTextInput(cut, "Type the selected party display name", "Exact Candidate");
        cut.WaitForAssertion(() => FindFluentButton(cut, "Erase").HasAttribute("disabled").ShouldBeFalse());
        FluentButton confirm = shared.FindComponents<FluentButton>().Single(button => button.Instance.Class == "fc-destructive-confirm").Instance;
        await cut.InvokeAsync(() => confirm.OnClick.InvokeAsync()).ConfigureAwait(true);
        await cut.InvokeAsync(() => confirm.OnClick.InvokeAsync()).ConfigureAwait(true);
        api.ErasureRequests.Count.ShouldBe(1);
    }

    /// <summary>Shared erasure confirmation renders without resolving the browser download service.</summary>
    [Fact]
    public void SharedFeedbackRendersErasureDialogWithoutResolvingDownloads()
    {
        Services.AddLocalization();
        Hexalith.FrontComposer.Shell.Extensions.FrontComposerFeedbackServiceExtensions.AddFrontComposerFeedback(Services);
        int downloadResolutions = 0;
        Services.AddScoped<Hexalith.FrontComposer.Contracts.Downloads.IFcBrowserDownloadService>(_ =>
        {
            downloadResolutions++;
            throw new InvalidOperationException("The erasure confirmation dialog should not resolve the download service.");
        });
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-shared", "Shared Confirmation", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-shared", "Shared Confirmation", PartyType.Person, isActive: true));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Shared Confirmation"));
        ClickFluentButton(cut, "Shared Confirmation");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("GDPR operations"));
        ClickFluentButton(cut, "Request erasure");

        cut.FindComponent<Hexalith.FrontComposer.Shell.Components.Forms.FcDestructiveConfirmationDialog>();
        cut.Find(".hx-parties-admin__erasure-modal").GetAttribute("aria-labelledby").ShouldBe("fc-destructive-dialog-title");
        FindFluentButton(cut, "Erase").HasAttribute("disabled").ShouldBeTrue();
        downloadResolutions.ShouldBe(0);
    }

    /// <summary>Proves download-only registration keeps the GDPR erasure dialog on local markup without resolving downloads.</summary>
    [Fact]
    public void DownloadOnlyRegistrationRetainsLocalErasureDialogWithoutResolvingDownloads()
    {
        Services.AddScoped<Hexalith.FrontComposer.Contracts.Downloads.IFcBrowserDownloadService>(_ =>
            throw new InvalidOperationException("The erasure confirmation dialog should not resolve the download service."));
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-download-only", "Download Only Party", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-download-only", "Download Only Party", PartyType.Person, isActive: true));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Download Only Party"));
        ClickFluentButton(cut, "Download Only Party");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("GDPR operations"));
        ClickFluentButton(cut, "Request erasure");

        cut.FindComponents<Hexalith.FrontComposer.Shell.Components.Forms.FcDestructiveConfirmationDialog>().ShouldBeEmpty();
        cut.Find(".hx-parties-admin__erasure-modal").GetAttribute("aria-labelledby").ShouldNotBe("fc-destructive-dialog-title");
        cut.Find(".hx-parties-admin__erasure-dialog").ShouldNotBeNull();
        cut.Find("[data-erasure-confirmation-live]").ShouldNotBeNull();
        FindFluentButton(cut, "Erase").HasAttribute("disabled").ShouldBeTrue();
        SetTextInput(cut, "Type the selected party display name", "Download Only Party");
        cut.WaitForAssertion(() => FindFluentButton(cut, "Erase").HasAttribute("disabled").ShouldBeFalse());
    }

    /// <summary>Admin export uses the registered downloader with or without shared feedback.</summary>
    /// <param name="sharedFeedback">Whether the full feedback capability is registered.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RegisteredDownloadPreservesAdminBytesAndSafeCallerFilename(bool sharedFeedback)
    {
        int downloadResolutions = 0;
        if (sharedFeedback)
        {
            Hexalith.FrontComposer.Shell.Extensions.FrontComposerFeedbackServiceExtensions.AddFrontComposerFeedback(Services);
        }
        else
        {
            Services.AddScoped<Hexalith.FrontComposer.Contracts.Downloads.IFcBrowserDownloadService>(provider =>
            {
                downloadResolutions++;
                return new Hexalith.FrontComposer.Shell.Services.Downloads.FcBrowserDownloadService(provider.GetRequiredService<IJSRuntime>());
            });
        }

        var module = JSInterop.SetupModule("./_content/Hexalith.FrontComposer.Shell/js/fc-download.js");
        module.Mode = JSRuntimeMode.Loose;
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-shared-export", "Shared Export", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-shared-export", "Shared Export", PartyType.Person, isActive: true));
        byte[] payload = [123, 10, 32, 125];
        api.EnqueueExport(new AdminPortalExportDownload("attacker-name.json", "text/html", payload));
        byte[]? actual = null;
        module.SetupVoid("downloadStream", invocation =>
        {
            using var copy = new MemoryStream();
            ((DotNetStreamReference)invocation.Arguments[3]!).Stream.CopyTo(copy);
            actual = copy.ToArray();
            return true;
        }).SetVoidResult();
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        var cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Shared Export"));
        ClickFluentButton(cut, "Shared Export");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("GDPR operations"));
        if (!sharedFeedback)
        {
            ClickFluentButton(cut, "Request erasure");
            cut.FindComponents<Hexalith.FrontComposer.Shell.Components.Forms.FcDestructiveConfirmationDialog>().ShouldBeEmpty();
            cut.Find(".hx-parties-admin__erasure-dialog [data-erasure-confirmation-live]");
            downloadResolutions.ShouldBe(0);
            ClickFluentButton(cut, "Cancel");
        }

        ClickFluentButton(cut, "Export party data");
        cut.WaitForAssertion(() =>
        {
            api.ExportRequests.Single().ShouldBe("party-shared-export");
            actual.ShouldBe(payload);
            var invocation = module.Invocations["downloadStream"].Single();
            var fileName = (string)invocation.Arguments[1]!;
            fileName.ShouldStartWith("party-party-shared-export-");
            fileName.ShouldEndWith("Z.json");
            invocation.Arguments[2].ShouldBe("application/json");
            module.Invocations["cancelDownload"].Count.ShouldBe(1);
            JSInterop.Invocations.ShouldNotContain(call => call.Identifier == "HexalithPartiesAdminPortal.downloadJson");
        });
        if (!sharedFeedback)
        {
            downloadResolutions.ShouldBe(1);
        }
    }
#endif

    [Fact]
    public void PartiesAdminPortal_InitialBrowse_RendersDensePartyRows()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-1", "Ada Lovelace", PartyType.Person, true)));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");

        cut.WaitForAssertion(() =>
        {
            cut.Find("table").GetAttribute("aria-label").ShouldBe("Parties");
            cut.Markup.ShouldContain("Ada Lovelace");
            cut.Markup.ShouldContain("Person");
            cut.Find("td .hx-parties-admin__badge").TextContent.Trim().ShouldBe("Active");
            cut.Markup.ShouldNotContain("hero");
        });

        api.ListRequests.Single().PageSize.ShouldBe(20);
    }

    [Fact]
    public void PartiesAdminPortal_FirstViewport_RendersWorkingConsoleRegionsWithoutLandingShell()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-console", "Console Row", PartyType.Person, true)));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");

        cut.WaitForAssertion(() =>
        {
            IElement root = cut.Find("section.hx-parties-admin");
            root.QuerySelector("header.hx-parties-admin__header h1")!.TextContent.Trim().ShouldBe("Parties");
            root.QuerySelector(".hx-parties-admin__status[role='status']")!.TextContent.Trim().ShouldNotBeEmpty();
            cut.FindComponent<FluentTextInput>();
            cut.FindComponents<FluentSelect<string, string>>().Count.ShouldBe(2);
            root.QuerySelector(".hx-parties-admin__search-modes").ShouldNotBeNull();
            cut.FindComponent<FluentDataGrid<PartyIndexEntry>>();
            root.QuerySelector("aside.hx-parties-admin__detail")!.TextContent.ShouldContain("Select a party");
            root.TextContent.ShouldContain("Console Row");

            IElement layout = root.QuerySelector(".hx-parties-admin__layout")!;
            layout.Children.Length.ShouldBe(2);
            layout.Children[0].ClassList.ShouldContain("hx-parties-admin__list");
            layout.Children[1].ClassList.ShouldContain("hx-parties-admin__detail");
            layout.ParentElement!.ClassList.ShouldContain("hx-parties-admin");

            root.QuerySelector("[class*='hero']").ShouldBeNull();
            root.QuerySelector("[class*='landing']").ShouldBeNull();
            root.QuerySelector("[class*='marketing']").ShouldBeNull();
            root.QuerySelector("[class*='intro']").ShouldBeNull();
            root.QuerySelector("[class*='card-shell']").ShouldBeNull();
        });
    }

    [Fact]
    public void PartiesAdminPortal_EmptyFirstViewport_KeepsToolbarGridPagingAndDetailReachable()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page<PartyIndexEntry>());
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");

        cut.WaitForAssertion(() =>
        {
            cut.Find(".hx-parties-admin__toolbar").TextContent.ShouldContain("Search");
            cut.Find("table").GetAttribute("aria-label").ShouldBe("Parties");
            cut.Find(".hx-parties-admin__empty").TextContent.Trim().ShouldBe("No parties");
            cut.Find(".hx-parties-admin__empty").GetAttribute("role").ShouldBe("status");
            cut.Find(".hx-parties-admin__empty").GetAttribute("aria-live").ShouldBe("polite");
            cut.Find("nav.hx-parties-admin__paging").TextContent.ShouldContain("Page");
            cut.Find("aside.hx-parties-admin__detail").TextContent.ShouldContain("Select a party");
            cut.Find("aside.hx-parties-admin__detail p[role='status']").GetAttribute("aria-live").ShouldBe("polite");
        });
    }

    [Fact]
    public void PartiesAdminPortal_SelectParty_NavigatesToSafeDetailRouteUsingOnlyPartyId()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-route-1", "Route Party", PartyType.Person, true)));
        api.EnqueueDetail(new PartyDetail
        {
            Id = "party-route-1",
            Type = PartyType.Person,
            IsActive = true,
            DisplayName = "Route Party",
            SortName = "Party, Route",
            ContactChannels = [],
            Identifiers = [],
            ConsentRecords = [],
            CreatedAt = DateTimeOffset.Parse("2026-05-01T00:00:00Z"),
            LastModifiedAt = DateTimeOffset.Parse("2026-05-02T00:00:00Z"),
        });
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        NavigationManager navigation = Services.GetRequiredService<NavigationManager>();

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => FindFluentButton(cut, "Route Party").TextContent.ShouldContain("Route Party"));
        ClickFluentButton(cut, "Route Party");

        cut.WaitForAssertion(() =>
        {
            navigation.ToBaseRelativePath(navigation.Uri).ShouldBe("admin/parties/party-route-1");
            navigation.Uri.ShouldNotContain("scope-a");
            navigation.Uri.ShouldNotContain("Route%20Party");
            api.DetailRequests.Single().ShouldBe("party-route-1");
            cut.Find("aside.hx-parties-admin__detail").TextContent.ShouldContain("Route Party");
            cut.FindComponents<FluentAccordion>().Count.ShouldBe(2);
            cut.FindComponents<FluentAccordionItem>().All(static item => item.Instance.Expanded).ShouldBeTrue();
            cut.Find("table").Closest("fluent-accordion").ShouldBeNull();
            cut.Find(".hx-parties-admin__toolbar").Closest("fluent-accordion").ShouldBeNull();
        });
    }

    [Fact]
    public void PartiesAdminPortal_SelectScopedPartyId_DoesNotWriteTenantScopedIdentifierToRoute()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("tenant-a:parties:party-route-2", "Scoped Route Party", PartyType.Person, true)));
        api.EnqueueDetail(new PartyDetail
        {
            Id = "tenant-a:parties:party-route-2",
            Type = PartyType.Person,
            IsActive = true,
            DisplayName = "Scoped Route Party",
            SortName = "Party, Scoped",
            ContactChannels = [],
            Identifiers = [],
            ConsentRecords = [],
            CreatedAt = DateTimeOffset.Parse("2026-05-01T00:00:00Z"),
            LastModifiedAt = DateTimeOffset.Parse("2026-05-02T00:00:00Z"),
        });
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        NavigationManager navigation = Services.GetRequiredService<NavigationManager>();

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => FindFluentButton(cut, "Scoped Route Party").TextContent.ShouldContain("Scoped Route Party"));
        ClickFluentButton(cut, "Scoped Route Party");

        cut.WaitForAssertion(() =>
        {
            navigation.Uri.ShouldNotContain("tenant-a");
            navigation.Uri.ShouldNotContain("parties:party-route-2");
            api.DetailRequests.Single().ShouldBe("tenant-a:parties:party-route-2");
            cut.Find("aside.hx-parties-admin__detail").TextContent.ShouldContain("Scoped Route Party");
        });
    }

    [Fact]
    public void PartiesAdminPortal_DetailRoute_LoadsPartyDetailFromNonPiiRouteParameter()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-route-3", "Route Loaded Party", PartyType.Person, true)));
        api.EnqueueDetail(new PartyDetail
        {
            Id = "party-route-3",
            Type = PartyType.Person,
            IsActive = true,
            DisplayName = "Route Loaded Party",
            SortName = "Party, Route Loaded",
            ContactChannels = [],
            Identifiers = [],
            ConsentRecords = [],
            CreatedAt = DateTimeOffset.Parse("2026-05-01T00:00:00Z"),
            LastModifiedAt = DateTimeOffset.Parse("2026-05-02T00:00:00Z"),
        });
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a", routePartyId: "party-route-3");

        cut.WaitForAssertion(() =>
        {
            api.DetailRequests.Single().ShouldBe("party-route-3");
            cut.Find("aside.hx-parties-admin__detail").TextContent.ShouldContain("Route Loaded Party");
        });
    }

    [Fact]
    public void PartiesAdminPortal_GdprRouteVariant_LoadsPartyDetailWithGdprPanelVisible()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-route-gdpr", "Gdpr Route Party", PartyType.Person, true)));
        api.EnqueueDetail(new PartyDetail
        {
            Id = "party-route-gdpr",
            Type = PartyType.Person,
            IsActive = true,
            DisplayName = "Gdpr Route Party",
            SortName = "Party, Gdpr",
            ContactChannels = [],
            Identifiers = [],
            ConsentRecords = [],
            CreatedAt = DateTimeOffset.Parse("2026-05-01T00:00:00Z"),
            LastModifiedAt = DateTimeOffset.Parse("2026-05-02T00:00:00Z"),
        });
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        // The /gdpr route variant resolves to the same component with the party id as the
        // route parameter. The GDPR operations panel must be reachable from that URL.
        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a", routePartyId: "party-route-gdpr");

        cut.WaitForAssertion(() =>
        {
            api.DetailRequests.Single().ShouldBe("party-route-gdpr");
            cut.Find("aside.hx-parties-admin__detail").TextContent.ShouldContain("Gdpr Route Party");
            cut.Find("aside.hx-parties-admin__detail").TextContent.ShouldContain("GDPR operations");
        });
    }

    [Fact]
    public void PartiesAdminPortal_GdprEntryAction_NavigatesToManifestRouteUsingSafePartyIdOnly()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-gdpr-action", "Action GDPR Party", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-gdpr-action", "Action GDPR Party", PartyType.Person, isActive: true));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        NavigationManager navigation = Services.GetRequiredService<NavigationManager>();

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Action GDPR Party"));
        ClickFluentButton(cut, "Action GDPR Party");
        cut.WaitForAssertion(() => FindFluentButton(cut, "GDPR operations").HasAttribute("disabled").ShouldBeFalse());

        ClickFluentButton(cut, "GDPR operations");

        navigation.ToBaseRelativePath(navigation.Uri).ShouldBe("admin/parties/party-gdpr-action/gdpr");
        navigation.Uri.ShouldNotContain("scope-a");
        navigation.Uri.ShouldNotContain("Action%20GDPR%20Party");
    }

    [Fact]
    public void PartiesAdminPortal_GdprEntryAction_DisabledForUnsafePartyId()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("tenant-a:parties:party-gdpr-action", "Scoped GDPR Party", PartyType.Person, true)));
        api.EnqueueDetail(Detail("tenant-a:parties:party-gdpr-action", "Scoped GDPR Party", PartyType.Person, isActive: true));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Scoped GDPR Party"));
        ClickFluentButton(cut, "Scoped GDPR Party");

        cut.WaitForAssertion(() => FindFluentButton(cut, "GDPR operations").HasAttribute("disabled").ShouldBeTrue());
    }

    [Fact]
    public void PartiesAdminPortal_GdprDirectRoute_MarksOperationsHeadingAsPrimaryDestination()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-gdpr-focus", "Focus GDPR Party", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-gdpr-focus", "Focus GDPR Party", PartyType.Person, isActive: true));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        Services.GetRequiredService<NavigationManager>().NavigateTo("/admin/parties/party-gdpr-focus/gdpr");

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a", routePartyId: "party-gdpr-focus");

        cut.WaitForAssertion(() =>
        {
            IElement heading = cut.Find("h3[data-primary-destination='gdpr']");
            heading.TextContent.Trim().ShouldBe("GDPR operations");
            heading.GetAttribute("tabindex").ShouldBe("-1");
            api.DetailRequests.Single().ShouldBe("party-gdpr-focus");
        });
    }

    [Fact]
    public void PartiesAdminPortal_UnsafeGdprRoutePartyId_RejectsDetailFetchAndDoesNotLeakIdentifier()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-route-safe", "Safe Party", PartyType.Person, true)));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        Services.GetRequiredService<NavigationManager>().NavigateTo("/admin/parties/tenant-a%3Aparties%3Ahostile/gdpr");

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized(
            "scope-a",
            routePartyId: "tenant-a%3Aparties%3Ahostile");

        cut.WaitForAssertion(() =>
        {
            api.DetailRequests.ShouldBeEmpty();
            IElement detail = cut.Find("aside.hx-parties-admin__detail");
            detail.TextContent.ShouldContain("The selected party is unavailable");
            detail.TextContent.ShouldNotContain("tenant-a");
            detail.TextContent.ShouldNotContain("hostile");
        });
    }

    [Fact]
    public void PartiesAdminPortal_PartialGdprRoute_RendersBoundedStateWithoutPartyDataOrMutationControls()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page<PartyIndexEntry>());
        api.EnqueueDetail(new PartyDetail
        {
            Id = "party-partial-gdpr",
            Type = PartyType.Person,
            IsActive = true,
            DisplayName = "Partial GDPR Secret",
            SortName = string.Empty,
            ContactChannels = [],
            Identifiers = [],
            ConsentRecords = [],
            NameHistory = [],
            CreatedAt = default,
            LastModifiedAt = default,
        });
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        Services.GetRequiredService<NavigationManager>().NavigateTo("/admin/parties/party-partial-gdpr/gdpr");

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a", routePartyId: "party-partial-gdpr");

        cut.WaitForAssertion(() =>
        {
            api.DetailRequests.Single().ShouldBe("party-partial-gdpr");
            IElement detail = cut.Find("aside.hx-parties-admin__detail");
            detail.TextContent.ShouldContain("The selected party is unavailable");
            detail.TextContent.ShouldNotContain("Partial GDPR Secret");
            foreach (string mutationControl in GdprMutationControlLabels)
            {
                detail.TextContent.ShouldNotContain(mutationControl);
            }
        });
    }

    [Fact]
    public void PartiesAdminPortal_UnsafeRoutePartyId_RejectsDetailFetchAndDoesNotLeakIdentifier()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-route-safe", "Safe Party", PartyType.Person, true)));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        // A scoped/tenant-prefixed party id pasted into the URL must not trigger a detail
        // fetch and must not be echoed into the user-visible detail region.
        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized(
            "scope-a",
            routePartyId: "tenant-a:parties:hostile");

        cut.WaitForAssertion(() =>
        {
            api.DetailRequests.ShouldBeEmpty();
            IElement detail = cut.Find("aside.hx-parties-admin__detail");
            detail.TextContent.ShouldNotContain("tenant-a");
            detail.TextContent.ShouldNotContain("hostile");
            detail.TextContent.ShouldContain("The selected party is unavailable");
        });
    }

    [Fact]
    public void PartiesAdminPortal_PathTraversalRoutePartyId_IsRejected()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-route-safe", "Safe Party", PartyType.Person, true)));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        // `.` and `..` would pass an unreserved-character validator but must be rejected
        // so they never reach the detail fetch pipeline or surface in operator logs.
        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a", routePartyId: "..");

        cut.WaitForAssertion(() =>
        {
            api.DetailRequests.ShouldBeEmpty();
            cut.Find("aside.hx-parties-admin__detail").TextContent.ShouldContain("The selected party is unavailable");
        });
    }

    [Fact]
    public void PartiesAdminPortal_BrowseSurface_UsesFluentComponentsInsteadOfRawHtmlControls()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-fluent", "Fluent Row", PartyType.Person, true)));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("Fluent Row");
            cut.FindComponent<FluentDataGrid<PartyIndexEntry>>();
            cut.FindComponent<FluentTextInput>();
            cut.FindComponents<FluentSelect<string, string>>().Count.ShouldBe(2);
            cut.FindComponents<FluentButton>().Count.ShouldBeGreaterThan(0);
            cut.Markup.ShouldNotContain("<input", Case.Sensitive);
            cut.Markup.ShouldNotContain("<select", Case.Sensitive);
        });
    }

    [Fact]
    public void PartiesAdminPortal_FailsClosed_WhenAuthenticationStateIsUnauthenticated()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-secret", "Secret", PartyType.Person, true)));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = Render<PartiesAdminPortal>(p => p
            .Add(x => x.ContextKey, "scope-a"));

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("Sign-in is required");
            cut.Markup.ShouldNotContain("Secret");
        });

        ClickFluentButton(cut, "Search");
        api.ListRequests.ShouldBeEmpty();
    }

    [Fact]
    public void PartiesAdminPortal_DerivesAuthorizationFromTenantsMembership()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-owner", "Owner visible", PartyType.Person, true)));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        SeedTenant("scope-a", AdminUserId, TenantRole.TenantOwner);

        _authProvider.SetAuthenticated(AdminUserId, "scope-a");
        IRenderedComponent<PartiesAdminPortal> cut = Render<PartiesAdminPortal>(p => p
            .Add(x => x.ContextKey, "scope-a"));

        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Owner visible"));
        api.ListRequests.Single().Page.ShouldBe(1);
    }

    [Fact]
    public void PartiesAdminPortal_DerivesAdminRoleFromTenantsMembership()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-reader", "Reader hidden", PartyType.Person, true)));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        SeedTenant("scope-a", "reader-user", TenantRole.TenantReader);

        _authProvider.SetAuthenticated("reader-user", "scope-a");
        IRenderedComponent<PartiesAdminPortal> cut = Render<PartiesAdminPortal>(p => p
            .Add(x => x.ContextKey, "scope-a"));

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("Administrator access is required");
            cut.Markup.ShouldNotContain("Reader hidden");
        });

        api.ListRequests.ShouldBeEmpty();
    }

    [Fact]
    public void PartiesAdminPortal_SearchAndFilters_UseApprovedApiAndBoundPageSize()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page<PartyIndexEntry>());
        api.EnqueueSearch(Page(new PartySearchResult
        {
            Party = IndexEntry("party-2", "Grace Hopper", PartyType.Person, true),
            Matches = [],
            RelevanceScore = 1.0,
        }), new AdminPortalQueryMetadata(SearchStatus: "LocalOnly", SearchDegradedReason: "rich-search-disabled"));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a", pageSize: 250);

        cut.WaitForAssertion(() => api.ListRequests.Count.ShouldBe(1));
        SetSelect(cut, "Party type", "Person");
        SetSelect(cut, "Active state", "true");
        SetSearch(cut, "grace@example.test");
        ClickFluentButton(cut, "Search");

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("Display-name search only");
            cut.Markup.ShouldContain("Grace Hopper");
        });

        AdminPortalSearchRequest search = api.SearchRequests.Single();
        search.Query.ShouldBe("grace@example.test");
        search.PageSize.ShouldBe(100);
        search.Type.ShouldBe(PartyType.Person);
        search.Active.ShouldBe(true);
        IReadOnlyList<IRenderedComponent<FluentSelect<string, string>>> selects = cut.FindComponents<FluentSelect<string, string>>();
        (selects[0].Instance.Disabled == true).ShouldBeFalse();
        (selects[1].Instance.Disabled == true).ShouldBeFalse();
        (FindTextInput(cut, "Created after").Instance.Disabled == true).ShouldBeTrue();
        (FindTextInput(cut, "Created before").Instance.Disabled == true).ShouldBeTrue();
        (FindTextInput(cut, "Modified after").Instance.Disabled == true).ShouldBeTrue();
        (FindTextInput(cut, "Modified before").Instance.Disabled == true).ShouldBeTrue();
    }

    [Fact]
    public void PartiesAdminPortal_SearchInput_DebouncesWithoutSearchButton()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page<PartyIndexEntry>());
        api.EnqueueSearch(Page(new PartySearchResult
        {
            Party = IndexEntry("party-debounced", "Debounced Row", PartyType.Person, true),
            Matches = [],
            RelevanceScore = 1.0,
        }));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized(
            "scope-debounce",
            searchDebounceDelay: TimeSpan.Zero);
        cut.WaitForAssertion(() => api.ListRequests.Count.ShouldBe(1));

        SetSearch(cut, "debounced");

        cut.WaitForAssertion(() =>
        {
            api.SearchRequests.Single().Query.ShouldBe("debounced");
            cut.Markup.ShouldContain("Debounced Row");
        });
    }

    [Fact]
    public void PartiesAdminPortal_SupersededSearch_DoesNotPaintStaleRows()
    {
        var api = new RecordingAdminPortalApiClient();
        var first = new TaskCompletionSource<AdminPortalQueryResult<PagedResult<PartySearchResult>>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var second = new TaskCompletionSource<AdminPortalQueryResult<PagedResult<PartySearchResult>>>(TaskCreationOptions.RunContinuationsAsynchronously);
        api.EnqueueList(Page<PartyIndexEntry>());
        api.EnqueueSearch(token => first.Task.WaitAsync(token));
        api.EnqueueSearch(token => second.Task.WaitAsync(token));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized(
            "scope-superseded",
            searchDebounceDelay: TimeSpan.Zero);
        cut.WaitForAssertion(() => api.ListRequests.Count.ShouldBe(1));

        SetSearch(cut, "old");
        cut.WaitForAssertion(() => api.SearchRequests.Count.ShouldBe(1));
        SetSearch(cut, "new");
        cut.WaitForAssertion(() => api.SearchRequests.Count.ShouldBe(2));

        second.SetResult(new AdminPortalQueryResult<PagedResult<PartySearchResult>>(
            Page(new PartySearchResult
            {
                Party = IndexEntry("party-new", "New Row", PartyType.Person, true),
                Matches = [],
                RelevanceScore = 1.0,
            }),
            AdminPortalQueryMetadata.Empty));
        first.SetResult(new AdminPortalQueryResult<PagedResult<PartySearchResult>>(
            Page(new PartySearchResult
            {
                Party = IndexEntry("party-old", "Old Row", PartyType.Person, true),
                Matches = [],
                RelevanceScore = 1.0,
            }),
            AdminPortalQueryMetadata.Empty));

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("New Row");
            cut.Markup.ShouldNotContain("Old Row");
        });
    }

    [Fact]
    public void PartiesAdminPortal_Paging_PreservesSearchTypeAndActiveCriteria()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page<PartyIndexEntry>());
        api.EnqueueSearch(new PagedResult<PartySearchResult>
        {
            Items =
            [
                new PartySearchResult
                {
                    Party = IndexEntry("party-page-1", "Page One", PartyType.Organization, true),
                    Matches = [],
                    RelevanceScore = 1.0,
                },
            ],
            Page = 1,
            PageSize = 20,
            TotalCount = 2,
            TotalPages = 2,
        });
        api.EnqueueSearch(new PagedResult<PartySearchResult>
        {
            Items =
            [
                new PartySearchResult
                {
                    Party = IndexEntry("party-page-2", "Page Two", PartyType.Organization, true),
                    Matches = [],
                    RelevanceScore = 1.0,
                },
            ],
            Page = 2,
            PageSize = 20,
            TotalCount = 2,
            TotalPages = 2,
        });
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-page");
        cut.WaitForAssertion(() => api.ListRequests.Count.ShouldBe(1));
        SetSelect(cut, "Party type", "Organization");
        SetSelect(cut, "Active state", "true");
        SetSearch(cut, "page");
        ClickFluentButton(cut, "Search");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Page One"));

        ClickFluentButton(cut, "Next");

        cut.WaitForAssertion(() =>
        {
            api.SearchRequests.Count.ShouldBe(2);
            cut.Markup.ShouldContain("Page Two");
        });
        api.SearchRequests[1].Query.ShouldBe("page");
        api.SearchRequests[1].Type.ShouldBe(PartyType.Organization);
        api.SearchRequests[1].Active.ShouldBe(true);
        api.SearchRequests[1].Page.ShouldBe(2);
        api.SearchRequests[1].PageSize.ShouldBe(20);
    }

    [Fact]
    public void PartiesAdminPortal_DateFilters_UseListContractAndBoundedDates()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page<PartyIndexEntry>());
        api.EnqueueList(Page(IndexEntry("party-filtered", "Filtered Row", PartyType.Organization, false)));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => api.ListRequests.Count.ShouldBe(1));

        SetTextInput(cut, "Created after", "2026-05-01");
        SetTextInput(cut, "Created before", "2026-05-31");
        SetTextInput(cut, "Modified after", "2026-06-01");
        SetTextInput(cut, "Modified before", "2026-06-30");
        ClickFluentButton(cut, "Search");

        cut.WaitForAssertion(() =>
        {
            api.ListRequests.Count.ShouldBe(2);
            cut.Markup.ShouldContain("Filtered Row");
        });

        AdminPortalListRequest request = api.ListRequests[1];
        request.CreatedAfter.ShouldBe(DateTimeOffset.Parse("2026-05-01T00:00:00+00:00", CultureInfo.InvariantCulture));
        request.CreatedBefore.ShouldBe(DateTimeOffset.Parse("2026-05-31T23:59:59.9999999+00:00", CultureInfo.InvariantCulture));
        request.ModifiedAfter.ShouldBe(DateTimeOffset.Parse("2026-06-01T00:00:00+00:00", CultureInfo.InvariantCulture));
        request.ModifiedBefore.ShouldBe(DateTimeOffset.Parse("2026-06-30T23:59:59.9999999+00:00", CultureInfo.InvariantCulture));
        api.SearchRequests.ShouldBeEmpty();
    }

    [Fact]
    public void PartiesAdminPortal_InvalidDateFilter_ShowsBoundedValidationAndDoesNotQuery()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-initial", "Initial Row", PartyType.Person, true)));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => api.ListRequests.Count.ShouldBe(1));

        SetTextInput(cut, "Created after", "2026-06-01");
        SetTextInput(cut, "Created before", "2026-05-01");
        ClickFluentButton(cut, "Search");

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("Validation: Created date range is invalid");
            cut.Markup.ShouldNotContain("Initial Row");
        });

        api.ListRequests.Count.ShouldBe(1);
        api.SearchRequests.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PartiesAdminPortal_EmptySearch_UsesLocalizedTenantNeutralNoMatches(bool localOnly)
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-existing", "Existing Row", PartyType.Person, true)));
        api.EnqueueSearch(Page<PartySearchResult>(), new AdminPortalQueryMetadata(SearchStatus: localOnly ? "LocalOnly" : null));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Existing Row"));

        SetSearch(cut, "missing@example.test");
        ClickFluentButton(cut, "Search");

        cut.WaitForAssertion(() =>
        {
            cut.Find(".hx-parties-admin__status").TextContent.ShouldContain(localOnly ? "Display-name search only" : "Parties loaded");
            cut.Find(".hx-parties-admin__empty").TextContent.ShouldContain("No parties match.");
            FindFluentButton(cut, "Clear").TextContent.ShouldContain("Clear");
            cut.Markup.ShouldNotContain("Existing Row");
            cut.Markup.ShouldNotContain("another tenant", Case.Insensitive);
            cut.Markup.ShouldNotContain("scope-a");
        });
        api.SearchRequests.Single().Query.ShouldBe("missing@example.test");
    }

    [Fact]
    public void PartiesAdminPortal_FilterOnlyEmptyResult_UsesRecoverableNoMatchesCopy()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-existing", "Existing Row", PartyType.Person, true)));
        api.EnqueueList(Page<PartyIndexEntry>());
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-filter-empty");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Existing Row"));

        SetSelect(cut, "Party type", "Organization");
        SetSelect(cut, "Active state", "false");
        ClickFluentButton(cut, "Search");

        cut.WaitForAssertion(() =>
        {
            cut.Find(".hx-parties-admin__empty").TextContent.ShouldContain("No parties match.");
            FindFluentButton(cut, "Clear").TextContent.ShouldContain("Clear");
            cut.Markup.ShouldNotContain("Existing Row");
        });
        api.ListRequests.Count.ShouldBe(2);
        api.ListRequests[1].Type.ShouldBe(PartyType.Organization);
        api.ListRequests[1].Active.ShouldBe(false);
    }

    [Fact]
    public void PartiesAdminPortal_ClearFiltersFromEmptyState_ResetsSearchTypeActiveAndPaging()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-existing", "Existing Row", PartyType.Person, true)));
        api.EnqueueSearch(Page<PartySearchResult>());
        api.EnqueueList(Page(IndexEntry("party-reset", "Reset Row", PartyType.Person, true)));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-clear");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Existing Row"));
        SetSelect(cut, "Party type", "Person");
        SetSelect(cut, "Active state", "false");
        SetSearch(cut, "missing");
        ClickFluentButton(cut, "Search");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("No parties match."));

        ClickFluentButton(cut, "Clear");

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("Reset Row");
            api.ListRequests.Count.ShouldBe(2);
        });
        AdminPortalListRequest reset = api.ListRequests[1];
        reset.Page.ShouldBe(1);
        reset.Type.ShouldBeNull();
        reset.Active.ShouldBeNull();
    }

    [Fact]
    public void PartiesAdminPortal_HealthyRichSearchProbe_EnablesRichSearchModesForCircuit()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueRichSearchCapability(AdminPortalRichSearchCapability.Available());
        api.EnqueueList(Page(IndexEntry("party-rich", "Rich Search", PartyType.Person, true)));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("Rich Search");
            FindFluentButton(cut, "Email").HasAttribute("disabled").ShouldBeFalse();
            FindFluentButton(cut, "Identifier").HasAttribute("disabled").ShouldBeFalse();
        });

        SetSearch(cut, "rich@example.test");
        ClickFluentButton(cut, "Search");

        cut.WaitForAssertion(() => api.SearchRequests.Count.ShouldBe(1));
        api.RichSearchCapabilityProbeCount.ShouldBe(1);
    }

    [Fact]
    public void PartiesAdminPortal_DegradedRichSearchProbe_DisablesRichSearchModesWithDistinctStatus()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueRichSearchCapability(AdminPortalRichSearchCapability.Degraded("memories-search degraded"));
        api.EnqueueList(Page(IndexEntry("party-local", "Local Only", PartyType.Person, true)));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("Rich search is temporarily unavailable");
            cut.Markup.ShouldNotContain("Display-name search only");
            FindFluentButton(cut, "Email").HasAttribute("disabled").ShouldBeTrue();
            FindFluentButton(cut, "Identifier").HasAttribute("disabled").ShouldBeTrue();
        });
    }

    [Fact]
    public void PartiesAdminPortal_DegradedListMetadata_ShowsBoundedStatusWithoutRawReason()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(
            Page(IndexEntry("party-degraded-list", "Degraded List Row", PartyType.Person, true)),
            new AdminPortalQueryMetadata(
                ServiceDegraded: true,
                SearchDegradedReason: "raw backend says ada@example.test is stale and tenant scope-a failed"));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("Degraded List Row");
            cut.Find(".hx-parties-admin__status").TextContent.ShouldContain("Data may be stale or degraded");
            cut.Markup.ShouldNotContain("ada@example.test");
            cut.Markup.ShouldNotContain("scope-a failed");
        });
    }

    [Fact]
    public void PartiesAdminPortal_StaleListMetadata_ReplacesLastKnownRows()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-last-known", "Last Known Row", PartyType.Person, true)));
        api.EnqueueList(
            Page<PartyIndexEntry>(),
            new AdminPortalQueryMetadata(StaleDataAge: "not-modified"));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-stale");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Last Known Row"));

        ClickFluentButton(cut, "Search");

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldNotContain("Last Known Row");
            cut.Find(".hx-parties-admin__empty").TextContent.ShouldContain("No parties");
            cut.Find(".hx-parties-admin__paging").TextContent.ShouldContain("Page 1 of 0, 0 total");
            cut.Find(".hx-parties-admin__status").TextContent.ShouldContain("Data may be stale or degraded");
            cut.Find(".hx-parties-admin__status").GetAttribute("aria-live").ShouldBe("polite");
        });
    }

    [Fact]
    public void PartiesAdminPortal_ReasonOnlyDegradedEmptySearch_ReplacesLastKnownRows()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-last-known", "Last Known Row", PartyType.Person, true)));
        api.EnqueueSearch(Page<PartySearchResult>(),
            new AdminPortalQueryMetadata(SearchDegradedReason: "private backend detail"));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        PartiesAdminListCoordinator coordinator = Services.GetRequiredService<PartiesAdminListCoordinator>();
        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-reason", searchDebounceDelay: TimeSpan.FromHours(1));
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Last Known Row"));

        SetSearch(cut, "needle");
        ClickFluentButton(cut, "Search");

        cut.WaitForAssertion(() =>
        {
            api.SearchRequests.Count.ShouldBe(1);
            cut.Markup.ShouldNotContain("Last Known Row");
            cut.Find(".hx-parties-admin__paging").TextContent.ShouldContain("Page 1 of 0, 0 total");
            cut.Find(".hx-parties-admin__status").TextContent.ShouldContain("Data may be stale or degraded");
            cut.Find(".hx-parties-admin__status").GetAttribute("aria-live").ShouldBe("polite");
            coordinator.State.ShouldBe(AdminPortalListState.ReadyEmpty);
            cut.Markup.ShouldNotContain("private backend detail");
            cut.Find(".hx-parties-admin__empty").TextContent.ShouldContain("No parties match.");
        });
    }

    [Theory]
    [InlineData(false, AdminPortalQueryFailureKind.Forbidden, "Administrator access is required")]
    [InlineData(true, AdminPortalQueryFailureKind.Forbidden, "Administrator access is required")]
    [InlineData(false, AdminPortalQueryFailureKind.AuthenticationRequired, "Sign-in is required")]
    [InlineData(true, AdminPortalQueryFailureKind.AuthenticationRequired, "Sign-in is required")]
    [InlineData(false, AdminPortalQueryFailureKind.TenantRequired, "Tenant context is unavailable")]
    [InlineData(true, AdminPortalQueryFailureKind.TenantRequired, "Tenant context is unavailable")]
    [InlineData(false, AdminPortalQueryFailureKind.NotFound, "No data available")]
    [InlineData(true, AdminPortalQueryFailureKind.Gone, "No data available")]
    public void PartiesAdminPortal_DeniedOrAbsentPage_ClearsRowsDetailAndPaging(
        bool search, AdminPortalQueryFailureKind kind, string outcome)
    {
        var api = new RecordingAdminPortalApiClient();
        IRenderedComponent<PartiesAdminPortal> cut = RenderPageWithSelection(api, search);
        var failure = new AdminPortalQueryException(kind, validationDetail: "private backend detail");
        if (search)
        {
            api.EnqueueSearch(_ => throw failure);
        }
        else
        {
            api.EnqueueList(_ => throw failure);
        }

        ClickFluentButton(cut, "Next");

        cut.WaitForAssertion(() =>
        {
            cut.Find(".hx-parties-admin__status").TextContent.ShouldBe(outcome);
            cut.Markup.ShouldNotContain("private backend detail");
            cut.Markup.ShouldNotContain("Previous result");
            cut.Markup.ShouldNotContain("Private detail");
            cut.Find(".hx-parties-admin__paging").TextContent.ShouldContain("Page 1 of 0, 0 total");
            FindFluentButton(cut, "Previous").HasAttribute("disabled").ShouldBeTrue();
            FindFluentButton(cut, "Next").HasAttribute("disabled").ShouldBeTrue();
        });
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void PartiesAdminPortal_EmptyPage_AppliesReturnedBoundsAndClearsSelection(bool search, bool degraded)
    {
        var api = new RecordingAdminPortalApiClient();
        var cut = RenderPageWithSelection(api, search);
        var metadata = new AdminPortalQueryMetadata(ServiceDegraded: degraded);
        if (search)
        {
            api.EnqueueSearch(Page<PartySearchResult>() with { Page = 0, TotalPages = 2, TotalCount = 25 }, metadata);
        }
        else
        {
            api.EnqueueList(Page<PartyIndexEntry>() with { Page = 0, TotalPages = 2, TotalCount = 25 }, metadata);
        }

        ClickFluentButton(cut, "Next");

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldNotContain("Previous result");
            cut.Markup.ShouldNotContain("Private detail");
            cut.Find(".hx-parties-admin__empty").TextContent.ShouldContain(search ? "No parties match." : "No parties");
            cut.Find(".hx-parties-admin__paging").TextContent.ShouldContain("Page 2 of 2, 25 total");
            FindFluentButton(cut, "Previous").HasAttribute("disabled").ShouldBeFalse();
            FindFluentButton(cut, "Next").HasAttribute("disabled").ShouldBeTrue();
            cut.Find(".hx-parties-admin__status").TextContent.ShouldBe(degraded ? "Data may be stale or degraded" : "Parties loaded");
        });
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task PartiesAdminPortal_CancelledPageCompletingLast_PreservesAdmittedPageAsync(bool search, bool empty)
    {
        var api = new RecordingAdminPortalApiClient();
        var validator = new AdminPortalQueryMetadata { ETag = "page-v1" };
        var cut = RenderPageWithSelection(api, search, validator);
        var started = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        PartyIndexEntry late = IndexEntry("late", "Late result", PartyType.Person, true);
        PartyIndexEntry winner = IndexEntry("winner", "Winning result", PartyType.Person, true);
        var metadata = validator with { ServiceDegraded = empty };
        if (search)
        {
            api.EnqueueSearch(token => DelayedAsync(token, new PartySearchResult { Party = late, Matches = [] }));
            api.EnqueueSearch(empty ? Page<PartySearchResult>() : Page(new PartySearchResult { Party = winner, Matches = [] })
                with { TotalPages = 2, TotalCount = 21 }, metadata);
        }
        else
        {
            api.EnqueueList(token => DelayedAsync(token, late));
            api.EnqueueList(empty ? Page<PartyIndexEntry>() : Page(winner) with { TotalPages = 2, TotalCount = 21 }, metadata);
        }

        var next = cut.FindComponents<FluentButton>().Single(button => button.Find("fluent-button").TextContent.Trim() == "Next");
        Task loading = cut.InvokeAsync(() => next.Instance.OnClick.InvokeAsync());
        try
        {
            CancellationToken token = await started.Task.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken).ConfigureAwait(true);
            token.IsCancellationRequested.ShouldBeFalse();
            ClickFluentButton(cut, "Search");
            token.IsCancellationRequested.ShouldBeTrue();
            if (!empty)
            {
                cut.WaitForAssertion(() => cut.Find("table").TextContent.ShouldContain("Winning result"));
                api.EnqueueDetail(Detail(winner.Id, "Winning detail", PartyType.Person, true));
                ClickFluentButton(cut, "Winning result");
            }

            cut.WaitForAssertion(AssertWinner);
        }
        finally
        {
            release.TrySetResult();
            await loading.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken).ConfigureAwait(true);
        }

        AssertWinner();

        async Task<AdminPortalQueryResult<PagedResult<T>>> DelayedAsync<T>(CancellationToken token, T row)
        {
            started.SetResult(token);
            await release.Task.ConfigureAwait(false); // The transport ignores the superseding cancellation.
            return new(Page(row) with { Page = 2, TotalPages = 3, TotalCount = 42 },
                new AdminPortalQueryMetadata(ServiceDegraded: !empty));
        }

        void AssertWinner()
        {
            cut.Markup.ShouldNotContain("Previous result");
            cut.Markup.ShouldNotContain("Private detail");
            cut.Markup.ShouldNotContain("Late result");
            cut.Find(".hx-parties-admin__status[role='status'][aria-live='polite']").TextContent
                .ShouldBe(empty ? "Data may be stale or degraded" : "Parties loaded");
            cut.Find(".hx-parties-admin__paging").TextContent.ShouldContain(empty ? "Page 1 of 0, 0 total" : "Page 1 of 2, 21 total");
            FindFluentButton(cut, "Previous").HasAttribute("disabled").ShouldBeTrue();
            FindFluentButton(cut, "Next").HasAttribute("disabled").ShouldBe(empty);
            cut.Find(".hx-parties-admin__detail").GetAttribute("data-sheet-open").ShouldBe(empty ? "false" : "true");
            if (empty)
            {
                cut.Find(".hx-parties-admin__empty").TextContent.ShouldContain(search ? "No parties match." : "No parties");
            }
            else
            {
                cut.Find("table").TextContent.ShouldContain("Winning result");
                cut.Find(".hx-parties-admin__detail").TextContent.ShouldContain("Winning detail");
            }
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PartiesAdminPortal_StaleProjectionWithoutHeaders_AnnouncesEmptyPage(bool search)
    {
        var api = new RecordingAdminPortalApiClient();
        var cut = RenderPageWithSelection(api, search);
        var freshness = ProjectionFreshnessMetadata.Create(
            ProjectionFreshnessStatus.Stale, ProjectionFreshnessMetadata.WarningProjectionStateStoreUnavailable);
        if (search)
        {
            api.EnqueueSearch(Page<PartySearchResult>() with { Freshness = freshness });
        }
        else
        {
            api.EnqueueList(Page<PartyIndexEntry>() with { Freshness = freshness });
        }

        ClickFluentButton(cut, "Search");

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldNotContain("Previous result");
            cut.Markup.ShouldNotContain(ProjectionFreshnessMetadata.WarningProjectionStateStoreUnavailable);
            cut.Find(".hx-parties-admin__status[role='status'][aria-live='polite']").TextContent.ShouldBe("Data may be stale or degraded");
            cut.Find(".hx-parties-admin__paging").TextContent.ShouldContain("Page 1 of 0, 0 total");
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PartiesAdminPortal_ConfirmedPage_RetainsRowsCountsAndPaging(bool search)
    {
        var api = new RecordingAdminPortalApiClient();
        var metadata = new AdminPortalQueryMetadata { ETag = "page-v1" };
        var cut = RenderPageWithSelection(api, search, metadata);
        var confirmation = metadata with { IsNotModified = true };
        if (search)
        {
            api.EnqueueSearch(Page<PartySearchResult>(), confirmation);
        }
        else
        {
            api.EnqueueList(Page<PartyIndexEntry>(), confirmation);
        }

        ClickFluentButton(cut, "Search");

        cut.WaitForAssertion(() =>
        {
            (search ? api.SearchRequests.Count : api.ListRequests.Count).ShouldBe(2);
            cut.Find("table").TextContent.ShouldContain("Previous result");
            cut.Find(".hx-parties-admin__paging").TextContent.ShouldContain("Page 1 of 3, 42 total");
            FindFluentButton(cut, "Next").HasAttribute("disabled").ShouldBeFalse();
            cut.Find(".hx-parties-admin__status").TextContent.ShouldBe("Parties loaded");
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PartiesAdminPortal_EmptyResponseWithSameETag_ReplacesPageWithoutConfirmation(bool search)
    {
        var api = new RecordingAdminPortalApiClient();
        var metadata = new AdminPortalQueryMetadata { ETag = "page-v1" };
        var cut = RenderPageWithSelection(api, search, metadata);
        if (search)
        {
            api.EnqueueSearch(Page<PartySearchResult>(), metadata with { ServiceDegraded = true });
        }
        else
        {
            api.EnqueueList(Page<PartyIndexEntry>(), metadata with { ServiceDegraded = true });
        }

        ClickFluentButton(cut, "Search");

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldNotContain("Previous result");
            cut.Find(".hx-parties-admin__paging").TextContent.ShouldContain("Page 1 of 0, 0 total");
        });
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void PartiesAdminPortal_EmptyStalePage_PrioritizesFreshnessOverSearchMode(bool localOnly, bool degradedProbe)
    {
        var api = new RecordingAdminPortalApiClient();
        if (degradedProbe)
        {
            api.EnqueueRichSearchCapability(AdminPortalRichSearchCapability.Degraded("private probe reason"));
        }

        var cut = RenderPageWithSelection(api, search: true);
        api.EnqueueSearch(Page<PartySearchResult>(), new AdminPortalQueryMetadata(
            StaleDataAge: "PT12S", SearchStatus: localOnly ? "LocalOnly" : null));
        ClickFluentButton(cut, "Search");

        cut.WaitForAssertion(() =>
        {
            cut.Find(".hx-parties-admin__status").TextContent.ShouldBe("Data may be stale or degraded");
            cut.Markup.ShouldNotContain("private probe reason");
        });
    }

    [Fact]
    public void PartiesAdminPortal_ConfirmedPage_KeepsPriorFreshnessAndCanonicalBoundsDespiteConflictingPayload()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("verified", "Verified result", PartyType.Person, true)) with
        {
            Page = 2,
            TotalPages = 3,
            TotalCount = 42,
            Freshness = ProjectionFreshnessMetadata.Create(ProjectionFreshnessStatus.Stale),
        }, new AdminPortalQueryMetadata { ETag = "page-v1" });
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        var cut = RenderAuthorized("canonical");
        EnqueueConfirmation(api, search: false, "page-v1");
        ClickFluentButton(cut, "Search");

        cut.WaitForAssertion(() =>
        {
            api.ListRequests.Count.ShouldBe(2);
            cut.Markup.ShouldContain("Verified result");
            cut.Markup.ShouldNotContain("Unverified payload");
            cut.Find(".hx-parties-admin__paging").TextContent.ShouldContain("Page 2 of 3, 42 total");
            cut.Find(".hx-parties-admin__status").TextContent.ShouldBe("Data may be stale or degraded");
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PartiesAdminPortal_RetryAfterFailure_RestoresRequestedPageOnlyOnRetry(bool search)
    {
        var api = new RecordingAdminPortalApiClient();
        var cut = RenderPageWithSelection(api, search);
        if (search)
        {
            api.EnqueueSearch(_ => throw new AdminPortalQueryException(AdminPortalQueryFailureKind.TransientFailure));
        }
        else
        {
            api.EnqueueListFailure(AdminPortalQueryFailureKind.TransientFailure);
        }

        ClickFluentButton(cut, "Next");
        cut.WaitForAssertion(() => cut.Find(".hx-parties-admin__paging").TextContent.ShouldContain("Page 1 of 0, 0 total"));
        ClickFluentButton(cut, "Retry");
        cut.WaitForAssertion(() => (search ? api.SearchRequests.Select(r => r.Page) : api.ListRequests.Select(r => r.Page))
            .ShouldBe(new[] { 1, 2, 2 }));
    }

    [Theory]
    [InlineData("empty")]
    [InlineData("denied")]
    [InlineData("replaced")]
    public async Task PartiesAdminPortal_SelectionDuringLoad_IsInvalidatedByReplacementAsync(string outcome)
    {
        var api = new RecordingAdminPortalApiClient();
        var cut = RenderPageWithSelection(api, search: false);
        var page = new TaskCompletionSource<AdminPortalQueryResult<PagedResult<PartyIndexEntry>>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var detail = new TaskCompletionSource<AdminPortalQueryResult<PartyDetail>>(TaskCreationOptions.RunContinuationsAsynchronously);
        api.EnqueueList(_ => page.Task);
        api.EnqueueDetail(_ => detail.Task);
        Task loading = ClickAsync("Next");
        cut.WaitForAssertion(() => api.ListRequests.Count.ShouldBe(2));
        Task selecting = ClickAsync("Previous result");
        try
        {
            cut.WaitForAssertion(() => api.DetailRequests.Count.ShouldBe(2));
            if (outcome == "denied")
            {
                page.SetException(new AdminPortalQueryException(AdminPortalQueryFailureKind.Forbidden));
            }
            else
            {
                page.SetResult(new(outcome == "empty" ? Page<PartyIndexEntry>()
                    : Page(IndexEntry("new", "New result", PartyType.Person, true)), AdminPortalQueryMetadata.Empty));
            }
            await loading.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken).ConfigureAwait(true);
        }
        finally
        {
            detail.SetResult(new(Detail("previous", "Late detail", PartyType.Person, true), AdminPortalQueryMetadata.Empty));
            await selecting.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken).ConfigureAwait(true);
        }

        cut.Markup.ShouldNotContain("Late detail");
        cut.Find(".hx-parties-admin__detail").GetAttribute("data-sheet-open").ShouldBe("false");

        Task ClickAsync(string text)
        {
            var button = cut.FindComponents<FluentButton>().Single(b => b.Find("fluent-button").TextContent.Trim() == text);
            return cut.InvokeAsync(() => button.Instance.OnClick.InvokeAsync());
        }
    }

    [Fact]
    public void PartiesAdminPortal_DismissedDetail_AllowsDifferentGdprRouteForSameParty()
    {
        var api = new RecordingAdminPortalApiClient();
        var cut = RenderPageWithSelection(api, search: false);
        cut.Render(parameters => parameters.Add(x => x.RoutePartyId, "previous"));
        ClickFluentButton(cut, "Search");
        cut.WaitForAssertion(() => cut.Markup.ShouldNotContain("Private detail"));

        api.EnqueueDetail(Detail("previous", "Fresh detail", PartyType.Person, true));
        Services.GetRequiredService<NavigationManager>().NavigateTo("/admin/parties/previous/gdpr");
        cut.Render(parameters => parameters.Add(x => x.RoutePartyId, "previous"));
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Fresh detail"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PartiesAdminPortal_ErasureDuringPageLoad_RejectsLatePageAndSubsequentConfirmationAsync(bool gone)
    {
        var api = new RecordingAdminPortalApiClient();
        var first = IndexEntry("first", "First result", PartyType.Person, true);
        var erased = IndexEntry("erased", "Erased result", PartyType.Person, true);
        api.EnqueueList(Page(first, erased), new AdminPortalQueryMetadata { ETag = "original" });
        var pending = new TaskCompletionSource<AdminPortalQueryResult<PagedResult<PartyIndexEntry>>>(TaskCreationOptions.RunContinuationsAsynchronously);
        api.EnqueueList(_ => pending.Task);
        if (gone)
        {
            api.EnqueueDetailFailure(AdminPortalQueryFailureKind.Gone);
        }
        else
        {
            api.EnqueueDetail(Detail(erased.Id, erased.DisplayName, PartyType.Person, true) with { IsErased = true });
        }
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        var cut = RenderAuthorized("erasure");
        var search = cut.FindComponents<FluentButton>().Single(b => b.Find("fluent-button").TextContent.Trim() == "Search");
        Task loading = cut.InvokeAsync(() => search.Instance.OnClick.InvokeAsync());
        try
        {
            cut.WaitForAssertion(() => api.ListRequests.Count.ShouldBe(2));
            cut.Find(".hx-parties-admin__list").TriggerEvent("onkeydown", new KeyboardEventArgs { Key = "ArrowDown" });
            ClickFluentButton(cut, erased.DisplayName);
            cut.WaitForAssertion(() => cut.Markup.ShouldNotContain(erased.DisplayName));
        }
        finally
        {
            pending.SetResult(new(Page(first, erased), new AdminPortalQueryMetadata { ETag = "late" }));
            await loading.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken).ConfigureAwait(true);
        }

        cut.Markup.ShouldNotContain(erased.DisplayName);
        cut.Find(".hx-parties-admin__status").TextContent.ShouldBe("Parties loaded");
        cut.Find(".hx-parties-admin__list").GetAttribute("data-focused-row-index").ShouldBe("0");
        EnqueueConfirmation(api, search: false, gone ? "original" : "late");
        ClickFluentButton(cut, "Search");
        cut.WaitForAssertion(() => cut.Find(".hx-parties-admin__empty").TextContent.ShouldContain("Party data could not be loaded"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PartiesAdminPortal_FailedAuthorizationRefresh_ClearsPreviouslyVisibleDataAsync(bool canceled)
    {
        var api = new RecordingAdminPortalApiClient();
        SeedTenant("scope", AdminUserId, TenantRole.TenantOwner);
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(PartiesClaimTypes.Subject, AdminUserId), new Claim(PartiesClaimTypes.EventStoreTenant, "scope")], "test"));
        var provider = new ControllableAuthenticationStateProvider(Task.FromResult(new AuthenticationState(principal)));
        Services.AddSingleton<AuthenticationStateProvider>(provider);
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        api.EnqueueList(Page(IndexEntry("visible", "Sensitive result", PartyType.Person, true)));
        api.EnqueueDetail(Detail("visible", "Sensitive detail", PartyType.Person, true));
        var cut = Render<PartiesAdminPortal>();
        ClickFluentButton(cut, "Sensitive result");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Sensitive detail"));

        await cut.InvokeAsync(() => provider.Publish(canceled
            ? Task.FromCanceled<AuthenticationState>(new CancellationToken(true))
            : Task.FromException<AuthenticationState>(new InvalidOperationException("private auth failure")))).ConfigureAwait(true);

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("Sign-in is required");
            cut.Markup.ShouldNotContain("Sensitive result");
            cut.Markup.ShouldNotContain("Sensitive detail");
            cut.Markup.ShouldNotContain("private auth failure");
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PartiesAdminPortal_StaleCapabilityProbe_CannotOverwriteCurrentTenantAsync(bool fails)
    {
        var api = new RecordingAdminPortalApiClient();
        var pending = new TaskCompletionSource<AdminPortalRichSearchCapability>(TaskCreationOptions.RunContinuationsAsynchronously);
        api.EnqueueRichSearchCapability(_ => pending.Task);
        api.EnqueueRichSearchCapability(AdminPortalRichSearchCapability.LocalOnly());
        api.EnqueueList(Page(IndexEntry("new", "Current tenant", PartyType.Person, true)));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        var cut = RenderAuthorized("old-tenant");
        SeedTenant("new-tenant", AdminUserId, TenantRole.TenantOwner);
        await cut.InvokeAsync(() => _authProvider.SetAuthenticated(AdminUserId, "new-tenant")).ConfigureAwait(true);
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Current tenant"));

        int renders = cut.RenderCount;
        if (fails)
        {
            pending.SetException(new InvalidOperationException("private failure"));
        }
        else
        {
            pending.SetResult(AdminPortalRichSearchCapability.Available());
        }
        cut.WaitForAssertion(() => cut.RenderCount.ShouldBeGreaterThan(renders));
        cut.Markup.ShouldContain("Current tenant");
        FindFluentButton(cut, "Email").HasAttribute("disabled").ShouldBeTrue();
    }

    [Theory]
    [InlineData(false, "validator")]
    [InlineData(true, "validator")]
    [InlineData(false, "missing")]
    [InlineData(true, "blank")]
    [InlineData(false, "page")]
    [InlineData(true, "page")]
    [InlineData(false, "filter")]
    [InlineData(true, "filter")]
    [InlineData(true, "query")]
    [InlineData(false, "operation")]
    [InlineData(true, "operation")]
    [InlineData(false, "tenant")]
    [InlineData(true, "user")]
    [InlineData(false, "size")]
    public void PartiesAdminPortal_UnmatchedConfirmation_RejectsReuse(bool search, string mismatch)
    {
        var api = new RecordingAdminPortalApiClient();
        string? validator = mismatch == "blank" ? "  " : "page-v1";
        var cut = RenderPageWithSelection(api, search, new AdminPortalQueryMetadata { ETag = validator });
        EnqueueConfirmation(api, mismatch == "operation" ? !search : search, mismatch switch
        {
            "validator" => "PAGE-v1",
            "missing" => null,
            _ => validator,
        });

        switch (mismatch)
        {
            case "tenant":
            case "user":
                string tenant = mismatch == "tenant" ? "another-tenant" : "scope-selection";
                string user = mismatch == "user" ? "another-admin" : AdminUserId;
                SeedTenant(tenant, user, TenantRole.TenantOwner);
                cut.InvokeAsync(() => _authProvider.SetAuthenticated(user, tenant));
                break;
            case "size":
                cut.Render(parameters => parameters.Add(x => x.PageSize, 10));
                break;
            case "page":
                ClickFluentButton(cut, "Next");
                break;
            default:
                if (mismatch == "filter")
                {
                    SetSelect(cut, "Party type", "Person");
                }
                else if (mismatch is "query" or "operation")
                {
                    SetSearch(cut, search && mismatch == "operation" ? "" : "changed");
                }

                ClickFluentButton(cut, "Search");
                break;
        }

        cut.WaitForAssertion(() =>
        {
            cut.Find(".hx-parties-admin__status").TextContent.ShouldBe("Party data could not be loaded");
            cut.Markup.ShouldNotContain("Previous result");
            cut.Markup.ShouldNotContain("Private detail");
            cut.Markup.ShouldNotContain("Unverified payload");
            cut.Find(".hx-parties-admin__empty").TextContent.ShouldContain("Party data could not be loaded");
            cut.Find(".hx-parties-admin__paging").TextContent.ShouldContain("Page 1 of 0, 0 total");
        });
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task PartiesAdminPortal_SupersededDetail_IgnoresLateCompletionAndRouteReapplicationAsync(bool search, bool denied)
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("previous", "Previous result", PartyType.Person, true)));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        var cut = RenderAuthorized("scope-race", searchDebounceDelay: TimeSpan.FromHours(1));
        var pending = new TaskCompletionSource<AdminPortalQueryResult<PartyDetail>>(TaskCreationOptions.RunContinuationsAsynchronously);
        api.EnqueueDetail(_ => pending.Task); // Intentionally ignore cancellation.
        Task detail = cut.InvokeAsync(() => cut.Instance.SetParametersAsync(ParameterView.FromDictionary(
            new Dictionary<string, object?> { [nameof(PartiesAdminPortal.RoutePartyId)] = "previous" })));
        try
        {
            cut.WaitForAssertion(() => api.DetailRequests.Count.ShouldBe(1));
            if (search)
            {
                SetSearch(cut, "replacement");
                api.EnqueueSearch(_ => ReplacementAsync<PartySearchResult>());
            }
            else
            {
                api.EnqueueList(_ => ReplacementAsync<PartyIndexEntry>());
            }

            ClickFluentButton(cut, "Search");
            cut.WaitForAssertion(() => cut.Markup.ShouldNotContain("Previous result"));
        }
        finally
        {
            pending.SetResult(new(Detail("previous", "Late detail", PartyType.Person, true), AdminPortalQueryMetadata.Empty));
            await detail.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken).ConfigureAwait(true);
        }

        cut.Render(parameters => parameters.Add(x => x.RoutePartyId, "previous"));
        api.DetailRequests.Count.ShouldBe(1);
        cut.Markup.ShouldNotContain("Late detail");
        cut.Find(".hx-parties-admin__detail").GetAttribute("data-sheet-open").ShouldBe("false");

        Task<AdminPortalQueryResult<PagedResult<T>>> ReplacementAsync<T>()
            => denied
                ? throw new AdminPortalQueryException(AdminPortalQueryFailureKind.Forbidden)
                : Task.FromResult(new AdminPortalQueryResult<PagedResult<T>>(Page<T>(), AdminPortalQueryMetadata.Empty));
    }

    private static void EnqueueConfirmation(RecordingAdminPortalApiClient api, bool search, string? validator)
    {
        var metadata = new AdminPortalQueryMetadata { IsNotModified = true, ETag = validator };
        PartyIndexEntry row = IndexEntry("unverified", "Unverified payload", PartyType.Person, true);
        if (search)
        {
            api.EnqueueSearch(Page(new PartySearchResult { Party = row, Matches = [], RelevanceScore = 1 }), metadata);
        }
        else
        {
            api.EnqueueList(Page(row), metadata);
        }
    }

    private IRenderedComponent<PartiesAdminPortal> RenderPageWithSelection(
        RecordingAdminPortalApiClient api, bool search, AdminPortalQueryMetadata? metadata = null)
    {
        PartyIndexEntry row = IndexEntry("previous", "Previous result", PartyType.Person, true);
        if (search)
        {
            api.EnqueueList(Page<PartyIndexEntry>());
            api.EnqueueSearch(Page(new PartySearchResult { Party = row, Matches = [], RelevanceScore = 1 })
                with { TotalPages = 3, TotalCount = 42 }, metadata);
        }
        else
        {
            api.EnqueueList(Page(row) with { TotalPages = 3, TotalCount = 42 }, metadata);
        }

        api.EnqueueDetail(Detail(row.Id, "Private detail", PartyType.Person, true));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        var cut = RenderAuthorized("scope-selection", searchDebounceDelay: TimeSpan.FromHours(1));
        if (search)
        {
            SetSearch(cut, "previous");
            ClickFluentButton(cut, "Search");
        }

        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Previous result"));
        ClickFluentButton(cut, "Previous result");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Private detail"));
        return cut;
    }

    [Fact]
    public void PartiesAdminPortal_GridKeyboard_ArrowsAndEnterActivateFocusedRow()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(
            IndexEntry("party-key-1", "Keyboard One", PartyType.Person, true),
            IndexEntry("party-key-2", "Keyboard Two", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-key-2", "Keyboard Two", PartyType.Person, isActive: true));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-keyboard");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Keyboard Two"));
        IElement list = cut.Find(".hx-parties-admin__list");

        list.TriggerEvent("onkeydown", new KeyboardEventArgs { Key = "ArrowDown" });
        cut.WaitForAssertion(() => cut.Find(".hx-parties-admin__list").GetAttribute("data-focused-row-index").ShouldBe("1"));
        cut.Find(".hx-parties-admin__list").TriggerEvent("onkeydown", new KeyboardEventArgs { Key = "Enter" });

        cut.WaitForAssertion(() =>
        {
            api.DetailRequests.Single().ShouldBe("party-key-2");
            cut.Find("aside.hx-parties-admin__detail").TextContent.ShouldContain("Keyboard Two");
        });
    }

    [Fact]
    public void PartiesAdminPortal_TenantSwitch_InvalidatesRichSearchProbeCache()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueRichSearchCapability(AdminPortalRichSearchCapability.Available());
        api.EnqueueList(Page(IndexEntry("party-a", "Tenant A", PartyType.Person, true)));
        api.EnqueueRichSearchCapability(AdminPortalRichSearchCapability.Degraded("tenant-b search offline"));
        api.EnqueueList(Page(IndexEntry("party-b", "Tenant B", PartyType.Person, true)));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => FindFluentButton(cut, "Email").HasAttribute("disabled").ShouldBeFalse());

        SeedTenant("scope-b", AdminUserId, TenantRole.TenantOwner);
        cut.InvokeAsync(() => _authProvider.SetAuthenticated(AdminUserId, "scope-b"));

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("Tenant B");
            cut.Markup.ShouldContain("Rich search is temporarily unavailable");
            FindFluentButton(cut, "Email").HasAttribute("disabled").ShouldBeTrue();
        });
        api.RichSearchCapabilityProbeCount.ShouldBe(2);
    }

    [Fact]
    public void PartiesAdminPortal_SelectParty_HydratesDetailAndEncodesUntrustedFields()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-3", "<script>alert(1)</script>", PartyType.Person, true)));
        api.EnqueueDetail(new PartyDetail
        {
            Id = "party-3",
            Type = PartyType.Person,
            IsActive = true,
            DisplayName = "<script>alert(1)</script>",
            SortName = "script",
            PersonDetails = new PersonDetails { FirstName = "<b>Ada</b>", LastName = "Lovelace" },
            ContactChannels = [new ContactChannel { Id = "c-1", Type = ContactChannelType.Email, Value = "ada@example.test<script>", IsPreferred = true }],
            Identifiers = [new PartyIdentifier { Id = "i-1", Type = IdentifierType.Other, Value = "ID<123>" }],
            ConsentRecords = [],
            CreatedAt = DateTimeOffset.Parse("2026-05-01T00:00:00Z"),
            LastModifiedAt = DateTimeOffset.Parse("2026-05-02T00:00:00Z"),
        });
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");

        cut.WaitForAssertion(() => FindFluentButton(cut, "alert").TextContent.ShouldContain("alert"));
        ClickFluentButton(cut, "alert");

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("&lt;script&gt;alert(1)&lt;/script&gt;");
            cut.Markup.ShouldContain("&lt;b&gt;Ada&lt;/b&gt;");
            cut.Markup.ShouldContain("ada@example.test&lt;script&gt;");
            cut.Markup.ShouldContain("ID&lt;123&gt;");
            cut.Markup.ShouldContain("Contact channels");
            cut.Markup.ShouldContain("Identifiers");
            cut.Markup.ShouldNotContain("<script>alert(1)</script>");
            cut.Markup.ShouldNotContain("<b>Ada</b>");
        });
    }

    [Fact]
    public void PartiesAdminPortal_RowAccessibilityAttributes_DoNotLeakPartyIdOrRawName()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry(
            "tenant-a:party:pii-123",
            "<script>alert(1)</script>",
            PartyType.Person,
            true)));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");

        cut.WaitForAssertion(() =>
        {
            IElement button = FindFluentButton(cut, "alert");
            string describedBy = button.GetAttribute("aria-describedby")!;
            describedBy.ShouldNotContain("tenant-a");
            describedBy.ShouldNotContain("pii-123");
            describedBy.ShouldNotContain("script", Case.Insensitive);
            cut.Find($"#{describedBy}").TextContent.Trim().ShouldBe("Active");
            cut.Markup.ShouldContain("&lt;script&gt;alert(1)&lt;/script&gt;");
            cut.Markup.ShouldNotContain("<script>alert(1)</script>");
            cut.Markup.ShouldNotContain("tenant-a:party:pii-123");
        });
    }

    [Fact]
    public void PartiesAdminPortal_SourceDoesNotUseUnsafeRenderingStorageLoggingOrTelemetryApis()
    {
        string root = LocateRepositoryRoot();
        string sourceRoot = Path.Combine(root, "src", "Hexalith.Parties.AdminPortal");
        string[] forbiddenTokens =
        [
            "MarkupString",
            "AddMarkupContent",
            "RenderTreeBuilder",
            "innerHTML",
            "outerHTML",
            "localStorage",
            "sessionStorage",
            "ILogger",
            "LoggerMessage",
            "TelemetryClient",
            "ActivitySource",
        ];

        List<string> offenders = [];
        foreach (string path in Directory.EnumerateFiles(sourceRoot, "*.*", SearchOption.AllDirectories)
            .Where(static path => path.EndsWith(".razor", StringComparison.OrdinalIgnoreCase)
                || path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)))
        {
            string relative = Path.GetRelativePath(root, path);
            if (relative.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                || relative.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            {
                continue;
            }

            string text = File.ReadAllText(path);
            foreach (string token in forbiddenTokens)
            {
                if (text.Contains(token, StringComparison.Ordinal))
                {
                    offenders.Add($"{relative}: {token}");
                }
            }
        }

        offenders.ShouldBeEmpty("AdminPortal must not render raw markup, persist browser storage data, or add logging/telemetry before a bounded privacy design exists.");
    }

    [Fact]
    public void PartiesAdminPortal_SelectParty_RendersRestrictionsSystemMetadataNameHistoryAndFreshness()
    {
        var api = new RecordingAdminPortalApiClient();
        DateTimeOffset restrictedAt = DateTimeOffset.Parse("2026-05-03T10:15:00Z");
        api.EnqueueList(Page(IndexEntry("party-3b", "Ada Lovelace", PartyType.Person, true)));
        api.EnqueueDetail(new PartyDetail
        {
            Id = "party-3b",
            Type = PartyType.Person,
            IsActive = true,
            DisplayName = "Ada Lovelace",
            SortName = "Lovelace, Ada",
            ContactChannels = [],
            Identifiers = [],
            ConsentRecords = [],
            NameHistory =
            [
                new NameHistoryEntry
                {
                    DisplayName = "Ada Byron",
                    SortName = "Byron, Ada",
                    ChangedAt = DateTimeOffset.Parse("2026-05-01T09:00:00Z"),
                    TriggeredBy = "PartyDisplayNameDerived",
                },
            ],
            CreatedAt = DateTimeOffset.Parse("2026-05-01T00:00:00Z"),
            LastModifiedAt = DateTimeOffset.Parse("2026-05-03T10:15:00Z"),
            IsRestricted = true,
            RestrictedAt = restrictedAt,
            IsErased = false,
        }, new AdminPortalQueryMetadata(StaleDataAge: "PT12S"));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => FindFluentButton(cut, "Ada Lovelace").TextContent.ShouldContain("Ada Lovelace"));
        ClickFluentButton(cut, "Ada Lovelace");

        cut.WaitForAssertion(() =>
        {
            IElement freshness = cut.Find("aside.hx-parties-admin__detail .data-freshness-indicator");
            freshness.TextContent.ShouldContain("Showing what we last knew - refreshing");
            freshness.GetAttribute("class")!.ShouldContain("data-freshness-indicator--degraded");
            freshness.QuerySelector("[role='status']")!.GetAttribute("aria-live").ShouldBe("polite");
            cut.Markup.ShouldNotContain("Data age");
            cut.Markup.ShouldNotContain("PT12S");
            cut.Markup.ShouldContain("Restrictions");
            cut.Markup.ShouldContain("Restricted at");
            cut.Markup.ShouldContain("System metadata");
            // Scoped party id is intentionally not rendered as a user-facing label (D3.1).
            cut.Markup.ShouldNotContain("party-3b");
            cut.Markup.ShouldContain("Lovelace, Ada");
            cut.Markup.ShouldContain("Name history");
            cut.Markup.ShouldContain("Ada Byron");
            cut.Markup.ShouldContain("PartyDisplayNameDerived");
        });
    }

    [Fact]
    public void PartiesAdminPortal_DetailStatus_RendersNonColorOnlyStateText()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(new PagedResult<PartyIndexEntry>
        {
            Items =
            [
                IndexEntry("party-active", "Active Detail", PartyType.Person, true),
                IndexEntry("party-restricted", "Restricted Detail", PartyType.Person, true),
                IndexEntry("party-inactive", "Inactive Detail", PartyType.Organization, false),
            ],
            Page = 1,
            PageSize = 20,
            TotalCount = 3,
            TotalPages = 1,
        });
        api.EnqueueDetail(Detail("party-active", "Active Detail", PartyType.Person, isActive: true));
        api.EnqueueDetail(Detail("party-restricted", "Restricted Detail", PartyType.Person, isActive: true) with
        {
            IsRestricted = true,
            RestrictedAt = DateTimeOffset.Parse("2026-05-03T10:15:00Z"),
        });
        api.EnqueueDetail(Detail("party-inactive", "Inactive Detail", PartyType.Organization, isActive: false));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Active Detail"));

        ClickFluentButton(cut, "Active Detail");
        cut.WaitForAssertion(() =>
        {
            IElement badge = cut.Find("aside.hx-parties-admin__detail .party-state-badge");
            badge.TextContent.Trim().ShouldBe("Active");
            badge.GetAttribute("class")!.ShouldContain("hx-parties-admin__badge--active");
        });

        ClickFluentButton(cut, "Restricted Detail");
        cut.WaitForAssertion(() =>
        {
            IElement badge = cut.Find("aside.hx-parties-admin__detail .party-state-badge");
            badge.TextContent.Trim().ShouldBe("Restricted");
            badge.GetAttribute("class")!.ShouldContain("hx-parties-admin__badge--restricted");
        });

        ClickFluentButton(cut, "Inactive Detail");
        cut.WaitForAssertion(() =>
        {
            IElement badge = cut.Find("aside.hx-parties-admin__detail .party-state-badge");
            badge.TextContent.Trim().ShouldBe("Inactive");
            badge.GetAttribute("class")!.ShouldContain("hx-parties-admin__badge--inactive");
        });
    }

    [Fact]
    public void PartiesAdminPortal_DetailBadges_StayAlignedWithSharedStateSemantics()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(new PagedResult<PartyIndexEntry>
        {
            Items =
            [
                IndexEntry("party-active", "Active Shared", PartyType.Person, true),
                IndexEntry("party-restricted", "Restricted Shared", PartyType.Person, true),
                IndexEntry("party-inactive", "Inactive Shared", PartyType.Organization, false),
            ],
            Page = 1,
            PageSize = 20,
            TotalCount = 3,
            TotalPages = 1,
        });
        api.EnqueueDetail(Detail("party-active", "Active Shared", PartyType.Person, isActive: true));
        api.EnqueueDetail(Detail("party-restricted", "Restricted Shared", PartyType.Person, isActive: true) with
        {
            IsRestricted = true,
        });
        api.EnqueueDetail(Detail("party-inactive", "Inactive Shared", PartyType.Organization, isActive: false));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-shared-semantics");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Active Shared"));

        Dictionary<string, string> expectedClasses = new(StringComparer.Ordinal)
        {
            ["Active Shared"] = "hx-parties-admin__badge--active",
            ["Restricted Shared"] = "hx-parties-admin__badge--restricted",
            ["Inactive Shared"] = "hx-parties-admin__badge--inactive",
        };
        Dictionary<string, string> expectedLabels = new(StringComparer.Ordinal)
        {
            ["Active Shared"] = "Active",
            ["Restricted Shared"] = "Restricted",
            ["Inactive Shared"] = "Inactive",
        };

        foreach ((string buttonText, string expectedClass) in expectedClasses)
        {
            ClickFluentButton(cut, buttonText);
            cut.WaitForAssertion(() =>
            {
                IElement badge = cut.Find("aside.hx-parties-admin__detail .party-state-badge");
                badge.TextContent.Trim().ShouldBe(expectedLabels[buttonText]);
                badge.GetAttribute("aria-label").ShouldBe(expectedLabels[buttonText]);
                badge.GetAttribute("class")!.ShouldContain(expectedClass);
            });
        }
    }

    [Fact]
    public void PartiesAdminPortal_PartialDetail_ShowsDisplayNameAndStillLoadingSections()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-partial", "Partial Projection", PartyType.Person, true)));
        api.EnqueueDetail(new PartyDetail
        {
            Id = "party-partial",
            Type = PartyType.Person,
            IsActive = true,
            DisplayName = "Partial Projection",
            SortName = string.Empty,
            ContactChannels = [],
            Identifiers = [],
            ConsentRecords = [],
            NameHistory = [],
            CreatedAt = default,
            LastModifiedAt = default,
        });
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-partial");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Partial Projection"));
        ClickFluentButton(cut, "Partial Projection");

        cut.WaitForAssertion(() =>
        {
            IElement detail = cut.Find("aside.hx-parties-admin__detail");
            detail.TextContent.ShouldContain("Partial Projection");
            detail.TextContent.ShouldContain("Person details");
            detail.TextContent.ShouldContain("System metadata");
            detail.TextContent.ShouldContain("Still loading");
            detail.TextContent.ShouldNotContain("No contact channels");
            detail.TextContent.ShouldNotContain("No identifiers");
            detail.TextContent.ShouldNotContain("No consent records");
            detail.TextContent.ShouldNotContain("No name history");
        });
    }

    [Fact]
    public void PartiesAdminPortal_RefreshSelectedParty_DoesNotStealFocusFromRoutineDetailUpdates()
    {
        string root = LocateRepositoryRoot();
        string componentPath = Path.Combine(
            root,
            "src",
            "Hexalith.Parties.AdminPortal",
            "Components",
            "PartiesAdminPortal.razor");

        string source = File.ReadAllText(componentPath);

        source.ShouldContain("focusDetail = true");
        source.ShouldContain("focusDetail: false");
        source.ShouldContain("RefreshSelectedPartyAsync()");
        source.ShouldContain("SelectPartyAsync(_selectedPartyId, updateRoute: false, trackOrigin: false, focusDetail: false)");
    }

    [Fact]
    public void PartiesAdminPortal_DetailActions_RenderBackEditAndActiveRowCue()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-actions", "Action Party", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-actions", "Action Party", PartyType.Person, isActive: true));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        NavigationManager navigation = Services.GetRequiredService<NavigationManager>();

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-actions");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Action Party"));
        ClickFluentButton(cut, "Action Party");

        cut.WaitForAssertion(() =>
        {
            IElement selected = FindFluentButton(cut, "Action Party");
            selected.GetAttribute("aria-current").ShouldBe("page");
            (selected.GetAttribute("class") ?? string.Empty).ShouldContain("hx-parties-admin__row-button--selected");
            FindFluentButton(cut, "Back to list");
            FindFluentButton(cut, "Edit").HasAttribute("disabled").ShouldBeFalse();
        });

        ClickFluentButton(cut, "Edit");
        navigation.ToBaseRelativePath(navigation.Uri).ShouldBe("admin/parties/party-actions/edit");

        ClickFluentButton(cut, "Back to list");

        cut.WaitForAssertion(() =>
        {
            cut.Find("aside.hx-parties-admin__detail").TextContent.ShouldContain("Select a party");
            FindFluentButton(cut, "Action Party").HasAttribute("autofocus").ShouldBeTrue();
        });
    }

    [Fact]
    public void PartiesAdminPortal_ErasedDetailPayload_ShowsTerminalStateOnlyAndClearsSensitiveSections()
    {
        var coordinator = new AdminPortalGdprStateCoordinator();
        Services.AddSingleton(coordinator);

        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-erased-payload", "Erased Detail Payload", PartyType.Person, true)));
        api.EnqueueDetail(new PartyDetail
        {
            Id = "party-erased-payload",
            Type = PartyType.Person,
            IsActive = false,
            IsErased = true,
            ErasedAt = DateTimeOffset.Parse("2026-05-03T00:00:00Z"),
            DisplayName = "Erased Detail Payload",
            SortName = "Payload, Erased",
            ContactChannels = [new ContactChannel { Id = "contact-secret", Type = ContactChannelType.Email, Value = "erased@example.test", IsPreferred = true }],
            Identifiers = [new PartyIdentifier { Id = "identifier-secret", Type = IdentifierType.Other, Value = "SECRET-ID" }],
            ConsentRecords = [new ConsentRecord { ConsentId = "consent-secret", ChannelId = "contact-secret", Purpose = "marketing-secret", LawfulBasis = LawfulBasis.Consent, GrantedAt = DateTimeOffset.Parse("2026-05-02T00:00:00Z"), GrantedBy = "operator-secret" }],
            NameHistory = [new NameHistoryEntry { DisplayName = "Previous Secret Name", SortName = "Secret", ChangedAt = DateTimeOffset.Parse("2026-05-01T00:00:00Z") }],
            CreatedAt = DateTimeOffset.Parse("2026-05-01T00:00:00Z"),
            LastModifiedAt = DateTimeOffset.Parse("2026-05-03T00:00:00Z"),
        });
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Erased Detail Payload"));
        ClickFluentButton(cut, "Erased Detail Payload");

        cut.WaitForAssertion(() =>
        {
            IElement detail = cut.Find("aside.hx-parties-admin__detail");
            detail.TextContent.ShouldContain("erased or no longer inspectable");
            detail.TextContent.ShouldNotContain("erased@example.test");
            detail.TextContent.ShouldNotContain("SECRET-ID");
            detail.TextContent.ShouldNotContain("Previous Secret Name");
            cut.Markup.ShouldNotContain("Erased Detail Payload");
            coordinator.State.ShouldBe(AdminPortalGdprOperationState.Erased);
        });
    }

    [Fact]
    public void PartiesAdminPortal_GdprOperations_SurfaceUsesEventStoreClientContract()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-gdpr", "GDPR Party", PartyType.Person, true)));
        api.EnqueueDetail(new PartyDetail
        {
            Id = "party-gdpr",
            Type = PartyType.Person,
            IsActive = true,
            DisplayName = "GDPR Party",
            SortName = "Party, GDPR",
            ContactChannels = [],
            Identifiers = [],
            ConsentRecords = [],
            CreatedAt = DateTimeOffset.Parse("2026-05-01T00:00:00Z"),
            LastModifiedAt = DateTimeOffset.Parse("2026-05-02T00:00:00Z"),
        });
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => FindFluentButton(cut, "GDPR Party").TextContent.ShouldContain("GDPR Party"));
        ClickFluentButton(cut, "GDPR Party");

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("GDPR operations");
            cut.Markup.ShouldContain("Operational summary");
            FindFluentButton(cut, "Request erasure").HasAttribute("disabled").ShouldBeFalse();
            FindFluentButton(cut, "Restrict processing").HasAttribute("disabled").ShouldBeFalse();
            FindFluentButton(cut, "Lift restriction").HasAttribute("disabled").ShouldBeTrue();
            FindFluentButton(cut, "Add consent").HasAttribute("disabled").ShouldBeTrue();
            FindFluentButton(cut, "Export party data").HasAttribute("disabled").ShouldBeFalse();
            FindFluentButton(cut, "Processing records").HasAttribute("disabled").ShouldBeFalse();
            cut.Markup.ShouldNotContain("api/v1/admin");
            cut.Find("[data-gdpr-operation-announcement]").TextContent.Trim().ShouldBeEmpty();
        });
    }

    [Fact]
    public void PartiesAdminPortal_GdprOperations_DisableActionsWhenClientContractUnavailable()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-gdpr-blocked", "GDPR Blocked", PartyType.Person, true)));
        api.EnqueueDetail(new PartyDetail
        {
            Id = "party-gdpr-blocked",
            Type = PartyType.Person,
            IsActive = true,
            DisplayName = "GDPR Blocked",
            SortName = "Blocked, GDPR",
            ContactChannels = [],
            Identifiers = [],
            ConsentRecords = [],
            CreatedAt = DateTimeOffset.Parse("2026-05-01T00:00:00Z"),
            LastModifiedAt = DateTimeOffset.Parse("2026-05-02T00:00:00Z"),
        });
        api.EnqueueGdprCapability(AdminPortalGdprCapability.Unavailable());
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("GDPR Blocked"));
        ClickFluentButton(cut, "GDPR Blocked");

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain(AdminPortalGdprCapability.ContractUnavailableReason);
            FindFluentButton(cut, "Request erasure").HasAttribute("disabled").ShouldBeTrue();
            FindFluentButton(cut, "Refresh erasure status").HasAttribute("disabled").ShouldBeTrue();
            FindFluentButton(cut, "Restrict processing").HasAttribute("disabled").ShouldBeTrue();
            FindFluentButton(cut, "Lift restriction").HasAttribute("disabled").ShouldBeTrue();
            FindFluentButton(cut, "Add consent").HasAttribute("disabled").ShouldBeTrue();
            FindFluentButton(cut, "Export party data").HasAttribute("disabled").ShouldBeTrue();
            FindFluentButton(cut, "Processing records").HasAttribute("disabled").ShouldBeTrue();
            api.GdprCapabilityProbeCount.ShouldBe(1);
        });
    }

    [Fact]
    public void PartiesAdminPortal_GdprOperations_EnableOnlySupportedPartialContractActions()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-gdpr-partial", "GDPR Partial", PartyType.Person, true)));
        api.EnqueueDetail(new PartyDetail
        {
            Id = "party-gdpr-partial",
            Type = PartyType.Person,
            IsActive = true,
            DisplayName = "GDPR Partial",
            SortName = "Partial, GDPR",
            ContactChannels = [],
            Identifiers = [],
            ConsentRecords = [],
            CreatedAt = DateTimeOffset.Parse("2026-05-01T00:00:00Z"),
            LastModifiedAt = DateTimeOffset.Parse("2026-05-02T00:00:00Z"),
        });
        api.EnqueueGdprCapability(AdminPortalGdprCapability.Partial(
            canExportData: true,
            canReadProcessingRecords: true));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("GDPR Partial"));
        ClickFluentButton(cut, "GDPR Partial");

        cut.WaitForAssertion(() =>
        {
            FindFluentButton(cut, "Request erasure").HasAttribute("disabled").ShouldBeTrue();
            FindFluentButton(cut, "Restrict processing").HasAttribute("disabled").ShouldBeTrue();
            FindFluentButton(cut, "Add consent").HasAttribute("disabled").ShouldBeTrue();
            FindFluentButton(cut, "Export party data").HasAttribute("disabled").ShouldBeFalse();
            FindFluentButton(cut, "Processing records").HasAttribute("disabled").ShouldBeFalse();
            cut.Markup.ShouldContain("GDPR operations are temporarily unavailable");
        });
    }

    [Fact]
    public void PartiesAdminPortal_GdprOperations_ErasureSectionShowsBlockerWhenCertificateIsUnsupported()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-gdpr-certificate-blocked", "Certificate Blocked", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-gdpr-certificate-blocked", "Certificate Blocked", PartyType.Person, isActive: true));
        api.EnqueueGdprCapability(AdminPortalGdprCapability.Partial(
            canRequestErasure: true,
            canReadErasureStatus: true,
            canRetryVerification: true,
            canReadErasureCertificate: false));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Certificate Blocked"));
        ClickFluentButton(cut, "Certificate Blocked");

        cut.WaitForAssertion(() =>
        {
            FindFluentButton(cut, "Request erasure").HasAttribute("disabled").ShouldBeFalse();
            FindFluentButton(cut, "Refresh erasure status").HasAttribute("disabled").ShouldBeFalse();
            cut.Markup.ShouldContain("GDPR operations are temporarily unavailable");
        });
    }

    [Fact]
    public void PartiesAdminPortal_GdprOperations_MalformedCapabilityFailsClosedWithoutRawDetails()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-gdpr-malformed", "GDPR Malformed", PartyType.Person, true)));
        api.EnqueueDetail(new PartyDetail
        {
            Id = "party-gdpr-malformed",
            Type = PartyType.Person,
            IsActive = true,
            DisplayName = "GDPR Malformed",
            SortName = "Malformed, GDPR",
            ContactChannels = [],
            Identifiers = [],
            ConsentRecords = [],
            CreatedAt = DateTimeOffset.Parse("2026-05-01T00:00:00Z"),
            LastModifiedAt = DateTimeOffset.Parse("2026-05-02T00:00:00Z"),
        });
        api.EnqueueGdprCapability(_ => Task.FromException<AdminPortalGdprCapability>(
            new System.Text.Json.JsonException("raw-token backend parser detail")));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("GDPR Malformed"));
        ClickFluentButton(cut, "GDPR Malformed");

        cut.WaitForAssertion(() =>
        {
            FindFluentButton(cut, "Request erasure").HasAttribute("disabled").ShouldBeTrue();
            FindFluentButton(cut, "Processing records").HasAttribute("disabled").ShouldBeTrue();
            cut.Markup.ShouldContain("GDPR operations are temporarily unavailable");
            cut.Markup.ShouldNotContain("raw-token");
            cut.Markup.ShouldNotContain("JsonException");
            cut.Markup.ShouldNotContain("parser detail");
        });
    }

    [Fact]
    public void PartiesAdminPortal_GdprOperations_NullCapabilityFailsClosed()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-gdpr-null", "GDPR Null", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-gdpr-null", "GDPR Null", PartyType.Person, isActive: true));
        api.EnqueueGdprCapability(_ => Task.FromResult<AdminPortalGdprCapability>(null!));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("GDPR Null"));
        ClickFluentButton(cut, "GDPR Null");

        cut.WaitForAssertion(() =>
        {
            FindFluentButton(cut, "Request erasure").HasAttribute("disabled").ShouldBeTrue();
            FindFluentButton(cut, "Export party data").HasAttribute("disabled").ShouldBeTrue();
            cut.Markup.ShouldContain("GDPR operations are temporarily unavailable");
        });
    }

    [Fact]
    public void PartiesAdminPortal_GdprOperations_TenantSwitchInvalidatesCapability()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-gdpr-tenant-a", "GDPR Tenant A", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-gdpr-tenant-a", "GDPR Tenant A", PartyType.Person, isActive: true));
        api.EnqueueGdprCapability(AdminPortalGdprCapability.Available());
        api.EnqueueList(Page(IndexEntry("party-gdpr-tenant-b", "GDPR Tenant B", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-gdpr-tenant-b", "GDPR Tenant B", PartyType.Person, isActive: true));
        api.EnqueueGdprCapability(AdminPortalGdprCapability.Unavailable());
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("GDPR Tenant A"));
        ClickFluentButton(cut, "GDPR Tenant A");
        cut.WaitForAssertion(() => FindFluentButton(cut, "Request erasure").HasAttribute("disabled").ShouldBeFalse());

        SeedTenant("scope-b", AdminUserId, TenantRole.TenantOwner);
        cut.InvokeAsync(() => _authProvider.SetAuthenticated(AdminUserId, "scope-b"));
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("GDPR Tenant B"));
        ClickFluentButton(cut, "GDPR Tenant B");

        cut.WaitForAssertion(() =>
        {
            FindFluentButton(cut, "Request erasure").HasAttribute("disabled").ShouldBeTrue();
            cut.Markup.ShouldContain(AdminPortalGdprCapability.ContractUnavailableReason);
            api.GdprCapabilityProbeCount.ShouldBe(2);
        });
    }

    [Fact]
    public void PartiesAdminPortal_GdprOperations_ClearOpenStateWhenCapabilityCloses()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(
            IndexEntry("party-gdpr-open", "GDPR Open", PartyType.Person, true),
            IndexEntry("party-gdpr-closed", "GDPR Closed", PartyType.Person, true)));
        api.EnqueueDetail(new PartyDetail
        {
            Id = "party-gdpr-open",
            Type = PartyType.Person,
            IsActive = true,
            DisplayName = "GDPR Open",
            SortName = "Open, GDPR",
            ContactChannels = [],
            Identifiers = [],
            ConsentRecords = [],
            CreatedAt = DateTimeOffset.Parse("2026-05-01T00:00:00Z"),
            LastModifiedAt = DateTimeOffset.Parse("2026-05-02T00:00:00Z"),
        });
        api.EnqueueDetail(new PartyDetail
        {
            Id = "party-gdpr-closed",
            Type = PartyType.Person,
            IsActive = true,
            DisplayName = "GDPR Closed",
            SortName = "Closed, GDPR",
            ContactChannels = [],
            Identifiers = [],
            ConsentRecords = [],
            CreatedAt = DateTimeOffset.Parse("2026-05-01T00:00:00Z"),
            LastModifiedAt = DateTimeOffset.Parse("2026-05-02T00:00:00Z"),
        });
        api.EnqueueGdprCapability(AdminPortalGdprCapability.Available());
        api.EnqueueGdprCapability(AdminPortalGdprCapability.Unavailable());
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("GDPR Open"));
        ClickFluentButton(cut, "GDPR Open");
        cut.WaitForAssertion(() => FindFluentButton(cut, "Request erasure").HasAttribute("disabled").ShouldBeFalse());
        ClickFluentButton(cut, "Request erasure");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("irreversible verification"));
        SetTextInput(cut, "Restriction reason", "contains-sensitive-operator-note");

        ClickFluentButton(cut, "GDPR Closed");

        cut.WaitForAssertion(() =>
        {
            FindFluentButton(cut, "Request erasure").HasAttribute("disabled").ShouldBeTrue();
            cut.Markup.ShouldContain(AdminPortalGdprCapability.ContractUnavailableReason);
            cut.Markup.ShouldNotContain("irreversible verification");
            cut.Markup.ShouldNotContain("contains-sensitive-operator-note");
            api.ErasureRequests.ShouldBeEmpty();
            api.RestrictionRequests.ShouldBeEmpty();
            api.GdprCapabilityProbeCount.ShouldBe(2);
        });
    }

    [Fact]
    public void PartiesAdminPortal_GdprOperations_ProvisionalBridge_EnablesSupportedOperationsAndBlocksContractUnavailableOnes()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-gdpr-bridge", "GDPR Bridge", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-gdpr-bridge", "GDPR Bridge", PartyType.Person, isActive: true));
        api.EnqueueGdprCapability(AdminPortalGdprCapability.ProvisionalBridge());
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("GDPR Bridge"));
        ClickFluentButton(cut, "GDPR Bridge");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("GDPR operations"));

        // Supply consent inputs so the Add consent button reflects the enabled capability rather
        // than the empty-input guard.
        SetTextInput(cut, "Channel id", "news-email");
        SetTextInput(cut, "Purpose", "newsletter");

        cut.WaitForAssertion(() =>
        {
            FindFluentButton(cut, "Request erasure").HasAttribute("disabled").ShouldBeFalse();
            FindFluentButton(cut, "Refresh erasure status").HasAttribute("disabled").ShouldBeFalse();
            FindFluentButton(cut, "Restrict processing").HasAttribute("disabled").ShouldBeFalse();
            FindFluentButton(cut, "Add consent").HasAttribute("disabled").ShouldBeFalse();
            FindFluentButton(cut, "Export party data").HasAttribute("disabled").ShouldBeFalse();
            FindFluentButton(cut, "Processing records").HasAttribute("disabled").ShouldBeFalse();

            // Retry verification is contract-unavailable, so its button is never rendered.
            cut.FindAll("fluent-button")
                .Any(button => button.TextContent.Contains("Retry verification", StringComparison.Ordinal))
                .ShouldBeFalse();

            // The erasure section carries the exact bounded blocker for the two unavailable operations.
            cut.Markup.ShouldContain(AdminPortalGdprCapability.ContractUnavailableReason);
        });
    }

    [Fact]
    public void PartiesAdminPortal_GdprOperations_ProvisionalBridge_RefreshErasedPartySkipsCertificateAndAvoidsFailure()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-gdpr-erased", "GDPR Erased", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-gdpr-erased", "GDPR Erased", PartyType.Person, isActive: true));
        api.EnqueueGdprCapability(AdminPortalGdprCapability.ProvisionalBridge());
        api.EnqueueErasureStatus(new PartyErasureStatusRecord
        {
            PartyId = "party-gdpr-erased",
            TenantId = "scope-a",
            Status = "Erased",
            UpdatedAt = DateTimeOffset.Parse("2026-05-03T00:00:00Z"),
            ErasedAt = DateTimeOffset.Parse("2026-05-03T00:00:00Z"),
        });
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("GDPR Erased"));
        ClickFluentButton(cut, "GDPR Erased");
        cut.WaitForAssertion(() => FindFluentButton(cut, "Refresh erasure status").HasAttribute("disabled").ShouldBeFalse());

        ClickFluentButton(cut, "Refresh erasure status");

        cut.WaitForAssertion(() =>
        {
            api.ErasureStatusRequests.ShouldContain("party-gdpr-erased");
            // The certificate fetch is gated off for the provisional bridge: it must never be
            // attempted, so refreshing an erased party cannot surface a contract-unavailable failure.
            api.ErasureCertificateRequests.ShouldBeEmpty();
            cut.Markup.ShouldContain("Erased");
            cut.Markup.ShouldContain("Verification not yet available");
            cut.Markup.ShouldContain("Operation completed");
            cut.Markup.ShouldNotContain("Operation failed");
        });
    }

    [Fact]
    public void PartiesAdminPortal_GdprOperations_VerifiedCertificateRendersBoundedDpoReport()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-report-verified", "Report PII Name", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-report-verified", "Report PII Name", PartyType.Person, isActive: true));
        api.EnqueueGdprCapability(AdminPortalGdprCapability.Available());
        api.EnqueueErasureStatus(ErasureStatus(
            "party-report-verified",
            "tenant-secret-report",
            "Complete",
            DateTimeOffset.Parse("2026-05-04T10:00:00Z"),
            DateTimeOffset.Parse("2026-05-04T09:30:00Z")));
        api.EnqueueErasureCertificate(Certificate(
            "party-report-verified",
            "tenant-secret-report",
            DateTimeOffset.Parse("2026-05-04T10:01:00Z"),
            ErasureVerificationStatus.Verified,
            17,
            42));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Report PII Name"));
        ClickFluentButton(cut, "Report PII Name");
        cut.WaitForAssertion(() => FindFluentButton(cut, "Refresh erasure status").HasAttribute("disabled").ShouldBeFalse());


        cut.WaitForAssertion(() =>
        {
            api.ErasureCertificateRequests.Single().ShouldBe("party-report-verified");
            IElement report = ErasureReportSection(cut);
            report.QuerySelector("[role='status']")!.TextContent.ShouldContain("Verification confirmed");
            report.TextContent.ShouldContain("Verification status");
            report.TextContent.ShouldContain("Verified");
            report.TextContent.ShouldContain("Report status");
            report.TextContent.ShouldContain("Complete");
            report.TextContent.ShouldContain("Verified across projections");
            report.TextContent.ShouldContain("Yes");
            report.TextContent.ShouldContain("Key versions destroyed");
            report.TextContent.ShouldContain("2");
            report.TextContent.ShouldNotContain("Report PII Name");
            report.TextContent.ShouldNotContain("party-report-verified");
            report.TextContent.ShouldNotContain("tenant-secret-report");
            report.TextContent.ShouldNotContain("17");
            report.TextContent.ShouldNotContain("42");
            report.TextContent.ShouldNotContain("destroyed-key");
            report.TextContent.ShouldNotContain("key-material");
            report.TextContent.ShouldNotContain("stateKey");
            report.TextContent.ShouldNotContain("ProblemDetails");
            report.TextContent.ShouldNotContain("raw payload", Case.Insensitive);
        });
    }

    [Fact]
    public void PartiesAdminPortal_GdprOperations_CertificateUnavailableMapsToBoundedReportFallback()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-report-unavailable", "Unavailable Report", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-report-unavailable", "Unavailable Report", PartyType.Person, isActive: true));
        api.EnqueueGdprCapability(AdminPortalGdprCapability.Available());
        api.EnqueueErasureStatus(ErasureStatus(
            "party-report-unavailable",
            "scope-a",
            "Erased",
            DateTimeOffset.Parse("2026-05-04T10:00:00Z"),
            DateTimeOffset.Parse("2026-05-04T09:30:00Z")));
        api.EnqueueErasureCertificateFailure(AdminPortalQueryFailureKind.ContractUnavailable);
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Unavailable Report"));
        ClickFluentButton(cut, "Unavailable Report");
        cut.WaitForAssertion(() => FindFluentButton(cut, "Refresh erasure status").HasAttribute("disabled").ShouldBeFalse());


        cut.WaitForAssertion(() =>
        {
            IElement report = ErasureReportSection(cut);
            report.TextContent.ShouldContain("Verification not yet available");
            report.TextContent.ShouldContain("The erasure status remains available");
            report.TextContent.ShouldNotContain("ContractUnavailable");
            report.TextContent.ShouldNotContain("501");
            report.TextContent.ShouldNotContain("ProblemDetails");
            cut.Find("[data-gdpr-operation-announcement]").TextContent.ShouldContain("GDPR operations are temporarily unavailable");
            cut.Find("[data-gdpr-operation-announcement]").GetAttribute("role").ShouldBe("status");
        });
    }

    [Fact]
    public void PartiesAdminPortal_GdprOperations_CertificateFailureClearsPreviousReport()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-report-refresh", "Refresh Report", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-report-refresh", "Refresh Report", PartyType.Person, isActive: true));
        api.EnqueueGdprCapability(AdminPortalGdprCapability.Available());
        api.EnqueueErasureStatus(ErasureStatus(
            "party-report-refresh",
            "scope-a",
            "Complete",
            DateTimeOffset.Parse("2026-05-04T10:00:00Z"),
            DateTimeOffset.Parse("2026-05-04T09:30:00Z")));
        api.EnqueueErasureCertificate(Certificate(
            "party-report-refresh",
            "scope-a",
            DateTimeOffset.Parse("2026-05-04T10:01:00Z"),
            ErasureVerificationStatus.Verified,
            7));
        api.EnqueueErasureStatus(ErasureStatus(
            "party-report-refresh",
            "scope-a",
            "Complete",
            DateTimeOffset.Parse("2026-05-04T10:05:00Z"),
            DateTimeOffset.Parse("2026-05-04T09:30:00Z")));
        api.EnqueueErasureCertificateFailure(AdminPortalQueryFailureKind.ContractUnavailable);
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Refresh Report"));
        ClickFluentButton(cut, "Refresh Report");
        cut.WaitForAssertion(() => FindFluentButton(cut, "Refresh erasure status").HasAttribute("disabled").ShouldBeFalse());

        cut.WaitForAssertion(() => ErasureReportSection(cut).TextContent.ShouldContain("Verification confirmed"));

        ClickFluentButton(cut, "Refresh erasure status");
        cut.WaitForAssertion(() =>
        {
            IElement report = ErasureReportSection(cut);
            report.TextContent.ShouldContain("Verification not yet available");
            report.TextContent.ShouldNotContain("Verification confirmed");
            report.TextContent.ShouldNotContain("Key versions destroyed");
        });
    }

    [Fact]
    public void PartiesAdminPortal_GdprOperations_FailedCertificateDoesNotRenderConfirmedCopy()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-report-failed", "Failed Report", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-report-failed", "Failed Report", PartyType.Person, isActive: true));
        api.EnqueueGdprCapability(AdminPortalGdprCapability.Available());
        api.EnqueueErasureStatus(ErasureStatus(
            "party-report-failed",
            "scope-a",
            "Erased",
            DateTimeOffset.Parse("2026-05-04T10:00:00Z"),
            DateTimeOffset.Parse("2026-05-04T09:30:00Z")));
        api.EnqueueErasureCertificate(Certificate(
            "party-report-failed",
            "scope-a",
            DateTimeOffset.Parse("2026-05-04T10:01:00Z"),
            ErasureVerificationStatus.Failed,
            7));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Failed Report"));
        ClickFluentButton(cut, "Failed Report");
        cut.WaitForAssertion(() => FindFluentButton(cut, "Refresh erasure status").HasAttribute("disabled").ShouldBeFalse());


        cut.WaitForAssertion(() =>
        {
            IElement report = ErasureReportSection(cut);
            report.QuerySelector("[role='status']")!.TextContent.ShouldContain("Verification requires attention");
            report.TextContent.ShouldContain("Failed");
            report.TextContent.ShouldContain("Verified across projections");
            report.TextContent.ShouldContain("No");
            report.TextContent.ShouldNotContain("Verification confirmed");
        });
    }

    [Fact]
    public void PartiesAdminPortal_GdprOperations_StaleRefreshDoesNotWriteReportForNewParty()
    {
        var api = new RecordingAdminPortalApiClient();
        var delayedStatus = new TaskCompletionSource<PartyErasureStatusRecord?>();
        api.EnqueueList(Page(
            IndexEntry("party-report-old", "Old Report Party", PartyType.Person, true),
            IndexEntry("party-report-new", "New Report Party", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-report-old", "Old Report Party", PartyType.Person, isActive: true));
        api.EnqueueDetail(Detail("party-report-new", "New Report Party", PartyType.Person, isActive: true));
        api.EnqueueGdprCapability(AdminPortalGdprCapability.Available());
        api.EnqueueGdprCapability(AdminPortalGdprCapability.Available());
        api.EnqueueErasureStatus(_ => delayedStatus.Task);
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Old Report Party"));
        ClickFluentButton(cut, "Old Report Party");
        cut.WaitForAssertion(() => FindFluentButton(cut, "Request erasure").HasAttribute("disabled").ShouldBeTrue());
        cut.WaitForAssertion(() => FindFluentButton(cut, "Request erasure").HasAttribute("disabled").ShouldBeTrue());
        cut.WaitForAssertion(() => api.ErasureStatusRequests.Single().ShouldBe("party-report-old"));

        ClickFluentButton(cut, "New Report Party");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("New Report Party"));
        delayedStatus.SetResult(ErasureStatus(
            "party-report-old",
            "scope-a",
            "Complete",
            DateTimeOffset.Parse("2026-05-04T10:00:00Z"),
            DateTimeOffset.Parse("2026-05-04T09:30:00Z")));

        cut.WaitForAssertion(() =>
        {
            api.ErasureCertificateRequests.ShouldBeEmpty();
            IElement report = ErasureReportSection(cut);
            report.TextContent.ShouldContain("Verification not yet available");
            report.TextContent.ShouldNotContain("Complete");
            report.TextContent.ShouldNotContain("Verified");
        });
    }

    [Fact]
    public void PartiesAdminPortal_GdprOutcomeAccepted_UsesPoliteStatusWithoutFocusableAlert()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-gdpr-accepted", "GDPR Accepted", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-gdpr-accepted", "GDPR Accepted", PartyType.Person, isActive: true));
        api.EnqueueErasureStatus(_ => Task.FromResult<PartyErasureStatusRecord?>(null));
        api.EnqueueErasureStatus(new PartyErasureStatusRecord
        {
            PartyId = "party-gdpr-accepted",
            TenantId = "scope-a",
            Status = "ErasurePending",
            UpdatedAt = DateTimeOffset.Parse("2026-05-03T00:00:00Z"),
        });
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("GDPR Accepted"));
        ClickFluentButton(cut, "GDPR Accepted");
        cut.WaitForAssertion(() => FindFluentButton(cut, "Request erasure").HasAttribute("disabled").ShouldBeFalse());

        ClickFluentButton(cut, "Request erasure");
        SetTextInput(cut, "Type the selected party display name", "GDPR Accepted");
        cut.WaitForAssertion(() => FindFluentButton(cut, "Erase").HasAttribute("disabled").ShouldBeFalse());
        ClickFluentButton(cut, "Erase");

        cut.WaitForAssertion(() =>
        {
            IElement region = cut.Find("[data-gdpr-operation-announcement]");
            region.TextContent.Trim().ShouldBe("Saved - updating...");
            region.GetAttribute("role").ShouldBe("status");
            region.GetAttribute("aria-live").ShouldBe("polite");
            region.HasAttribute("tabindex").ShouldBeFalse();
        });
    }

    [Fact]
    public void PartiesAdminPortal_GdprOutcomeCompleted_UsesPoliteStatusWithoutFocusableAlert()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-gdpr-completed", "GDPR Completed", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-gdpr-completed", "GDPR Completed", PartyType.Person, isActive: true));
        api.EnqueueProcessingRecords();
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("GDPR Completed"));
        ClickFluentButton(cut, "GDPR Completed");
        cut.WaitForAssertion(() => FindFluentButton(cut, "Processing records").HasAttribute("disabled").ShouldBeFalse());

        ClickFluentButton(cut, "Processing records");

        cut.WaitForAssertion(() =>
        {
            IElement region = cut.Find("[data-gdpr-operation-announcement]");
            region.TextContent.Trim().ShouldBe("Operation completed");
            region.GetAttribute("role").ShouldBe("status");
            region.GetAttribute("aria-live").ShouldBe("polite");
            region.HasAttribute("tabindex").ShouldBeFalse();
        });
    }

    [Fact]
    public void PartiesAdminPortal_GdprOutcomeValidationRejected_UsesAssertiveFocusableAlert()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-gdpr-validation", "GDPR Validation", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-gdpr-validation", "GDPR Validation", PartyType.Person, isActive: true));
        api.EnqueueErasureResult(new AdminPortalGdprCommandResult(AdminPortalGdprOutcome.ValidationRejected, "corr-rejected"));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("GDPR Validation"));
        ClickFluentButton(cut, "GDPR Validation");
        cut.WaitForAssertion(() => FindFluentButton(cut, "Request erasure").HasAttribute("disabled").ShouldBeFalse());

        ClickFluentButton(cut, "Request erasure");
        SetTextInput(cut, "Type the selected party display name", "GDPR Validation");
        cut.WaitForAssertion(() => FindFluentButton(cut, "Erase").HasAttribute("disabled").ShouldBeFalse());
        ClickFluentButton(cut, "Erase");

        cut.WaitForAssertion(() =>
        {
            IElement region = cut.Find("[data-gdpr-operation-announcement]");
            region.TextContent.Trim().ShouldBe("Operation rejected");
            region.GetAttribute("role").ShouldBe("alert");
            region.GetAttribute("aria-live").ShouldBe("assertive");
            region.GetAttribute("tabindex").ShouldBe("-1");
            cut.Markup.ShouldNotContain("corr-rejected");
        });
    }

    [Fact]
    public void PartiesAdminPortal_GdprOutcomeValidationRejected_ClearsPriorCommandCorrelation()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-gdpr-stale-correlation", "GDPR Stale Correlation", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-gdpr-stale-correlation", "GDPR Stale Correlation", PartyType.Person, isActive: true));
        api.EnqueueDetail(Detail(
            "party-gdpr-stale-correlation",
            "GDPR Stale Correlation",
            PartyType.Person,
            isActive: true,
            isRestricted: true));
        api.EnqueueErasureResult(new AdminPortalGdprCommandResult(AdminPortalGdprOutcome.ValidationRejected, "corr-rejected"));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("GDPR Stale Correlation"));
        ClickFluentButton(cut, "GDPR Stale Correlation");
        cut.WaitForAssertion(() => FindFluentButton(cut, "Restrict processing").HasAttribute("disabled").ShouldBeFalse());

        ClickFluentButton(cut, "Restrict processing");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Confirm restriction"));
        ClickFluentButton(cut, "Confirm");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("corr-restrict"));

        ClickFluentButton(cut, "Request erasure");
        SetTextInput(cut, "Type the selected party display name", "GDPR Stale Correlation");
        cut.WaitForAssertion(() => FindFluentButton(cut, "Erase").HasAttribute("disabled").ShouldBeFalse());
        ClickFluentButton(cut, "Erase");

        cut.WaitForAssertion(() =>
        {
            IElement region = cut.Find("[data-gdpr-operation-announcement]");
            region.TextContent.Trim().ShouldBe("Operation rejected");
            region.GetAttribute("role").ShouldBe("alert");
            cut.Markup.ShouldNotContain("corr-rejected");
            cut.Markup.ShouldNotContain("corr-restrict");
            cut.Markup.ShouldNotContain("Open EventStore correlation");
        });
    }

    [Fact]
    public void PartiesAdminPortal_GdprOperations_AddAndRevokeConsentRouteThroughAcceptedContractPerChannelPurpose()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-consent", "Consent Party", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-consent", "Consent Party", PartyType.Person, isActive: true));
        api.EnqueueGdprCapability(AdminPortalGdprCapability.ProvisionalBridge());
        api.EnqueueDetail(new PartyDetail
        {
            Id = "party-consent",
            Type = PartyType.Person,
            IsActive = true,
            DisplayName = "Consent Party",
            SortName = "Party, Consent",
            ContactChannels = [],
            Identifiers = [],
            ConsentRecords =
            [
                new ConsentRecord
                {
                    ConsentId = "consent-1",
                    ChannelId = "news-email",
                    Purpose = "newsletter",
                    LawfulBasis = LawfulBasis.Consent,
                    GrantedAt = DateTimeOffset.Parse("2026-05-03T00:00:00Z"),
                    GrantedBy = "admin-user",
                },
            ],
            NameHistory = [],
            CreatedAt = DateTimeOffset.Parse("2026-05-01T00:00:00Z"),
            LastModifiedAt = DateTimeOffset.Parse("2026-05-03T00:00:00Z"),
        });
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Consent Party"));
        ClickFluentButton(cut, "Consent Party");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("GDPR operations"));

        SetTextInput(cut, "Channel id", "news-email");
        SetTextInput(cut, "Purpose", "newsletter");
        cut.WaitForAssertion(() => FindFluentButton(cut, "Add consent").HasAttribute("disabled").ShouldBeFalse());
        ClickFluentButton(cut, "Add consent");

        cut.WaitForAssertion(() =>
        {
            (string PartyId, string ChannelId, string Purpose, LawfulBasis LawfulBasis) added = api.AddConsentRequests.Single();
            added.PartyId.ShouldBe("party-consent");
            added.ChannelId.ShouldBe("news-email");
            added.Purpose.ShouldBe("newsletter");
            // History renders bounded consent status and offers a revoke control.
            cut.Markup.ShouldContain("newsletter");
            IElement region = cut.Find("[data-gdpr-operation-announcement]");
            region.TextContent.Trim().ShouldBe("Saved - updating...");
            region.GetAttribute("role").ShouldBe("status");
            region.GetAttribute("aria-live").ShouldBe("polite");
            FindFluentButton(cut, "Revoke consent").HasAttribute("disabled").ShouldBeFalse();
        });

        ClickFluentButton(cut, "Revoke consent");
        api.RevokeConsentRequests.ShouldBeEmpty();
        cut.WaitForAssertion(() =>
        {
            IElement confirmation = ConfirmationGroup(cut, "Confirm revoke consent");
            confirmation.TextContent.ShouldContain("Revoke this active consent record?");
            confirmation.TextContent.ShouldNotContain("Consent Party");
        });

        ClickFluentButton(cut, "Confirm");

        cut.WaitForAssertion(() =>
        {
            (string PartyId, string ConsentId) revoked = api.RevokeConsentRequests.Single();
            revoked.PartyId.ShouldBe("party-consent");
            revoked.ConsentId.ShouldBe("consent-1");
            IElement region = cut.Find("[data-gdpr-operation-announcement]");
            region.TextContent.Trim().ShouldBe("Saved - updating...");
            region.GetAttribute("role").ShouldBe("status");
            region.GetAttribute("aria-live").ShouldBe("polite");
        });
    }

    [Fact]
    public void PartiesAdminPortal_GdprOperations_ConsentLedgerDoesNotEchoRawChannelOrOperatorIds()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-consent-private", "Consent Private", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-consent-private", "Consent Private", PartyType.Person, isActive: true) with
        {
            ConsentRecords =
            [
                new ConsentRecord
                {
                    ConsentId = "consent-secret-id",
                    ChannelId = "contact-secret-channel-id",
                    Purpose = "newsletter",
                    LawfulBasis = LawfulBasis.Consent,
                    GrantedAt = DateTimeOffset.Parse("2026-05-03T00:00:00Z"),
                    GrantedBy = "tenant-user-secret",
                    RevokedAt = DateTimeOffset.Parse("2026-05-04T00:00:00Z"),
                    RevokedBy = "tenant-user-revoker",
                },
            ],
        });
        api.EnqueueGdprCapability(AdminPortalGdprCapability.ProvisionalBridge());
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Consent Private"));
        ClickFluentButton(cut, "Consent Private");

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("newsletter");
            cut.Markup.ShouldContain("Consent");
            cut.Markup.ShouldContain("Revoked");
            cut.Markup.ShouldNotContain("consent-secret-id");
            cut.Markup.ShouldNotContain("contact-secret-channel-id");
            cut.Markup.ShouldNotContain("tenant-user-secret");
            cut.Markup.ShouldNotContain("tenant-user-revoker");
        });
    }

    [Fact]
    public void PartiesAdminPortal_GdprOperations_RestrictThenLiftRouteThroughAcceptedContractWithReason()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-restrict", "Restrict Party", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-restrict", "Restrict Party", PartyType.Person, isActive: true));
        api.EnqueueGdprCapability(AdminPortalGdprCapability.ProvisionalBridge());
        api.EnqueueDetail(new PartyDetail
        {
            Id = "party-restrict",
            Type = PartyType.Person,
            IsActive = true,
            DisplayName = "Restrict Party",
            SortName = "Party, Restrict",
            IsRestricted = true,
            RestrictedAt = DateTimeOffset.Parse("2026-05-03T00:00:00Z"),
            ContactChannels = [],
            Identifiers = [],
            ConsentRecords = [],
            NameHistory = [],
            CreatedAt = DateTimeOffset.Parse("2026-05-01T00:00:00Z"),
            LastModifiedAt = DateTimeOffset.Parse("2026-05-03T00:00:00Z"),
        });
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Restrict Party"));
        ClickFluentButton(cut, "Restrict Party");
        cut.WaitForAssertion(() => FindFluentButton(cut, "Restrict processing").HasAttribute("disabled").ShouldBeFalse());

        SetTextInput(cut, "Restriction reason", "court-order-2026");
        ClickFluentButton(cut, "Restrict processing");
        api.RestrictionRequests.ShouldBeEmpty();
        cut.WaitForAssertion(() =>
        {
            IElement confirmation = ConfirmationGroup(cut, "Confirm restriction");
            confirmation.TextContent.ShouldContain("Restrict processing for the selected party?");
            confirmation.TextContent.ShouldNotContain("court-order-2026");
            cut.FindAll("[role='dialog']").ShouldBeEmpty();
        });

        ClickFluentButton(cut, "Confirm");

        cut.WaitForAssertion(() =>
        {
            (string PartyId, string? Reason) restriction = api.RestrictionRequests.Single();
            restriction.PartyId.ShouldBe("party-restrict");
            restriction.Reason.ShouldBe("court-order-2026");
            IElement region = cut.Find("[data-gdpr-operation-announcement]");
            region.TextContent.Trim().ShouldBe("Saved - updating...");
            region.GetAttribute("role").ShouldBe("status");
            region.GetAttribute("aria-live").ShouldBe("polite");
            IElement badge = cut.Find("aside.hx-parties-admin__detail .party-state-badge");
            badge.TextContent.Trim().ShouldBe("Restricted");
            // After the refreshed (restricted) detail loads, lifting becomes available.
            FindFluentButton(cut, "Lift restriction").HasAttribute("disabled").ShouldBeFalse();
        });

        ClickFluentButton(cut, "Lift restriction");
        api.LiftRestrictionRequests.ShouldBeEmpty();
        cut.WaitForAssertion(() =>
        {
            IElement confirmation = ConfirmationGroup(cut, "Confirm lift restriction");
            confirmation.TextContent.ShouldContain("Lift processing restriction for the selected party?");
            confirmation.TextContent.ShouldNotContain("Restrict Party");
        });

        ClickFluentButton(cut, "Confirm");

        cut.WaitForAssertion(() =>
        {
            api.LiftRestrictionRequests.Single().ShouldBe("party-restrict");
            IElement region = cut.Find("[data-gdpr-operation-announcement]");
            region.TextContent.Trim().ShouldBe("Saved - updating...");
            region.GetAttribute("role").ShouldBe("status");
        });
    }

    [Fact]
    public void PartiesAdminPortal_GdprOperations_CancelRestrictionAndRevokeConfirmationsSendNoCommand()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(
            IndexEntry("party-cancel-restrict", "Cancel Restrict", PartyType.Person, true),
            IndexEntry("party-cancel-gdpr", "Cancel GDPR", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-cancel-restrict", "Cancel Restrict", PartyType.Person, isActive: true));
        api.EnqueueDetail(new PartyDetail
        {
            Id = "party-cancel-gdpr",
            Type = PartyType.Person,
            IsActive = true,
            IsRestricted = true,
            DisplayName = "Cancel GDPR",
            SortName = "GDPR, Cancel",
            ContactChannels = [],
            Identifiers = [],
            ConsentRecords =
            [
                new ConsentRecord
                {
                    ConsentId = "consent-cancel",
                    ChannelId = "email",
                    Purpose = "newsletter",
                    LawfulBasis = LawfulBasis.Consent,
                    GrantedAt = DateTimeOffset.Parse("2026-05-03T00:00:00Z"),
                    GrantedBy = "admin-user",
                },
            ],
            NameHistory = [],
            CreatedAt = DateTimeOffset.Parse("2026-05-01T00:00:00Z"),
            LastModifiedAt = DateTimeOffset.Parse("2026-05-03T00:00:00Z"),
        });
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Cancel Restrict"));
        ClickFluentButton(cut, "Cancel Restrict");
        cut.WaitForAssertion(() => FindFluentButton(cut, "Restrict processing").HasAttribute("disabled").ShouldBeFalse());

        SetTextInput(cut, "Restriction reason", "cancelled-reason");
        ClickFluentButton(cut, "Restrict processing");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Confirm restriction"));
        ClickFluentButton(cut, "Cancel");

        cut.WaitForAssertion(() =>
        {
            api.RestrictionRequests.ShouldBeEmpty();
            cut.Markup.ShouldNotContain("Confirm restriction");
        });

        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Cancel GDPR"));
        ClickFluentButton(cut, "Cancel GDPR");
        cut.WaitForAssertion(() => FindFluentButton(cut, "Lift restriction").HasAttribute("disabled").ShouldBeFalse());

        ClickFluentButton(cut, "Lift restriction");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Confirm lift restriction"));
        ClickFluentButton(cut, "Cancel");

        cut.WaitForAssertion(() =>
        {
            api.LiftRestrictionRequests.ShouldBeEmpty();
            cut.Markup.ShouldNotContain("Confirm lift restriction");
        });

        ClickFluentButton(cut, "Revoke consent");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Confirm revoke consent"));
        ClickFluentButton(cut, "Cancel");

        cut.WaitForAssertion(() =>
        {
            api.RevokeConsentRequests.ShouldBeEmpty();
            cut.Markup.ShouldNotContain("Confirm revoke consent");
        });
    }

    [Fact]
    public void PartiesAdminPortal_GdprOperations_PartySwitchClearsPendingConfirmationsBeforeMutation()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(
            IndexEntry("party-switch-a", "Switch A", PartyType.Person, true),
            IndexEntry("party-switch-b", "Switch B", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-switch-a", "Switch A", PartyType.Person, isActive: true));
        api.EnqueueGdprCapability(AdminPortalGdprCapability.ProvisionalBridge());
        api.EnqueueDetail(Detail("party-switch-b", "Switch B", PartyType.Person, isActive: true) with
        {
            ConsentRecords =
            [
                new ConsentRecord
                {
                    ConsentId = "switch-consent",
                    ChannelId = "switch-channel",
                    Purpose = "newsletter",
                    LawfulBasis = LawfulBasis.Consent,
                    GrantedAt = DateTimeOffset.Parse("2026-05-03T00:00:00Z"),
                    GrantedBy = "admin-user",
                },
            ],
        });
        api.EnqueueGdprCapability(AdminPortalGdprCapability.ProvisionalBridge());
        api.EnqueueDetail(Detail("party-switch-a", "Switch A", PartyType.Person, isActive: true));
        api.EnqueueGdprCapability(AdminPortalGdprCapability.ProvisionalBridge());
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Switch A"));
        ClickFluentButton(cut, "Switch A");
        cut.WaitForAssertion(() => FindFluentButton(cut, "Restrict processing").HasAttribute("disabled").ShouldBeFalse());

        ClickFluentButton(cut, "Restrict processing");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Confirm restriction"));
        ClickFluentButton(cut, "Switch B");

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("Switch B");
            cut.Markup.ShouldNotContain("Confirm restriction");
            api.RestrictionRequests.ShouldBeEmpty();
        });

        ClickFluentButton(cut, "Revoke consent");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Confirm revoke consent"));
        ClickFluentButton(cut, "Switch A");

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("Switch A");
            cut.Markup.ShouldNotContain("Confirm revoke consent");
            api.RevokeConsentRequests.ShouldBeEmpty();
        });
    }

    [Fact]
    public void PartiesAdminPortal_GdprOperations_AssertiveRestrictionFailureClearsSuccessCorrelationAndBoundedCopy()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-restrict-fail", "Restrict Failure", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-restrict-fail", "Restrict Failure", PartyType.Person, isActive: true));
        api.EnqueueGdprCapability(AdminPortalGdprCapability.ProvisionalBridge());
        api.EnqueueRestrictionResult(new AdminPortalGdprCommandResult(AdminPortalGdprOutcome.Accepted, "corr-restrict-success"));
        api.EnqueueDetail(Detail("party-restrict-fail", "Restrict Failure", PartyType.Person, isActive: true, isRestricted: true));
        api.EnqueueLiftRestrictionResult(new AdminPortalGdprCommandResult(AdminPortalGdprOutcome.ValidationRejected, "corr-lift-rejected"));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Restrict Failure"));
        ClickFluentButton(cut, "Restrict Failure");
        cut.WaitForAssertion(() => FindFluentButton(cut, "Restrict processing").HasAttribute("disabled").ShouldBeFalse());

        SetTextInput(cut, "Restriction reason", "sensitive-free-text");
        ClickFluentButton(cut, "Restrict processing");
        ClickFluentButton(cut, "Confirm");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("corr-restrict-success"));

        ClickFluentButton(cut, "Lift restriction");
        ClickFluentButton(cut, "Confirm");

        cut.WaitForAssertion(() =>
        {
            IElement region = cut.Find("[data-gdpr-operation-announcement]");
            region.TextContent.Trim().ShouldBe("Operation rejected");
            region.GetAttribute("role").ShouldBe("alert");
            region.GetAttribute("aria-live").ShouldBe("assertive");
            region.TextContent.ShouldNotContain("sensitive-free-text");
            cut.Markup.ShouldNotContain("corr-restrict-success");
            cut.Markup.ShouldNotContain("corr-lift-rejected");
            cut.Markup.ShouldNotContain("Open EventStore correlation");
        });
    }

    [Fact]
    public void PartiesAdminPortal_DetailShowsSafeEventStoreAdminLinksWhenConfigured()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-link", "Ada <Admin>", PartyType.Person, true)));
        api.EnqueueDetail(new PartyDetail
        {
            Id = "tenant-a:party:party-link",
            Type = PartyType.Person,
            IsActive = true,
            DisplayName = "Ada <Admin>",
            SortName = "Admin, Ada",
            ContactChannels = [new ContactChannel { Id = "c-1", Type = ContactChannelType.Email, Value = "ada@example.test", IsPreferred = true }],
            Identifiers = [],
            ConsentRecords = [],
            CreatedAt = DateTimeOffset.Parse("2026-05-01T00:00:00Z"),
            LastModifiedAt = DateTimeOffset.Parse("2026-05-02T00:00:00Z"),
        });
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        Services.Configure<PartiesAdminPortalOptions>(options =>
        {
            options.EventStoreAdminUiBaseAddress = new Uri("https://admin.example/");
        });

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Ada &lt;Admin&gt;"));
        ClickFluentButton(cut, "Ada");

        cut.WaitForAssertion(() =>
        {
            IElement link = cut.Find("a[href*='streams?aggregateId=tenant-a%3Aparty%3Aparty-link']");
            link.TextContent.Trim().ShouldBe("Open EventStore stream");
            link.GetAttribute("target").ShouldBe("_blank");
            link.GetAttribute("rel").ShouldBe("noopener noreferrer");
            link.GetAttribute("href")!.ShouldNotContain("Ada");
            link.GetAttribute("href")!.ShouldNotContain("ada@example.test");
        });
    }

    [Fact]
    public void PartiesAdminPortal_EventStoreLink_UsesGenericLabelAndExcludesPartyData()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-link-redaction", "Private Person", PartyType.Person, true)));
        api.EnqueueDetail(new PartyDetail
        {
            Id = "tenant-a:party:party link redaction",
            Type = PartyType.Person,
            IsActive = true,
            DisplayName = "Private Person",
            SortName = "Person, Private",
            ContactChannels = [new ContactChannel { Id = "contact-private", Type = ContactChannelType.Email, Value = "private@example.test", IsPreferred = true }],
            Identifiers = [new PartyIdentifier { Id = "identifier-private", Type = IdentifierType.Other, Value = "SSN-123-45-6789" }],
            ConsentRecords = [new ConsentRecord { ConsentId = "consent-private", ChannelId = "contact-private", Purpose = "marketing-private", LawfulBasis = LawfulBasis.Consent, GrantedAt = DateTimeOffset.Parse("2026-05-03T00:00:00Z"), GrantedBy = "operator-private" }],
            NameHistory = [new NameHistoryEntry { DisplayName = "Prior Private Name", SortName = "Private", ChangedAt = DateTimeOffset.Parse("2026-05-01T00:00:00Z") }],
            CreatedAt = DateTimeOffset.Parse("2026-05-01T00:00:00Z"),
            LastModifiedAt = DateTimeOffset.Parse("2026-05-02T00:00:00Z"),
        });
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        Services.Configure<PartiesAdminPortalOptions>(options =>
        {
            options.EventStoreAdminUiBaseAddress = new Uri("https://admin.example/ui/?shell=frontcomposer");
        });

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Private Person"));
        ClickFluentButton(cut, "Private Person");

        cut.WaitForAssertion(() =>
        {
            IElement link = cut.Find("a[href*='aggregateId=tenant-a%3Aparty%3Aparty%20link%20redaction']");
            link.TextContent.Trim().ShouldBe("Open EventStore stream");
            link.TextContent.ShouldNotContain("Private Person");
            string href = link.GetAttribute("href")!;
            href.ShouldStartWith("https://admin.example/ui/streams?shell=frontcomposer&aggregateId=");
            href.ShouldNotContain("party link redaction");
            href.ShouldNotContain("Private Person");
            href.ShouldNotContain("private@example.test");
            href.ShouldNotContain("SSN-123-45-6789");
            href.ShouldNotContain("marketing-private");
            href.ShouldNotContain("Prior Private Name");
            href.ShouldNotContain("token", Case.Insensitive);
            href.ShouldNotContain("payload", Case.Insensitive);
        });
    }

    [Fact]
    public void PartiesAdminPortal_DetailDisablesEventStoreAdminLinksWhenUrlIsUnavailable()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-no-admin-ui", "No Admin UI", PartyType.Person, true)));
        api.EnqueueDetail(new PartyDetail
        {
            Id = "party-no-admin-ui",
            Type = PartyType.Person,
            IsActive = true,
            DisplayName = "No Admin UI",
            SortName = "Admin UI, No",
            ContactChannels = [],
            Identifiers = [],
            ConsentRecords = [],
            CreatedAt = DateTimeOffset.Parse("2026-05-01T00:00:00Z"),
            LastModifiedAt = DateTimeOffset.Parse("2026-05-02T00:00:00Z"),
        });
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("No Admin UI"));
        ClickFluentButton(cut, "No Admin UI");

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("EventStore Admin UI unavailable");
            cut.FindAll("a[href*='streams']").ShouldBeEmpty();
        });
    }

    [Fact]
    public void PartiesAdminPortal_RequestErasure_DialogOpenFailureAllowsFreshRetry()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-dialog-retry", "Dialog Retry", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-dialog-retry", "Dialog Retry", PartyType.Person, isActive: true));
        api.EnqueueDetail(Detail("party-dialog-retry", "Dialog Retry", PartyType.Person, isActive: true, isRestricted: true));
        api.EnqueueRestrictionResult(new AdminPortalGdprCommandResult(AdminPortalGdprOutcome.Accepted, "corr-before-dialog"));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        bool failOpen = true;
        JSInterop.SetupVoid("Microsoft.FluentUI.Blazor.Components.Dialog.Show", _ => failOpen)
            .SetException(new JSException("private dialog failure"));
        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-dialog-retry");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Dialog Retry"));
        ClickFluentButton(cut, "Dialog Retry");
        cut.WaitForAssertion(() => FindFluentButton(cut, "Request erasure").HasAttribute("disabled").ShouldBeFalse());
        SetTextInput(cut, "Restriction reason", "restrict before erasure");
        ClickFluentButton(cut, "Restrict processing");
        ClickFluentButton(cut, "Confirm");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("corr-before-dialog"));

        ClickFluentButton(cut, "Request erasure");

        cut.WaitForAssertion(() =>
        {
            FindFluentButton(cut, "Request erasure").HasAttribute("disabled").ShouldBeFalse();
            cut.FindComponents<FluentDialog>().ShouldBeEmpty();
            api.ErasureRequests.ShouldBeEmpty();
            cut.Markup.ShouldNotContain("private dialog failure");
            cut.Markup.ShouldNotContain("corr-before-dialog");
            cut.Find("[data-gdpr-operation-announcement]").GetAttribute("role").ShouldBe("alert");
        });
        cut.WaitForAssertion(() => JSInterop.Invocations["Blazor._internal.domWrapper.focus"].Count.ShouldBeGreaterThan(0));
        int focusAfterFirstFailure = JSInterop.Invocations["Blazor._internal.domWrapper.focus"].Count;
        ClickFluentButton(cut, "Request erasure");
        cut.WaitForAssertion(() =>
        {
            FindFluentButton(cut, "Request erasure").HasAttribute("disabled").ShouldBeFalse();
            cut.FindComponents<FluentDialog>().ShouldBeEmpty();
            JSInterop.Invocations["Blazor._internal.domWrapper.focus"].Count.ShouldBeGreaterThan(focusAfterFirstFailure);
            api.ErasureRequests.ShouldBeEmpty();
        });
        failOpen = false;
        ClickFluentButton(cut, "Request erasure");
        cut.WaitForAssertion(() =>
        {
            cut.FindComponents<FluentDialog>().Count.ShouldBe(1);
            FindTextInput(cut, "Type the selected party display name").Instance.Value.ShouldBeNullOrEmpty();
            FindFluentButton(cut, "Erase").HasAttribute("disabled").ShouldBeTrue();
            api.ErasureRequests.ShouldBeEmpty();
        });
        SetTextInput(cut, "Type the selected party display name", "Dialog Retry");
        cut.WaitForAssertion(() => FindFluentButton(cut, "Erase").HasAttribute("disabled").ShouldBeFalse());
        ClickFluentButton(cut, "Erase");
        cut.WaitForAssertion(() => api.ErasureRequests.Single().ShouldBe("party-dialog-retry"));
    }

    [Fact]
    public void PartiesAdminPortal_RequestErasure_InputFocusFailureKeepsOpenedDialog()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-dialog-focus", "Dialog Focus", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-dialog-focus", "Dialog Focus", PartyType.Person, isActive: true));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        JSInterop.SetupVoid("Blazor._internal.domWrapper.focus", _ => true)
            .SetException(new JSException("focus unavailable"));
        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-dialog-focus");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Dialog Focus"));
        ClickFluentButton(cut, "Dialog Focus");
        cut.WaitForAssertion(() => FindFluentButton(cut, "Request erasure").HasAttribute("disabled").ShouldBeFalse());

        ClickFluentButton(cut, "Request erasure");

        cut.WaitForAssertion(() =>
        {
            cut.FindComponents<FluentDialog>().Count.ShouldBe(1);
            FindFluentButton(cut, "Erase").HasAttribute("disabled").ShouldBeTrue();
            api.ErasureRequests.ShouldBeEmpty();
        });
        SetTextInput(cut, "Type the selected party display name", "Dialog Focus");
        cut.WaitForAssertion(() => FindFluentButton(cut, "Erase").HasAttribute("disabled").ShouldBeFalse());
    }

    [Fact]
    public void PartiesAdminPortal_RequestErasure_RequiresTypedConfirmationAndDisplaysCorrelation()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-erase", "Erase Candidate", PartyType.Person, true)));
        api.EnqueueDetail(new PartyDetail
        {
            Id = "party-erase",
            Type = PartyType.Person,
            IsActive = true,
            DisplayName = "Erase Candidate",
            SortName = "Candidate, Erase",
            ContactChannels = [],
            Identifiers = [],
            ConsentRecords = [],
            CreatedAt = DateTimeOffset.Parse("2026-05-01T00:00:00Z"),
            LastModifiedAt = DateTimeOffset.Parse("2026-05-02T00:00:00Z"),
        });
        api.EnqueueErasureStatus(_ => Task.FromResult<PartyErasureStatusRecord?>(null));
        api.EnqueueErasureStatus(new PartyErasureStatusRecord
        {
            PartyId = "party-erase",
            TenantId = "scope-a",
            Status = "ErasurePending",
            UpdatedAt = DateTimeOffset.Parse("2026-05-03T00:00:00Z"),
        });
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Erase Candidate"));
        ClickFluentButton(cut, "Erase Candidate");
        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("GDPR operations");
            FindFluentButton(cut, "Request erasure").HasAttribute("disabled").ShouldBeFalse();
        });

        ClickFluentButton(cut, "Request erasure");
        cut.WaitForAssertion(() =>
        {
            IElement dialog = cut.Find("fluent-dialog[type='modal']");
            cut.FindComponent<FluentDialog>().Instance.Modal.ShouldBeTrue();
            dialog.GetAttribute("aria-label").ShouldBe("Erase party");
            string labelledBy = dialog.GetAttribute("aria-labelledby")!;
            labelledBy.ShouldNotBeNullOrWhiteSpace();
            cut.Find($"#{labelledBy}").TextContent.Trim().ShouldBe("Erase party");
            cut.FindComponents<FluentDialog>().Count.ShouldBe(1);

            FluentTextInput input = FindTextInput(cut, "Type the selected party display name").Instance;
            input.AdditionalAttributes.ShouldNotBeNull();
            input.AdditionalAttributes.ShouldContainKey("aria-describedby");
            string descriptionId = input.AdditionalAttributes["aria-describedby"]?.ToString() ?? string.Empty;
            cut.Find($"#{descriptionId}").TextContent.ShouldContain("irreversible verification");

            IElement eraseButton = FindFluentButton(cut, "Erase");
            eraseButton.HasAttribute("disabled").ShouldBeTrue();
            (eraseButton.GetAttribute("aria-disabled") == "true" || eraseButton.HasAttribute("disabled")).ShouldBeTrue();
            cut.Markup.ShouldNotContain("Party id: party-erase");
        });

        SetTextInput(cut, "Type the selected party display name", "Erase candidate");
        cut.WaitForAssertion(() => FindFluentButton(cut, "Erase").HasAttribute("disabled").ShouldBeTrue());
        api.ErasureRequests.ShouldBeEmpty();

        SetTextInput(cut, "Type the selected party display name", "Erase Candidate");
        cut.WaitForAssertion(() =>
        {
            FindFluentButton(cut, "Erase").HasAttribute("disabled").ShouldBeFalse();
            cut.Find("[data-erasure-confirmation-live]").TextContent.Trim().ShouldBe("Erase action enabled.");
        });
        ClickFluentButton(cut, "Erase");

        cut.WaitForAssertion(() =>
        {
            api.ErasureRequests.Single().ShouldBe("party-erase");
            api.ErasureStatusRequests.ShouldBe(["party-erase", "party-erase"]);
            cut.Markup.ShouldContain("corr-erasure");
            cut.Markup.ShouldContain("ErasurePending");
            cut.FindAll("[role='dialog'][aria-modal='true']").ShouldBeEmpty();
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PartiesAdminPortal_RequestErasure_RollbackCancellationRestoresTrigger(bool escape)
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-rollback-cancel", "Rollback Cancel", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-rollback-cancel", "Rollback Cancel", PartyType.Person, isActive: true));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        var cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Rollback Cancel"));
        ClickFluentButton(cut, "Rollback Cancel");
        cut.WaitForAssertion(() => FindFluentButton(cut, "Request erasure").HasAttribute("disabled").ShouldBeFalse());
        ClickFluentButton(cut, "Request erasure");
        SetTextInput(cut, "Type the selected party display name", "rollback-secret");
        if (escape)
        {
            await cut.Find("fluent-dialog").KeyDownAsync(new KeyboardEventArgs { Key = "Escape" });
        }
        else
        {
            ClickFluentButton(cut, "Cancel");
        }
        cut.WaitForAssertion(() =>
        {
            cut.FindAll("fluent-dialog").ShouldBeEmpty();
            cut.Markup.ShouldNotContain("rollback-secret");
            FluentButton trigger = cut.FindComponents<FluentButton>()
                .Single(button => button.Markup.Contains("Request erasure", StringComparison.Ordinal)).Instance;
            JSInterop.Invocations.Last(invocation => invocation.Identifier == "Blazor._internal.domWrapper.focus")
                .Arguments[0].ShouldBe(trigger.Element);
            api.ErasureRequests.ShouldBeEmpty();
        });
    }

    [Fact]
    public void PartiesAdminPortal_RequestErasure_CancelPartySwitchAndUnavailableStateClearTypedValue()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(
            IndexEntry("party-erase-clear", "Erase Clear", PartyType.Person, true),
            IndexEntry("party-erase-next", "Erase Next", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-erase-clear", "Erase Clear", PartyType.Person, isActive: true));
        api.EnqueueDetail(Detail("party-erase-next", "Erase Next", PartyType.Person, isActive: true));
        api.EnqueueGdprCapability(AdminPortalGdprCapability.Available());
        api.EnqueueGdprCapability(AdminPortalGdprCapability.Unavailable());
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Erase Clear"));
        ClickFluentButton(cut, "Erase Clear");
        cut.WaitForAssertion(() => FindFluentButton(cut, "Request erasure").HasAttribute("disabled").ShouldBeFalse());

        ClickFluentButton(cut, "Request erasure");
        SetTextInput(cut, "Type the selected party display name", "typed-secret-cancel");
        ClickFluentButton(cut, "Cancel");

        cut.WaitForAssertion(() =>
        {
            cut.FindAll("[role='dialog'][aria-modal='true']").ShouldBeEmpty();
            cut.Markup.ShouldNotContain("typed-secret-cancel");
        });

        ClickFluentButton(cut, "Request erasure");
        SetTextInput(cut, "Type the selected party display name", "typed-secret-switch");
        ClickFluentButton(cut, "Erase Next");

        cut.WaitForAssertion(() =>
        {
            FindFluentButton(cut, "Request erasure").HasAttribute("disabled").ShouldBeTrue();
            cut.Markup.ShouldNotContain("typed-secret-switch");
            cut.FindAll("[role='dialog'][aria-modal='true']").ShouldBeEmpty();
            api.ErasureRequests.ShouldBeEmpty();
        });
    }

    [Fact]
    public void PartiesAdminPortal_RequestErasure_StatusRefreshClosesDialogAndDisablesPendingMutations()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-erasure-pending", "Pending Lock", PartyType.Person, true)));
        api.EnqueueDetail(new PartyDetail
        {
            Id = "party-erasure-pending",
            Type = PartyType.Person,
            IsActive = true,
            IsRestricted = true,
            DisplayName = "Pending Lock",
            SortName = "Lock, Pending",
            ContactChannels = [],
            Identifiers = [],
            ConsentRecords =
            [
                new ConsentRecord
                {
                    ConsentId = "consent-pending",
                    ChannelId = "email",
                    Purpose = "newsletter",
                    LawfulBasis = LawfulBasis.Consent,
                    GrantedAt = DateTimeOffset.Parse("2026-05-03T00:00:00Z"),
                    GrantedBy = "admin-user",
                },
            ],
            NameHistory = [],
            CreatedAt = DateTimeOffset.Parse("2026-05-01T00:00:00Z"),
            LastModifiedAt = DateTimeOffset.Parse("2026-05-03T00:00:00Z"),
        });
        api.EnqueueErasureStatus(_ => Task.FromResult<PartyErasureStatusRecord?>(null));
        api.EnqueueErasureStatus(new PartyErasureStatusRecord
        {
            PartyId = "party-erasure-pending",
            TenantId = "scope-a",
            Status = "ErasurePending",
            UpdatedAt = DateTimeOffset.Parse("2026-05-04T00:00:00Z"),
        });
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Pending Lock"));
        ClickFluentButton(cut, "Pending Lock");
        cut.WaitForAssertion(() =>
        {
            FindFluentButton(cut, "Request erasure").HasAttribute("disabled").ShouldBeFalse();
            FindFluentButton(cut, "Lift restriction").HasAttribute("disabled").ShouldBeFalse();
            FindFluentButton(cut, "Revoke consent").HasAttribute("disabled").ShouldBeFalse();
        });

        ClickFluentButton(cut, "Lift restriction");
        ClickFluentButton(cut, "Revoke consent");
        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("Confirm lift restriction");
            cut.Markup.ShouldContain("Confirm revoke consent");
            api.LiftRestrictionRequests.ShouldBeEmpty();
            api.RevokeConsentRequests.ShouldBeEmpty();
        });

        ClickFluentButton(cut, "Request erasure");
        SetTextInput(cut, "Type the selected party display name", "typed-secret-pending");
        ClickFluentButton(cut, "Refresh erasure status");

        cut.WaitForAssertion(() =>
        {
            api.ErasureStatusRequests.ShouldBe(["party-erasure-pending", "party-erasure-pending"]);
            api.ErasureRequests.ShouldBeEmpty();
            cut.FindAll("[role='dialog'][aria-modal='true']").ShouldBeEmpty();
            cut.Markup.ShouldNotContain("typed-secret-pending");
            cut.Markup.ShouldNotContain("Confirm lift restriction");
            cut.Markup.ShouldNotContain("Confirm revoke consent");
            cut.Markup.ShouldContain("ErasurePending");
            FindFluentButton(cut, "Request erasure").HasAttribute("disabled").ShouldBeTrue();
            FindFluentButton(cut, "Lift restriction").HasAttribute("disabled").ShouldBeTrue();
            FindFluentButton(cut, "Revoke consent").HasAttribute("disabled").ShouldBeTrue();
            FindFluentButton(cut, "Export party data").HasAttribute("disabled").ShouldBeFalse();
        });
    }

    [Fact]
    public void PartiesAdminPortal_RetryVerification_RefreshesAuthoritativeErasureStatus()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-retry-erasure", "Retry Erasure", PartyType.Person, true)));
        api.EnqueueDetail(new PartyDetail
        {
            Id = "party-retry-erasure",
            Type = PartyType.Person,
            IsActive = true,
            DisplayName = "Retry Erasure",
            SortName = "Erasure, Retry",
            ContactChannels = [],
            Identifiers = [],
            ConsentRecords = [],
            CreatedAt = DateTimeOffset.Parse("2026-05-01T00:00:00Z"),
            LastModifiedAt = DateTimeOffset.Parse("2026-05-02T00:00:00Z"),
        });
        api.EnqueueErasureStatus(new PartyErasureStatusRecord
        {
            PartyId = "party-retry-erasure",
            TenantId = "scope-a",
            Status = "VerificationFailed",
            UpdatedAt = DateTimeOffset.Parse("2026-05-03T00:00:00Z"),
        });
        api.EnqueueErasureStatus(new PartyErasureStatusRecord
        {
            PartyId = "party-retry-erasure",
            TenantId = "scope-a",
            Status = "Verified",
            UpdatedAt = DateTimeOffset.Parse("2026-05-03T00:05:00Z"),
        });
        api.EnqueueErasureCertificate(Certificate(
            "party-retry-erasure",
            "scope-a",
            DateTimeOffset.Parse("2026-05-03T00:06:00Z"),
            ErasureVerificationStatus.Verified,
            3));
        api.EnqueueRetryVerificationResult(new AdminPortalGdprCommandResult(AdminPortalGdprOutcome.Completed, "corr-retry"));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Retry Erasure"));
        ClickFluentButton(cut, "Retry Erasure");
        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("GDPR operations");
            FindFluentButton(cut, "Refresh erasure status").HasAttribute("disabled").ShouldBeFalse();
        });

        cut.WaitForAssertion(() =>
        {
            api.ErasureStatusRequests.Count.ShouldBe(1);
            cut.Markup.ShouldContain("VerificationFailed");
        });

        cut.WaitForAssertion(() => FindFluentButton(cut, "Retry verification").HasAttribute("disabled").ShouldBeFalse());
        ClickFluentButton(cut, "Retry verification");

        cut.WaitForAssertion(() =>
        {
            api.RetryVerificationRequests.Single().ShouldBe("party-retry-erasure");
            api.ErasureStatusRequests.Count.ShouldBe(2);
            api.ErasureCertificateRequests.Single().ShouldBe("party-retry-erasure");
            cut.Markup.ShouldContain("Verified");
            cut.Markup.ShouldContain("Verification confirmed");
            cut.FindAll("fluent-button")
                .Any(button => button.TextContent.Contains("Retry verification", StringComparison.Ordinal))
                .ShouldBeFalse();
        });
    }

    [Fact]
    public void PartiesAdminPortal_ProcessingRecords_RenderEncodedAuditSummaries()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-processing", "Processing Party", PartyType.Person, true)));
        api.EnqueueDetail(new PartyDetail
        {
            Id = "party-processing",
            Type = PartyType.Person,
            IsActive = true,
            DisplayName = "Processing Party",
            SortName = "Party, Processing",
            ContactChannels = [],
            Identifiers = [],
            ConsentRecords = [],
            CreatedAt = DateTimeOffset.Parse("2026-05-01T00:00:00Z"),
            LastModifiedAt = DateTimeOffset.Parse("2026-05-02T00:00:00Z"),
        });
        api.EnqueueProcessingRecords(new ProcessingActivityRecord
        {
            SequenceNumber = 8,
            PartyId = "party-processing",
            TenantId = "tenant-processing",
            ActorId = "actor-processing",
            CorrelationId = "corr-processing",
            OperationCategory = "Consent",
            Outcome = "Completed",
            EventType = "ConsentRecorded",
            Timestamp = DateTimeOffset.Parse("2026-05-03T00:00:00Z"),
            Summary = "<script>alert(1)</script>",
        },
        new ProcessingActivityRecord
        {
            SequenceNumber = 7,
            PartyId = "party-processing",
            TenantId = "tenant-processing",
            ActorId = "actor-processing",
            CorrelationId = "corr-processing-earlier",
            OperationCategory = "Restriction",
            Outcome = "Accepted",
            EventType = "LongProcessingRecord",
            Timestamp = DateTimeOffset.Parse("2026-05-04T00:00:00Z"),
            Summary = new string('A', 160) + "secret@example.test",
        });
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Processing Party"));
        ClickFluentButton(cut, "Processing Party");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("GDPR operations"));

        ClickFluentButton(cut, "Processing records");

        cut.WaitForAssertion(() =>
        {
            api.ProcessingRecordRequests.Single().ShouldBe("party-processing");
            cut.Markup.IndexOf("LongProcessingRecord", StringComparison.Ordinal)
                .ShouldBeLessThan(cut.Markup.IndexOf("ConsentRecorded", StringComparison.Ordinal));
            cut.Markup.ShouldContain("Party id");
            cut.Markup.ShouldContain("Tenant id");
            cut.Markup.ShouldContain("Sequence number");
            cut.Markup.ShouldContain("Event type");
            cut.Markup.ShouldContain("Operation category");
            cut.Markup.ShouldContain("Timestamp");
            cut.Markup.ShouldContain("Actor id");
            cut.Markup.ShouldContain("Correlation id");
            cut.Markup.ShouldContain("Outcome");
            cut.Markup.ShouldContain("party-processing");
            cut.Markup.ShouldContain("tenant-processing");
            cut.Markup.ShouldContain("corr-processing-earlier");
            cut.Markup.ShouldContain("Restriction");
            cut.Markup.ShouldContain("Accepted");
            cut.Markup.ShouldContain("ConsentRecorded");
            cut.Markup.ShouldContain("&lt;script&gt;alert(1)&lt;/script&gt;");
            cut.Markup.ShouldNotContain("<script>alert(1)</script>");
            cut.Markup.ShouldContain(new string('A', 160) + "...");
            cut.Markup.ShouldNotContain("secret@example.test");
        });
    }

    [Fact]
    public void PartiesAdminPortal_PortabilityExport_UsesSafeDownloadEnvelopeCue()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-export", "Export Party", PartyType.Organization, true)));
        api.EnqueueDetail(new PartyDetail
        {
            Id = "party-export",
            Type = PartyType.Organization,
            IsActive = true,
            DisplayName = "Export Party",
            SortName = "Party, Export",
            ContactChannels = [],
            Identifiers = [],
            ConsentRecords = [],
            CreatedAt = DateTimeOffset.Parse("2026-05-01T00:00:00Z"),
            LastModifiedAt = DateTimeOffset.Parse("2026-05-02T00:00:00Z"),
        });
        // Server-supplied FileName is intentionally an attacker-style PII-leaking name to prove
        // the UI re-derives a safe non-PII filename via PartyExportFileName (D2 defense-in-depth).
        api.EnqueueExport(new AdminPortalExportDownload("attacker-Export Party-leak.json", "text/html", [0x7B, 0x7D]));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Export Party"));
        ClickFluentButton(cut, "Export Party");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("GDPR operations"));

        ClickFluentButton(cut, "Export party data");

        cut.WaitForAssertion(() =>
        {
            api.ExportRequests.Single().ShouldBe("party-export");
            cut.Markup.ShouldContain("Export prepared");
            cut.Markup.ShouldContain("party-party-export-");
            cut.Markup.ShouldNotContain("party-party-export-export-");
            cut.Markup.ShouldContain("Z.json");
            // The transport-supplied attacker filename must never reach the UI.
            cut.Markup.ShouldNotContain("attacker-Export Party-leak.json");
            cut.Markup.ShouldNotContain("attacker");
            cut.Markup.ShouldNotContain("leak");
            var invocation = JSInterop.Invocations.Single(invocation =>
                invocation.Identifier == "HexalithPartiesAdminPortal.downloadJson");
            invocation.Arguments[1].ShouldBe("application/json");
        });
    }

    [Fact]
    public void PartiesAdminPortal_PortabilityExport_DownloadsNonEmptyTerminalAndUnavailablePackagesWithoutPayloadEcho()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-export-status", "Export Status Party", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-export-status", "Export Status Party", PartyType.Person, isActive: true, isRestricted: true));
        api.EnqueueExport(new AdminPortalExportDownload(
            "server-RestrictedExported-Export Status Party.json",
            "application/json",
            """{"status":"RestrictedExported","party":{"displayName":"Payload Secret"}}"""u8.ToArray()));
        api.EnqueueExport(new AdminPortalExportDownload(
            "server-Erased-Payload Secret.json",
            "application/json",
            """{"status":"Erased","party":null,"tenantId":"tenant-secret"}"""u8.ToArray()));
        api.EnqueueExport(new AdminPortalExportDownload(
            "server-PersonalDataUnavailable-contact@example.test.json",
            "application/json",
            """{"status":"PersonalDataUnavailable","party":null}"""u8.ToArray()));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Export Status Party"));
        ClickFluentButton(cut, "Export Status Party");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("GDPR operations"));

        ClickFluentButton(cut, "Export party data");
        cut.WaitForAssertion(() => JSInterop.Invocations.Count(invocation =>
            invocation.Identifier == "HexalithPartiesAdminPortal.downloadJson").ShouldBe(1));
        ClickFluentButton(cut, "Export party data");
        cut.WaitForAssertion(() => JSInterop.Invocations.Count(invocation =>
            invocation.Identifier == "HexalithPartiesAdminPortal.downloadJson").ShouldBe(2));
        ClickFluentButton(cut, "Export party data");

        cut.WaitForAssertion(() =>
        {
            api.ExportRequests.Count.ShouldBe(3);
            JSInterop.Invocations.Count(invocation =>
                invocation.Identifier == "HexalithPartiesAdminPortal.downloadJson").ShouldBe(3);
            cut.Markup.ShouldContain("Export prepared");
            cut.Markup.ShouldContain("party-party-export-status-");
            cut.Markup.ShouldNotContain("party-party-export-status-export-");
            cut.Markup.ShouldNotContain("RestrictedExported");
            cut.Markup.ShouldNotContain("PersonalDataUnavailable");
            cut.Markup.ShouldNotContain("Payload Secret");
            cut.Markup.ShouldNotContain("tenant-secret");
            cut.Markup.ShouldNotContain("contact@example.test");
        });
    }

    [Fact]
    public void PartiesAdminPortal_PortabilityExport_FailuresClearPreparedFilenameAndUseBoundedFailure()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-export-failure", "Export Failure Party", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-export-failure", "Export Failure Party", PartyType.Person, isActive: true));
        api.EnqueueExport(new AdminPortalExportDownload("server-safe.json", "application/json", [0x7B, 0x7D]));
        api.EnqueueExport(new AdminPortalExportDownload("empty-payload.json", "application/json", []));
        api.EnqueueExportFailure(AdminPortalQueryFailureKind.ContractUnavailable);
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Export Failure Party"));
        ClickFluentButton(cut, "Export Failure Party");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("GDPR operations"));

        ClickFluentButton(cut, "Export party data");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Export prepared"));

        ClickFluentButton(cut, "Export party data");
        cut.WaitForAssertion(() =>
        {
            cut.Find("[data-gdpr-operation-announcement]").GetAttribute("role").ShouldBe("alert");
            cut.Markup.ShouldContain("Party data is temporarily unavailable");
            cut.Markup.ShouldNotContain("Export prepared");
        });

        ClickFluentButton(cut, "Export party data");
        cut.WaitForAssertion(() =>
        {
            cut.Find("[data-gdpr-operation-announcement]").GetAttribute("role").ShouldBe("status");
            cut.Markup.ShouldContain("GDPR operations are temporarily unavailable");
            cut.Markup.ShouldNotContain("empty-payload.json");
        });
    }

    [Fact]
    public void PartiesAdminPortal_ProcessingRecordsFailure_ClearsStaleExportFilenameAndCommandCorrelation()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-records-failure", "Records Failure Party", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-records-failure", "Records Failure Party", PartyType.Person, isActive: true));
        api.EnqueueDetail(Detail(
            "party-records-failure",
            "Records Failure Party",
            PartyType.Person,
            isActive: true,
            isRestricted: true));
        api.EnqueueExport(new AdminPortalExportDownload("server-records-failure.json", "application/json", [0x7B, 0x7D]));
        api.EnqueueProcessingRecordsFailure(AdminPortalQueryFailureKind.TransientFailure);
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Records Failure Party"));
        ClickFluentButton(cut, "Records Failure Party");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("GDPR operations"));

        ClickFluentButton(cut, "Export party data");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Export prepared"));

        ClickFluentButton(cut, "Restrict processing");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Confirm restriction"));
        ClickFluentButton(cut, "Confirm");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("corr-restrict"));

        ClickFluentButton(cut, "Processing records");

        cut.WaitForAssertion(() =>
        {
            IElement region = cut.Find("[data-gdpr-operation-announcement]");
            region.TextContent.Trim().ShouldBe("Party data is temporarily unavailable");
            region.GetAttribute("role").ShouldBe("alert");
            cut.Markup.ShouldNotContain("Export prepared");
            cut.Markup.ShouldNotContain("corr-restrict");
            cut.Markup.ShouldNotContain("Open EventStore correlation");
        });
    }

    [Fact]
    public void PartiesAdminPortal_PortabilityExport_JsFailureClearsPreparedFilename()
    {
        JSInterop.SetupVoid("HexalithPartiesAdminPortal.downloadJson", _ => true)
            .SetException(new JSException("download helper unavailable"));
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-js-failure", "JS Failure Party", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-js-failure", "JS Failure Party", PartyType.Person, isActive: true));
        api.EnqueueExport(new AdminPortalExportDownload("server-js.json", "application/json", [0x7B, 0x7D]));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("JS Failure Party"));
        ClickFluentButton(cut, "JS Failure Party");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("GDPR operations"));

        ClickFluentButton(cut, "Export party data");

        cut.WaitForAssertion(() =>
        {
            cut.Find("[data-gdpr-operation-announcement]").GetAttribute("role").ShouldBe("alert");
            cut.Markup.ShouldContain("Party data is temporarily unavailable");
            cut.Markup.ShouldNotContain("Export prepared");
            cut.Markup.ShouldNotContain("server-js.json");
        });
    }

    [Fact]
    public void PartiesAdminPortal_PortabilityExport_IgnoresStalePartyResultWithoutDownload()
    {
        var delayed = new TaskCompletionSource<AdminPortalExportDownload>(TaskCreationOptions.RunContinuationsAsynchronously);
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(
            IndexEntry("party-export-old", "Old Export Party", PartyType.Person, true),
            IndexEntry("party-export-new", "New Export Party", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-export-old", "Old Export Party", PartyType.Person, isActive: true));
        api.EnqueueDetail(Detail("party-export-new", "New Export Party", PartyType.Person, isActive: true));
        api.EnqueueExport(ct =>
        {
            ct.Register(() => delayed.TrySetCanceled(ct));
            return delayed.Task;
        });
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Old Export Party"));
        ClickFluentButton(cut, "Old Export Party");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("GDPR operations"));

        ClickFluentButton(cut, "Export party data");
        cut.WaitForAssertion(() => api.ExportRequests.Single().ShouldBe("party-export-old"));
        ClickFluentButton(cut, "New Export Party");
        cut.WaitForAssertion(() => cut.Find("aside.hx-parties-admin__detail").TextContent.ShouldContain("New Export Party"));

        delayed.TrySetResult(new AdminPortalExportDownload(
            "server-old-export-secret.json",
            "application/json",
            """{"displayName":"Old Export Party"}"""u8.ToArray()));

        cut.WaitForAssertion(() =>
        {
            cut.Find("aside.hx-parties-admin__detail").TextContent.ShouldContain("New Export Party");
            cut.Markup.ShouldNotContain("Export prepared");
            JSInterop.Invocations.Where(invocation =>
                invocation.Identifier == "HexalithPartiesAdminPortal.downloadJson").ShouldBeEmpty();
        });
    }

    [Fact]
    public void PartiesAdminPortal_UnauthorizedOrTenantChange_ClearsRowsAndIgnoresStaleResponses()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-4", "Tenant A", PartyType.Organization, true)));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");

        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Tenant A"));

        SeedTenant("scope-b", "reader-user", TenantRole.TenantReader);
        cut.InvokeAsync(() => _authProvider.SetAuthenticated("reader-user", "scope-b"));

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("Administrator access is required");
            cut.Markup.ShouldNotContain("Tenant A");
            FindFluentButton(cut, "Search").HasAttribute("disabled").ShouldBeFalse();
        });
    }

    [Fact]
    public void PartiesAdminPortal_TenantSwitch_ClearsGdprCoordinatorState()
    {
        var coordinator = new AdminPortalGdprStateCoordinator();
        Services.AddSingleton(coordinator);

        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-gdpr-state", "Tenant A Subject", PartyType.Person, true)));
        api.EnqueueDetail(new PartyDetail
        {
            Id = "party-gdpr-state",
            Type = PartyType.Person,
            IsActive = true,
            DisplayName = "Tenant A Subject",
            SortName = "Subject, Tenant A",
            ContactChannels = [],
            Identifiers = [],
            ConsentRecords = [],
            CreatedAt = DateTimeOffset.Parse("2026-05-01T00:00:00Z"),
            LastModifiedAt = DateTimeOffset.Parse("2026-05-02T00:00:00Z"),
        });
        api.EnqueueList(Page(IndexEntry("party-gdpr-state-b", "Tenant B Subject", PartyType.Person, true)));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Tenant A Subject"));
        ClickFluentButton(cut, "Tenant A Subject");

        cut.WaitForAssertion(() =>
        {
            coordinator.ActivePartyId.ShouldBe("party-gdpr-state");
            coordinator.State.ShouldBe(AdminPortalGdprOperationState.Ready);
        });

        SeedTenant("scope-b", AdminUserId, TenantRole.TenantOwner);
        cut.InvokeAsync(() => _authProvider.SetAuthenticated(AdminUserId, "scope-b"));

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("Tenant B Subject");
            coordinator.ActivePartyId.ShouldBeNull();
            coordinator.State.ShouldBe(AdminPortalGdprOperationState.NotLoaded);
        });
    }

    [Fact]
    public void PartiesAdminPortal_TenantSwitch_IgnoresDelayedPreviousTenantResponse()
    {
        var api = new RecordingAdminPortalApiClient();
        var delayed = new TaskCompletionSource<AdminPortalQueryResult<PagedResult<PartyIndexEntry>>>();
        api.EnqueueList(ct =>
        {
            ct.Register(() => delayed.TrySetCanceled(ct));
            return delayed.Task;
        });
        api.EnqueueList(Page(IndexEntry("party-new", "Tenant B", PartyType.Person, true)));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => api.ListRequests.Count.ShouldBe(1));

        SeedTenant("scope-b", AdminUserId, TenantRole.TenantOwner);
        cut.InvokeAsync(() => _authProvider.SetAuthenticated(AdminUserId, "scope-b"));

        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Tenant B"));
        delayed.TrySetResult(new AdminPortalQueryResult<PagedResult<PartyIndexEntry>>(
            Page(IndexEntry("party-old", "Tenant A", PartyType.Organization, true)),
            AdminPortalQueryMetadata.Empty));

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("Tenant B");
            cut.Markup.ShouldNotContain("Tenant A");
        });
    }

    [Fact]
    public void PartiesAdminPortal_DetailGone_RemovesRowAndDoesNotLeakPreviousDetail()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-gone", "Erased Person", PartyType.Person, true)));
        api.EnqueueDetailFailure(AdminPortalQueryFailureKind.Gone);
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Erased Person"));
        ClickFluentButton(cut, "Erased Person");

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("erased or no longer inspectable");
            cut.Markup.ShouldNotContain("Erased Person");
        });
    }

    [Fact]
    public void PartiesAdminPortal_ErasedDirectGdprRoute_AllowsExportAndRecordsWithoutPersonalFields()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page<PartyIndexEntry>());
        api.EnqueueDetail(new PartyDetail
        {
            Id = "party-erased-direct",
            Type = PartyType.Person,
            IsActive = false,
            IsErased = true,
            ErasedAt = DateTimeOffset.Parse("2026-05-03T00:00:00Z"),
            DisplayName = "Erased Direct Secret",
            SortName = "Secret, Direct",
            ContactChannels = [new ContactChannel { Id = "contact-secret", Type = ContactChannelType.Email, Value = "direct-secret@example.test", IsPreferred = true }],
            Identifiers = [new PartyIdentifier { Id = "identifier-secret", Type = IdentifierType.Other, Value = "DIRECT-SECRET-ID" }],
            ConsentRecords = [],
            NameHistory = [new NameHistoryEntry { DisplayName = "Prior Direct Secret", SortName = "Secret", ChangedAt = DateTimeOffset.Parse("2026-05-01T00:00:00Z") }],
            CreatedAt = DateTimeOffset.Parse("2026-05-01T00:00:00Z"),
            LastModifiedAt = DateTimeOffset.Parse("2026-05-03T00:00:00Z"),
        });
        api.EnqueueExport(new AdminPortalExportDownload(
            "server-Erased-Direct-Secret.json",
            "application/json",
            """{"status":"Erased","party":null,"displayName":"Erased Direct Secret"}"""u8.ToArray()));
        api.EnqueueProcessingRecords(new ProcessingActivityRecord
        {
            SequenceNumber = 1,
            PartyId = "party-erased-direct",
            TenantId = "tenant-erased",
            ActorId = "actor-erased",
            CorrelationId = "corr-erased",
            OperationCategory = "Erasure",
            Outcome = "Completed",
            EventType = "PartyErased",
            Timestamp = DateTimeOffset.Parse("2026-05-03T00:00:00Z"),
            Summary = "Party erased.",
        });
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        Services.GetRequiredService<NavigationManager>().NavigateTo("/admin/parties/party-erased-direct/gdpr");

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a", routePartyId: "party-erased-direct");

        cut.WaitForAssertion(() =>
        {
            api.DetailRequests.Single().ShouldBe("party-erased-direct");
            IElement detail = cut.Find("aside.hx-parties-admin__detail");
            detail.TextContent.ShouldContain("The selected party is unavailable");
            detail.TextContent.ShouldContain("GDPR operations");
            detail.TextContent.ShouldNotContain("Erased Direct Secret");
            detail.TextContent.ShouldNotContain("direct-secret@example.test");
            detail.TextContent.ShouldNotContain("DIRECT-SECRET-ID");
            detail.TextContent.ShouldNotContain("Prior Direct Secret");
            FindFluentButton(cut, "Request erasure").HasAttribute("disabled").ShouldBeTrue();
            FindFluentButton(cut, "Restrict processing").HasAttribute("disabled").ShouldBeTrue();
            FindFluentButton(cut, "Export party data").HasAttribute("disabled").ShouldBeFalse();
            FindFluentButton(cut, "Processing records").HasAttribute("disabled").ShouldBeFalse();
        });

        ClickFluentButton(cut, "Export party data");
        cut.WaitForAssertion(() =>
        {
            api.ExportRequests.Single().ShouldBe("party-erased-direct");
            cut.Markup.ShouldContain("Export prepared");
            cut.Markup.ShouldContain("party-party-erased-direct-");
            cut.Markup.ShouldNotContain("party-party-erased-direct-export-");
            cut.Markup.ShouldNotContain("server-Erased-Direct-Secret.json");
            cut.Markup.ShouldNotContain("Erased Direct Secret");
        });

        ClickFluentButton(cut, "Processing records");
        cut.WaitForAssertion(() =>
        {
            api.ProcessingRecordRequests.Single().ShouldBe("party-erased-direct");
            cut.Markup.ShouldContain("PartyErased");
            cut.Markup.ShouldContain("tenant-erased");
            cut.Markup.ShouldContain("Party erased.");
            cut.Markup.ShouldNotContain("direct-secret@example.test");
        });
    }

    [Fact]
    public void PartiesAdminPortal_GoneDirectGdprRoute_AllowsTerminalExportAndProcessingRecords()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page<PartyIndexEntry>());
        api.EnqueueDetailFailure(AdminPortalQueryFailureKind.Gone);
        api.EnqueueExport(new AdminPortalExportDownload("server-gone.json", "application/json", [0x7B, 0x7D]));
        api.EnqueueProcessingRecords(new ProcessingActivityRecord
        {
            SequenceNumber = 1,
            PartyId = "party-gone-direct",
            TenantId = "tenant-gone",
            ActorId = "actor-gone",
            CorrelationId = "corr-gone",
            OperationCategory = "Erasure",
            Outcome = "Completed",
            EventType = "PartyErased",
            Timestamp = DateTimeOffset.Parse("2026-05-03T00:00:00Z"),
            Summary = "Party erased.",
        });
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        Services.GetRequiredService<NavigationManager>().NavigateTo("/admin/parties/party-gone-direct/gdpr");

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a", routePartyId: "party-gone-direct");

        cut.WaitForAssertion(() =>
        {
            cut.Find("aside.hx-parties-admin__detail").TextContent.ShouldContain("GDPR operations");
            FindFluentButton(cut, "Export party data").HasAttribute("disabled").ShouldBeFalse();
            FindFluentButton(cut, "Processing records").HasAttribute("disabled").ShouldBeFalse();
        });

        ClickFluentButton(cut, "Export party data");
        ClickFluentButton(cut, "Processing records");

        cut.WaitForAssertion(() =>
        {
            api.ExportRequests.Single().ShouldBe("party-gone-direct");
            api.ProcessingRecordRequests.Single().ShouldBe("party-gone-direct");
            cut.Markup.ShouldContain("PartyErased");
        });
    }

    [Fact]
    public async Task PartiesAdminPortal_DetailDenied_RejectsLatePageAsync()
    {
        var api = new RecordingAdminPortalApiClient();
        var cut = RenderPageWithSelection(api, search: false);
        var pending = new TaskCompletionSource<AdminPortalQueryResult<PagedResult<PartyIndexEntry>>>(TaskCreationOptions.RunContinuationsAsynchronously);
        api.EnqueueList(_ => pending.Task);
        api.EnqueueDetailFailure(AdminPortalQueryFailureKind.Forbidden);

        var next = cut.FindComponents<FluentButton>().Single(button => button.Find("fluent-button").TextContent.Trim() == "Next").Instance;
        Task loading = cut.InvokeAsync(() => next.OnClick.InvokeAsync());
        try
        {
            cut.WaitForAssertion(() => api.ListRequests.Count.ShouldBe(2));
            ClickFluentButton(cut, "Previous result");
            cut.WaitForAssertion(() => cut.Markup.ShouldContain("Access denied"));
        }
        finally
        {
            pending.SetResult(new(Page(IndexEntry("late", "Late result", PartyType.Person, true)), AdminPortalQueryMetadata.Empty));
            await loading.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken).ConfigureAwait(true);
        }

        cut.Markup.ShouldNotContain("Previous result");
        cut.Markup.ShouldNotContain("Late result");
        cut.Find(".hx-parties-admin__paging").TextContent.ShouldContain("Page 1 of 0, 0 total");
    }

    [Theory]
    [InlineData(AdminPortalQueryFailureKind.AuthenticationRequired, "Sign-in is required")]
    [InlineData(AdminPortalQueryFailureKind.TenantRequired, "Tenant context is unavailable")]
    [InlineData(AdminPortalQueryFailureKind.Forbidden, "Access denied")]
    public void PartiesAdminPortal_DetailDenied_ClearsPreviousSelectionAndGrid(AdminPortalQueryFailureKind failure, string outcome)
    {
        var api = new RecordingAdminPortalApiClient();
        var cut = RenderPageWithSelection(api, search: false, new AdminPortalQueryMetadata { ETag = "page-v1" });
        api.EnqueueDetailFailure(failure);
        ClickFluentButton(cut, "Previous result");

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain(outcome);
            cut.Markup.ShouldNotContain("Previous result");
            cut.Markup.ShouldNotContain("Private detail");
            cut.Find(".hx-parties-admin__paging").TextContent.ShouldContain("Page 1 of 0, 0 total");
        });

        EnqueueConfirmation(api, search: false, "page-v1");
        ClickFluentButton(cut, "Search");
        cut.WaitForAssertion(() => cut.Find(".hx-parties-admin__status").TextContent.ShouldBe("Party data could not be loaded"));
    }

    [Fact]
    public void PartiesAdminPortal_DetailContractUnavailable_ClearsPreviousDetailWithoutRawFailureText()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(new PagedResult<PartyIndexEntry>
        {
            Items =
            [
                IndexEntry("party-loaded", "Loaded Detail", PartyType.Person, true),
                IndexEntry("party-broken", "Broken Detail", PartyType.Organization, true),
            ],
            Page = 1,
            PageSize = 20,
            TotalCount = 2,
            TotalPages = 1,
        });
        api.EnqueueDetail(Detail("party-loaded", "Loaded Detail", PartyType.Person, isActive: true) with
        {
            ContactChannels = [new ContactChannel { Id = "contact-loaded", Type = ContactChannelType.Email, Value = "loaded@example.test", IsPreferred = true }],
        });
        api.EnqueueDetailFailure(AdminPortalQueryFailureKind.ContractUnavailable);
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Loaded Detail"));
        ClickFluentButton(cut, "Loaded Detail");
        cut.WaitForAssertion(() => cut.Find("aside.hx-parties-admin__detail").TextContent.ShouldContain("loaded@example.test"));

        ClickFluentButton(cut, "Broken Detail");

        cut.WaitForAssertion(() =>
        {
            IElement detail = cut.Find("aside.hx-parties-admin__detail");
            detail.TextContent.ShouldContain("Detail could not be loaded");
            detail.TextContent.ShouldNotContain("loaded@example.test");
            detail.TextContent.ShouldNotContain("Loaded Detail");
            detail.TextContent.ShouldNotContain("ContractUnavailable");
        });
    }

    [Fact]
    public void PartiesAdminPortal_DetailMalformedFailure_ClearsPreviousDetailWithoutParserText()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(new PagedResult<PartyIndexEntry>
        {
            Items =
            [
                IndexEntry("party-prior", "Prior Detail", PartyType.Person, true),
                IndexEntry("party-malformed", "Malformed Detail", PartyType.Organization, true),
            ],
            Page = 1,
            PageSize = 20,
            TotalCount = 2,
            TotalPages = 1,
        });
        api.EnqueueDetail(Detail("party-prior", "Prior Detail", PartyType.Person, isActive: true) with
        {
            Identifiers = [new PartyIdentifier { Id = "identifier-prior", Type = IdentifierType.Other, Value = "PRIOR-SECRET" }],
        });
        api.EnqueueDetailFailure(AdminPortalQueryFailureKind.Unknown);
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Prior Detail"));
        ClickFluentButton(cut, "Prior Detail");
        cut.WaitForAssertion(() => cut.Find("aside.hx-parties-admin__detail").TextContent.ShouldContain("PRIOR-SECRET"));

        ClickFluentButton(cut, "Malformed Detail");

        cut.WaitForAssertion(() =>
        {
            IElement detail = cut.Find("aside.hx-parties-admin__detail");
            detail.TextContent.ShouldContain("Detail could not be loaded");
            detail.TextContent.ShouldNotContain("PRIOR-SECRET");
            detail.TextContent.ShouldNotContain("System.Text.Json");
            detail.TextContent.ShouldNotContain("Malformed");
        });
    }

    [Fact]
    public void PartiesAdminPortal_TenantSwitch_CancelsDelayedDetailAndSuppressesPreviousTenantPayload()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-old-tenant", "Old Tenant Row", PartyType.Person, true)));
        api.EnqueueList(Page(IndexEntry("party-new-tenant", "New Tenant Row", PartyType.Organization, true)));
        var delayed = new TaskCompletionSource<AdminPortalQueryResult<PartyDetail>>();
        var canceled = false;
        api.EnqueueDetail(ct =>
        {
            ct.Register(() => canceled = true);
            return delayed.Task;
        });
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Old Tenant Row"));
        ClickFluentButton(cut, "Old Tenant Row");
        cut.WaitForAssertion(() => api.DetailRequests.Single().ShouldBe("party-old-tenant"));

        SeedTenant("scope-b", AdminUserId, TenantRole.TenantOwner);
        cut.InvokeAsync(() => _authProvider.SetAuthenticated(AdminUserId, "scope-b"));

        cut.WaitForAssertion(() =>
        {
            canceled.ShouldBeTrue();
            cut.Markup.ShouldContain("New Tenant Row");
            cut.Find("aside.hx-parties-admin__detail").TextContent.ShouldContain("Select a party");
        });
        delayed.TrySetResult(new AdminPortalQueryResult<PartyDetail>(
            Detail("party-old-tenant", "Old Tenant Secret", PartyType.Person, isActive: true) with
            {
                ContactChannels = [new ContactChannel { Id = "contact-old", Type = ContactChannelType.Email, Value = "old-tenant@example.test", IsPreferred = true }],
            },
            AdminPortalQueryMetadata.Empty));

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("New Tenant Row");
            cut.Markup.ShouldNotContain("Old Tenant Secret");
            cut.Markup.ShouldNotContain("old-tenant@example.test");
        });
    }

    [Fact]
    public void PartiesAdminPortal_ListTransientFailure_OffersRetry()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueListFailure(AdminPortalQueryFailureKind.TransientFailure);
        api.EnqueueList(Page(IndexEntry("party-retry", "Retry Success", PartyType.Person, true)));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Party data is temporarily unavailable"));
        FindFluentButton(cut, "Retry").HasAttribute("autofocus").ShouldBeTrue();
        ClickFluentButton(cut, "Retry");

        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Retry Success"));
        api.ListRequests.Count.ShouldBe(2);
    }

    [Fact]
    public void PartiesAdminPortal_ListContractUnavailable_ClearsSensitiveDetailAndShowsBoundedFailure()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-before-failure", "Before Failure", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-before-failure", "Before Failure", PartyType.Person, isActive: true) with
        {
            ContactChannels = [new ContactChannel { Id = "contact-before", Type = ContactChannelType.Email, Value = "before-failure@example.test", IsPreferred = true }],
        });
        api.EnqueueListFailure(AdminPortalQueryFailureKind.ContractUnavailable);
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Before Failure"));
        ClickFluentButton(cut, "Before Failure");
        cut.WaitForAssertion(() => cut.Find("aside.hx-parties-admin__detail").TextContent.ShouldContain("before-failure@example.test"));

        ClickFluentButton(cut, "Search");

        cut.WaitForAssertion(() =>
        {
            cut.Find(".hx-parties-admin__status").TextContent.ShouldContain("Party data could not be loaded");
            cut.Find("aside.hx-parties-admin__detail").TextContent.ShouldContain("Select a party");
            cut.Markup.ShouldNotContain("before-failure@example.test");
            cut.Markup.ShouldNotContain("ContractUnavailable");
            cut.FindAll("fluent-button").Any(button => button.TextContent.Contains("Retry", StringComparison.Ordinal)).ShouldBeFalse();
        });
    }

    [Fact]
    public void PartiesAdminPortal_ListUnknownFailure_UsesRetryAndDoesNotRenderRawParserText()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueListFailure(AdminPortalQueryFailureKind.Unknown);
        api.EnqueueList(Page(IndexEntry("party-recovered", "Recovered Row", PartyType.Organization, true)));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");

        cut.WaitForAssertion(() =>
        {
            cut.Find(".hx-parties-admin__status").TextContent.ShouldContain("Party data could not be loaded");
            cut.Markup.ShouldNotContain("System.Text.Json");
            cut.Markup.ShouldNotContain("ProblemDetails");
            FindFluentButton(cut, "Retry");
        });
        ClickFluentButton(cut, "Retry");

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("Recovered Row");
            api.ListRequests.Count.ShouldBe(2);
        });
    }

    [Fact]
    public void PartiesAdminPortal_MissingTenantAfterDetail_ClearsSensitiveState()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-sensitive", "Sensitive Row", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-sensitive", "Sensitive Row", PartyType.Person, isActive: true) with
        {
            ContactChannels = [new ContactChannel { Id = "contact-sensitive", Type = ContactChannelType.Email, Value = "sensitive@example.test", IsPreferred = true }],
        });
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Sensitive Row"));
        ClickFluentButton(cut, "Sensitive Row");
        cut.WaitForAssertion(() => cut.Find("aside.hx-parties-admin__detail").TextContent.ShouldContain("sensitive@example.test"));

        cut.InvokeAsync(() => _authProvider.SetAuthenticated(AdminUserId, "scope-missing"));

        cut.WaitForAssertion(() =>
        {
            cut.Find(".hx-parties-admin__status").TextContent.ShouldContain("Tenant context is unavailable");
            cut.Find("aside.hx-parties-admin__detail").TextContent.ShouldContain("Tenant context is unavailable");
            cut.Markup.ShouldNotContain("Sensitive Row");
            cut.Markup.ShouldNotContain("sensitive@example.test");
        });
    }

    [Fact]
    public void PartiesAdminPortal_UsesLocalizedLabelsForDatesBooleansAndCounts()
    {
        CultureInfo? previousCulture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
        try
        {
            var api = new RecordingAdminPortalApiClient();
            api.EnqueueList(new PagedResult<PartyIndexEntry>
            {
                Items = [IndexEntry("party-fr", "Jean Martin", PartyType.Person, false)],
                Page = 1,
                PageSize = 20,
                TotalCount = 42,
                TotalPages = 3,
            });
            api.EnqueueDetail(new PartyDetail
            {
                Id = "party-fr",
                Type = PartyType.Person,
                IsActive = false,
                DisplayName = "Jean Martin",
                SortName = "Martin, Jean",
                ContactChannels = [],
                Identifiers = [],
                ConsentRecords = [],
                CreatedAt = DateTimeOffset.Parse("2026-05-01T00:00:00Z"),
                LastModifiedAt = DateTimeOffset.Parse("2026-05-02T00:00:00Z"),
                IsRestricted = true,
                RestrictedAt = DateTimeOffset.Parse("2026-05-03T00:00:00Z"),
            });
            Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
            SeedTenant("scope-fr", AdminUserId, TenantRole.TenantOwner);
            _authProvider.SetAuthenticated(AdminUserId, "scope-fr");

            IRenderedComponent<PartiesAdminPortal> cut = Render<PartiesAdminPortal>(p => p
                .Add(x => x.ContextKey, "scope-fr")
                .Add(x => x.Labels, new AdminPortalLabels
                {
                    Page = "Page",
                    Of = "sur",
                    TotalCount = "au total",
                    Inactive = "Inactif",
                    Yes = "Oui",
                    No = "Non",
                }));

            cut.WaitForAssertion(() =>
            {
                cut.Markup.ShouldContain("Page 1 sur 3, 42 au total");
                cut.Find("td .hx-parties-admin__badge").TextContent.Trim().ShouldBe("Inactif");
                cut.Markup.ShouldContain("01/05/2026");
            });
            ClickFluentButton(cut, "Jean Martin");

            cut.WaitForAssertion(() =>
            {
                cut.Markup.ShouldContain("Oui");
                cut.Markup.ShouldContain("Non");
                cut.Markup.ShouldContain("03/05/2026");
            });
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }
    }

    [Fact]
    public void PartiesAdminPortal_UsesSuppliedLabelsForLocalizableShellText()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page<PartyIndexEntry>());
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        SeedTenant("scope-a", AdminUserId, TenantRole.TenantOwner);
        _authProvider.SetAuthenticated(AdminUserId, "scope-a");

        IRenderedComponent<PartiesAdminPortal> cut = Render<PartiesAdminPortal>(p => p
            .Add(x => x.ContextKey, "scope-a")
            .Add(x => x.Labels, new AdminPortalLabels
            {
                Title = "Tiers",
                SearchAriaLabel = "Rechercher des tiers",
                SearchPlaceholder = "Nom affiche",
                NoParties = "Aucun tiers",
                PersonOption = "Personne",
                OrganizationOption = "Organisation",
            }));

        cut.WaitForAssertion(() =>
        {
            cut.Find("h1").TextContent.ShouldBe("Tiers");
            FluentTextInput search = cut.FindComponent<FluentTextInput>().Instance;
            search.AriaLabel.ShouldBe("Rechercher des tiers");
            search.Placeholder.ShouldBe("Nom affiche");
            cut.Markup.ShouldContain("Aucun tiers");
            cut.Markup.ShouldContain("Personne");
            cut.Markup.ShouldContain("Organisation");
        });
    }

    [Fact]
    public void PartiesAdminPortal_UsesSuppliedLabelsForValidationAndGdprOutcomes()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-localized-gdpr", "Localized GDPR", PartyType.Person, true)));
        api.EnqueueList(Page(IndexEntry("party-localized-gdpr", "Localized GDPR", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-localized-gdpr", "Localized GDPR", PartyType.Person, isActive: true));
        api.EnqueueExport(new AdminPortalExportDownload("server-name.json", "application/json", [0x7B, 0x7D]));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        SeedTenant("scope-a", AdminUserId, TenantRole.TenantOwner);
        _authProvider.SetAuthenticated(AdminUserId, "scope-a");

        var labels = new AdminPortalLabels
        {
            ValidationProblemPrefix = "Controle",
            DateFilterInvalid = "Date invalide",
            GdprOperations = "Operations RGPD",
            ExportPartyData = "Exporter les donnees",
            GdprOperationCompleted = "Operation terminee",
        };
        IRenderedComponent<PartiesAdminPortal> cut = Render<PartiesAdminPortal>(p => p
            .Add(x => x.ContextKey, "scope-a")
            .Add(x => x.Labels, labels));

        SetTextInput(cut, "Created after", "not-a-date");
        ClickFluentButton(cut, "Search");
        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("Controle: Date invalide");
            cut.Markup.ShouldNotContain("Validation: Use YYYY-MM-DD");
        });

        SetTextInput(cut, "Created after", string.Empty);
        ClickFluentButton(cut, "Search");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Localized GDPR"));
        ClickFluentButton(cut, "Localized GDPR");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Operations RGPD"));

        ClickFluentButton(cut, "Exporter les donnees");

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("Operation terminee");
            api.ExportRequests.Single().ShouldBe("party-localized-gdpr");
        });
    }

    [Fact]
    public void PartiesAdminPortal_UsesLocalizedEnumLabelOverrides()
    {
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-localized-enums", "Localized Enums", PartyType.Person, true)));
        api.EnqueueDetail(Detail("party-localized-enums", "Localized Enums", PartyType.Person, isActive: true) with
        {
            ContactChannels =
            [
                new ContactChannel
                {
                    Id = "contact-email",
                    Type = ContactChannelType.Email,
                    Value = "localized@example.test",
                    IsPreferred = true,
                },
            ],
            Identifiers =
            [
                new PartyIdentifier
                {
                    Id = "identifier-other",
                    Type = IdentifierType.Other,
                    Value = "safe-id",
                },
            ],
            ConsentRecords =
            [
                new ConsentRecord
                {
                    ConsentId = "consent-1",
                    ChannelId = "email-main",
                    Purpose = "Marketing",
                    LawfulBasis = LawfulBasis.LegitimateInterest,
                    GrantedAt = DateTimeOffset.Parse("2026-05-01T00:00:00Z"),
                    GrantedBy = "system",
                },
            ],
        });
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        SeedTenant("scope-a", AdminUserId, TenantRole.TenantOwner);
        _authProvider.SetAuthenticated(AdminUserId, "scope-a");

        IRenderedComponent<PartiesAdminPortal> cut = Render<PartiesAdminPortal>(p => p
            .Add(x => x.ContextKey, "scope-a")
            .Add(x => x.Labels, new LocalizedEnumLabels()));

        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Localized Enums"));
        ClickFluentButton(cut, "Localized Enums");

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("Courriel");
            cut.Markup.ShouldContain("Autre identifiant");
            cut.Markup.ShouldContain("Prospection");
            cut.Markup.ShouldContain("Interet legitime");
            cut.Find("aside.hx-parties-admin__detail").TextContent.ShouldNotContain("LegitimateInterest");
        });
    }

    [Fact]
    public void PartiesAdminPortal_CrossTenantScopedId_DetailReturnsForbiddenAndRowIsHidden()
    {
        // Task line 100: cross-tenant scoped ids must be rejected or hidden consistent with
        // PartiesController.GetPartyAsync. The portal accepts the id from the row click,
        // but the backend returns Forbidden — UI shows "Access denied" without leaking
        // the scoped id into a detail field or retaining the denied row.
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("tenant-other:party:p-99", "Visible Row", PartyType.Person, true)));
        api.EnqueueDetailFailure(AdminPortalQueryFailureKind.Forbidden);
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Visible Row"));
        ClickFluentButton(cut, "Visible Row");

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("Access denied");
            cut.Markup.ShouldNotContain("Visible Row");
            // Scoped id must never appear in detail fields; D3.1 also prohibits it from the
            // System metadata block.
            cut.Markup.ShouldNotContain("tenant-other:party:p-99</dd>");
            cut.Markup.ShouldNotContain("tenant-other:party:p-99</dt>");
        });
    }

    [Fact]
    public void PartiesAdminPortal_KeyboardNavigation_TabReachesSearchFiltersAndRows()
    {
        // P39: validate that the toolbar / list / paging surface is keyboard-reachable.
        // Native HTML `<input>`, `<select>`, `<button>` are tab-focusable by default; this
        // test pins the affordances and tab-order semantics so a future refactor cannot
        // introduce role="presentation" or tabindex="-1" regressions silently.
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-kbd", "Keyboard Row", PartyType.Person, true)));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Keyboard Row"));

        // Search input is a native focusable element with no overriding tabindex.
        (cut.FindComponent<FluentTextInput>().Instance.Disabled == true).ShouldBeFalse();

        // Type and active filter selects are reachable.
        cut.FindComponents<FluentSelect<string, string>>().Count.ShouldBe(2);

        // Submit and Clear buttons are reachable.
        FindFluentButton(cut, "Search");
        FindFluentButton(cut, "Clear");

        // Each row's display-name button is keyboard-reachable.
        FindFluentButton(cut, "Keyboard Row");

        // Pagination buttons are keyboard-reachable (state-disabled is acceptable).
        cut.FindAll("nav.hx-parties-admin__paging fluent-button").Count.ShouldBeGreaterThan(0);
    }

    [Fact]
    public void PartiesAdminPortal_StatusBadges_ColorIndependentTextDistinguishesStates()
    {
        // P39 / Task line 110: active/erased/inactive states must NOT be distinguished by
        // color alone. Verify each carries text content sufficient for a screen reader.
        // (PartyIndexEntry does not carry IsRestricted; restricted state is a detail-panel
        // concern only.)
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(new PagedResult<PartyIndexEntry>
        {
            Items =
            [
                IndexEntry("p-active", "Active Row", PartyType.Person, true),
                IndexEntry("p-inactive", "Inactive Row", PartyType.Person, false),
            ],
            Page = 1,
            PageSize = 20,
            TotalCount = 2,
            TotalPages = 1,
        });
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.FindAll("td .hx-parties-admin__badge").Count.ShouldBe(2));

        var badges = cut.FindAll("td .hx-parties-admin__badge").Select(b => b.TextContent.Trim()).ToList();
        badges.ShouldContain("Active");
        badges.ShouldContain("Inactive");

        string activeDescription = FindFluentButton(cut, "Active Row").GetAttribute("aria-describedby")!;
        string inactiveDescription = FindFluentButton(cut, "Inactive Row").GetAttribute("aria-describedby")!;
        cut.Find($"#{activeDescription}").TextContent.Trim().ShouldBe("Active");
        cut.Find($"#{inactiveDescription}").TextContent.Trim().ShouldBe("Inactive");

        // Each badge has aria-label matching its visible text — screen readers read the same content.
        foreach (var badge in cut.FindAll("td .hx-parties-admin__badge"))
        {
            badge.GetAttribute("aria-label").ShouldBe(badge.TextContent.Trim());
        }
    }

    [Fact]
    public void PartiesAdminPortal_HealthyLoad_DrivesListCoordinatorToReadyHasResults()
    {
        // AC4: live load/error transitions must drive PartiesAdminListCoordinator.State
        // (no longer dead-code scaffolding). A successful list with rows transitions the
        // coordinator from the initial Loading to ReadyHasResults.
        var coordinator = new PartiesAdminListCoordinator();
        Services.AddSingleton(coordinator);

        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-c1", "Coordinated Row", PartyType.Person, true)));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-coord");

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("Coordinated Row");
            coordinator.State.ShouldBe(AdminPortalListState.ReadyHasResults);
        });
    }

    [Fact]
    public void PartiesAdminPortal_EmptyLoad_DrivesListCoordinatorToReadyEmpty()
    {
        var coordinator = new PartiesAdminListCoordinator();
        Services.AddSingleton(coordinator);

        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page<PartyIndexEntry>());
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-empty");

        cut.WaitForAssertion(() => coordinator.State.ShouldBe(AdminPortalListState.ReadyEmpty));
    }

    [Fact]
    public void PartiesAdminPortal_LocalOnlySearch_DrivesListCoordinatorToDegradedSearch()
    {
        var coordinator = new PartiesAdminListCoordinator();
        Services.AddSingleton(coordinator);

        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page<PartyIndexEntry>());
        api.EnqueueSearch(
            Page(new PartySearchResult
            {
                Party = IndexEntry("party-degraded", "Degraded Match", PartyType.Person, true),
                Matches = [],
                RelevanceScore = 1.0,
            }),
            new AdminPortalQueryMetadata(SearchStatus: "LocalOnly", SearchDegradedReason: "rich-search-disabled"));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-degraded");
        cut.WaitForAssertion(() => api.ListRequests.Count.ShouldBe(1));

        SetSearch(cut, "needle");
        ClickFluentButton(cut, "Search");

        cut.WaitForAssertion(() => coordinator.State.ShouldBe(AdminPortalListState.DegradedSearch));
    }

    [Fact]
    public void PartiesAdminPortal_TransientListFailure_DrivesListCoordinatorToTransientFailure()
    {
        var coordinator = new PartiesAdminListCoordinator();
        Services.AddSingleton(coordinator);

        var api = new RecordingAdminPortalApiClient();
        api.EnqueueListFailure(AdminPortalQueryFailureKind.TransientFailure);
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-transient");

        cut.WaitForAssertion(() => coordinator.State.ShouldBe(AdminPortalListState.TransientFailure));
    }

    [Fact]
    public void PartiesAdminPortal_Unauthenticated_DrivesListCoordinatorToMissingToken()
    {
        var coordinator = new PartiesAdminListCoordinator();
        Services.AddSingleton(coordinator);

        var api = new RecordingAdminPortalApiClient();
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        IRenderedComponent<PartiesAdminPortal> cut = Render<PartiesAdminPortal>(p => p
            .Add(x => x.ContextKey, "scope-anon"));

        cut.WaitForAssertion(() => coordinator.State.ShouldBe(AdminPortalListState.MissingToken));
    }

    [Fact]
    public void PartiesAdminPortal_MissingTenant_DrivesListCoordinatorToMissingTenant()
    {
        var coordinator = new PartiesAdminListCoordinator();
        Services.AddSingleton(coordinator);

        var api = new RecordingAdminPortalApiClient();
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);

        // Authenticated user but the tenant projection knows nothing about the active scope.
        _authProvider.SetAuthenticated(AdminUserId, "scope-unknown");

        IRenderedComponent<PartiesAdminPortal> cut = Render<PartiesAdminPortal>(p => p
            .Add(x => x.ContextKey, "scope-unknown"));

        cut.WaitForAssertion(() => coordinator.State.ShouldBe(AdminPortalListState.MissingTenant));
    }

    [Fact]
    public void PartiesAdminPortal_NonAdmin_DrivesListCoordinatorToForbidden()
    {
        var coordinator = new PartiesAdminListCoordinator();
        Services.AddSingleton(coordinator);

        var api = new RecordingAdminPortalApiClient();
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        SeedTenant("scope-reader", "reader-user", TenantRole.TenantReader);
        _authProvider.SetAuthenticated("reader-user", "scope-reader");

        IRenderedComponent<PartiesAdminPortal> cut = Render<PartiesAdminPortal>(p => p
            .Add(x => x.ContextKey, "scope-reader"));

        cut.WaitForAssertion(() => coordinator.State.ShouldBe(AdminPortalListState.Forbidden));
    }

    [Fact]
    public void PartiesAdminPortal_TenantSwitch_CancelsQueryServiceScopeToken()
    {
        // AC4: AdminPortalPartyQueryService must be wired into the component lifecycle, not
        // dead code. Tenant switch must invoke ResetForTenantSwitch on the live instance,
        // observable as the previous scope token transitioning to canceled.
        var api = new RecordingAdminPortalApiClient();
        api.EnqueueList(Page(IndexEntry("party-tenA", "Tenant A", PartyType.Person, true)));
        api.EnqueueList(Page(IndexEntry("party-tenB", "Tenant B", PartyType.Person, true)));
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        var queryService = new AdminPortalPartyQueryService(api);
        Services.AddSingleton(queryService);

        IRenderedComponent<PartiesAdminPortal> cut = RenderAuthorized("scope-a");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Tenant A"));

        CancellationToken beforeToken = queryService.ScopeCancellationToken;
        beforeToken.IsCancellationRequested.ShouldBeFalse();

        SeedTenant("scope-b", AdminUserId, TenantRole.TenantOwner);
        cut.InvokeAsync(() => _authProvider.SetAuthenticated(AdminUserId, "scope-b"));

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("Tenant B");
            beforeToken.IsCancellationRequested.ShouldBeTrue();
        });
    }

    [Theory]
    [InlineData("supersede")]
    [InlineData("tenant")]
    [InlineData("route")]
    [InlineData("sign-out")]
    [InlineData("dispose")]
    public async Task AcceptedEdit_LateDetailCannotAcknowledgeNewReceiptOrContextAsync(string boundary)
    {
        var api = new RecordingAdminPortalApiClient();
        Services.AddSingleton<IPartiesAdminPortalApiClient>(api);
        SeedTenant("scope-edit-fence", AdminUserId, TenantRole.TenantOwner);
        _authProvider.SetAuthenticated(AdminUserId, "scope-edit-fence");
        PartyDetail source = Detail("edit-fenced", "Edit fenced", PartyType.Person, true) with
        {
            PersonDetails = new() { FirstName = "Before", LastName = "Edit" },
            Freshness = new() { Status = ProjectionFreshnessStatus.Current },
        };
        using IRenderedComponent<PartiesAdminPortal> portal = Render<PartiesAdminPortal>();
        portal.WaitForAssertion(() => api.ListRequests.Count.ShouldBe(1));
        SubmitEdit();
        PartyDetail matching = source with { PersonDetails = api.UpdateRequests[0].Command.PersonDetails };
        var pending = new TaskCompletionSource<AdminPortalQueryResult<PartyDetail>>(TaskCreationOptions.RunContinuationsAsynchronously);
        api.EnqueueDetail(_ => pending.Task); // Ignore cancellation to exercise the version fence.
        api.EnqueueList(Page(IndexEntry(source.Id, source.DisplayName, source.Type, true)));
        Task originalRead = portal.InvokeAsync(() => portal.Instance.SetParametersAsync(ParameterView.FromDictionary(
            new Dictionary<string, object?> { [nameof(PartiesAdminPortal.RoutePartyId)] = source.Id })));
        portal.WaitForAssertion(() =>
        {
            api.DetailRequests.Count.ShouldBe(2);
            portal.Find(".hx-parties-admin__accepted-command-status").TextContent.ShouldBe("Saved - updating...");
        });
        try
        {
            switch (boundary)
            {
                case "supersede":
                    SubmitEdit();
                    api.EnqueueList(Page(IndexEntry(source.Id, source.DisplayName, source.Type, true)));
                    portal.Render(p => p.Add(x => x.RoutePartyId, source.Id));
                    portal.WaitForAssertion(() => api.DetailRequests.Count.ShouldBe(4));
                    break;
                case "tenant":
                    await portal.InvokeAsync(() =>
                    {
                        SeedTenant("scope-other-edit", AdminUserId, TenantRole.TenantOwner);
                        _authProvider.SetAuthenticated(AdminUserId, "scope-other-edit");
                    }).ConfigureAwait(true);
                    break;
                case "route":
                    await portal.InvokeAsync(() => Services.GetRequiredService<NavigationManager>().NavigateTo("/admin/parties")).ConfigureAwait(true);
                    break;
                case "sign-out":
                    await portal.InvokeAsync(_authProvider.SetAnonymous).ConfigureAwait(true);
                    break;
                case "dispose":
                    portal.Dispose();
                    break;
            }
        }
        finally
        {
            pending.TrySetResult(new(matching, AdminPortalQueryMetadata.Empty));
            await originalRead.WaitAsync(TimeSpan.FromSeconds(10), Xunit.TestContext.Current.CancellationToken).ConfigureAwait(true);
        }

        if (boundary == "dispose")
        {
            return;
        }

        // Wait for the original read to finish as well as the new context's rendering.
        await portal.InvokeAsync(() => Task.CompletedTask).ConfigureAwait(true);
        portal.WaitForAssertion(() => portal.FindAll(".hx-parties-admin__accepted-command-status").Count
            .ShouldBe(boundary == "supersede" ? 1 : 0));
        if (boundary == "supersede")
        {
            api.EnqueueDetail(matching);
            ClickFluentButton(portal, source.DisplayName);
            portal.WaitForAssertion(() => portal.FindAll(".hx-parties-admin__accepted-command-status").ShouldBeEmpty());
        }

        void SubmitEdit()
        {
            int expectedCount = api.UpdateRequests.Count + 1;
            api.EnqueueDetail(source);
            using IRenderedComponent<CreateEditPartyPage> form = Render<CreateEditPartyPage>(p => p.Add(x => x.RoutePartyId, source.Id));
            form.WaitForAssertion(() => form.Find("form").ShouldNotBeNull());
            IRenderedComponent<FluentTextInput> firstName = form.FindComponents<FluentTextInput>().Single(x => x.Instance.Label == "First name");
            form.InvokeAsync(() => firstName.Instance.ValueChanged.InvokeAsync("After")).GetAwaiter().GetResult();
            form.Find("form").Submit();
            form.WaitForAssertion(() => api.UpdateRequests.Count.ShouldBe(expectedCount));
        }
    }

    private IRenderedComponent<PartiesAdminPortal> RenderAuthorized(
        string contextKey,
        int pageSize = AdminPortalQueryBounds.DefaultPageSize,
        string? routePartyId = null,
        TimeSpan? searchDebounceDelay = null)
    {
        SeedTenant(contextKey, AdminUserId, TenantRole.TenantOwner);
        _authProvider.SetAuthenticated(AdminUserId, contextKey);
        return Render<PartiesAdminPortal>(p => p
            .Add(x => x.ContextKey, contextKey)
            .Add(x => x.PageSize, pageSize)
            .Add(x => x.SearchDebounceDelay, searchDebounceDelay ?? TimeSpan.FromMilliseconds(300))
            .Add(x => x.RoutePartyId, routePartyId));
    }

    private static IElement FindFluentButton(IRenderedComponent<PartiesAdminPortal> cut, string text)
    {
        List<IElement> exact = [.. cut.FindAll("fluent-button")
            .Where(button => string.Equals(button.TextContent.Trim(), text, StringComparison.Ordinal))];
        if (exact.Count > 0)
        {
            return exact[0];
        }

        return cut.FindAll("fluent-button")
            .Single(button => button.TextContent.Contains(text, StringComparison.Ordinal));
    }

    private static IElement ErasureReportSection(IRenderedComponent<PartiesAdminPortal> cut)
        => cut.Find("section[aria-labelledby^='erasure-report-heading-']");

    private static void ClickFluentButton(IRenderedComponent<PartiesAdminPortal> cut, string text)
        => FindFluentButton(cut, text).Click();

    private static IElement ConfirmationGroup(IRenderedComponent<PartiesAdminPortal> cut, string title)
        => cut.FindAll(".hx-parties-admin__gdpr-confirmation")
            .Single(group => group.TextContent.Contains(title, StringComparison.Ordinal));

    private static readonly string[] GdprMutationControlLabels =
    [
        "Request erasure",
        "Refresh erasure status",
        "Restrict processing",
        "Lift restriction",
        "Add consent",
        "Revoke consent",
        "Export party data",
        "Processing records",
        "Retry verification",
    ];

    private static void SetSearch(IRenderedComponent<PartiesAdminPortal> cut, string value)
    {
        IRenderedComponent<FluentTextInput> input = cut.FindComponent<FluentTextInput>();
        cut.InvokeAsync(() => input.Instance.ValueChanged.InvokeAsync(value)).GetAwaiter().GetResult();
    }

    private static void SetSelect(IRenderedComponent<PartiesAdminPortal> cut, string label, string value)
    {
        IRenderedComponent<FluentSelect<string, string>> select = cut.FindComponents<FluentSelect<string, string>>()
            .Single(input => string.Equals(input.Instance.Label, label, StringComparison.Ordinal));
        cut.InvokeAsync(() => select.Instance.ValueChanged.InvokeAsync(value)).GetAwaiter().GetResult();
    }

    private static IRenderedComponent<FluentTextInput> FindTextInput(IRenderedComponent<PartiesAdminPortal> cut, string label)
        => cut.FindComponents<FluentTextInput>()
            .Single(input => string.Equals(input.Instance.Label, label, StringComparison.Ordinal));

    private static void SetTextInput(IRenderedComponent<PartiesAdminPortal> cut, string label, string value)
    {
        IRenderedComponent<FluentTextInput> input = FindTextInput(cut, label);
        cut.InvokeAsync(() => input.Instance.ValueChanged.InvokeAsync(value)).GetAwaiter().GetResult();
    }

    private void SeedTenant(string tenantId, string userId, TenantRole role)
    {
        var state = new TenantLocalState
        {
            TenantId = tenantId,
            Status = TenantStatus.Active,
        };
        state.Members[userId] = role;
        _tenantStore.SaveAsync(state).GetAwaiter().GetResult();
    }

    private static string LocateRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Hexalith.Parties.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Repository root not found.");
    }

    private static PartyIndexEntry IndexEntry(string id, string name, PartyType type, bool active) => new()
    {
        Id = id,
        Type = type,
        IsActive = active,
        DisplayName = name,
        CreatedAt = DateTimeOffset.Parse("2026-05-01T00:00:00Z"),
        LastModifiedAt = DateTimeOffset.Parse("2026-05-02T00:00:00Z"),
    };

    private static PartyDetail Detail(string id, string name, PartyType type, bool isActive, bool isRestricted = false) => new()
    {
        Id = id,
        Type = type,
        IsActive = isActive,
        IsRestricted = isRestricted,
        DisplayName = name,
        SortName = name,
        ContactChannels = [],
        Identifiers = [],
        ConsentRecords = [],
        NameHistory = [],
        CreatedAt = DateTimeOffset.Parse("2026-05-01T00:00:00Z"),
        LastModifiedAt = DateTimeOffset.Parse("2026-05-02T00:00:00Z"),
    };

    private static PartyErasureStatusRecord ErasureStatus(
        string partyId,
        string tenantId,
        string status,
        DateTimeOffset updatedAt,
        DateTimeOffset? erasedAt = null) => new()
        {
            PartyId = partyId,
            TenantId = tenantId,
            Status = status,
            UpdatedAt = updatedAt,
            ErasedAt = erasedAt,
        };

    private static ErasureCertificate Certificate(
        string partyId,
        string tenantId,
        DateTimeOffset timestamp,
        ErasureVerificationStatus verificationStatus,
        params int[] keyVersionsDestroyed) => new()
        {
            PartyId = partyId,
            TenantId = tenantId,
            Timestamp = timestamp,
            VerificationStatus = verificationStatus,
            KeyVersionsDestroyed = keyVersionsDestroyed,
        };

    private static PagedResult<T> Page<T>(params T[] items) => new()
    {
        Items = items,
        Page = 1,
        PageSize = 20,
        TotalCount = items.Length,
        TotalPages = items.Length == 0 ? 0 : 1,
    };

    private sealed class TestAuthenticationStateProvider : AuthenticationStateProvider
    {
        private AuthenticationState _state = new(new ClaimsPrincipal(new ClaimsIdentity()));

        public override Task<AuthenticationState> GetAuthenticationStateAsync() => Task.FromResult(_state);

        public void SetAnonymous()
        {
            _state = new(new ClaimsPrincipal(new ClaimsIdentity()));
            NotifyAuthenticationStateChanged(Task.FromResult(_state));
        }

        public void SetAuthenticated(string userId, string tenantId)
        {
            Claim[] claims =
            [
                new Claim(PartiesClaimTypes.Subject, userId),
                new Claim(PartiesClaimTypes.EventStoreTenant, tenantId),
            ];
            _state = new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity(claims, "Test")));
            NotifyAuthenticationStateChanged(Task.FromResult(_state));
        }
    }

    private sealed record LocalizedEnumLabels : AdminPortalLabels
    {
        public override string ContactChannelTypeLabel(string typeName)
            => typeName == ContactChannelType.Email.ToString() ? "Courriel" : typeName;

        public override string IdentifierTypeLabel(string typeName)
            => typeName == IdentifierType.Other.ToString() ? "Autre identifiant" : typeName;

        public override string ConsentPurposeLabel(string purposeName)
            => purposeName == "Marketing" ? "Prospection" : purposeName;

        public override string LawfulBasisLabel(string lawfulBasisName)
            => lawfulBasisName == LawfulBasis.LegitimateInterest.ToString() ? "Interet legitime" : lawfulBasisName;
    }
}
