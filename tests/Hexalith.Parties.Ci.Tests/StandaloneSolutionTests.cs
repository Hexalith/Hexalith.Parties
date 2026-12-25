using System.Diagnostics;
using System.Xml.Linq;

using Hexalith.Parties.PackageTests;

namespace Hexalith.Parties.Ci.Tests;

/// <summary>Verifies the complete package-mode solution and its external dependency boundaries.</summary>
public sealed class StandaloneSolutionTests
{
    private const string GatewayTestHostProject =
        "tests/Hexalith.Parties.EventStoreGateway.TestHost/Hexalith.Parties.EventStoreGateway.TestHost.csproj";

    private const string AttachedLifecycleForwarder =
        "tests/Hexalith.Parties.Platform.AttachedLifecycleTests/Hexalith.Parties.Platform.AttachedLifecycleTests.csproj";

    private const string AttachedLifecycleQualification =
        "tests/Hexalith.Parties.Platform.AttachedLifecycleTests/Hexalith.Parties.Platform.AttachedLifecycleQualification.Tests.csproj";

    /// <summary>Verifies that every owned project and the compatibility entry are represented exactly once.</summary>
    [Fact]
    public void StandaloneSolutionContainsEveryOwnedProjectAndNoReferenceEntries()
    {
        XDocument solution = XDocument.Load(CiTestPaths.RepoFile("Hexalith.Parties.Standalone.slnx"));
        string[] projects = solution.Descendants("Project")
            .Select(static project => NormalizePath(project.Attribute("Path")?.Value))
            .Order(StringComparer.Ordinal)
            .ToArray();

        projects.Append(AttachedLifecycleForwarder).Order(StringComparer.Ordinal).ShouldBe(EnumerateOwnedProjectFiles());
        solution.Descendants("File")
            .Count(file => NormalizePath(file.Attribute("Path")?.Value) == AttachedLifecycleForwarder)
            .ShouldBe(1);
        solution.Descendants()
            .Where(static entry => entry.Name.LocalName is "Project" or "File")
            .Select(static entry => NormalizePath(entry.Attribute("Path")?.Value))
            .ShouldAllBe(static path => !path.StartsWith("references/", StringComparison.Ordinal));
    }

    private static string[] EnumerateOwnedProjectFiles() =>
        [
            .. new[] { "samples", "src", "tests" }
                .SelectMany(root => Directory.EnumerateFiles(
                    CiTestPaths.RepoFile(root),
                    "*.csproj",
                    SearchOption.AllDirectories))
                .Where(path => !NormalizePath(Path.GetRelativePath(CiTestPaths.RepositoryRoot, path))
                    .Split('/')
                    .Any(segment => segment is "bin" or "obj"))
                .Select(path => NormalizePath(Path.GetRelativePath(CiTestPaths.RepositoryRoot, path)))
                .Order(StringComparer.Ordinal),
        ];

    /// <summary>Verifies that the canonical solution owns a package-built gateway host.</summary>
    [Fact]
    public void CanonicalSolutionIncludesOwnedPackageBuiltGatewayTestHost()
    {
        XDocument canonicalSolution = XDocument.Load(CiTestPaths.RepoFile("Hexalith.Parties.slnx"));
        canonicalSolution.Descendants("Project")
            .Select(static project => NormalizePath(project.Attribute("Path")?.Value))
            .ShouldContain(GatewayTestHostProject);

        XDocument gatewayHost = XDocument.Load(CiTestPaths.RepoFile(GatewayTestHostProject));
        gatewayHost.Descendants("ProjectReference").ShouldBeEmpty();
        gatewayHost.Descendants("PackageReference")
            .Single(reference => string.Equals(
                (string?)reference.Attribute("Include"),
                "Hexalith.EventStore.Gateway",
                StringComparison.Ordinal))
            .Attribute("Version")
            .ShouldBeNull();
    }

