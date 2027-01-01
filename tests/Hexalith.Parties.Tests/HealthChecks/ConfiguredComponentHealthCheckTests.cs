using Dapr.Client;
using Hexalith.Parties.HealthChecks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;

namespace Hexalith.Parties.Tests.HealthChecks;

public sealed class ConfiguredComponentHealthCheckTests
{
    [Fact]
    public async Task WithoutSdkRegistrationOneSidecarCheckTracksDaprAvailabilityAsync()
    {
        DaprClient dapr = Substitute.For<DaprClient>();
        dapr.CheckHealthAsync(Arg.Any<CancellationToken>()).Returns(true, false);
        ServiceCollection services = new();
        services.AddSingleton(dapr);
        services.AddLogging();
        services.AddHealthChecks().AddPartiesDaprHealthChecks();
        using ServiceProvider provider = services.BuildServiceProvider();
        HealthCheckRegistration sidecar = provider.GetRequiredService<IOptions<HealthCheckServiceOptions>>()
            .Value.Registrations.Single(check => check.Name == "dapr-sidecar");
        sidecar.Tags.ShouldContain("ready");
        sidecar.Tags.ShouldNotContain("live");
        sidecar.FailureStatus.ShouldBe(HealthStatus.Unhealthy);
        sidecar.Timeout.ShouldBe(TimeSpan.FromSeconds(3));
        sidecar.Factory(provider).ShouldBeOfType<DaprSidecarHealthCheck>();

        var health = provider.GetRequiredService<HealthCheckService>();
        foreach (HealthStatus expected in new[] { HealthStatus.Healthy, HealthStatus.Unhealthy })
        {
            HealthReport report = await health.CheckHealthAsync(check => check.Name == "dapr-sidecar");
            report.Entries["dapr-sidecar"].Status.ShouldBe(expected);
        }

        await dapr.Received(2).CheckHealthAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public void UnrelatedDuplicateStillFailsRegistrationValidation()
    {
        ServiceCollection services = new();
        services.AddLogging();
        services.AddHealthChecks()
            .AddCheck("conflict", () => HealthCheckResult.Healthy())
            .AddPartiesDaprHealthChecks()
            .AddCheck("conflict", () => HealthCheckResult.Healthy());
        using ServiceProvider provider = services.BuildServiceProvider();
        Should.Throw<ArgumentException>(() => provider.GetRequiredService<HealthCheckService>())
            .Message.ShouldContain("conflict");
    }

    [Fact]
    public async Task RegistrationsProbeBoundNamesAndRetainReadinessSemantics()
    {
        DaprClient dapr = Substitute.For<DaprClient>();
        dapr.GetMetadataAsync(Arg.Any<CancellationToken>()).Returns(new DaprMetadata(
            "parties", [], new Dictionary<string, string>(),
            [new DaprComponentsMetadata("custom-events", "pubsub.redis", "v1", [])]));
        ServiceCollection services = new();
        services.AddSingleton(dapr);
        services.AddLogging();
        services.AddHealthChecks().AddPartiesDaprHealthChecks("custom-security", "custom-events");
        using ServiceProvider provider = services.BuildServiceProvider();
        HealthCheckServiceOptions options = provider.GetRequiredService<IOptions<HealthCheckServiceOptions>>().Value;
        HealthCheckRegistration state = options.Registrations.Single(check => check.Name == "dapr-statestore");
        HealthCheckRegistration events = options.Registrations.Single(check => check.Name == "dapr-pubsub");
        state.Tags.ShouldContain("ready");
        state.FailureStatus.ShouldBe(HealthStatus.Unhealthy);
        events.Tags.ShouldNotContain("ready");
        events.FailureStatus.ShouldBe(HealthStatus.Degraded);
        (await state.Factory(provider).CheckHealthAsync(new HealthCheckContext { Registration = state })).Status.ShouldBe(HealthStatus.Healthy);
        (await events.Factory(provider).CheckHealthAsync(new HealthCheckContext { Registration = events })).Status.ShouldBe(HealthStatus.Healthy);
        await dapr.Received(1).GetStateAsync<string>("custom-security", "__health_check__", cancellationToken: Arg.Any<CancellationToken>());
    }
}
