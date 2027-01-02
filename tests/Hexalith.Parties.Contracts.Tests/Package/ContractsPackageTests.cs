using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Text.Json;
using System.Xml.Linq;

using Hexalith.Parties.PackageTests;
using Hexalith.Parties.Contracts;
using Hexalith.Parties.Contracts.Events;
using Hexalith.Parties.Contracts.ValueObjects;

using Shouldly;

namespace Hexalith.Parties.Contracts.Tests.Package;

public sealed class ContractsPackageTests : IClassFixture<ContractsPackageFixture>
{
    internal const string LocalVersionOverride = "0.0.0-local.0";
    internal const string LocalPackVersionProperties = $"-p:MinVerVersionOverride={LocalVersionOverride} -p:PackageVersion={LocalVersionOverride}";

    private readonly ContractsPackageFixture _fixture;
    private readonly ITestOutputHelper _output;

    private static readonly string[] s_forbiddenDependencyTerms =
    [
        "Dapr",
        "Aspire",
        "Hosting",
        "MediatR",
        "FluentValidation",
        "Hexalith.Parties.AdminPortal",
        "Hexalith.Parties.Mcp",
        "Hexalith.Parties.Picker",
        "Hexalith.Parties.Projections",
        "Hexalith.Parties.Security",
        "Hexalith.Parties.Server",
        "Microsoft.AspNetCore.Components",
        "Microsoft.Extensions.Hosting",
    ];

    public ContractsPackageTests(ContractsPackageFixture fixture, ITestOutputHelper output)
    {
        _fixture = fixture;
        _output = output;
    }

    [Fact]
    public void PackedContractsPackage_HasContractSpecificMetadataAndXmlDocs()
    {
        ContractsPackageArtifacts package = _fixture.Artifacts;

        using ZipArchive archive = ZipFile.OpenRead(package.PartiesPackagePath);
        ZipArchiveEntry nuspecEntry = archive.Entries.Single(entry => entry.FullName.EndsWith(".nuspec", StringComparison.Ordinal));
        XDocument nuspec = XDocument.Load(nuspecEntry.Open());
        XNamespace ns = nuspec.Root!.Name.Namespace;

        string description = nuspec.Root
            .Element(ns + "metadata")!
            .Element(ns + "description")!
            .Value;
        string tags = nuspec.Root
            .Element(ns + "metadata")!
            .Element(ns + "tags")!
            .Value;

        description.ShouldContain("contract types", Case.Insensitive);
        description.ShouldNotContain("microservice", Case.Insensitive);
        tags.ShouldContain("contracts", Case.Insensitive);
        tags.ShouldNotContain("dapr", Case.Insensitive);

        archive.Entries.ShouldContain(entry => entry.FullName == "lib/net11.0/Hexalith.Parties.Contracts.dll");
        ZipArchiveEntry xmlEntry = archive.Entries.Single(entry => entry.FullName == "lib/net11.0/Hexalith.Parties.Contracts.xml");
        XDocument xmlDocs = XDocument.Load(xmlEntry.Open());
        string docs = xmlDocs.ToString(SaveOptions.DisableFormatting);

        docs.ShouldContain("T:Hexalith.Parties.Contracts.Queries.GetParty");
        docs.ShouldContain("T:Hexalith.Parties.Contracts.Queries.ListParties");
        docs.ShouldContain("T:Hexalith.Parties.Contracts.Queries.SearchParties");
        docs.ShouldContain("T:Hexalith.Parties.Contracts.Events.PartyMerged");
        docs.ShouldContain("T:Hexalith.Parties.Contracts.Models.TemporalNameResult");
    }

    [Fact]
    public void PackedContractsPackage_DependencyGraphStaysContractOnly()
    {
        ContractsPackageArtifacts package = _fixture.Artifacts;

        string[] dependencies = ReadDependencyIds(package.PartiesPackagePath);

        dependencies.ShouldBe(["ByteAether.Ulid", "Hexalith.Commons.UniqueIds", "Hexalith.EventStore.Contracts", "Hexalith.McpCli.Abstractions"]);
        ReadDependencyVersion(package.PartiesPackagePath, "Hexalith.EventStore.Contracts")
            .ShouldBe(package.EventStoreVersion);
        ReadDependencyVersion(package.PartiesPackagePath, "Hexalith.McpCli.Abstractions")
            .ShouldBe(package.McpCliVersion);
        AssertNoForbiddenDependencyIds(dependencies, package.PartiesPackagePath);
    }

