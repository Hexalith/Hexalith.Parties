using System.Net;

using Hexalith.Parties.UI.Status;

namespace Hexalith.Parties.UI.Services;

/// <summary>Runs after the FrontComposer relay so missing or expired sessions never reach the gateway.</summary>
internal sealed class GatewayAuthorizationRequiredHandler(GatewayCaller caller) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();
        GatewaySignIn? signIn = caller.Services?.GetRequiredService<GatewaySignIn>();
        if (request.Headers.Authorization is { Scheme: "Bearer", Parameter: { Length: > 0 } bearer })
        {
            HttpResponseMessage response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (response.IsSuccessStatusCode)
            {
                return response;
            }

            HttpStatusCode status = response.StatusCode;
            if (StatusPresentation.FromHttpStatus((int)status) != StatusKind.SignInRequired)
            {
                // A gateway error can reflect credentials in ProblemDetails (including its title).
                try
                {
                    string body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                    if (!body.Contains(bearer, StringComparison.Ordinal)
                        && !body.Contains("Bearer ", StringComparison.OrdinalIgnoreCase)
                        && response.ReasonPhrase?.Contains(bearer, StringComparison.Ordinal) != true)
                    {
                        return response;
                    }
                }
                catch
                {
                    response.Dispose();
                    throw;
                }

                response.Dispose();
                return new HttpResponseMessage(status);
            }

            response.Dispose();
        }

        cancellationToken.ThrowIfCancellationRequested();
        if (signIn is not null)
        {
            await signIn.RequestAsync().ConfigureAwait(false);
        }

        // Preserve the typed clients' distinct exception and GDPR result contracts.
        return new HttpResponseMessage(HttpStatusCode.Unauthorized);
    }
}
