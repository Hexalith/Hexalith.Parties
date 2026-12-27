using Bunit;

using Hexalith.Parties.ConsumerPortal.Components;
using Hexalith.Parties.ConsumerPortal.Services;
using Hexalith.Parties.Contracts.Models;

using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.FluentUI.AspNetCore.Components;
using Microsoft.JSInterop;

using Shouldly;

namespace Hexalith.Parties.ConsumerPortal.Tests.Components;

public sealed class MyPrivacyPageTests : ConsumerPortalBunitContext
{
    public MyPrivacyPageTests()
    {
        Services.AddFluentUIComponents();
        Services.TryAddSingleton<IConsumerPrivacyErasureClient>(new QueuePrivacyErasureClient());
        Services.TryAddSingleton<IConsumerPrivacyProcessingClient>(new QueuePrivacyProcessingClient());
        JSInterop.SetupVoid("HexalithPartiesConsumerPortal.downloadJson", _ => true);
    }

    [Theory]
    [InlineData("Static", false)]
    [InlineData("Server", true)]
    public void MyPrivacyPage_RendererInteractivity_GatesErasureRequest(string rendererName, bool isInteractive)
    {
        PageRenderer = new RendererInfo(rendererName, isInteractive);
        var erasure = new QueuePrivacyErasureClient();
        Services.AddSingleton<IConsumerPrivacyExportClient>(new QueuePrivacyExportClient());
        Services.Replace(ServiceDescriptor.Singleton<IConsumerPrivacyErasureClient>(erasure));

        IRenderedComponent<MyPrivacyPage> cut = Render<MyPrivacyPage>();

        cut.WaitForAssertion(() =>
        {
            AngleSharp.Dom.IElement request = cut.FindAll("fluent-button")
                .Single(button => button.TextContent.Contains("Delete my data", StringComparison.Ordinal));
            request.HasAttribute("disabled").ShouldBe(!isInteractive);
            request.GetAttribute("aria-disabled").ShouldBe(isInteractive ? "false" : "true");
        });
        cut.FindAll("[role='dialog']").Count.ShouldBe(0);
        erasure.RequestCount.ShouldBe(0);
    }

    [Theory]
    [InlineData("Static", false)]
    [InlineData("Server", true)]
    public async Task MyPrivacyPage_RendererInteractivity_GatesExportDownloadAndCancelDeletionAsync(string rendererName, bool isInteractive)
    {
        PageRenderer = new RendererInfo(rendererName, isInteractive);
        var export = new QueuePrivacyExportClient();
        var erasure = new QueuePrivacyErasureClient(status: _ => Task.FromResult(new ConsumerPrivacyErasureResult(
            ConsumerPrivacyErasureOutcome.Pending,
            ConsumerPrivacyErasureState.ErasurePending,
            CanCancel: true)));
        Services.AddSingleton<IConsumerPrivacyExportClient>(export);
        Services.Replace(ServiceDescriptor.Singleton<IConsumerPrivacyErasureClient>(erasure));

        IRenderedComponent<MyPrivacyPage> cut = Render<MyPrivacyPage>();

        // Prerendered markup has no Blazor listener until the circuit renders interactively; a click there would be lost.
        cut.WaitForAssertion(() =>
        {
            ShouldBeGated(cut, "Export my data", isInteractive);
            ShouldBeGated(cut, "Cancel deletion request", isInteractive);
        });
        export.CallCount.ShouldBe(0);
        erasure.CancelCount.ShouldBe(0);

        // A page offers Download only after an export, so reach it through the export action's own callback and
        // observe its gate under the same renderer.
        IRenderedComponent<FluentButton> prepare = cut.FindComponents<FluentButton>()
            .Single(button => button.Markup.Contains("Export my data", StringComparison.Ordinal));
        await cut.InvokeAsync(() => prepare.Instance.OnClick.InvokeAsync(new MouseEventArgs())).ConfigureAwait(true);

        cut.WaitForAssertion(() => ShouldBeGated(cut, "Download JSON", isInteractive));
        export.CallCount.ShouldBe(1);
        JSInterop.Invocations.ShouldNotContain(invocation => invocation.Identifier == "HexalithPartiesConsumerPortal.downloadJson");
        erasure.CancelCount.ShouldBe(0);

        static void ShouldBeGated(IRenderedComponent<MyPrivacyPage> page, string action, bool interactive)
        {
            AngleSharp.Dom.IElement button = page.FindAll("fluent-button")
                .Single(item => item.TextContent.Trim() == action);
            button.HasAttribute("disabled").ShouldBe(!interactive);
            button.GetAttribute("aria-disabled").ShouldBe(interactive ? "false" : "true");
        }
    }

