using Hexalith.Parties.Authentication;
using Hexalith.Parties.Extensions;

using Microsoft.AspNetCore.Authentication;
#if HEXALITH_EVENTSTORE_JWT_INVENTORY
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
#endif
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Shouldly;

namespace Hexalith.Parties.Tests.Authentication;

public sealed class PartiesAuthenticationCompositionTests
{
#if HEXALITH_EVENTSTORE_JWT_INVENTORY
    [Fact]
    public void HumanBearerRequiresExplicitSymmetricAlgorithmAndKeepsSdkValidation()
    {
        var settings = new PartiesAuthenticationOptions
        {
            Issuer = "parties-test",
            Audience = "hexalith-parties",
            SigningKey = "DevOnlySigningKey-AtLeast32Chars-MustBeSecure!",
            RequireHttpsMetadata = false,
        };
        var configure = new ConfigurePartiesJwtBearerOptions(Options.Create(settings), NullLoggerFactory.Instance);
        Should.Throw<ArgumentException>(() => configure.Configure(new JwtBearerOptions()));

        var bearer = new JwtBearerOptions();
        var originalHandler = bearer.Events.OnTokenValidated;
        var originalChallenge = bearer.Events.OnChallenge;
        settings = settings with { AllowedAlgorithms = [SecurityAlgorithms.HmacSha256] };
        new ConfigurePartiesJwtBearerOptions(Options.Create(settings), NullLoggerFactory.Instance).Configure(bearer);

        bearer.Events.OnTokenValidated.ShouldNotBe(originalHandler);
        bearer.Events.OnChallenge.ShouldNotBe(originalChallenge);
        bearer.TokenValidationParameters.ValidAlgorithms.ShouldBe([SecurityAlgorithms.HmacSha256]);
        bearer.TokenValidationParameters.ValidAudiences.ShouldBe(["hexalith-parties"]);
        bearer.TokenValidationParameters.IgnoreTrailingSlashWhenValidatingAudience.ShouldBeFalse();
    }
#endif

    [Fact]
    public void AddPartiesRegistersSharedClaimsTransformationForActorHost()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Authentication:JwtBearer:Issuer"] = "hexalith-test",
                ["Authentication:JwtBearer:Audience"] = "hexalith-parties",
                ["Authentication:JwtBearer:SigningKey"] = "DevOnlySigningKey-AtLeast32Chars-MustBeSecure!",
                ["Authentication:JwtBearer:RequireHttpsMetadata"] = "false",
                ["Tenants:PubSubName"] = "pubsub",
                ["Tenants:TopicName"] = "system.tenants.events",
            })
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();

        services.AddParties(configuration);

        services.ShouldContain(descriptor =>
            descriptor.ServiceType == typeof(IClaimsTransformation)
            && descriptor.ImplementationType == typeof(PartiesClaimsTransformation)
            && descriptor.Lifetime == ServiceLifetime.Transient);

        using ServiceProvider provider = services.BuildServiceProvider();
        provider.GetRequiredService<IClaimsTransformation>().ShouldBeOfType<PartiesClaimsTransformation>();
    }
}