    /// <summary>Verifies that gateway tests use the production host in source mode and the owned host in package mode.</summary>
    [Fact]
    public void GatewayTestsSelectHostByDependencyMode()
    {
        XDocument testsProject = XDocument.Load(CiTestPaths.RepoFile(
            "tests/Hexalith.Parties.Tests/Hexalith.Parties.Tests.csproj"));
        XElement[] aliasedHosts = testsProject.Descendants("ProjectReference")
            .Where(reference => reference.Elements("Aliases").Any(alias => alias.Value == "eventstore"))
            .ToArray();

        aliasedHosts.Length.ShouldBe(2);
        aliasedHosts.Any(reference =>
            ((string?)reference.Attribute("Include"))?.EndsWith(
                @"\Hexalith.EventStore\Hexalith.EventStore.csproj",
                StringComparison.Ordinal) == true
            && string.Equals(
                (string?)reference.Attribute("Condition"),
                "'$(HexalithEventStoreFromSource)' == 'true'",
                StringComparison.Ordinal)).ShouldBeTrue();
        aliasedHosts.Any(reference =>
            ((string?)reference.Attribute("Include"))?.EndsWith(
                @"\Hexalith.Parties.EventStoreGateway.TestHost.csproj",
                StringComparison.Ordinal) == true
            && string.Equals(
                (string?)reference.Attribute("Condition"),
                "'$(HexalithEventStoreFromSource)' != 'true'",
                StringComparison.Ordinal)).ShouldBeTrue();
    }

    /// <summary>Verifies that AppHost has no compile-time topology-host dependency except Aspire integration.</summary>
    [Fact]
    public void AppHostUsesPathsForExternalTopologyProjects()
    {
        XDocument appHost = XDocument.Load(CiTestPaths.RepoFile("src/Hexalith.Parties.AppHost/Hexalith.Parties.AppHost.csproj"));
        XElement[] projectReferences = appHost.Descendants("ProjectReference").ToArray();
        string[] includes = projectReferences
            .Select(static reference => (string?)reference.Attribute("Include") ?? string.Empty)
            .ToArray();
        XElement eventStoreAspire = projectReferences.Single(reference =>
            ((string?)reference.Attribute("Include"))?.Contains("Hexalith.EventStore.Aspire", StringComparison.Ordinal) == true);
        XElement eventStoreAspirePackage = appHost.Descendants("PackageReference").Single(reference =>
            string.Equals((string?)reference.Attribute("Include"), "Hexalith.EventStore.Aspire", StringComparison.Ordinal));
        string program = CiTestPaths.ReadRepoFile("src/Hexalith.Parties.AppHost/Program.cs");

        includes.ShouldBe(
        [
            @"$(HexalithEventStoreRoot)\src\Hexalith.EventStore.Aspire\Hexalith.EventStore.Aspire.csproj",
            @"..\Hexalith.Parties\Hexalith.Parties.csproj",
            @"..\Hexalith.Parties.Mcp\Hexalith.Parties.Mcp.csproj",
            @"..\Hexalith.Parties.UI\Hexalith.Parties.UI.csproj",
        ]);
        ((string?)eventStoreAspire.Attribute("Condition")).ShouldBe("'$(HexalithEventStoreFromSource)' == 'true'");
        ((string?)eventStoreAspirePackage.Attribute("Condition")).ShouldBe("'$(HexalithEventStoreFromSource)' != 'true'");
        eventStoreAspirePackage.Attribute("Version").ShouldBeNull();
        program.ShouldContain("ReferenceProjectResolver.ResolveRequired");
        program.ShouldContain("builder.AddProject(\"eventstore\", eventStoreProjectPath)");
        program.ShouldContain("builder.AddProject(\"eventstore-admin\", adminServerProjectPath)");
        program.ShouldContain("builder.AddProject(\"eventstore-admin-ui\", adminUiProjectPath)");
        program.ShouldContain("builder.AddProject(\"tenants\", tenantsProjectPath)");
    }