    [Fact]
    public void MyPrivacyPage_InitialRender_ReplacesPlaceholderWithExportAction()
    {
        Services.AddSingleton<IConsumerPrivacyExportClient>(new QueuePrivacyExportClient());

        IRenderedComponent<MyPrivacyPage> cut = Render<MyPrivacyPage>();

        cut.FindComponents<FluentAccordion>().Count.ShouldBe(1);
        cut.FindComponents<FluentAccordionItem>().Count.ShouldBe(3);
        cut.FindComponents<FluentAccordionItem>().All(static item => item.Instance.Expanded).ShouldBeTrue();
        cut.Markup.ShouldContain("Export my data");
        cut.Markup.ShouldContain("Delete my data");
        cut.Markup.ShouldContain("right to erasure");
        cut.Markup.ShouldContain("Machine-readable JSON");
        cut.Markup.ShouldNotContain("ConsumerRouteShell");
        cut.FindAll("[role='status'][aria-live='polite']")
            .Count(node => node.TextContent.Contains("Ready to prepare your export.", StringComparison.Ordinal))
            .ShouldBe(1);
        cut.FindAll("[role='status'][aria-live='polite']")
            .Count(node => node.TextContent.Contains("No processing records are available", StringComparison.Ordinal))
            .ShouldBe(1);
    }

    [Fact]
    public void MyPrivacyPage_ProcessingLoading_KeepsExportAndErasureSectionsVisible()
    {
        var pending = new TaskCompletionSource<ConsumerPrivacyProcessingResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        Services.AddSingleton<IConsumerPrivacyExportClient>(new QueuePrivacyExportClient());
        Services.Replace(ServiceDescriptor.Singleton<IConsumerPrivacyProcessingClient>(
            new QueuePrivacyProcessingClient(_ => pending.Task)));

        IRenderedComponent<MyPrivacyPage> cut = Render<MyPrivacyPage>();

        cut.Markup.ShouldContain("Loading processing summary.");
        cut.Markup.ShouldContain("Export my data");
        cut.Markup.ShouldContain("Delete my data");
    }

