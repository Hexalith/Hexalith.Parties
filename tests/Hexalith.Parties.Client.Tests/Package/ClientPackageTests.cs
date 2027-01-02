using System.Xml.Linq;

using Hexalith.Parties.PackageTests;

using Shouldly;

namespace Hexalith.Parties.Client.Tests.Package;

public sealed class ClientPackageTests(ClientPackageFixture fixture) : IClassFixture<ClientPackageFixture>
{
    private const int MaxDeclaredDependencyCount = 12;
    private const long MaxPackedClientPackageBytes = 5L * 1024L * 1024L;

    private static readonly string[] s_forbiddenDependencyTerms =
    [
        "Dapr",
        "MediatR",
        "FluentValidation",
        "Swagger",
        "OpenApi",
        "AspNetCore.Mvc",
        "Hexalith.Parties.Server",
        "Hexalith.Parties.Projections",
        "Hexalith.Parties.Mcp",
        "Hexalith.Parties.AdminPortal",
        "Hexalith.Parties.Picker",
    ];

    [Fact]
    public void PackedClientPackage_HasOnlyApprovedDeclaredDependenciesAndFitsSizeBudget()
    {
        ClientPackageProbe probe = fixture.Probe;
        string nuspecXml = ClientPackageFixture.ReadNuspecXml(probe.ClientPackagePath);
        IReadOnlyList<string> dependencyIds = ReadDependencyIds(nuspecXml);
        ReadDependencyVersion(nuspecXml, "Hexalith.EventStore.Contracts")
            .ShouldBe(probe.EventStoreVersion);

        dependencyIds.OrderBy(static value => value, StringComparer.OrdinalIgnoreCase).ShouldBe(
        [
            "ByteAether.Ulid",
            "Hexalith.Commons.Http",
            "Hexalith.Commons.UniqueIds",
            "Hexalith.EventStore.Contracts",
            "Hexalith.McpCli.Abstractions",
            "Hexalith.Parties.Contracts",
            "Microsoft.Extensions.Configuration",
            "Microsoft.Extensions.Configuration.Binder",
            "Microsoft.Extensions.DependencyInjection",
            "Microsoft.Extensions.Http",
            "Microsoft.Extensions.Options",
            "Microsoft.Extensions.Options.ConfigurationExtensions",
        ]);

        dependencyIds.Count.ShouldBeLessThanOrEqualTo(MaxDeclaredDependencyCount);
        new FileInfo(probe.ClientPackagePath).Length.ShouldBeLessThan(MaxPackedClientPackageBytes);

        foreach (string forbidden in s_forbiddenDependencyTerms)
        {
            dependencyIds.ShouldNotContain(
                id => id.Contains(forbidden, StringComparison.OrdinalIgnoreCase),
                $"Client package must not declare forbidden dependency '{forbidden}'. Nuspec: {nuspecXml}");
        }
    }

    [Fact]
    public void CleanPackageConsumer_RegistersTypedClientsWithoutForbiddenTransitivePackages()
    {
        ClientPackageProbe probe = fixture.Probe;
        string consumerDirectory = Path.Combine(fixture.WorkDirectory, "consumer");
        Directory.CreateDirectory(consumerDirectory);

        string projectPath = Path.Combine(consumerDirectory, "Consumer.csproj");
        File.WriteAllText(
            projectPath,
            $$"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <OutputType>Exe</OutputType>
                <TargetFramework>net11.0</TargetFramework>
                <ImplicitUsings>enable</ImplicitUsings>
                <Nullable>enable</Nullable>
                <RestoreNoCache>true</RestoreNoCache>
                <RestorePackagesPath>$(MSBuildProjectDirectory)\packages</RestorePackagesPath>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Hexalith.Parties.Client" Version="{{probe.ClientPackageVersion}}" />
              </ItemGroup>
            </Project>
            """);


        File.WriteAllText(
            Path.Combine(consumerDirectory, "Program.cs"),
            """
            using Hexalith.Parties.Client.Abstractions;
            using Hexalith.Parties.Client.Extensions;
            using Microsoft.Extensions.Configuration;
            using Microsoft.Extensions.DependencyInjection;

            IConfiguration configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Parties:BaseUrl"] = "https://eventstore.example",
                    ["Parties:Tenant"] = "tenant-a",
                })
                .Build();

            var services = new ServiceCollection();
            IServiceCollection returned = services.AddPartiesClient(configuration);
            if (!ReferenceEquals(services, returned))
            {
                throw new InvalidOperationException("AddPartiesClient must return the original service collection.");
            }

            Type[] sharedFrameworkTypes =
            [
                typeof(IConfiguration),
                typeof(IServiceCollection),
                typeof(System.Diagnostics.Metrics.IMeterFactory),
                typeof(Microsoft.Extensions.Logging.ILogger),
            ];
            if (sharedFrameworkTypes.Any(type => string.IsNullOrEmpty(type.Assembly.Location)))
            {
                throw new InvalidOperationException("The shared framework abstraction closure must resolve.");
            }

            using ServiceProvider provider = services.BuildServiceProvider();
            _ = provider.GetRequiredService<IPartiesCommandClient>();
            _ = provider.GetRequiredService<IPartiesQueryClient>();
            """);

        ClientPackageFixture.RunDotnet("build", $"\"{projectPath}\" --configuration {PackageTestProcess.ProbeConfiguration}", consumerDirectory);
        string listOutput = ClientPackageFixture.RunDotnet(
            "package",
            $"list --project \"{projectPath}\" --include-transitive",
            consumerDirectory);
        string assetsJson = File.ReadAllText(Path.Combine(consumerDirectory, "obj", "project.assets.json"));
        assetsJson.ShouldContain($"Hexalith.EventStore.Contracts/{probe.EventStoreVersion}");

        foreach (string forbidden in s_forbiddenDependencyTerms)
        {
            listOutput.ShouldNotContain(forbidden);
        }
    }

    private static IReadOnlyList<string> ReadDependencyIds(string nuspecXml)
    {
        XDocument document = XDocument.Parse(nuspecXml);

        return
        [
            .. document
                .Descendants()
                .Where(static element => element.Name.LocalName == "dependency")
                .Select(static element => element.Attribute("id")?.Value)
                .Where(static value => !string.IsNullOrWhiteSpace(value))
                .Select(static value => value!)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(static value => value, StringComparer.OrdinalIgnoreCase),
        ];
    }

    private static string ReadDependencyVersion(string nuspecXml, string dependencyId)
    {
        XDocument document = XDocument.Parse(nuspecXml);
        return document
            .Descendants()
            .Single(element =>
                element.Name.LocalName == "dependency"
                && string.Equals(element.Attribute("id")?.Value, dependencyId, StringComparison.Ordinal))
            .Attribute("version")?.Value
            ?? throw new InvalidOperationException($"Dependency {dependencyId} has no version.");
    }
}
