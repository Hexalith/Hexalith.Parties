using System.Diagnostics;
using System.Net;
using System.Text.Json;

using Hexalith.Parties.Compliance;
using Hexalith.Parties.Contracts;
using Hexalith.Parties.Contracts.Events;
using Hexalith.Parties.Contracts.Security;
using Hexalith.Parties.Contracts.ValueObjects;
using Hexalith.Parties.Extensions;
using Hexalith.Parties.PackageTests;
using Hexalith.Parties.Security;
using Hexalith.Parties.Tests.HealthChecks;

using Microsoft.AspNetCore.Builder;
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
    [InlineData("Production", "Production")]
    [InlineData("Staging", "Staging")]
    [InlineData("QA", "Unknown")]
    public void NonDevelopmentEnvironmentWithDefaultCustody_ThrowsOptionsValidationExceptionBeforeDapr(
        string environmentName, string expectedLogLabel)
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
        failure.Message.ShouldContain("register a durable IKeyStorageBackend", Case.Insensitive);
        failure.Message.ShouldContain(nameof(LocalDevKeyStorageBackend));
        baseFactory.DaprClient.ReceivedCalls().ShouldBeEmpty();

        CapturedStartupLogEntry critical = logProvider.Entries
            .Single(entry => entry.Level == LogLevel.Critical && entry.Category.EndsWith(nameof(CryptoShreddingKeyCustodyStartupGuard), StringComparison.Ordinal));
        critical.EventId.Id.ShouldBe(1);
        critical.Message.ShouldContain(expectedLogLabel);
        critical.Message.ShouldContain("register a durable IKeyStorageBackend", Case.Insensitive);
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
    public void StandaloneRefusal_EmitsCriticalDiagnosticWithoutCustomEnvironmentLabel()
    {
        const string label = "qa-canary-tenant-4711";
        ProcessStartInfo start = new("dotnet");
        start.ArgumentList.Add(typeof(Program).Assembly.Location);
        start.Environment["DOTNET_ENVIRONMENT"] = label;
        start.Environment["ASPNETCORE_ENVIRONMENT"] = label;
        start.Environment["Parties__CryptoShredding__IsEnabled"] = "true";
        DirectoryInfo directory = Directory.CreateTempSubdirectory();
        try
        {
            PackageTestProcessResult result = PackageTestProcess.Run(start, directory.FullName, 30_000);
            result.ExitCode.ShouldNotBe(0);
            result.StandardOutput.ShouldContain("Critical");
            result.StandardOutput.ShouldContain("register a durable IKeyStorageBackend", Case.Insensitive);
            result.StandardError.ShouldContain(nameof(OptionsValidationException));
            (result.StandardOutput + result.StandardError).ShouldNotContain(label);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task StandaloneRefusal_DrainsBufferedLogsAndPreservesFailureIfCleanupThrowsAsync()
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = Environments.Production,
        });
        builder.Configuration["Parties:CryptoShredding:IsEnabled"] = "true";
        builder.Logging.ClearProviders();
        using CapturingStartupLoggerProvider buffer = new();
        CapturedStartupLogEntry[] delivered = [];
        ILoggerProvider provider = Substitute.For<ILoggerProvider>();
        provider.CreateLogger(Arg.Any<string>()).Returns(call => buffer.CreateLogger(call.ArgAt<string>(0)));
        provider.When(p => p.Dispose()).Do(_ =>
        {
            delivered = [.. buffer.Entries];
            throw new InvalidOperationException("Synthetic logger disposal fault");
        });
        builder.Services.AddSingleton<ILoggerProvider>(_ => provider);
        builder.Services.AddParties(builder.Configuration);
        WebApplication app = builder.Build();

        OptionsValidationException failure = await Should.ThrowAsync<OptionsValidationException>(() =>
            Program.ValidateKeyCustodyAsync(app, ownsHost: true));

        failure.OptionsType.ShouldBe(typeof(CryptoShreddingOptions));
        delivered.Single(entry => entry.Level == LogLevel.Critical)
            .Message.ShouldContain("register a durable IKeyStorageBackend", Case.Insensitive);
    }

    [Fact]
    public void Refusal_DoesNotDisposeAnExternallyOwnedHost()
    {
        using WebApplicationFactory<Program> baseFactory = new();
        ILoggerProvider provider = Substitute.For<ILoggerProvider>();
        provider.CreateLogger(Arg.Any<string>()).Returns(NullLogger.Instance);
        provider.When(p => p.Dispose()).Do(_ => throw new InvalidOperationException("Synthetic logger disposal fault"));
        using WebApplicationFactory<Program> factory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.ConfigureServices(services => services.AddSingleton<ILoggerProvider>(_ => provider));
        });

        Should.Throw<OptionsValidationException>(() => factory.CreateClient()).OptionsType.ShouldBe(typeof(CryptoShreddingOptions));
        provider.DidNotReceive().Dispose();
    }

    [Fact]
    public void ProviderInitializationFailure_DoesNotExposeTheOriginalException()
    {
        const string canary = "synthetic-provider-secret";
        using WebApplicationFactory<Program> baseFactory = new();
        using CapturingStartupLoggerProvider logs = new();
        using WebApplicationFactory<Program> factory = baseFactory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.ConfigureLogging(logging => logging.AddProvider(logs));
            builder.ConfigureServices(services => services.AddSingleton<IKeyStorageBackend>(
                _ => throw new InvalidOperationException(canary)));
        });

        OptionsValidationException failure = Should.Throw<OptionsValidationException>(() => factory.CreateClient());
        failure.OptionsType.ShouldBe(typeof(CryptoShreddingOptions));
        failure.ToString().ShouldNotContain(canary);
        logs.Entries.Single(entry => entry.Level == LogLevel.Critical).Message.ShouldContain("initialize IKeyStorageBackend");
        foreach (CapturedStartupLogEntry entry in logs.Entries)
        {
            entry.Message.ShouldNotContain(canary);
            entry.Exception?.ToString().ShouldNotContain(canary);
        }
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
    public async Task GenericHost_RefusesLocalBackendOverridingEarlierReplacementAsync()
    {
        HostApplicationBuilder builder = CreateProductionGenericHostBuilder();
        builder.Services.AddSingleton<IKeyStorageBackend, StubDurableKeyStorageBackend>();
        builder.Services.AddParties(builder.Configuration);
        builder.Services.AddSingleton<IKeyStorageBackend, LocalDevKeyStorageBackend>();
        using IHost host = builder.Build();

        host.Services.GetRequiredService<IKeyStorageBackend>().ShouldBeOfType<LocalDevKeyStorageBackend>();
        OptionsValidationException failure = await Should.ThrowAsync<OptionsValidationException>(() => host.StartAsync());
        failure.OptionsType.ShouldBe(typeof(CryptoShreddingOptions));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ProductionHost_ChangingEncryptionModeBlocksEventWritesUntilRestartAsync(bool enabled)
    {
        const string key = "Parties:CryptoShredding:IsEnabled";
        HostApplicationBuilder builder = CreateProductionGenericHostBuilder();
        builder.Configuration[key] = enabled.ToString();
        builder.Services.AddParties(builder.Configuration);
        builder.Services.AddSingleton(Substitute.For<IKeyOperationAuditService>());
        builder.Services.AddSingleton(Substitute.For<IPartyKeyRetryScheduler>());
        if (enabled)
        {
            builder.Services.AddSingleton<IKeyStorageBackend, StubDurableKeyStorageBackend>();
        }

        using IHost host = builder.Build();
        await host.StartAsync();
        try
        {
            PartyPayloadProtectionService service = host.Services.GetRequiredService<PartyPayloadProtectionService>();
            IKeyStorageBackend backend = host.Services.GetRequiredService<IKeyStorageBackend>();
            builder.Configuration[key] = (!enabled).ToString();
            ((IConfigurationRoot)builder.Configuration).Reload();
            host.Services.GetRequiredService<IOptionsMonitor<CryptoShreddingOptions>>().CurrentValue.IsEnabled.ShouldBe(!enabled);

            PartyCreated payload = new()
            {
                Type = PartyType.Person,
                PersonDetails = new PersonDetails { FirstName = "Synthetic", LastName = "Example" },
            };
            byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(payload, PartiesJsonOptions.Default);
            OptionsValidationException failure = await Should.ThrowAsync<OptionsValidationException>(() =>
                service.ProtectEventPayloadAsync(new("example", "party", "p1"), payload, typeof(PartyCreated).FullName!, bytes, "json"));
            failure.Message.ShouldContain("restart");
            (await backend.ListKeyVersionsAsync("example", "p1")).ShouldBeEmpty();
        }
        finally
        {
            await host.StopAsync();
        }
    }

    [Fact]
    public async Task ProductionHost_ResolvesDurableKeyStorageBackendOnlyOnceAcrossProgramAndHostedLifecycleAsync()
    {
        int resolutionCount = 0;
        LocalDevKeyStorageBackend fallback = new();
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
                services.AddSingleton(Substitute.For<IKeyOperationAuditService>());
                services.AddTransient<IKeyStorageBackend>(_ => Interlocked.Increment(ref resolutionCount) == 1
                    ? new StubDurableKeyStorageBackend()
                    : fallback);
            });
        });

        using HttpClient client = factory.CreateClient();
        using HttpResponseMessage response = await client.GetAsync("/alive");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        _ = factory.Services.GetRequiredService<PartyPayloadProtectionService>();
        _ = factory.Services.GetRequiredService<ITenantKeyRotationService>();
        _ = factory.Services.GetRequiredService<IPersonalDataCommandGuard>();
        _ = await factory.Services.GetRequiredService<PartyKeyManagementService>().CreateKeyAsync("example", "p1");
        (await fallback.ListKeyVersionsAsync("example", "p1")).ShouldBeEmpty();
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

        durableProvider.GetService(typeof(PartyKeyStorage)).Returns(_ =>
            new PartyKeyStorage(durableProvider, NullLogger<PartyKeyStorage>.Instance));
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

        ephemeralProvider.GetService(typeof(PartyKeyStorage)).Returns(_ =>
            new PartyKeyStorage(ephemeralProvider, NullLogger<PartyKeyStorage>.Instance));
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

        emptyProvider.GetService(typeof(PartyKeyStorage)).Returns(_ =>
            new PartyKeyStorage(emptyProvider, NullLogger<PartyKeyStorage>.Instance));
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
