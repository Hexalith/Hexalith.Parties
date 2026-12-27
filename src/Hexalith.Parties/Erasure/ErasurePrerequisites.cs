using Hexalith.Parties.Contracts.Security;
using Hexalith.Parties.Search;

using Microsoft.Extensions.Options;

namespace Hexalith.Parties.Erasure;

/// <summary>Uses the cleanup client's startup endpoint and the active protection mode.</summary>
public sealed record ErasurePrerequisites(Uri? InventoryEndpoint, IOptionsMonitor<CryptoShreddingOptions> Protection,
    bool PostShredDeliveryQualified, bool InventoryCredentialsConfigured)
{
    public bool Available
    {
        get
        {
            try
            {
                return InventoryCredentialsConfigured && InventoryEndpoint is { IsAbsoluteUri: true, Scheme: "http" or "https" }
                    && PartyMemorySearchOptionsValidator.IsEndpointBaseAddressShape(InventoryEndpoint)
                    && Protection.CurrentValue.IsEnabled;
            }
            catch (OptionsValidationException)
            {
                return false;
            }
        }
    }
}
