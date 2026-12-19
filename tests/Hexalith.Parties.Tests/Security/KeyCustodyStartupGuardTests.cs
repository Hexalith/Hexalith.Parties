using System.Net;

using Hexalith.Parties.Compliance;
using Hexalith.Parties.Contracts.Security;
using Hexalith.Parties.Extensions;
using Hexalith.Parties.Security;
using Hexalith.Parties.Tests.HealthChecks;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;

using Shouldly;

namespace Hexalith.Parties.Tests.Security;

public sealed class KeyCustodyStartupGuardTests
{
    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    [InlineData("QA")]
    public void NonDevelopmentEnvironmentWithDefaultCustody_ThrowsOptionsValidationExceptionBeforeDapr(string environmentName)
    {
        using HealthEndpointIntegrationTests.HealthTestFactory baseFactory = new(new Dictionary<string, string>
        {
            ["EventStore:DataProtection:PersistToStateStore"] = "false",
        });
        using CapturingStartupLoggerProvider logProvider = new();
        using WebApplicationFactory<Program> factory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environmentName);
            builder.ConfigureLogging(logging => logging.AddProvider(logProvider));
        });

        OptionsValidationException failure = Should.Throw<OptionsValidationException>(() => factory.CreateClient());

        failure.OptionsType.ShouldBe(typeof(CryptoShreddingOptions));
        failure.Message.ShouldContain("IKeyStorageBackend");
        failure.Message.ShouldContain(nameof(LocalDevKeyStorageBackend));
        baseFactory.DaprClient.ReceivedCalls().ShouldBeEmpty();

        CapturedStartupLogEntry critical = logProvider.Entries
            .Single(entry => entry.Level == LogLevel.Critical && entry.Category.EndsWith(nameof(CryptoShreddingKeyCustodyStartupGuard), StringComparison.Ordinal));
        critical.EventId.Id.ShouldBe(1);
        critical.Message.ShouldContain(environmentName);
        critical.Message.ShouldContain("IKeyStorageBackend");
        critical.Message.ShouldContain(nameof(LocalDevKeyStorageBackend));
    }

    [Fact]
    public void BareProductionHostWithDefaultConfig_ThrowsOptionsValidationExceptionDirectlyBeforeJwtOrEventStoreValidation()
    {
        using WebApplicationFactory<Program> baseFactory = new();
        using CapturingStartupLoggerProvider logProvider = new();
        using WebApplicationFactory<Program> factory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.ConfigureLogging(logging => logging.AddProvider(logProvider));
        });

        OptionsValidationException failure = Should.Throw<OptionsValidationException>(() => factory.CreateClient());

        failure.OptionsType.ShouldBe(typeof(CryptoShreddingOptions));
        failure.Message.ShouldContain("IKeyStorageBackend");
        failure.Message.ShouldContain(nameof(LocalDevKeyStorageBackend));
        failure.Message.ShouldNotContain("JwtBearer");

        CapturedStartupLogEntry critical = logProvider.Entries
            .Single(entry => entry.Level == LogLevel.Critical && entry.Category.EndsWith(nameof(CryptoShreddingKeyCustodyStartupGuard), StringComparison.Ordinal));
        critical.EventId.Id.ShouldBe(1);
        critical.Message.ShouldContain("Production");
    }

    [Fact]
    public void NonDevelopmentRefusal_LogsSecretFreeCriticalDiagnosticAndExposesNoConfigSecrets()
    {
        const string syntheticSigningKey = "canary-jwt-signing-secret-9f8e7d6c5b4a3210";
        const string syntheticAppApiToken = "canary-dapr-app-token-7711223344";
        const string syntheticMemoriesToken = "canary-memories-token-9988776655";
        const string syntheticTenantId = "canary-tenant-id-acme-eu-001";
        const string syntheticPiiEmail = "ada.lovelace.canary@example.invalid";

        IConfiguration? effectiveConfiguration = null;
        using HealthEndpointIntegrationTests.HealthTestFactory baseFactory = new(new Dictionary<string, string>
        {
            ["EventStore:DataProtection:PersistToStateStore"] = "false",
        });
        using CapturingStartupLoggerProvider logProvider = new();
        using WebApplicationFactory<Program> factory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            // Override inside WithWebHostBuilder so HealthTestFactory.ConfigureWebHost does not overwrite SigningKey.
            builder.UseSetting("Authentication:JwtBearer:SigningKey", syntheticSigningKey);
            builder.UseSetting("APP_API_TOKEN", syntheticAppApiToken);
            builder.UseSetting("Parties:MemoriesSearch:ApiToken", syntheticMemoriesToken);
            builder.UseSetting("Parties:MemoriesSearch:TenantId", syntheticTenantId);
            builder.UseSetting("Parties:Diagnostics:SyntheticSubjectEmail", syntheticPiiEmail);
            builder.ConfigureLogging(logging => logging.AddProvider(logProvider));
            builder.ConfigureServices((context, _) => effectiveConfiguration = context.Configuration);
        });

        OptionsValidationException failure = Should.Throw<OptionsValidationException>(() => factory.CreateClient());

        // Non-vacuous check: verify the synthetic canary values were actually loaded by the host configuration.
        effectiveConfiguration.ShouldNotBeNull();
        effectiveConfiguration["Authentication:JwtBearer:SigningKey"].ShouldBe(syntheticSigningKey);
        effectiveConfiguration["APP_API_TOKEN"].ShouldBe(syntheticAppApiToken);
        effectiveConfiguration["Parties:MemoriesSearch:ApiToken"].ShouldBe(syntheticMemoriesToken);
        effectiveConfiguration["Parties:MemoriesSearch:TenantId"].ShouldBe(syntheticTenantId);
        effectiveConfiguration["Parties:Diagnostics:SyntheticSubjectEmail"].ShouldBe(syntheticPiiEmail);

        CapturedStartupLogEntry critical = logProvider.Entries
            .Single(entry => entry.Level == LogLevel.Critical && entry.Category.EndsWith(nameof(CryptoShreddingKeyCustodyStartupGuard), StringComparison.Ordinal));
        critical.EventId.Id.ShouldBe(1);
        critical.Message.ShouldContain("IKeyStorageBackend");
        critical.Message.ShouldContain(nameof(LocalDevKeyStorageBackend));

        string[] forbiddenCanaries =
        [
            syntheticSigningKey,
            syntheticAppApiToken,
            syntheticMemoriesToken,
            syntheticTenantId,
            syntheticPiiEmail,
        ];

        string exceptionText = failure.ToString();
        foreach (string canary in forbiddenCanaries)
        {
            exceptionText.ShouldNotContain(canary);
            foreach (CapturedStartupLogEntry entry in logProvider.Entries)
            {
                entry.Message.ShouldNotContain(canary);
                entry.Exception?.ToString().ShouldNotContain(canary);
            }
        }
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("development")]
    public async Task DevelopmentEnvironment_WithDefaultCustody_StartsAndServesAliveWithoutCriticalRefusalAsync(string environmentName)
    {
        using HealthEndpointIntegrationTests.HealthTestFactory baseFactory = new(new Dictionary<string, string>
        {
            ["EventStore:DataProtection:PersistToStateStore"] = "false",
        });
        using CapturingStartupLoggerProvider logProvider = new();
        using WebApplicationFactory<Program> factory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environmentName);
            builder.ConfigureLogging(logging => logging.AddProvider(logProvider));
        });

        using HttpClient client = factory.CreateClient();
        using HttpResponseMessage response = await client.GetAsync("/alive");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        factory.Services.GetRequiredService<IKeyStorageBackend>().ShouldBeOfType<LocalDevKeyStorageBackend>();
        logProvider.Entries
            .Where(entry => entry.Level == LogLevel.Critical && entry.Category.EndsWith(nameof(CryptoShreddingKeyCustodyStartupGuard), StringComparison.Ordinal))
            .ShouldBeEmpty();
    }

    [Fact]
    public async Task ProductionEnvironment_WithCryptoShreddingDisabled_StartsWithoutDurableBackendAsync()
    {
        using HealthEndpointIntegrationTests.HealthTestFactory baseFactory = new(new Dictionary<string, string>
        {
            ["EventStore:DataProtection:PersistToStateStore"] = "false",
            ["Parties:CryptoShredding:IsEnabled"] = "false",
        });
        using CapturingStartupLoggerProvider logProvider = new();
        using WebApplicationFactory<Program> factory = baseFactory.WithWebHostBuilder(builder =>
        {
            ConfigureProductionHostSettings(builder);
            builder.ConfigureLogging(logging => logging.AddProvider(logProvider));
        });

        using HttpClient client = factory.CreateClient();
        using HttpResponseMessage response = await client.GetAsync("/alive");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        factory.Services.GetRequiredService<IKeyStorageBackend>().ShouldBeOfType<LocalDevKeyStorageBackend>();
        logProvider.Entries
            .Where(entry => entry.Level == LogLevel.Critical && entry.Category.EndsWith(nameof(CryptoShreddingKeyCustodyStartupGuard), StringComparison.Ordinal))
            .ShouldBeEmpty();
    }

    [Fact]
    public async Task ProductionEnvironment_WithDurableKeyStorageBackend_StartsWithoutRefusalAsync()
    {
        using HealthEndpointIntegrationTests.HealthTestFactory baseFactory = new(new Dictionary<string, string>
        {
            ["EventStore:DataProtection:PersistToStateStore"] = "false",
        });
        using CapturingStartupLoggerProvider logProvider = new();
        using WebApplicationFactory<Program> factory = baseFactory.WithWebHostBuilder(builder =>
        {
            ConfigureProductionHostSettings(builder);
            builder.ConfigureLogging(logging => logging.AddProvider(logProvider));
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IKeyStorageBackend>();
                services.AddSingleton<IKeyStorageBackend, StubDurableKeyStorageBackend>();
            });
        });

        using HttpClient client = factory.CreateClient();
        using HttpResponseMessage response = await client.GetAsync("/alive");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        factory.Services.GetRequiredService<IKeyStorageBackend>().ShouldBeOfType<StubDurableKeyStorageBackend>();
        logProvider.Entries
            .Where(entry => entry.Level == LogLevel.Critical && entry.Category.EndsWith(nameof(CryptoShreddingKeyCustodyStartupGuard), StringComparison.Ordinal))
            .ShouldBeEmpty();
    }

    [Fact]
    public async Task ProductionEnvironment_WithOptionsReadingDurableKeyStorageBackend_StartsWithoutReentrancyOrCycleAsync()
    {
        using HealthEndpointIntegrationTests.HealthTestFactory baseFactory = new(new Dictionary<string, string>
        {
            ["EventStore:DataProtection:PersistToStateStore"] = "false",
        });
        using WebApplicationFactory<Program> factory = baseFactory.WithWebHostBuilder(builder =>
        {
            ConfigureProductionHostSettings(builder);
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IKeyStorageBackend>();
                services.AddSingleton<IKeyStorageBackend, OptionsReadingDurableKeyStorageBackend>();
            });
        });

        using HttpClient client = factory.CreateClient();
        using HttpResponseMessage response = await client.GetAsync("/alive");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        OptionsReadingDurableKeyStorageBackend backend = factory.Services
            .GetRequiredService<IKeyStorageBackend>()
            .ShouldBeOfType<OptionsReadingDurableKeyStorageBackend>();
        backend.ObservedOptionsIsEnabled.ShouldBeTrue();
        backend.ObservedMonitorIsEnabled.ShouldBeTrue();
    }

    [Fact]
    public void ProductionEnvironment_WithGdprFeaturesActiveTrue_StillRefusesEphemeralCustody()
    {
        using HealthEndpointIntegrationTests.HealthTestFactory baseFactory = new(new Dictionary<string, string>
        {
            ["EventStore:DataProtection:PersistToStateStore"] = "false",
            [MvpComplianceWarning.ActivationConfigurationKey] = "true",
        });
        using CapturingStartupLoggerProvider logProvider = new();
        using WebApplicationFactory<Program> factory = baseFactory.WithWebHostBuilder(builder =>
        {
            ConfigureProductionHostSettings(builder);
            builder.ConfigureLogging(logging => logging.AddProvider(logProvider));
        });

        OptionsValidationException failure = Should.Throw<OptionsValidationException>(() => factory.CreateClient());

        failure.OptionsType.ShouldBe(typeof(CryptoShreddingOptions));
        logProvider.Entries
            .Single(entry => entry.Level == LogLevel.Critical && entry.Category.EndsWith(nameof(CryptoShreddingKeyCustodyStartupGuard), StringComparison.Ordinal))
            .EventId.Id.ShouldBe(1);
    }

    [Fact]
    public void ProductionEnvironment_WithMissingKeyStorageBackend_FailsClosed()
    {
        using HealthEndpointIntegrationTests.HealthTestFactory baseFactory = new(new Dictionary<string, string>
        {
            ["EventStore:DataProtection:PersistToStateStore"] = "false",
        });
        using CapturingStartupLoggerProvider logProvider = new();
        using WebApplicationFactory<Program> factory = baseFactory.WithWebHostBuilder(builder =>
        {
            ConfigureProductionHostSettings(builder);
            builder.ConfigureLogging(logging => logging.AddProvider(logProvider));
            builder.ConfigureServices(services => services.RemoveAll<IKeyStorageBackend>());
        });

        OptionsValidationException failure = Should.Throw<OptionsValidationException>(() => factory.CreateClient());

        failure.OptionsType.ShouldBe(typeof(CryptoShreddingOptions));
        logProvider.Entries
            .Single(entry => entry.Level == LogLevel.Critical && entry.Category.EndsWith(nameof(CryptoShreddingKeyCustodyStartupGuard), StringComparison.Ordinal))
            .EventId.Id.ShouldBe(1);
    }

    [Fact]
    public async Task GenericHost_InProduction_AdmitsDurableBackendRegisteredBeforeAddPartiesAsync()
    {
        HostApplicationBuilder builder = CreateProductionGenericHostBuilder();
        builder.Services.AddSingleton<IKeyStorageBackend, StubDurableKeyStorageBackend>();
        builder.Services.AddParties(builder.Configuration);

        using IHost host = builder.Build();
        await host.StartAsync();
        try
        {
            host.Services.GetRequiredService<IKeyStorageBackend>().ShouldBeOfType<StubDurableKeyStorageBackend>();
        }
        finally
        {
            await host.StopAsync();
        }
    }

    [Fact]
    public async Task GenericHost_InProduction_AdmitsDurableBackendRegisteredAfterAddPartiesAsync()
    {
        HostApplicationBuilder builder = CreateProductionGenericHostBuilder();
        builder.Services.AddParties(builder.Configuration);
        builder.Services.AddSingleton<IKeyStorageBackend, StubDurableKeyStorageBackend>();

        using IHost host = builder.Build();
        await host.StartAsync();
        try
        {
            host.Services.GetRequiredService<IKeyStorageBackend>().ShouldBeOfType<StubDurableKeyStorageBackend>();
        }
        finally
        {
            await host.StopAsync();
        }
    }

    [Fact]
    public async Task GenericHost_InProduction_WithDefaultEphemeralBackend_RefusesStartupViaHostedLifecycleAsync()
    {
        using CapturingStartupLoggerProvider logProvider = new();
        HostApplicationBuilder builder = CreateProductionGenericHostBuilder();
        builder.Logging.AddProvider(logProvider);
        builder.Services.AddParties(builder.Configuration);

        using IHost host = builder.Build();

        OptionsValidationException failure = await Should.ThrowAsync<OptionsValidationException>(() => host.StartAsync());

        failure.OptionsType.ShouldBe(typeof(CryptoShreddingOptions));
        logProvider.Entries
            .Single(entry => entry.Level == LogLevel.Critical && entry.Category.EndsWith(nameof(CryptoShreddingKeyCustodyStartupGuard), StringComparison.Ordinal))
            .EventId.Id.ShouldBe(1);
    }

    [Fact]
    public async Task ProductionHost_ResolvesDurableKeyStorageBackendOnlyOnceAcrossProgramAndHostedLifecycleAsync()
    {
        int resolutionCount = 0;
        using HealthEndpointIntegrationTests.HealthTestFactory baseFactory = new(new Dictionary<string, string>
        {
            ["EventStore:DataProtection:PersistToStateStore"] = "false",
        });
        using WebApplicationFactory<Program> factory = baseFactory.WithWebHostBuilder(builder =>
        {
            ConfigureProductionHostSettings(builder);
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IKeyStorageBackend>();
                services.AddTransient<IKeyStorageBackend>(provider =>
                {
                    _ = provider;
                    _ = Interlocked.Increment(ref resolutionCount);
                    return new StubDurableKeyStorageBackend();
                });
            });
        });

        using HttpClient client = factory.CreateClient();
        using HttpResponseMessage response = await client.GetAsync("/alive");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        Volatile.Read(ref resolutionCount).ShouldBe(1);

        CryptoShreddingKeyCustodyStartupGuard guard = factory.Services.GetRequiredService<CryptoShreddingKeyCustodyStartupGuard>();
        IHostedService hostedGuard = factory.Services.GetServices<IHostedService>()
            .Single(static service => service is CryptoShreddingKeyCustodyStartupGuard);
        hostedGuard.ShouldBeSameAs(guard);
    }

    [Fact]
    public async Task Guard_Validate_IsIdempotentAfterSuccessAndRetriesAfterFailureAsync()
    {
        IHostEnvironment productionEnvironment = Substitute.For<IHostEnvironment>();
        productionEnvironment.EnvironmentName.Returns("Production");

        using CapturingStartupLoggerProvider successLogs = new();
        using ILoggerFactory successLoggerFactory = LoggerFactory.Create(logging => logging.AddProvider(successLogs));
        IServiceProvider durableProvider = Substitute.For<IServiceProvider>();
        durableProvider.GetService(typeof(IKeyStorageBackend)).Returns(new StubDurableKeyStorageBackend());

        CryptoShreddingKeyCustodyStartupGuard successGuard = new(
            durableProvider,
            Options.Create(new CryptoShreddingOptions { IsEnabled = true }),
            productionEnvironment,
            successLoggerFactory.CreateLogger<CryptoShreddingKeyCustodyStartupGuard>());

        successGuard.Validate();
        await successGuard.StartingAsync(CancellationToken.None);

        durableProvider.Received(1).GetService(typeof(IKeyStorageBackend));
        successLogs.Entries.ShouldBeEmpty();

        using CapturingStartupLoggerProvider failureLogs = new();
        using ILoggerFactory failureLoggerFactory = LoggerFactory.Create(logging => logging.AddProvider(failureLogs));
        IServiceProvider ephemeralProvider = Substitute.For<IServiceProvider>();
        ephemeralProvider.GetService(typeof(IKeyStorageBackend)).Returns(new LocalDevKeyStorageBackend());

        CryptoShreddingKeyCustodyStartupGuard failureGuard = new(
            ephemeralProvider,
            Options.Create(new CryptoShreddingOptions { IsEnabled = true }),
            productionEnvironment,
            failureLoggerFactory.CreateLogger<CryptoShreddingKeyCustodyStartupGuard>());

        Should.Throw<OptionsValidationException>(() => failureGuard.Validate());
        await Should.ThrowAsync<OptionsValidationException>(() => failureGuard.StartingAsync(CancellationToken.None));

        ephemeralProvider.Received(2).GetService(typeof(IKeyStorageBackend));
        failureLogs.Entries.Count(entry => entry.Level == LogLevel.Critical).ShouldBe(2);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Guard_WithBlankEnvironmentName_TreatsAsNonDevelopmentAndLogsUnknown(string environmentName)
    {
        IHostEnvironment blankEnvironment = Substitute.For<IHostEnvironment>();
        blankEnvironment.EnvironmentName.Returns(environmentName);

        using CapturingStartupLoggerProvider logProvider = new();
        using ILoggerFactory loggerFactory = LoggerFactory.Create(logging => logging.AddProvider(logProvider));
        IServiceProvider emptyProvider = Substitute.For<IServiceProvider>();

        CryptoShreddingKeyCustodyStartupGuard guard = new(
            emptyProvider,
            Options.Create(new CryptoShreddingOptions { IsEnabled = true }),
            blankEnvironment,
            loggerFactory.CreateLogger<CryptoShreddingKeyCustodyStartupGuard>());

        OptionsValidationException failure = Should.Throw<OptionsValidationException>(() => guard.Validate());

        failure.OptionsType.ShouldBe(typeof(CryptoShreddingOptions));
        CapturedStartupLogEntry critical = logProvider.Entries.Single(entry => entry.Level == LogLevel.Critical);
        critical.EventId.Id.ShouldBe(1);
        critical.Message.ShouldContain("Unknown");
    }

    [Fact]
    public void Guard_Constructor_RejectsNullDependencies()
    {
        IServiceProvider serviceProvider = Substitute.For<IServiceProvider>();
        IOptions<CryptoShreddingOptions> options = Options.Create(new CryptoShreddingOptions());
        IHostEnvironment environment = Substitute.For<IHostEnvironment>();
        ILogger<CryptoShreddingKeyCustodyStartupGuard> logger = NullLogger<CryptoShreddingKeyCustodyStartupGuard>.Instance;

        Should.Throw<ArgumentNullException>(() => new CryptoShreddingKeyCustodyStartupGuard(null!, options, environment, logger));
        Should.Throw<ArgumentNullException>(() => new CryptoShreddingKeyCustodyStartupGuard(serviceProvider, null!, environment, logger));
        Should.Throw<ArgumentNullException>(() => new CryptoShreddingKeyCustodyStartupGuard(serviceProvider, options, null!, logger));
        Should.Throw<ArgumentNullException>(() => new CryptoShreddingKeyCustodyStartupGuard(serviceProvider, options, environment, null!));
    }

    private static void ConfigureProductionHostSettings(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Production");
        builder.UseSetting("Authentication:JwtBearer:SigningKey", string.Empty);
        builder.UseSetting("Authentication:JwtBearer:Authority", "https://idp.example.invalid");
        builder.UseSetting("Authentication:JwtBearer:RequireHttpsMetadata", "true");
        builder.UseSetting("Authentication:JwtBearer:Issuer", "https://idp.example.invalid");
        builder.UseSetting("Authentication:JwtBearer:Audience", "parties");
        builder.UseSetting("Authentication:JwtBearer:AllowedAlgorithms:0", "RS256");
        builder.UseSetting("APP_API_TOKEN", "test-app-channel-token");
        builder.UseSetting("Authentication:Workload:Audience", "parties");
        builder.UseSetting("Authentication:Workload:AllowedCallers:0", "eventstore");
        builder.UseSetting("EventStore:DataProtection:PersistToStateStore", "false");
    }

    private static HostApplicationBuilder CreateProductionGenericHostBuilder()
    {
        HostApplicationBuilder builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            EnvironmentName = Environments.Production,
            DisableDefaults = true,
        });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Authentication:JwtBearer:Authority"] = "https://idp.example.invalid",
            ["Authentication:JwtBearer:RequireHttpsMetadata"] = "true",
            ["Authentication:JwtBearer:Issuer"] = "https://idp.example.invalid",
            ["Authentication:JwtBearer:Audience"] = "parties",
            ["EventStore:DataProtection:PersistToStateStore"] = "false",
            ["Parties:MemoriesSearch:Enabled"] = "false",
        });
        return builder;
    }
}