    /// <summary>Verifies the standalone solution builds the complete native qualification graph.</summary>
    /// <param name="solutionName">The owned solution whose default build graph is checked.</param>
    /// <param name="buildLifecycleProjects">Whether lifecycle assemblies are built by default.</param>
    [Theory]
    [InlineData("Hexalith.Parties.Standalone.slnx", true)]
    [InlineData("Hexalith.Parties.slnx", false)]
    public void QualifiedNativeProjectsParticipateInTheSolutionBuild(string solutionName, bool buildLifecycleProjects)
    {
        ArgumentNullException.ThrowIfNull(solutionName);
        XDocument solution = XDocument.Load(CiTestPaths.RepoFile(solutionName));
        XElement integration = solution.Descendants("Project").Single(project =>
            (string?)project.Attribute("Path") == "tests/Hexalith.Parties.Platform.IntegrationTests/Hexalith.Parties.Platform.IntegrationTests.csproj");
        integration.Elements("Build").ShouldBeEmpty();
        string[] lifecycleProjects =
        [
            "tests/Hexalith.Parties.Platform.LifecycleTests/Hexalith.Parties.Platform.LifecycleTests.csproj",
            AttachedLifecycleQualification,
        ];
        foreach (string path in lifecycleProjects)
        {
            XElement native = solution.Descendants("Project").Single(project => (string?)project.Attribute("Path") == path);
            if (buildLifecycleProjects)
            {
                native.Elements("Build").ShouldBeEmpty();
            }
            else
            {
                native.Elements("Build").Single().Attribute("Project")!.Value.ShouldBe("false");
            }
        }
    }

    /// <summary>Verifies that default package-mode evaluation aligns HexalithMcpCliVersion and HexalithTenantsVersion across Parties, RuntimeArtifacts, and Tenants.</summary>
    [Fact]
    public void DefaultCatalogAlignsMcpCliVersionWithTenantsCohort()
    {
        const string expectedTenantsVersion = "8.2.6";
        const string expectedStandaloneMcpCliVersion = "6.0.4";
        string tenantsRequiredVersion = ReadTenantsRequiredMcpCliVersion();
        string buildsCatalogMcpCliVersion = ReadBuildsCatalogMcpCliVersion();
        string tenantsProject = CiTestPaths.RepoFile("references/Hexalith.Tenants/src/Hexalith.Tenants/Hexalith.Tenants.csproj");
        Dictionary<string, string> packageModeProperties = new(StringComparer.Ordinal)
        {
            ["UseHexalithProjectReferences"] = "false",
            ["UseNuGetDeps"] = "true",
        };
        Dictionary<string, string> mappedPackageModeProperties = new(packageModeProperties, StringComparer.Ordinal)
        {
            ["HexalithSourceMappingMode"] = "package",
        };

        string partiesVersion = EffectivePackageVersions.ReadProperty(
            CiTestPaths.RepositoryRoot,
            "HexalithMcpCliVersion",
            "src/Hexalith.Parties/Hexalith.Parties.csproj",
            isolateEnvironment: true,
            globalProperties: packageModeProperties);
        string partiesTenantsVersion = EffectivePackageVersions.ReadProperty(
            CiTestPaths.RepositoryRoot,
            "HexalithTenantsVersion",
            "src/Hexalith.Parties/Hexalith.Parties.csproj",
            isolateEnvironment: true,
            globalProperties: packageModeProperties);
        string runtimeArtifactsVersion = EffectivePackageVersions.ReadProperty(
            CiTestPaths.RepositoryRoot,
            "HexalithMcpCliVersion",
            "tests/Hexalith.Parties.RuntimeArtifacts/Hexalith.Parties.RuntimeArtifacts.csproj",
            isolateEnvironment: true,
            globalProperties: packageModeProperties);
        string runtimeArtifactsTenantsVersion = EffectivePackageVersions.ReadProperty(
            CiTestPaths.RepositoryRoot,
            "HexalithTenantsVersion",
            "tests/Hexalith.Parties.RuntimeArtifacts/Hexalith.Parties.RuntimeArtifacts.csproj",
            isolateEnvironment: true,
            globalProperties: packageModeProperties);
        string tenantsDefaultVersion = EffectivePackageVersions.ReadProperty(
            CiTestPaths.RepositoryRoot,
            "HexalithMcpCliVersion",
            tenantsProject,
            isolateEnvironment: true,
            globalProperties: packageModeProperties);
        string mappedPackageModeVersion = EffectivePackageVersions.ReadProperty(
            CiTestPaths.RepositoryRoot,
            "HexalithMcpCliVersion",
            "src/Hexalith.Parties/Hexalith.Parties.csproj",
            isolateEnvironment: true,
            globalProperties: mappedPackageModeProperties);
        IReadOnlyDictionary<string, string> packages = EffectivePackageVersions.ReadPackages(
            CiTestPaths.RepositoryRoot,
            "src/Hexalith.Parties/Hexalith.Parties.csproj",
            isolateEnvironment: true,
            globalProperties: packageModeProperties);
        IReadOnlyDictionary<string, string> mappedPackages = EffectivePackageVersions.ReadPackages(
            CiTestPaths.RepositoryRoot,
            "src/Hexalith.Parties/Hexalith.Parties.csproj",
            isolateEnvironment: true,
            globalProperties: mappedPackageModeProperties);
        string[] forwardedRuntimeProperties = ReadRuntimeBuildProperties(packageModeProperties)
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        tenantsRequiredVersion.ShouldNotBeNullOrWhiteSpace();
        partiesVersion.ShouldBe(expectedStandaloneMcpCliVersion);
        partiesTenantsVersion.ShouldBe(expectedTenantsVersion);
        runtimeArtifactsVersion.ShouldBe(expectedStandaloneMcpCliVersion);
        runtimeArtifactsTenantsVersion.ShouldBe(expectedTenantsVersion);
        tenantsDefaultVersion.ShouldBe(tenantsRequiredVersion);
        mappedPackageModeVersion.ShouldBe(buildsCatalogMcpCliVersion);
        packages["Hexalith.McpCli.Abstractions"].ShouldBe(expectedStandaloneMcpCliVersion);
        packages["Hexalith.Tenants.Contracts"].ShouldBe(expectedTenantsVersion);
        mappedPackages["Hexalith.McpCli.Abstractions"].ShouldBe(buildsCatalogMcpCliVersion);
        forwardedRuntimeProperties.ShouldContain($"HexalithMcpCliVersion={expectedStandaloneMcpCliVersion}");
        forwardedRuntimeProperties.ShouldContain($"HexalithCatalogMcpCliVersion={expectedStandaloneMcpCliVersion}");
        forwardedRuntimeProperties.ShouldContain($"HexalithTenantsVersion={expectedTenantsVersion}");
    }

