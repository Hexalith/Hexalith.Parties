using Hexalith.Parties.Contracts.Security;
using Hexalith.Parties.Security;

using Microsoft.Extensions.Options;

namespace Hexalith.Parties.Compliance;

/// <summary>
/// Refuses host startup outside Development when crypto-shredding is enabled without a durable
/// <see cref="IKeyStorageBackend"/> implementation.
/// </summary>
internal sealed partial class CryptoShreddingKeyCustodyStartupGuard : IHostedLifecycleService
{
    internal const string FailureMessage =
        "Crypto-shredding is enabled outside Development without a durable IKeyStorageBackend. "
        + "LocalDevKeyStorageBackend stores encryption keys in process memory only and is not permitted outside Development; "
        + "register a durable IKeyStorageBackend provider or set Parties:CryptoShredding:IsEnabled to false.";

    private readonly IServiceProvider _serviceProvider;
    private readonly IOptions<CryptoShreddingOptions> _options;
    private readonly IHostEnvironment _hostEnvironment;
    private readonly ILogger<CryptoShreddingKeyCustodyStartupGuard> _logger;
    private int _validated;

    /// <summary>
    /// Initializes a new instance of the <see cref="CryptoShreddingKeyCustodyStartupGuard"/> class.
    /// </summary>
    /// <param name="serviceProvider">The root service provider used to resolve the registered <see cref="IKeyStorageBackend"/>.</param>
    /// <param name="options">The crypto-shredding configuration options.</param>
    /// <param name="hostEnvironment">The active host environment.</param>
    /// <param name="logger">The logger used for critical startup diagnostics.</param>
    public CryptoShreddingKeyCustodyStartupGuard(
        IServiceProvider serviceProvider,
        IOptions<CryptoShreddingOptions> options,
        IHostEnvironment hostEnvironment,
        ILogger<CryptoShreddingKeyCustodyStartupGuard> logger)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(hostEnvironment);
        ArgumentNullException.ThrowIfNull(logger);

        _serviceProvider = serviceProvider;
        _options = options;
        _hostEnvironment = hostEnvironment;
        _logger = logger;
    }

    /// <summary>
    /// Validates key custody before the host begins listening or executing runtime work.
    /// Idempotent once validation succeeds so subsequent lifecycle hooks do not re-resolve
    /// <see cref="IKeyStorageBackend"/>.
    /// </summary>
    public void Validate()
    {
        if (Volatile.Read(ref _validated) != 0)
        {
            return;
        }

        if (!_options.Value.IsEnabled || _hostEnvironment.IsDevelopment())
        {
            _ = Interlocked.Exchange(ref _validated, 1);
            return;
        }

        IKeyStorageBackend? backend = _serviceProvider.GetRequiredService<PartyKeyStorage>().Backend;
        if (backend is not null and not LocalDevKeyStorageBackend)
        {
            _ = Interlocked.Exchange(ref _validated, 1);
            return;
        }

        // Deployment-specific labels can contain tenant or customer identifiers.
        string environmentName = _hostEnvironment.IsProduction() ? Environments.Production
            : _hostEnvironment.IsStaging() ? Environments.Staging
            : "Unknown";
        LogEphemeralKeyCustodyRefused(_logger, environmentName);
        throw new OptionsValidationException(
            Options.DefaultName,
            typeof(CryptoShreddingOptions),
            [FailureMessage]);
    }

    /// <inheritdoc />
    public Task StartingAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Validate();
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <inheritdoc />
    public Task StartedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <inheritdoc />
    public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <inheritdoc />
    public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    [LoggerMessage(
        EventId = 1,
        Level = LogLevel.Critical,
        Message = "Refusing host startup in environment {EnvironmentName}: Parties:CryptoShredding:IsEnabled is true but no durable IKeyStorageBackend is registered (LocalDevKeyStorageBackend is ephemeral and Development-only). Register a durable IKeyStorageBackend provider before starting outside Development.")]
    private static partial void LogEphemeralKeyCustodyRefused(ILogger logger, string environmentName);
}
