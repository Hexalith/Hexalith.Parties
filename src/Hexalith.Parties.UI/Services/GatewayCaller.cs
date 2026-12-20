using System.Security.Claims;

using Hexalith.FrontComposer.Shell.Services.Auth;

using Microsoft.AspNetCore.Components.Authorization;

namespace Hexalith.Parties.UI.Services;

/// <summary>Resolves the active caller on each send. A pooled handler's own scope belongs to the factory.</summary>
internal sealed class GatewayCaller(CircuitServicesAccessor circuit, IHttpContextAccessor http)
{
    internal IServiceProvider? Services => circuit.Services ?? http.HttpContext?.RequestServices;

    internal async Task<ClaimsPrincipal?> GetPrincipalAsync()
        => circuit.Services?.GetService<AuthenticationStateProvider>() is { } provider
            ? (await provider.GetAuthenticationStateAsync().ConfigureAwait(false)).User
            : http.HttpContext?.User;
}