    /// <summary>Verifies that EventStore, Tenants, FrontComposer, and Memories defer to the Builds catalog in package mode while standalone retains pins and explicit overrides win.</summary>
    [Fact]
    public void PackageModeDefersFamilyVersionsToBuildsCatalogWhileStandaloneRetainsPinsAndOverridesWin()
    {
        (string Property, string Package, string StandalonePin, string ExplicitOverride)[] families =
        [
            ("HexalithEventStoreVersion", "Hexalith.EventStore.Contracts", "7.6.0", "91.1.1"),
            ("HexalithTenantsVersion", "Hexalith.Tenants.Contracts", "8.2.6", "91.2.1"),
            ("HexalithFrontComposerVersion", "Hexalith.FrontComposer.Shell", "6.6.1", "91.3.1"),
            ("HexalithMemoriesVersion", "Hexalith.Memories.Client.Rest", "4.3.0", "91.4.1"),
        ];

        Dictionary<string, string> standaloneProperties = new(StringComparer.Ordinal)
        {
            ["UseHexalithProjectReferences"] = "false",
            ["UseNuGetDeps"] = "true",
        };
        Dictionary<string, string> packageModeProperties = new(standaloneProperties, StringComparer.Ordinal)
        {
            ["HexalithSourceMappingMode"] = "package",
        };
        Dictionary<string, string> explicitPackageModeProperties = new(packageModeProperties, StringComparer.Ordinal);

        IReadOnlyDictionary<string, string> standalonePackages = EffectivePackageVersions.ReadPackages(
            CiTestPaths.RepositoryRoot,
            "src/Hexalith.Parties/Hexalith.Parties.csproj",
            isolateEnvironment: true,
            globalProperties: standaloneProperties);
        IReadOnlyDictionary<string, string> packageModePackages = EffectivePackageVersions.ReadPackages(
            CiTestPaths.RepositoryRoot,
            "src/Hexalith.Parties/Hexalith.Parties.csproj",
            isolateEnvironment: true,
            globalProperties: packageModeProperties);
        string[] standaloneRuntimeProperties = ReadRuntimeBuildProperties(standaloneProperties)
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        string[] packageModeRuntimeProperties = ReadRuntimeBuildProperties(packageModeProperties)
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        foreach ((string property, string packageId, string standalonePin, string explicitOverride) in families)
        {
            string catalogVersion = ReadBuildsCatalogProperty(property);
            EffectivePackageVersions.ReadProperty(
                CiTestPaths.RepositoryRoot,
                property,
                "src/Hexalith.Parties/Hexalith.Parties.csproj",
                isolateEnvironment: true,
                globalProperties: standaloneProperties).ShouldBe(standalonePin, property);
            standalonePackages[packageId].ShouldBe(standalonePin, packageId);
            standaloneRuntimeProperties.ShouldContain($"{property}={standalonePin}");

            EffectivePackageVersions.ReadProperty(
                CiTestPaths.RepositoryRoot,
                property,
                "src/Hexalith.Parties/Hexalith.Parties.csproj",
                isolateEnvironment: true,
                globalProperties: packageModeProperties).ShouldBe(catalogVersion, property);
            EffectivePackageVersions.ReadProperty(
                CiTestPaths.RepositoryRoot,
                property,
                "tests/Hexalith.Parties.RuntimeArtifacts/Hexalith.Parties.RuntimeArtifacts.csproj",
                isolateEnvironment: true,
                globalProperties: packageModeProperties).ShouldBe(catalogVersion, property);
            packageModePackages[packageId].ShouldBe(catalogVersion, packageId);
            packageModeRuntimeProperties.ShouldContain($"{property}={catalogVersion}");

            explicitPackageModeProperties[property] = explicitOverride;
        }

        IReadOnlyDictionary<string, string> explicitPackages = EffectivePackageVersions.ReadPackages(
            CiTestPaths.RepositoryRoot,
            "src/Hexalith.Parties/Hexalith.Parties.csproj",
            isolateEnvironment: true,
            globalProperties: explicitPackageModeProperties);
        foreach ((string property, string packageId, _, string explicitOverride) in families)
        {
            EffectivePackageVersions.ReadProperty(
                CiTestPaths.RepositoryRoot,
                property,
                "src/Hexalith.Parties/Hexalith.Parties.csproj",
                isolateEnvironment: true,
                globalProperties: explicitPackageModeProperties).ShouldBe(explicitOverride, property);
            explicitPackages[packageId].ShouldBe(explicitOverride, packageId);
        }
    }

