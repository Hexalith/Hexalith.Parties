using Hexalith.Parties.Contracts.Security;

using Microsoft.Extensions.Options;

namespace Hexalith.Parties.Compliance;

/// <summary>
/// Pins the final backend registration for all Parties consumers. The container retains
/// ownership of the backend, including disposal when the registration is transient.
/// </summary>
internal sealed partial class PartyKeyStorage
{
    internal const string InitializationFailure =
        "Unable to initialize IKeyStorageBackend. Check the durable key provider configuration.";

    public PartyKeyStorage(IServiceProvider services, ILogger<PartyKeyStorage> logger)
    {
        try
        {
            Backend = services.GetService<IKeyStorageBackend>();
        }
        catch (Exception)
        {
            // Provider exceptions can contain credentials. Do not retain the original exception.
            LogInitializationFailure(logger);
            throw new OptionsValidationException(Options.DefaultName, typeof(CryptoShreddingOptions), [InitializationFailure]);
        }
    }

    public IKeyStorageBackend? Backend { get; }

    [LoggerMessage(EventId = 2, Level = LogLevel.Critical, Message = InitializationFailure)]
    private static partial void LogInitializationFailure(ILogger logger);
}
