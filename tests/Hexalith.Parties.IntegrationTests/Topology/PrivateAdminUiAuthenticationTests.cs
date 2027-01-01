using System.Security.Cryptography;

using Hexalith.EventStore.ServiceDefaults.Authentication;

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Options;

using Shouldly;

namespace Hexalith.Parties.IntegrationTests.Topology;

/// <summary>Verifies rejection by the native bearer validator before either UI can serve requests.</summary>
[Collection("Non-parallel")]
public sealed class PrivateAdminUiAuthenticationTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task MissingIssuerPreventsStartup(bool privateClient)
        => AssertRefusedAsync(privateClient, settings => settings.Remove("EventStore:Authentication:Issuer"),
            "Authentication:JwtBearer:Issuer must be configured.");

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task ShortSigningKeyPreventsStartup(bool privateClient)
        => AssertRefusedAsync(privateClient,
            settings => settings["EventStore:Authentication:SigningKey"] = Convert.ToHexString(RandomNumberGenerator.GetBytes(15)),
            "Authentication:JwtBearer:SigningKey must be at least 32 bytes (256 bits) for HS256.");

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public Task IncompatibleAlgorithmPreventsStartup(bool privateClient)
        => AssertRefusedAsync(privateClient, settings => settings["EventStore:Authentication:AllowedAlgorithms:0"] = "RS256",
            "Authentication:JwtBearer:AllowedAlgorithms must explicitly contain only HS256 in symmetric mode.");

    private static async Task AssertRefusedAsync(bool privateClient, Action<Dictionary<string, string?>> configure, string expected)
    {
        WebApplication app = PrivateAdminUiCompositionTests.Build(privateClient, configure);
        await using var lifetime = app.ConfigureAwait(true);
        OptionsValidationException failure = await Should.ThrowAsync<OptionsValidationException>(
            () => app.StartAsync(TestContext.Current.CancellationToken)).ConfigureAwait(true);
        failure.OptionsType.ShouldBe(typeof(JwtBearerAuthenticationOptions));
        failure.Failures.ShouldHaveSingleItem().ShouldBe(expected);
    }
}