    /// <summary>Verifies that explicit HexalithMcpCliVersion overrides and alternate caller catalogs win over the default pin.</summary>
    [Fact]
    public void CallerOverrideAndAlternateCatalogWinOverDefaultMcpCliPin()
    {
        const string explicitVersion = "99.1.1";
        Dictionary<string, string> defaultProperties = new(StringComparer.Ordinal)
        {
            ["UseHexalithProjectReferences"] = "false",
            ["UseNuGetDeps"] = "true",
        };
        string defaultVersion = EffectivePackageVersions.ReadProperty(
            CiTestPaths.RepositoryRoot,
            "HexalithMcpCliVersion",
            "src/Hexalith.Parties/Hexalith.Parties.csproj",
            isolateEnvironment: true,
            globalProperties: defaultProperties);
        explicitVersion.ShouldNotBe(defaultVersion);

        Dictionary<string, string> explicitProperties = new(defaultProperties, StringComparer.Ordinal)
        {
            ["HexalithMcpCliVersion"] = explicitVersion,
        };
        Dictionary<string, string> explicitPackageModeProperties = new(explicitProperties, StringComparer.Ordinal)
        {
            ["HexalithSourceMappingMode"] = "package",
        };

        EffectivePackageVersions.ReadProperty(
            CiTestPaths.RepositoryRoot,
            "HexalithMcpCliVersion",
            "src/Hexalith.Parties/Hexalith.Parties.csproj",
            isolateEnvironment: true,
            globalProperties: explicitProperties).ShouldBe(explicitVersion);
        EffectivePackageVersions.ReadProperty(
            CiTestPaths.RepositoryRoot,
            "HexalithMcpCliVersion",
            "tests/Hexalith.Parties.RuntimeArtifacts/Hexalith.Parties.RuntimeArtifacts.csproj",
            isolateEnvironment: true,
            globalProperties: explicitProperties).ShouldBe(explicitVersion);
        EffectivePackageVersions.ReadPackages(
            CiTestPaths.RepositoryRoot,
            "src/Hexalith.Parties/Hexalith.Parties.csproj",
            isolateEnvironment: true,
            globalProperties: explicitProperties)["Hexalith.McpCli.Abstractions"].ShouldBe(explicitVersion);
        ReadRuntimeBuildProperties(explicitProperties)
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ShouldContain($"HexalithMcpCliVersion={explicitVersion}");
        EffectivePackageVersions.ReadProperty(
            CiTestPaths.RepositoryRoot,
            "HexalithMcpCliVersion",
            "src/Hexalith.Parties/Hexalith.Parties.csproj",
            isolateEnvironment: true,
            globalProperties: explicitPackageModeProperties).ShouldBe(explicitVersion);
        EffectivePackageVersions.ReadPackages(
            CiTestPaths.RepositoryRoot,
            "src/Hexalith.Parties/Hexalith.Parties.csproj",
            isolateEnvironment: true,
            globalProperties: explicitPackageModeProperties)["Hexalith.McpCli.Abstractions"].ShouldBe(explicitVersion);
        ReadRuntimeBuildProperties(explicitPackageModeProperties)
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ShouldContain("HexalithCatalogMcpCliVersion=");

        string tempDirectory = Directory.CreateTempSubdirectory("parties-mcpcli-catalog-").FullName;
        try
        {
            const string catalogVersion = "90.5.1";
            catalogVersion.ShouldNotBe(defaultVersion);
            string catalogPath = Path.Combine(tempDirectory, "alternate-catalog.props");
            new XDocument(
                new XElement(
                    "Project",
                    new XElement(
                        "PropertyGroup",
                        new XElement("HexalithVersionsLoaded", "true"),
                        new XElement("HexalithAspireAppHostSdkVersion", "17.0.0"),
                        new XElement(
                            "HexalithMcpCliVersion",
                            new XAttribute("Condition", "'$(HexalithMcpCliVersion)' == ''"),
                            catalogVersion)),
                    new XElement(
                        "ItemGroup",
                        new XElement(
                            "PackageVersion",
                            new XAttribute("Include", "Hexalith.McpCli.Abstractions"),
                            new XAttribute("Version", "$(HexalithMcpCliVersion)"))))).Save(catalogPath);

            Dictionary<string, string> alternateCatalogProperties = new(defaultProperties, StringComparer.Ordinal)
            {
                ["Hexalith1BuildPackageProps"] = catalogPath,
            };
            Dictionary<string, string> alternateCatalogPackageModeProperties = new(alternateCatalogProperties, StringComparer.Ordinal)
            {
                ["HexalithSourceMappingMode"] = "package",
            };

            EffectivePackageVersions.ReadProperty(
                CiTestPaths.RepositoryRoot,
                "HexalithMcpCliVersion",
                "src/Hexalith.Parties/Hexalith.Parties.csproj",
                isolateEnvironment: true,
                globalProperties: alternateCatalogProperties).ShouldBe(catalogVersion);
            EffectivePackageVersions.ReadProperty(
                CiTestPaths.RepositoryRoot,
                "HexalithMcpCliVersion",
                "tests/Hexalith.Parties.RuntimeArtifacts/Hexalith.Parties.RuntimeArtifacts.csproj",
                isolateEnvironment: true,
                globalProperties: alternateCatalogProperties).ShouldBe(catalogVersion);
            EffectivePackageVersions.ReadPackages(
                CiTestPaths.RepositoryRoot,
                "src/Hexalith.Parties/Hexalith.Parties.csproj",
                isolateEnvironment: true,
                globalProperties: alternateCatalogProperties)["Hexalith.McpCli.Abstractions"].ShouldBe(catalogVersion);
            ReadRuntimeBuildProperties(alternateCatalogProperties)
                .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ShouldContain($"HexalithMcpCliVersion={catalogVersion}");
            EffectivePackageVersions.ReadProperty(
                CiTestPaths.RepositoryRoot,
                "HexalithMcpCliVersion",
                "src/Hexalith.Parties/Hexalith.Parties.csproj",
                isolateEnvironment: true,
                globalProperties: alternateCatalogPackageModeProperties).ShouldBe(catalogVersion);
            EffectivePackageVersions.ReadPackages(
                CiTestPaths.RepositoryRoot,
                "src/Hexalith.Parties/Hexalith.Parties.csproj",
                isolateEnvironment: true,
                globalProperties: alternateCatalogPackageModeProperties)["Hexalith.McpCli.Abstractions"].ShouldBe(catalogVersion);
            ReadRuntimeBuildProperties(alternateCatalogPackageModeProperties)
                .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ShouldContain("HexalithCatalogMcpCliVersion=");
        }
        finally
        {
            Directory.Delete(tempDirectory, recursive: true);
        }
    }