    [Fact]
    public void MyPrivacyPage_ProcessingRecords_RenderSafeRowsAndConsentLink()
    {
        Services.AddSingleton<IConsumerPrivacyExportClient>(new QueuePrivacyExportClient());
        Services.Replace(ServiceDescriptor.Singleton<IConsumerPrivacyProcessingClient>(new QueuePrivacyProcessingClient(_ =>
            Task.FromResult(ConsumerPrivacyProcessingResult.FromRecords(
            [
                new ConsumerPrivacyProcessingRecord(
                    ConsumerPrivacyProcessingCategory.DataRead,
                    ConsumerPrivacyProcessingRecordOutcome.Completed,
                    new DateTimeOffset(2026, 6, 10, 10, 0, 0, TimeSpan.Zero),
                    "Bounded GDPR operation record"),
            ])))));

        IRenderedComponent<MyPrivacyPage> cut = Render<MyPrivacyPage>();

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("What we process about you");
            cut.Markup.ShouldContain("Bounded GDPR operation record");
            cut.Markup.ShouldContain("Data read");
            cut.Markup.ShouldContain("Completed");
            cut.Markup.ShouldContain("Processing summary is current.");
            cut.Find("a[href='/me/consent']").TextContent.ShouldContain("Manage all consent");
            cut.Markup.ShouldNotContain("party-bound-001", Case.Sensitive);
            cut.Markup.ShouldNotContain("tenant-secret", Case.Sensitive);
            cut.Markup.ShouldNotContain("admin-e2e", Case.Sensitive);
            cut.Markup.ShouldNotContain("corr-gdpr-e2e", Case.Sensitive);
        });
    }

    [Theory]
    [InlineData(ConsumerPrivacyProcessingOutcome.TransientFailure, "Try again in a moment.")]
    [InlineData(ConsumerPrivacyProcessingOutcome.Forbidden, "can't confirm your account binding")]
    public void MyPrivacyPage_ProcessingFailure_UsesBoundedAlertAndKeepsOtherSectionsVisible(
        ConsumerPrivacyProcessingOutcome outcome,
        string expectedCopy)
    {
        Services.AddSingleton<IConsumerPrivacyExportClient>(new QueuePrivacyExportClient());
        Services.Replace(ServiceDescriptor.Singleton<IConsumerPrivacyProcessingClient>(new QueuePrivacyProcessingClient(_ =>
            Task.FromResult(ConsumerPrivacyProcessingResult.Failure(outcome)))));

        IRenderedComponent<MyPrivacyPage> cut = Render<MyPrivacyPage>();

        cut.WaitForAssertion(() =>
        {
            cut.Find("[role='alert']").TextContent.ShouldContain(expectedCopy);
            cut.Markup.ShouldContain("Export my data");
            cut.Markup.ShouldContain("Delete my data");
            cut.Markup.ShouldNotContain("ProblemDetails", Case.Sensitive);
            cut.Markup.ShouldNotContain("party-", Case.Sensitive);
            cut.Markup.ShouldNotContain("correlation", Case.Insensitive);
        });
    }

    [Fact]
    public void MyPrivacyPage_ErasedSelfStillShowsProcessingRecords()
    {
        Services.AddSingleton<IConsumerPrivacyExportClient>(new QueuePrivacyExportClient());
        Services.Replace(ServiceDescriptor.Singleton<IConsumerPrivacyErasureClient>(new QueuePrivacyErasureClient(
            status: _ => Task.FromResult(new ConsumerPrivacyErasureResult(
                ConsumerPrivacyErasureOutcome.Permanent,
                ConsumerPrivacyErasureState.Erased,
                CanCancel: false)))));
        Services.Replace(ServiceDescriptor.Singleton<IConsumerPrivacyProcessingClient>(new QueuePrivacyProcessingClient(_ =>
            Task.FromResult(ConsumerPrivacyProcessingResult.FromRecords(
            [
                new ConsumerPrivacyProcessingRecord(
                    ConsumerPrivacyProcessingCategory.Erasure,
                    ConsumerPrivacyProcessingRecordOutcome.Completed,
                    new DateTimeOffset(2026, 6, 10, 10, 0, 0, TimeSpan.Zero),
                    "Bounded GDPR operation record"),
            ])))));

        IRenderedComponent<MyPrivacyPage> cut = Render<MyPrivacyPage>();

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("Once it's done, it's permanent - we can't undo it.");
            cut.Markup.ShouldContain("Bounded GDPR operation record");
        });
    }

    [Fact]
    public void MyPrivacyPage_DeleteMyData_UsesInAppConfirmationWithoutTypedPii()
    {
        var erasure = new QueuePrivacyErasureClient();
        Services.AddSingleton<IConsumerPrivacyExportClient>(new QueuePrivacyExportClient());
        Services.Replace(ServiceDescriptor.Singleton<IConsumerPrivacyErasureClient>(erasure));
        IRenderedComponent<MyPrivacyPage> cut = Render<MyPrivacyPage>();

        ClickFluentButton(cut, "Delete my data");

        cut.Find("[role='dialog']").TextContent.ShouldContain("Confirm deletion request");
        cut.Find("[role='dialog']").TextContent.ShouldContain("You can cancel until deletion begins");
        cut.Markup.ShouldNotContain("prompt", Case.Insensitive);
        cut.Markup.ShouldNotContain("confirm(", Case.Insensitive);
        cut.Markup.ShouldNotContain("display name", Case.Insensitive);
        cut.Markup.ShouldNotContain("email", Case.Insensitive);
        erasure.RequestCount.ShouldBe(0);
    }

    [Fact]
    public void MyPrivacyPage_RequestAccepted_ShowsCancellableCopyAndCancelAction()
    {
        var erasure = new QueuePrivacyErasureClient(
            status: _ => Task.FromResult(ConsumerPrivacyErasureResult.Active()),
            request: _ => Task.FromResult(new ConsumerPrivacyErasureResult(
                ConsumerPrivacyErasureOutcome.Pending,
                ConsumerPrivacyErasureState.ErasurePending,
                CanCancel: true)));
        Services.AddSingleton<IConsumerPrivacyExportClient>(new QueuePrivacyExportClient());
        Services.Replace(ServiceDescriptor.Singleton<IConsumerPrivacyErasureClient>(erasure));
        IRenderedComponent<MyPrivacyPage> cut = Render<MyPrivacyPage>();

        ClickFluentButton(cut, "Delete my data");
        ClickFluentButton(cut, "Confirm delete my data");

        cut.WaitForAssertion(() =>
        {
            erasure.RequestCount.ShouldBe(1);
            cut.Markup.ShouldContain("You can cancel until deletion begins");
            cut.FindAll("[role='status'][aria-live='polite']")
                .Count(node => node.TextContent.Contains("Deletion requested.", StringComparison.Ordinal))
                .ShouldBe(1);
            cut.Markup.ShouldContain("Cancel deletion request");
        });
    }

    [Fact]
    public void MyPrivacyPage_CancelAccepted_ReconcilesToAuthoritativeStatus()
    {
        var erasure = new QueuePrivacyErasureClient(
            status: _ => Task.FromResult(new ConsumerPrivacyErasureResult(
                ConsumerPrivacyErasureOutcome.Pending,
                ConsumerPrivacyErasureState.ErasurePending,
                CanCancel: true)),
            cancel: _ => Task.FromResult(ConsumerPrivacyErasureResult.Active()));
        Services.AddSingleton<IConsumerPrivacyExportClient>(new QueuePrivacyExportClient());
        Services.Replace(ServiceDescriptor.Singleton<IConsumerPrivacyErasureClient>(erasure));
        IRenderedComponent<MyPrivacyPage> cut = Render<MyPrivacyPage>();
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Cancel deletion request"));

        ClickFluentButton(cut, "Cancel deletion request");

        cut.WaitForAssertion(() =>
        {
            erasure.CancelCount.ShouldBe(1);
            cut.Markup.ShouldContain("No deletion request is active.");
            cut.Markup.ShouldContain("Delete my data");
        });
    }

    [Theory]
    [InlineData(ConsumerPrivacyErasureState.ErasureInProgress)]
    [InlineData(ConsumerPrivacyErasureState.KeyDestroyed)]
    [InlineData(ConsumerPrivacyErasureState.VerificationInProgress)]
    [InlineData(ConsumerPrivacyErasureState.Verified)]
    public void MyPrivacyPage_DeletionStarted_DisablesCancelWithNeutralCopy(ConsumerPrivacyErasureState state)
    {
        Services.AddSingleton<IConsumerPrivacyExportClient>(new QueuePrivacyExportClient());
        Services.Replace(ServiceDescriptor.Singleton<IConsumerPrivacyErasureClient>(new QueuePrivacyErasureClient(
            status: _ => Task.FromResult(new ConsumerPrivacyErasureResult(
                ConsumerPrivacyErasureOutcome.Pending,
                state,
                CanCancel: false)))));

        IRenderedComponent<MyPrivacyPage> cut = Render<MyPrivacyPage>();

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("Deletion has begun. Cancellation is no longer available.");
            cut.Markup.ShouldContain("Cancellation is unavailable after deletion begins.");
            cut.Markup.ShouldNotContain("succeeded", Case.Insensitive);
        });
    }

    [Fact]
    public void MyPrivacyPage_ErasedState_StatesPermanentAndDoesNotShowCancel()
    {
        Services.AddSingleton<IConsumerPrivacyExportClient>(new QueuePrivacyExportClient());
        Services.Replace(ServiceDescriptor.Singleton<IConsumerPrivacyErasureClient>(new QueuePrivacyErasureClient(
            status: _ => Task.FromResult(new ConsumerPrivacyErasureResult(
                ConsumerPrivacyErasureOutcome.Permanent,
                ConsumerPrivacyErasureState.Erased,
                CanCancel: false)))));

        IRenderedComponent<MyPrivacyPage> cut = Render<MyPrivacyPage>();

        cut.WaitForAssertion(() =>
        {
            cut.Markup.ShouldContain("Once it's done, it's permanent - we can't undo it.");
            cut.Markup.ShouldNotContain("Cancel deletion request");
        });
    }

    [Fact]
    public void MyPrivacyPage_ErasureFailures_UseBoundedPiiFreeAlertAndKeepExportVisible()
    {
        Services.AddSingleton<IConsumerPrivacyExportClient>(new QueuePrivacyExportClient());
        Services.Replace(ServiceDescriptor.Singleton<IConsumerPrivacyErasureClient>(new QueuePrivacyErasureClient(
            request: _ => Task.FromResult(ConsumerPrivacyErasureResult.Failure(ConsumerPrivacyErasureOutcome.Rejected)))));
        IRenderedComponent<MyPrivacyPage> cut = Render<MyPrivacyPage>();

        ClickFluentButton(cut, "Delete my data");
        ClickFluentButton(cut, "Confirm delete my data");

        cut.WaitForAssertion(() =>
        {
            cut.Find("[role='alert']").TextContent.ShouldContain("Deletion has already begun or cannot be changed right now.");
            cut.Markup.ShouldContain("Export my data");
            cut.Markup.ShouldNotContain("party-", Case.Sensitive);
            cut.Markup.ShouldNotContain("tenant", Case.Insensitive);
            cut.Markup.ShouldNotContain("correlation", Case.Insensitive);
            cut.Markup.ShouldNotContain("within 30 days", Case.Insensitive);
        });
    }

    [Fact]
    public void MyPrivacyPage_Preparing_UsesApprovedCopyAndOneStatusSource()
    {
        var pending = new TaskCompletionSource<ConsumerPrivacyExportResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var client = new QueuePrivacyExportClient(_ => pending.Task);
        Services.AddSingleton<IConsumerPrivacyExportClient>(client);
        IRenderedComponent<MyPrivacyPage> cut = Render<MyPrivacyPage>();

        ClickFluentButton(cut, "Export my data");

        cut.WaitForAssertion(() =>
        {
            cut.FindAll("[role='status'][aria-live='polite']")
                .Count(node => node.TextContent.Contains("Preparing your export - this can take a little while. We'll show it here the moment it's ready.", StringComparison.Ordinal))
                .ShouldBe(1);
            cut.Markup.ShouldNotContain("under one minute", Case.Insensitive);
            cut.Markup.ShouldNotContain("within 30 days", Case.Insensitive);
            client.CallCount.ShouldBe(1);
        });
    }

    [Fact]
    public void MyPrivacyPage_ReadyState_ShowsDownloadActionWithoutEchoingTransportData()
    {
        Services.AddSingleton<IConsumerPrivacyExportClient>(new QueuePrivacyExportClient(_ => Task.FromResult(Ready(
            payload: """{"partyId":"party-bound-001","tenantId":"tenant-secret","party":{"displayName":"Ada Secret"}}"""u8.ToArray()))));
        IRenderedComponent<MyPrivacyPage> cut = Render<MyPrivacyPage>();

        ClickFluentButton(cut, "Export my data");

        cut.WaitForAssertion(() =>
        {
            cut.Find("[role='status'][aria-live='polite']").TextContent.ShouldContain("Your JSON export is ready.");
            cut.Markup.ShouldContain("Download JSON");
            cut.Markup.ShouldNotContain("party-bound-001", Case.Sensitive);
            cut.Markup.ShouldNotContain("tenant-secret", Case.Sensitive);
            cut.Markup.ShouldNotContain("Ada Secret", Case.Sensitive);
        });
    }

    [Fact]
    public void MyPrivacyPage_Download_UsesStreamHelperWithSafeFileName()
    {
        Services.AddSingleton<IConsumerPrivacyExportClient>(new QueuePrivacyExportClient(_ => Task.FromResult(Ready(
            safeFileName: "my-data-export-20260610000000Z.json"))));
        IRenderedComponent<MyPrivacyPage> cut = Render<MyPrivacyPage>();
        ClickFluentButton(cut, "Export my data");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Download JSON"));

        ClickFluentButton(cut, "Download JSON");

        cut.WaitForAssertion(() =>
        {
            var invocation = JSInterop.Invocations.Single(i =>
                i.Identifier == "HexalithPartiesConsumerPortal.downloadJson");
            invocation.Arguments[0].ShouldBe("my-data-export-20260610000000Z.json");
            invocation.Arguments[1].ShouldBe("application/json");
            invocation.Arguments[2].ShouldBeOfType<DotNetStreamReference>();
        });
    }

    [Fact]
    public void MyPrivacyPage_EmptyPayloadAndTransientFailure_RenderRetryAlert()
    {
        Services.AddSingleton<IConsumerPrivacyExportClient>(new QueuePrivacyExportClient(_ => Task.FromResult(Ready(payload: []))));
        IRenderedComponent<MyPrivacyPage> cut = Render<MyPrivacyPage>();

        ClickFluentButton(cut, "Export my data");

        cut.WaitForAssertion(() =>
        {
            cut.Find("[role='alert']").TextContent.ShouldContain("Your data is safe - try again.");
            cut.Markup.ShouldContain("Wait a short time, then retry the export.");
            cut.Markup.ShouldNotContain("completed", Case.Insensitive);
        });
    }

    [Fact]
    public void MyPrivacyPage_FailureState_UsesOneAlertAndNoCompetingStatus()
    {
        Services.AddSingleton<IConsumerPrivacyExportClient>(new QueuePrivacyExportClient(_ =>
            Task.FromResult(ConsumerPrivacyExportResult.Failure(ConsumerPrivacyExportOutcome.TransientFailure))));
        IRenderedComponent<MyPrivacyPage> cut = Render<MyPrivacyPage>();

        ClickFluentButton(cut, "Export my data");

        cut.WaitForAssertion(() =>
        {
            cut.FindAll("[role='alert']").Count.ShouldBe(1);
            cut.Find("[role='alert']").TextContent.ShouldContain("Your data is safe - try again.");
            cut.FindAll("[role='status'][aria-live='polite']")
                .Count(node => node.TextContent.Contains("Ready to prepare your export.", StringComparison.Ordinal))
                .ShouldBe(0);
        });
    }

    [Fact]
    public void MyPrivacyPage_JsFailure_MapsToTransientAlertAndKeepsDownloadVisible()
    {
        JSInterop.SetupVoid("HexalithPartiesConsumerPortal.downloadJson", _ => true)
            .SetException(new JSException("download helper unavailable"));
        Services.AddSingleton<IConsumerPrivacyExportClient>(new QueuePrivacyExportClient(_ => Task.FromResult(Ready())));
        IRenderedComponent<MyPrivacyPage> cut = Render<MyPrivacyPage>();
        ClickFluentButton(cut, "Export my data");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Download JSON"));

        ClickFluentButton(cut, "Download JSON");

        cut.WaitForAssertion(() =>
        {
            cut.Find("[role='alert']").TextContent.ShouldContain("Your data is safe - try again.");
            cut.Markup.ShouldContain("Download JSON");
        });
    }

    [Theory]
    [InlineData(ConsumerPrivacyExportOutcome.Restricted, "Some data may be limited.")]
    [InlineData(ConsumerPrivacyExportOutcome.Erased, "Only status information is available for this profile.")]
    [InlineData(ConsumerPrivacyExportOutcome.Unavailable, "Personal data is unavailable right now.")]
    public void MyPrivacyPage_SafeTerminalStatuses_DoNotExposeRawValues(
        ConsumerPrivacyExportOutcome outcome,
        string expectedCopy)
    {
        Services.AddSingleton<IConsumerPrivacyExportClient>(new QueuePrivacyExportClient(_ => Task.FromResult(Ready(
            outcome: outcome,
            payload: """{"status":"Erased","partyId":"party-secret","correlationId":"corr-secret"}"""u8.ToArray()))));
        IRenderedComponent<MyPrivacyPage> cut = Render<MyPrivacyPage>();

        ClickFluentButton(cut, "Export my data");

        cut.WaitForAssertion(() =>
        {
            cut.Find("[role='status'][aria-live='polite']").TextContent.ShouldContain(expectedCopy);
            cut.Markup.ShouldNotContain("party-secret", Case.Sensitive);
            cut.Markup.ShouldNotContain("corr-secret", Case.Sensitive);
        });
    }

    private static void ClickFluentButton(IRenderedComponent<MyPrivacyPage> cut, string text)
        => cut.FindAll("fluent-button")
            .First(button => button.TextContent.Contains(text, StringComparison.Ordinal))
            .Click();

