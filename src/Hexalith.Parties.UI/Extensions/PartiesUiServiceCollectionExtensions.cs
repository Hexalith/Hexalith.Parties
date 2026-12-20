using Hexalith.FrontComposer.Shell.Extensions;
using Hexalith.FrontComposer.Shell.Services.Auth;
using Hexalith.Parties.AdminPortal.Extensions;
using Hexalith.Parties.Client.Abstractions;
using Hexalith.Parties.Client.AdminPortal;
using Hexalith.Parties.Client.Extensions;
using Hexalith.Parties.ConsumerPortal.Services;
using Hexalith.Parties.UI.Authentication;
using Hexalith.Parties.UI.IdentityBinding;
using Hexalith.Parties.UI.Services;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Hexalith.Parties.UI.Extensions;

/// <summary>
/// Service registration helpers for hosts that embed the Parties UI module.
/// </summary>
public static class PartiesUiServiceCollectionExtensions
{
    /// <summary>
    /// Registers the Parties UI BFF services used by the standalone Parties UI host.
    /// </summary>
    /// <param name="services">The service collection to configure.</param>
    /// <param name="configuration">Host configuration.</param>
    /// <param name="enableGatewayAuthorization">Whether gateway HTTP clients should relay the signed-in user's bearer token.</param>
    /// <returns>The same service collection for chaining.</returns>
    public static IServiceCollection AddHexalithPartiesUiModule(
        this IServiceCollection services,
        IConfiguration configuration,
        bool enableGatewayAuthorization)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddHexalithPartiesAdminPortal();
        services.AddPartiesUiAuthorization();
        services.AddPartiesUiClaimsResolution();
        services.AddSelfScopedPartiesClient();
        services.AddScoped<IConsumerProfileDataClient, ConsumerProfileDataClient>();
        services.AddScoped<IConsumerProfileEditClient, ConsumerProfileEditClient>();
        services.AddScoped<IConsumerConsentClient, ConsumerConsentClient>();
        services.AddScoped<IConsumerPrivacyExportClient, ConsumerPrivacyExportClient>();
        services.AddScoped<IConsumerPrivacyErasureClient, ConsumerPrivacyErasureClient>();
        services.AddScoped<IConsumerPrivacyProcessingClient, ConsumerPrivacyProcessingClient>();
        services.AddIdentityBindingProvisioning();
        services.AddPartiesProjectionFreshness(configuration);

        services.AddPartiesGatewayClients(configuration, enableGatewayAuthorization, requireAuthorization: false);
        return services;
    }

    /// <summary>Shares the named gateway pipelines while preserving the embedded host's authorization opt-out.</summary>
    internal static void AddPartiesGatewayClients(
        this IServiceCollection services,
        IConfiguration configuration,
        bool enableGatewayAuthorization,
        bool requireAuthorization)
    {
        services.AddScoped<GatewaySignIn>();
        if (string.IsNullOrWhiteSpace(configuration["Parties:BaseUrl"]))
        {
            return;
        }

        services.AddPartiesClient(configuration);
        services.AddHttpContextAccessor();
        services.TryAddSingleton<CircuitServicesAccessor>();
        services.AddSingleton<GatewayCaller>();
        services.AddTransient<DegradedResponseHeaderHandler>();
        if (requireAuthorization)
        {
            services.AddTransient<GatewayAuthorizationResetHandler>();
            services.AddTransient<GatewayAuthorizationRequiredHandler>();
        }

        foreach (string name in new[] { nameof(IPartiesQueryClient), nameof(IAdminPortalGdprClient), nameof(IPartiesCommandClient) })
        {
            IHttpClientBuilder client = services.AddHttpClient(name);
            if (name != nameof(IPartiesCommandClient))
            {
                client.AddHttpMessageHandler<DegradedResponseHeaderHandler>();
            }

            if (requireAuthorization)
            {
                client.AddHttpMessageHandler<GatewayAuthorizationResetHandler>();
            }

            if (enableGatewayAuthorization)
            {
                client.AddFrontComposerGatewayAuthorization();
            }

            if (requireAuthorization)
            {
                client.AddHttpMessageHandler<GatewayAuthorizationRequiredHandler>();
            }
        }
    }
}