    private static string ReadRuntimeBuildProperties(IReadOnlyDictionary<string, string> globalProperties)
    {
        ProcessStartInfo startInfo = new("dotnet");
        startInfo.ArgumentList.Add("msbuild");
        startInfo.ArgumentList.Add(CiTestPaths.RepoFile("tests/Hexalith.Parties.RuntimeArtifacts/Hexalith.Parties.RuntimeArtifacts.csproj"));
        startInfo.ArgumentList.Add("-nologo");
        startInfo.ArgumentList.Add("-p:Configuration=Release");
        startInfo.ArgumentList.Add("-getProperty:_PartiesRuntimeBuildProperties");
        foreach ((string name, string value) in globalProperties)
        {
            startInfo.ArgumentList.Add($"-p:{name}={value}");
        }

        HashSet<string> platform = new(StringComparer.OrdinalIgnoreCase)
        {
            "PATH", "PATHEXT", "HOME", "USERPROFILE", "TMP", "TEMP", "TMPDIR", "SystemRoot",
            "SystemDrive", "WINDIR", "COMSPEC", "APPDATA", "LOCALAPPDATA", "ProgramFiles",
            "ProgramFiles(x86)", "ProgramW6432", "DOTNET_ROOT", "DOTNET_ROOT_X64", "DOTNET_ROOT_X86",
            "LD_LIBRARY_PATH", "DYLD_LIBRARY_PATH", "LANG", "LC_ALL", "DOTNET_SYSTEM_GLOBALIZATION_INVARIANT",
        };
        foreach (string name in startInfo.Environment.Keys.Where(name => !platform.Contains(name)).ToArray())
        {
            startInfo.Environment.Remove(name);
        }

        startInfo.Environment["DOTNET_CLI_USE_MSBUILD_SERVER"] = "false";
        startInfo.Environment["MSBUILDUSESERVER"] = "0";
        PackageTestProcessResult result = PackageTestProcess.Run(startInfo, CiTestPaths.RepositoryRoot, 30_000);
        result.ExitCode.ShouldBe(0, result.Diagnostic);
        return result.StandardOutput.Trim();
    }