#if HFC_SHARED_UI
    [Fact]
    public async Task RegisteredSharedDownloadCancellationDrainsInteropWithoutLateFeedback()
    {
        Hexalith.FrontComposer.Shell.Extensions.FrontComposerFeedbackServiceExtensions.AddFrontComposerFeedback(Services);
        var module = JSInterop.SetupModule("./_content/Hexalith.FrontComposer.Shell/js/fc-download.js");
        module.Mode = JSRuntimeMode.Loose;
        var transfer = module.SetupVoid("downloadStream", _ => true);
        Services.AddSingleton<IConsumerPrivacyExportClient>(new QueuePrivacyExportClient());
        var cut = Render<MyPrivacyPage>();
        ClickFluentButton(cut, "Export my data");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Download JSON"));
        Task click = cut.FindAll("fluent-button").First(button => button.TextContent.Contains("Download JSON", StringComparison.Ordinal))
            .ClickAsync(new MouseEventArgs());
        cut.WaitForAssertion(() => module.Invocations["downloadStream"].Count.ShouldBe(1));
        cut.Dispose();
        await click.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        string operationId = module.Invocations["beginDownload"].Single().Arguments[0]!.ToString()!;
        operationId.ShouldNotBeNullOrWhiteSpace();
        module.Invocations["downloadStream"].Single().Arguments[0].ShouldBe(operationId);
        module.Invocations["cancelDownload"].Single().Arguments[0].ShouldBe(operationId);
        JSInterop.Invocations.ShouldNotContain(invocation => invocation.Identifier == "HexalithPartiesConsumerPortal.downloadJson");
        transfer.SetVoidResult();
        module.Invocations["downloadStream"].Count.ShouldBe(1);
    }

    [Fact]
    public void SharedDownloadCandidatePreservesConsumerBytesFilenameAndRepeatedDownload()
    {
        Hexalith.FrontComposer.Shell.Extensions.FrontComposerFeedbackServiceExtensions.AddFrontComposerFeedback(Services);
        var module = JSInterop.SetupModule("./_content/Hexalith.FrontComposer.Shell/js/fc-download.js");
        module.Mode = JSRuntimeMode.Loose;
        byte[] payload = [123, 10, 32, 125];
        var received = new List<byte[]>();
        module.SetupVoid("downloadStream", invocation =>
        {
            using var copy = new MemoryStream();
            ((DotNetStreamReference)invocation.Arguments[3]!).Stream.CopyTo(copy);
            received.Add(copy.ToArray());
            return true;
        }).SetVoidResult();
        Services.AddSingleton<IConsumerPrivacyExportClient>(new QueuePrivacyExportClient(_ => Task.FromResult(Ready(payload: payload))));
        var cut = Render<MyPrivacyPage>();
        ClickFluentButton(cut, "Export my data");
        cut.WaitForAssertion(() => cut.Markup.ShouldContain("Download JSON"));
        ClickFluentButton(cut, "Download JSON");
        ClickFluentButton(cut, "Download JSON");
        cut.WaitForAssertion(() =>
        {
            received.Count.ShouldBe(2);
            received.ShouldAllBe(bytes => bytes.SequenceEqual(payload));
            module.Invocations["downloadStream"].ShouldAllBe(invocation =>
                Equals(invocation.Arguments[1], "my-data-export-20260610000000Z.json")
                && Equals(invocation.Arguments[2], "application/json"));
            module.Invocations["cancelDownload"].Count.ShouldBe(2);
            JSInterop.Invocations.ShouldNotContain(invocation => invocation.Identifier == "HexalithPartiesConsumerPortal.downloadJson");
        });
    }
