using Hexalith.Parties.Contracts.Security;

using Microsoft.Extensions.Options;

namespace Hexalith.Parties.Compliance;

/// <summary>
/// Protects writes from a change of encryption mode after custody was checked.
/// Validate on access so a rejected reload does not throw on the configuration watcher thread.
/// </summary>
internal sealed class PartyPayloadProtectionOptions(
    IOptions<CryptoShreddingOptions> startup,
    IOptionsMonitor<CryptoShreddingOptions> live) : IOptionsMonitor<CryptoShreddingOptions>
{
    public CryptoShreddingOptions CurrentValue => CheckMode(live.CurrentValue);

    public CryptoShreddingOptions Get(string? name) => CheckMode(live.Get(name));

    public IDisposable? OnChange(Action<CryptoShreddingOptions, string?> listener)
        => live.OnChange((options, name) =>
        {
            if (options.IsEnabled == startup.Value.IsEnabled)
            {
                listener(options, name);
            }
        });

    private CryptoShreddingOptions CheckMode(CryptoShreddingOptions options)
        => options.IsEnabled == startup.Value.IsEnabled
            ? options
            : throw new OptionsValidationException(Options.DefaultName, typeof(CryptoShreddingOptions),
                ["Changing Parties:CryptoShredding:IsEnabled outside Development requires a restart."]);
}
