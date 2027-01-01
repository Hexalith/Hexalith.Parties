using Hexalith.EventStore.Admin.UI;
using Hexalith.EventStore.ServiceDefaults;
using Hexalith.EventStore.ServiceDefaults.Authentication;

namespace Hexalith.Parties.EventStoreAdminUI.TestHost;

/// <summary>Preserves native SDK UI composition while this explicitly client-only host declares no Dapr subscription receiver.</summary>
public static class PrivateAdminUiComposition
{
    /// <summary>Uses the unchanged native SDK service registration and sidecar presence guard.</summary>
    public static WebApplicationBuilder AddNativeAdminUiServices(this WebApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.AddServiceDefaults();
        builder.RequireDaprSidecar();
        return builder.AddAdminUI();
    }

    /// <summary>Uses the unchanged native pipeline for the protocol comparison control.</summary>
    public static WebApplication UseNativeAdminUi(WebApplication app) => app.UseAdminUI();

    /// <summary>Maps the actual SDK Razor application and UI middleware without creating a subscription-discovery endpoint.</summary>
    /// <param name="app">The private Development UI application with actual SDK Admin UI services.</param>
    /// <returns>The configured application.</returns>
    public static WebApplication UsePrivateAuxiliaryAdminUI(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);
        _ = app.UseExceptionHandler();
        if (!app.Environment.IsDevelopment()) { _ = app.UseHsts(); }
        // Leave unmatched requests as 404s. The native status pages would re-execute
        // discovery on a human-only Razor route and challenge the sidecar.
        _ = app.UseRouting();
        _ = app.UseEventStoreUiBearer();
        _ = app.UseEventStoreHttpHostSecurity();
        _ = app.UseAuthorization();
        _ = app.UseWhen(static context => !EventStoreHttpEndpointInventory.IsProbe(context.Request.Path.Value),
            static branch => branch.UseHttpsRedirection());
        _ = app.UseAntiforgery();
        _ = app.MapStaticAssets().RequireAuthorization(EventStoreHttpHostSecurityExtensions.HumanPolicy);
        _ = app.MapRazorComponents<Hexalith.EventStore.Admin.UI.Components.App>()
            .AddInteractiveServerRenderMode()
            .RequireAuthorization(EventStoreHttpHostSecurityExtensions.HumanPolicy);
        return app;
    }
}