    [Fact]
    public void PackedContractsPackage_PassesSharedMcpCliCatalogAndVectorGates()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "The pinned McpCli replay selects over process pipes and requires POSIX.");
        ContractsPackageArtifacts package = _fixture.Artifacts;
        string root = ContractsPackageFixture.FindRepoRoot();
        string tools = Path.Combine(root, "references", "Hexalith.McpCli", "tools", "conformance-vectors", "v1");
        string requirements = Path.Combine(tools, "requirements.txt");
        File.Exists(requirements).ShouldBeTrue("Initialize the root-declared Hexalith.McpCli reference.");

        string executable = ResolveMcpCliPythonExecutable(requirements, package.WorkingDirectory, root);

        var runner = new ProcessStartInfo(executable)
        {
            ArgumentList =
            {
                "-I", "-B", Path.Combine(root, "scripts", "verify-mcpcli-contracts.py"),
                package.PartiesPackagePath, Path.Combine(package.WorkingDirectory, "mcpcli-verification"),
            },
        };
        PackageTestProcess.RemoveSourceMappingEnvironment(runner);
        // The pinned verifier invokes a fresh Python process for replay without -I or -B.
        foreach (string key in runner.Environment.Keys.Where(key => key.StartsWith("PYTHON", StringComparison.OrdinalIgnoreCase)).ToArray())
        {
            runner.Environment.Remove(key);
        }
        runner.Environment["PYTHONDONTWRITEBYTECODE"] = "1";
        // Match the exact producer dependency's CLR identity in the verifier's private host.
        // The pinned host's early routing export reflects over the package before the Catalog binder runs.
        runner.Environment["Version"] = package.McpCliVersion;
        PackageTestProcessResult verification = PackageTestProcess.Run(runner, root, processTimeoutMilliseconds: 600_000);
        verification.ExitCode.ShouldBe(0, verification.Diagnostic);
        foreach (string report in verification.StandardError.Split('\n'))
        {
            if (report.StartsWith("reported:", StringComparison.Ordinal))
            {
                _output.WriteLine(report.TrimEnd('\r'));
            }
        }
    }

    [Fact]
    public void PackedEventStoreContractsPackage_DoesNotLeakDaprOrInfrastructureDependencies()
    {
        // EventStore.Contracts remains a contract-only dependency alongside the declaration-only
        // McpCli.Abstractions package. AC1 therefore requires proving the transitive nuspec of EventStore.Contracts
        // is also contract-only — otherwise a consumer of Parties.Contracts inherits the leak.
        ContractsPackageArtifacts package = _fixture.Artifacts;

        string[] dependencies = ReadDependencyIds(package.EventStoreContractsPackagePath);

        AssertNoForbiddenDependencyIds(dependencies, package.EventStoreContractsPackagePath);
    }

    [Fact]
    public void CleanPackageConsumer_CompilesRepresentativeContractSurfaceAndMetadata()
    {
        ContractsPackageArtifacts package = _fixture.Artifacts;
        string consumerDirectory = Path.Combine(package.WorkingDirectory, "consumer");
        Directory.CreateDirectory(consumerDirectory);

        File.WriteAllText(
            Path.Combine(consumerDirectory, "Consumer.csproj"),
            $$"""
            <Project Sdk="Microsoft.NET.Sdk">
              <PropertyGroup>
                <OutputType>Exe</OutputType>
                <TargetFramework>net11.0</TargetFramework>
                <ImplicitUsings>enable</ImplicitUsings>
                <Nullable>enable</Nullable>
                <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
                <RestoreAdditionalProjectSources>{{package.PackageFeed}}</RestoreAdditionalProjectSources>
                <RestoreNoCache>true</RestoreNoCache>
                <RestorePackagesPath>{{Path.Combine(consumerDirectory, "packages")}}</RestorePackagesPath>
              </PropertyGroup>
              <ItemGroup>
                <PackageReference Include="Hexalith.Parties.Contracts" Version="{{package.PartiesVersion}}" />
              </ItemGroup>
            </Project>
            """);
        File.WriteAllText(
            Path.Combine(consumerDirectory, "Program.cs"),
            """
            using Hexalith.Parties.Contracts;
            using Hexalith.Parties.Contracts.Commands;
            using Hexalith.Parties.Contracts.Events;
            using Hexalith.Parties.Contracts.Models;
            using Hexalith.Parties.Contracts.Results;
            using Hexalith.Parties.Contracts.Queries;
            using Hexalith.Parties.Contracts.Search;
            using Hexalith.Parties.Contracts.Security;
            using Hexalith.Parties.Contracts.State;
            using Hexalith.Parties.Contracts.ValueObjects;

            Type[] contractTypes =
            [
                typeof(GetParty),
                typeof(ListParties),
                typeof(SearchParties),
                typeof(CreateParty),
                typeof(UpdatePersonDetails),
                typeof(PartyCreated),
                typeof(PartyMerged),
                typeof(PartyDetail),
                typeof(PartyIndexEntry),
                typeof(PartySearchResult),
                typeof(CompositeCommandResult),
                typeof(PartyCommandResult),
                typeof(IPartySearchProvider),
                typeof(IPersonalDataCommandGuard),
                typeof(PartyState),
                typeof(PersonDetails),
                typeof(PersonalDataAttribute),
            ];

            bool firstNameClassified = typeof(PersonDetails)
                .GetProperty(nameof(PersonDetails.FirstName))!
                .IsDefined(typeof(PersonalDataAttribute), inherit: true);

            if (!firstNameClassified || contractTypes.Length < 14)
            {
                throw new InvalidOperationException("Representative contract surface was not available.");
            }
            """);

        RunDotnet($"build Consumer.csproj --configuration {PackageTestProcess.ProbeConfiguration}", consumerDirectory);

        string assetsJson = File.ReadAllText(Path.Combine(consumerDirectory, "obj", "project.assets.json"));
        assetsJson.ShouldContain("Hexalith.Parties.Contracts");
        assetsJson.ShouldContain($"Hexalith.EventStore.Contracts/{package.EventStoreVersion}");
        AssertContractOnlyRestoreAssets(assetsJson);
    }

    [Fact]
    public void PersonalDataMetadata_IsVisibleFromPackagedContractsAssembly()
    {
        ContractsPackageArtifacts package = _fixture.Artifacts;
        ExtractPackageAssemblies(package.PackageFeed, package.WorkingDirectory);
        CopyTestOutputDependencyAssemblies(package.WorkingDirectory);

        ResolveEventHandler resolver = (_, args) =>
        {
            string dependencyPath = Path.Combine(package.WorkingDirectory, new AssemblyName(args.Name).Name + ".dll");
            return File.Exists(dependencyPath) ? Assembly.LoadFile(dependencyPath) : null;
        };

        AppDomain.CurrentDomain.AssemblyResolve += resolver;
        try
        {
            string assemblyPath = Path.Combine(package.WorkingDirectory, "Hexalith.Parties.Contracts.dll");
            Assembly packagedAssembly = Assembly.LoadFile(assemblyPath);

            Type personalDataAttribute = packagedAssembly.GetType("Hexalith.Parties.Contracts.PersonalDataAttribute", throwOnError: true)!;

            // Cross-surface representative checks. Story 3.1 keeps personal-data classification
            // for representative commands, events, models, state, and value objects; the packaged
            // assembly must surface every one of them without help from the source build.
            (string TypeName, string PropertyName)[] requiredMarkers =
            [
                ("Hexalith.Parties.Contracts.Commands.AddContactChannel", "Value"),
                ("Hexalith.Parties.Contracts.Commands.AddIdentifier", "Value"),
                ("Hexalith.Parties.Contracts.Commands.UpdateContactChannel", "Value"),
                ("Hexalith.Parties.Contracts.Events.ContactChannelAdded", "Value"),
                ("Hexalith.Parties.Contracts.Events.IdentifierAdded", "Value"),
                ("Hexalith.Parties.Contracts.Events.PartyDisplayNameDerived", "DisplayName"),
                ("Hexalith.Parties.Contracts.Models.PartyDetail", "DisplayName"),
                ("Hexalith.Parties.Contracts.Models.PartyIndexEntry", "DisplayName"),
                ("Hexalith.Parties.Contracts.Models.TemporalNameResult", "DisplayName"),
                ("Hexalith.Parties.Contracts.State.PartyState", "DisplayName"),
                ("Hexalith.Parties.Contracts.ValueObjects.PersonDetails", "FirstName"),
                ("Hexalith.Parties.Contracts.ValueObjects.PersonDetails", "LastName"),
                ("Hexalith.Parties.Contracts.ValueObjects.EmailAddress", "Address"),
                ("Hexalith.Parties.Contracts.ValueObjects.PhoneNumber", "Number"),
                ("Hexalith.Parties.Contracts.ValueObjects.PostalAddress", "Street"),
                ("Hexalith.Parties.Contracts.ValueObjects.SocialMediaHandle", "Handle"),
                ("Hexalith.Parties.Contracts.ValueObjects.PartyIdentifier", "Value"),
                ("Hexalith.Parties.Contracts.ValueObjects.NameHistoryEntry", "DisplayName"),
            ];

            string[] missing = requiredMarkers
                .Where(marker =>
                {
                    Type packagedType = packagedAssembly.GetType(marker.TypeName, throwOnError: true)!;
                    PropertyInfo property = packagedType.GetProperty(marker.PropertyName, BindingFlags.Public | BindingFlags.Instance)
                        ?? throw new InvalidOperationException($"Property {marker.TypeName}.{marker.PropertyName} not found in packaged assembly.");
                    return !property.IsDefined(personalDataAttribute, inherit: true);
                })
                .Select(marker => $"{marker.TypeName}.{marker.PropertyName}")
                .Order(StringComparer.Ordinal)
                .ToArray();

            missing.ShouldBeEmpty("Required personal-data markers must remain discoverable from the packaged Contracts assembly.");
        }
        finally
        {
            AppDomain.CurrentDomain.AssemblyResolve -= resolver;
        }
    }

    private static void ExtractPackageAssemblies(string packageFeed, string outputDirectory)
    {
        foreach (string packagePath in Directory.GetFiles(packageFeed, "*.nupkg", SearchOption.TopDirectoryOnly))
        {
            using ZipArchive archive = ZipFile.OpenRead(packagePath);
            foreach (ZipArchiveEntry entry in archive.Entries.Where(static item =>
                item.FullName.StartsWith("lib/net11.0/", StringComparison.Ordinal)
                && item.FullName.EndsWith(".dll", StringComparison.Ordinal)))
            {
                entry.ExtractToFile(Path.Combine(outputDirectory, Path.GetFileName(entry.FullName)), overwrite: true);
            }
        }
    }

    private static void CopyTestOutputDependencyAssemblies(string outputDirectory)
    {
        string[] dependencyNames =
        [
            "ByteAether.Ulid.dll",
        ];

        foreach (string dependencyName in dependencyNames)
        {
            string source = Path.Combine(AppContext.BaseDirectory, dependencyName);
            if (File.Exists(source))
            {
                File.Copy(source, Path.Combine(outputDirectory, dependencyName), overwrite: true);
            }
        }
    }

    private static string[] ReadDependencyIds(string packagePath)
    {
        using ZipArchive archive = ZipFile.OpenRead(packagePath);
        ZipArchiveEntry nuspecEntry = archive.Entries.Single(entry => entry.FullName.EndsWith(".nuspec", StringComparison.Ordinal));
        XDocument nuspec = XDocument.Load(nuspecEntry.Open());
        XNamespace ns = nuspec.Root!.Name.Namespace;

        return nuspec
            .Descendants(ns + "dependency")
            .Select(element => (string?)element.Attribute("id") ?? string.Empty)
            .Order(StringComparer.Ordinal)
            .ToArray();
    }

    private static string ReadDependencyVersion(string packagePath, string dependencyId)
    {
        using ZipArchive archive = ZipFile.OpenRead(packagePath);
        ZipArchiveEntry nuspecEntry = archive.Entries.Single(entry => entry.FullName.EndsWith(".nuspec", StringComparison.Ordinal));
        XDocument nuspec = XDocument.Load(nuspecEntry.Open());
        XNamespace ns = nuspec.Root!.Name.Namespace;

        return nuspec
            .Descendants(ns + "dependency")
            .Single(element => string.Equals((string?)element.Attribute("id"), dependencyId, StringComparison.Ordinal))
            .Attribute("version")?.Value
            ?? throw new InvalidOperationException($"Dependency {dependencyId} has no version in {packagePath}.");
    }

    [Fact]
    public void ContractRestoreAssets_AllowFrameworkPruningMetadata()
    {
        const string assets = """
            {"libraries":{"Hexalith.Parties.Contracts/1.0.0":{}},"project":{"frameworks":{"net11.0":{"prunePackageReferences":{"Microsoft.Extensions.Hosting":{"version":"11.0.0"}}}}}}
            """;

        AssertContractOnlyRestoreAssets(assets);
    }

    [Theory]
    [InlineData("Dapr.Client")]
    [InlineData("Microsoft.Extensions.Hosting")]
    public void ContractRestoreAssets_RejectInfrastructureLibraries(string packageId)
    {
        string assets = JsonSerializer.Serialize(new
        {
            libraries = new Dictionary<string, object> { [packageId + "/1.0.0"] = new { } },
        });

        Should.Throw<ShouldAssertException>(() => AssertContractOnlyRestoreAssets(assets));
    }

    private static void AssertContractOnlyRestoreAssets(string assetsJson)
    {
        using JsonDocument document = JsonDocument.Parse(assetsJson);
        string[] dependencies = document.RootElement.GetProperty("libraries")
            .EnumerateObject()
            .Select(library => library.Name.Split('/')[0])
            .ToArray();

        AssertNoForbiddenDependencyIds(dependencies, "project.assets.json libraries");
    }

    private static void AssertNoForbiddenDependencyIds(string[] dependencies, string packagePath)
    {
        string[] violations = dependencies
            .Where(dependency => s_forbiddenDependencyTerms
                .Any(term => dependency.Contains(term, StringComparison.OrdinalIgnoreCase)))
            .ToArray();

        violations.ShouldBeEmpty($"Packed dependencies in {packagePath} must not include forbidden infrastructure packages.");
    }

    internal static void RunDotnet(string arguments, string workingDirectory)
        => _ = PackageTestProcess.RunDotnet(arguments, workingDirectory);

    private static string ResolveMcpCliPythonExecutable(string requirementsPath, string workingDirectory, string root)
    {
        const string CheckRequirementsScript =
            "import importlib.metadata, pathlib, sys; "
            + "lines = [line.strip() for line in pathlib.Path(sys.argv[1]).read_text(encoding='utf-8').splitlines() if line.strip() and not line.strip().startswith('#')]; "
            + "assert lines; "
            + "[None for line in lines if '==' not in line and (_ for _ in ()).throw(AssertionError(line))]; "
            + "assert all(importlib.metadata.version(name.strip()) == version.strip() for name, version in (line.split('==', 1) for line in lines))";

        // Reuse an already-provisioned Python interpreter (e.g. runner CI Python or ambient python3)
        // when it satisfies the exact pinned versions in requirements.txt.
        foreach (string candidate in new[] { Environment.GetEnvironmentVariable("HEXALITH_CI_PYTHON"), "python3" }
            .OfType<string>()
            .Where(static value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.Ordinal))
        {
            PackageTestProcessResult probe = PackageTestProcess.Run(
                candidate, ["-I", "-c", CheckRequirementsScript, requirementsPath], root, processTimeoutMilliseconds: 15_000);
            if (probe.ExitCode == 0)
            {
                return candidate;
            }
        }

        string environment = Path.Combine(workingDirectory, "mcpcli-python");
        PackageTestProcessResult prepare = PackageTestProcess.Run("python3", ["-I", "-m", "venv", environment], root);
        prepare.ExitCode.ShouldBe(0, prepare.Diagnostic);
        string executable = Path.Combine(environment, "bin", "python");
        PackageTestProcessResult install = PackageTestProcess.Run(executable,
            ["-I", "-m", "pip", "--isolated", "install", "--disable-pip-version-check", "-r", requirementsPath], root);
        install.ExitCode.ShouldBe(0, install.Diagnostic);
        return executable;
    }
}