    private static string ReadTenantsRequiredMcpCliVersion()
    {
        XDocument tenantsTargets = XDocument.Load(CiTestPaths.RepoFile("references/Hexalith.Tenants/Directory.Build.targets"));
        XElement guard = tenantsTargets.Descendants("Target")
            .Single(target => string.Equals((string?)target.Attribute("Name"), "ValidateCanonicalBoundaryPackageCohort", StringComparison.Ordinal))
            .Elements("Error")
            .Single(error => ((string?)error.Attribute("Condition"))?.Contains("'$(HexalithMcpCliVersion)' != '", StringComparison.Ordinal) == true);
        string condition = (string)guard.Attribute("Condition")!;
        const string marker = "'$(HexalithMcpCliVersion)' != '";
        int start = condition.IndexOf(marker, StringComparison.Ordinal) + marker.Length;
        int end = condition.IndexOf('\'', start);
        end.ShouldBeGreaterThan(start, $"Could not extract HexalithMcpCliVersion literal from Tenants guard: {condition}");
        condition.IndexOf(marker, end, StringComparison.Ordinal).ShouldBe(-1, $"Multiple HexalithMcpCliVersion literals found in Tenants guard: {condition}");
        return condition[start..end];
    }

    private static string ReadBuildsCatalogMcpCliVersion() =>
        ReadBuildsCatalogProperty("HexalithMcpCliVersion");

    private static string ReadBuildsCatalogProperty(string propertyName)
    {
        XDocument buildsCatalog = XDocument.Load(CiTestPaths.RepoFile("references/Hexalith.Builds/Props/Directory.Packages.props"));
        string version = buildsCatalog.Root!
            .Elements("PropertyGroup")
            .Elements(propertyName)
            .Single()
            .Value
            .Trim();
        version.ShouldNotBeNullOrWhiteSpace();
        return version;
    }

    private static string NormalizePath(string? path) =>
        (path ?? throw new InvalidDataException("A solution entry is missing its Path attribute."))
            .Replace('\\', '/');
}