#endif

    private static ConsumerPrivacyExportResult Ready(
        ConsumerPrivacyExportOutcome outcome = ConsumerPrivacyExportOutcome.Ready,
        string safeFileName = "my-data-export-20260610000000Z.json",
        byte[]? payload = null)
        => new(
            outcome,
            safeFileName,
            "application/json",
            payload ?? """{"status":"Exported"}"""u8.ToArray(),
            ConsumerPrivacyExportStatus.Exported,
            ProjectionFreshnessMetadata.Create(ProjectionFreshnessStatus.Current));

    private sealed class QueuePrivacyExportClient(
        Func<CancellationToken, Task<ConsumerPrivacyExportResult>>? export = null) : IConsumerPrivacyExportClient
    {
        private readonly Func<CancellationToken, Task<ConsumerPrivacyExportResult>> _export =
            export ?? (_ => Task.FromResult(Ready()));

        public int CallCount { get; private set; }

        public Task<ConsumerPrivacyExportResult> ExportMyDataAsync(CancellationToken cancellationToken = default)
        {
            CallCount++;
            return _export(cancellationToken);
        }
    }

    private sealed class QueuePrivacyErasureClient(
        Func<CancellationToken, Task<ConsumerPrivacyErasureResult>>? status = null,
        Func<CancellationToken, Task<ConsumerPrivacyErasureResult>>? request = null,
        Func<CancellationToken, Task<ConsumerPrivacyErasureResult>>? cancel = null) : IConsumerPrivacyErasureClient
    {
        private readonly Func<CancellationToken, Task<ConsumerPrivacyErasureResult>> _status =
            status ?? (_ => Task.FromResult(ConsumerPrivacyErasureResult.Active()));
        private readonly Func<CancellationToken, Task<ConsumerPrivacyErasureResult>> _request =
            request ?? (_ => Task.FromResult(new ConsumerPrivacyErasureResult(
                ConsumerPrivacyErasureOutcome.Pending,
                ConsumerPrivacyErasureState.ErasurePending,
                CanCancel: true)));
        private readonly Func<CancellationToken, Task<ConsumerPrivacyErasureResult>> _cancel =
            cancel ?? (_ => Task.FromResult(ConsumerPrivacyErasureResult.Active()));

        public int RequestCount { get; private set; }

        public int CancelCount { get; private set; }

        public Task<ConsumerPrivacyErasureResult> GetMyErasureStatusAsync(CancellationToken cancellationToken = default)
            => _status(cancellationToken);

        public Task<ConsumerPrivacyErasureResult> RequestMyErasureAsync(CancellationToken cancellationToken = default)
        {
            RequestCount++;
            return _request(cancellationToken);
        }

        public Task<ConsumerPrivacyErasureResult> CancelMyErasureAsync(CancellationToken cancellationToken = default)
        {
            CancelCount++;
            return _cancel(cancellationToken);
        }
    }

    private sealed class QueuePrivacyProcessingClient(
        Func<CancellationToken, Task<ConsumerPrivacyProcessingResult>>? summary = null) : IConsumerPrivacyProcessingClient
    {
        private readonly Func<CancellationToken, Task<ConsumerPrivacyProcessingResult>> _summary =
            summary ?? (_ => Task.FromResult(ConsumerPrivacyProcessingResult.FromRecords([])));

        public Task<ConsumerPrivacyProcessingResult> GetMyProcessingSummaryAsync(CancellationToken cancellationToken = default)
            => _summary(cancellationToken);
    }
}
