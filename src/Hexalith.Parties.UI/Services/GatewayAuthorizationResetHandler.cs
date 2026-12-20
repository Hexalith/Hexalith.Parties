using System.Net;
using System.Security.Claims;

using Hexalith.FrontComposer.Shell.Services.Auth;
using Hexalith.Parties.Client;
using Hexalith.Parties.Contracts.Authorization;

using Microsoft.Extensions.Options;

namespace Hexalith.Parties.UI.Services;

/// <summary>Only FrontComposer can supply authorization, including when a retry reuses a request.</summary>
internal sealed class GatewayAuthorizationResetHandler(GatewayCaller caller, IOptions<PartiesClientOptions> options) : DelegatingHandler
{
    private static readonly HttpRequestOptionsKey<string> Session = new("Parties.GatewaySession");

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        request.Headers.Authorization = null;
        ClaimsPrincipal? principal = await caller.GetPrincipalAsync().ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        string? session = principal?.FindFirst(FrontComposerTokenSession.ClaimType)?.Value;

        // A retry reuses the already serialized party and tenant. Never resend that body
        // under a different session, even when both users belong to the same tenant.
        if ((request.Options.TryGetValue(Session, out string? original) && original != session)
            || (principal?.TryGetTenantId().Value is { } tenant && tenant != options.Value.Tenant))
        {
            return new HttpResponseMessage(HttpStatusCode.Forbidden);
        }

        if (session is not null)
        {
            request.Options.Set(Session, session);
        }

        try
        {
            return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            request.Headers.Authorization = null;
        }
    }
}
