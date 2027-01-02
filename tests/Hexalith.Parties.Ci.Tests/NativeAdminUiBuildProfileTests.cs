using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Text.Json;
using System.Xml.Linq;

using Hexalith.Parties.PackageTests;

namespace Hexalith.Parties.Ci.Tests;

/// <summary>Checks the properties and artifact returned by the actual nested native UI build target.</summary>
/// <param name="parallel">Lazy parallel fixture for independent native UI build profiles.</param>
public sealed class NativeAdminUiBuildProfileTests(NativeAdminUiBuildProfileTests.ParallelProfileFixture parallel)
    : IClassFixture<NativeAdminUiBuildProfileTests.ParallelProfileFixture>
{
    /// <summary>Runs independent native UI qualification cases concurrently while preserving per-row reporting.</summary>
    public sealed class ParallelProfileFixture : IDisposable
    {
        private readonly string _archiveWorkspace = Directory.CreateTempSubdirectory("parties-native-ui-legacy-archive-").FullName;
        private readonly Lazy<string> _legacyOwnerArchive;
        private readonly Lazy<IReadOnlyDictionary<string, Exception?>> _deliveredOwnerResults;
        private readonly Lazy<IReadOnlyDictionary<string, Exception?>> _historicalResults;
        private readonly Lazy<IReadOnlyDictionary<string, Exception?>> _cleanRebuildResults;
        private readonly Lazy<IReadOnlyDictionary<string, (PackageTestProcessResult Process, bool CompilerInvoked, bool ManifestExists, bool TargetExists)>> _unqualifiedResults;

        /// <summary>Initializes lazy parallel runners for the theory methods in this class.</summary>
        public ParallelProfileFixture()
        {
            _legacyOwnerArchive = new(ExportLegacyOwnerArchive, LazyThreadSafetyMode.ExecutionAndPublication);
            _deliveredOwnerResults = new(RunDeliveredOwnerInParallel, LazyThreadSafetyMode.ExecutionAndPublication);
            _historicalResults = new(RunHistoricalCompatibilityInParallel, LazyThreadSafetyMode.ExecutionAndPublication);
            _cleanRebuildResults = new(RunCleanRebuildsInParallel, LazyThreadSafetyMode.ExecutionAndPublication);
            _unqualifiedResults = new(RunUnqualifiedChecksInParallel, LazyThreadSafetyMode.ExecutionAndPublication);
        }

        internal void AssertDeliveredOwner(string sdkVersion)
        {
            if (_deliveredOwnerResults.Value[sdkVersion] is { } error)
            {
                ExceptionDispatchInfo.Capture(error).Throw();
            }
        }

        internal void AssertHistorical(string sdkVersion)
        {
            if (_historicalResults.Value[sdkVersion] is { } error)
            {
                ExceptionDispatchInfo.Capture(error).Throw();
            }
        }

        internal void AssertCleanRebuild(string mode, string? explicitSdkVersion)
        {
            if (_cleanRebuildResults.Value[CleanRebuildKey(mode, explicitSdkVersion)] is { } error)
            {
                ExceptionDispatchInfo.Capture(error).Throw();
            }
        }

        internal (PackageTestProcessResult Process, bool CompilerInvoked, bool ManifestExists, bool TargetExists) GetUnqualified(string sdkVersion)
            => _unqualifiedResults.Value[sdkVersion];

        /// <inheritdoc />
        public void Dispose()
        {
            try
            {
                if (Directory.Exists(_archiveWorkspace))
                {
                    Directory.Delete(_archiveWorkspace, recursive: true);
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        private string ExportLegacyOwnerArchive()
        {
            const string LegacyOwner = "1885c4e842523c390e8601175673470e316ffc6f";
            string owner = CiTestPaths.RepoFile("references/Hexalith.EventStore");
            string archive = Path.Combine(_archiveWorkspace, "owner.zip");
            PackageTestProcessResult export = PackageTestProcess.Run("git",
                ["archive", "--format=zip", "--output", archive, LegacyOwner, "--", "src/Hexalith.EventStore.Admin.UI",
                    ".editorconfig", "global.json", "Directory.Build.props", "Directory.Build.targets",
                    "Directory.Packages.props", "buildTransitive", "README.md"], owner);
            export.ExitCode.ShouldBe(0, "The historical controls require EventStore v7.3.0 in the direct checkout. " + export.Diagnostic);
            return archive;
        }

        private IReadOnlyDictionary<string, Exception?> RunHistoricalCompatibilityInParallel()
        {
            string[] versions = typeof(NativeAdminUiBuildProfileTests)
                .GetMethod(nameof(MappedPackageArtifactRetainsHistoricalOwnerCompatibility))!
                .GetCustomAttributes<InlineDataAttribute>()
                .Select(static attr => (string)attr.Data[0]!)
                .ToArray();
            string archivePath = _legacyOwnerArchive.Value;
            (string Version, Exception? Error)[] outcomes = new (string, Exception?)[versions.Length];
            Parallel.For(0, versions.Length, new ParallelOptions { MaxDegreeOfParallelism = Math.Min(Environment.ProcessorCount, 4) }, index =>
            {
                string version = versions[index];
                try
                {
                    VerifyNativeArtifact(version, historicalOwner: true, preExportedLegacyArchive: archivePath);
                    outcomes[index] = (version, null);
                }
                catch (Exception ex)
                {
                    outcomes[index] = (version, ex);
                }
            });
            return outcomes.ToDictionary(static item => item.Version, static item => item.Error, StringComparer.Ordinal);
        }

        private static IReadOnlyDictionary<string, Exception?> RunDeliveredOwnerInParallel()
        {
            string[] versions = typeof(NativeAdminUiBuildProfileTests)
                .GetMethod(nameof(MappedPackageArtifactQualifiesTheDeliveredOwner))!
                .GetCustomAttributes<InlineDataAttribute>()
                .Select(static attr => (string)attr.Data[0]!)
                .ToArray();
            (string Version, Exception? Error)[] outcomes = new (string, Exception?)[versions.Length];
            Parallel.For(0, versions.Length, new ParallelOptions { MaxDegreeOfParallelism = Math.Min(Environment.ProcessorCount, 2) }, index =>
            {
                string version = versions[index];
                try
                {
                    VerifyNativeArtifact(version, historicalOwner: false);
                    outcomes[index] = (version, null);
                }
                catch (Exception ex)
                {
                    outcomes[index] = (version, ex);
                }
            });
            return outcomes.ToDictionary(static item => item.Version, static item => item.Error, StringComparer.Ordinal);
        }

        private static string CleanRebuildKey(string mode, string? explicitSdkVersion)
            => $"{mode}|{explicitSdkVersion ?? "<catalog>"}";

        private static IReadOnlyDictionary<string, Exception?> RunCleanRebuildsInParallel()
        {
            (string Mode, string? ExplicitSdkVersion)[] cases = typeof(NativeAdminUiBuildProfileTests)
                .GetMethod(nameof(CleanHostedPackageRebuildQualifiesTheNativeOwner))!
                .GetCustomAttributes<InlineDataAttribute>()
                .Select(static attr => ((string)attr.Data[0]!, (string?)attr.Data[1]))
                .ToArray();
            (string Key, Exception? Error)[] outcomes = new (string, Exception?)[cases.Length];
            Parallel.For(0, cases.Length, new ParallelOptions { MaxDegreeOfParallelism = Math.Min(Environment.ProcessorCount, 3) }, index =>
            {
                (string mode, string? explicitSdkVersion) = cases[index];
                try
                {
                    RunCleanHostedPackageRebuild(mode, explicitSdkVersion);
                    outcomes[index] = (CleanRebuildKey(mode, explicitSdkVersion), null);
                }
                catch (Exception ex)
                {
                    outcomes[index] = (CleanRebuildKey(mode, explicitSdkVersion), ex);
                }
            });
            return outcomes.ToDictionary(static item => item.Key, static item => item.Error, StringComparer.Ordinal);
        }

        private static IReadOnlyDictionary<string, (PackageTestProcessResult Process, bool CompilerInvoked, bool ManifestExists, bool TargetExists)> RunUnqualifiedChecksInParallel()
        {
            string[] versions = typeof(NativeAdminUiBuildProfileTests)
                .GetMethod(nameof(MappedPackageArtifactRejectsUnqualifiedSdkVersions))!
                .GetCustomAttributes<InlineDataAttribute>()
                .Select(static attr => (string)attr.Data[0]!)
                .ToArray();
            (string Version, (PackageTestProcessResult, bool, bool, bool) Result)[] outcomes = new (string, (PackageTestProcessResult, bool, bool, bool))[versions.Length];
            Parallel.For(0, versions.Length, new ParallelOptions { MaxDegreeOfParallelism = Math.Min(Environment.ProcessorCount, 8) }, index =>
            {
                string version = versions[index];
                outcomes[index] = (version, ObserveNativePreparation(version));
            });
            return outcomes.ToDictionary(static item => item.Version, static item => item.Result, StringComparer.Ordinal);
        }
    }

    /// <summary>Qualifies the delivered UI checkout against retained (8.2.0) and current Builds (8.2.2) published SDKs.</summary>
    /// <param name="sdkVersion">The exact SDK version qualified against the delivered owner checkout.</param>
    [Theory]
    [InlineData("8.2.0")]
    [InlineData("8.2.2")]
    public void MappedPackageArtifactQualifiesTheDeliveredOwner(string sdkVersion)
        => parallel.AssertDeliveredOwner(sdkVersion);

    /// <summary>Rebuilds the hosted package profile from empty outputs without a source mapper.</summary>
    /// <param name="mode">The HexalithSourceMappingMode value ("package" for the Builds catalog, or empty for unmapped builds).</param>
    /// <param name="explicitSdkVersion">Optional explicit HexalithEventStoreVersion override, or null to use the mode's default.</param>
    [Theory]
    [InlineData("package", null)]
    [InlineData("", "8.2.0")]
    [InlineData("", "8.2.2")]
    public void CleanHostedPackageRebuildQualifiesTheNativeOwner(string mode, string? explicitSdkVersion)
        => parallel.AssertCleanRebuild(mode, explicitSdkVersion);

    private static void ScrubHexalithBuildEnvironment(ProcessStartInfo start)
    {
        PackageTestProcess.RemoveSourceMappingEnvironment(start);
        foreach (string key in start.Environment.Keys.Where(static name =>
            name.StartsWith("Hexalith", StringComparison.OrdinalIgnoreCase)
            || name.StartsWith("_Parties", StringComparison.OrdinalIgnoreCase)
            || name.Equals("DirectoryBuildPropsPath", StringComparison.OrdinalIgnoreCase)
            || name.Equals("DirectoryBuildTargetsPath", StringComparison.OrdinalIgnoreCase)
            || name.Equals("DirectoryPackagesPropsPath", StringComparison.OrdinalIgnoreCase)).ToArray())
        {
            start.Environment.Remove(key);
        }
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private static void RunCleanHostedPackageRebuild(string mode, string? explicitSdkVersion)
    {
        if (explicitSdkVersion == string.Empty)
        {
            throw new ArgumentException("Use null instead of an empty string to inherit the mode's default SDK version.", nameof(explicitSdkVersion));
        }

        string root = Directory.CreateTempSubdirectory("parties-hosted-ui-").FullName;
        try
        {
            const string Host = "Hexalith.Parties.EventStoreAdminUI.TestHost";
            string expectedSdkVersion = explicitSdkVersion ?? (mode == "package" ? "8.2.2" : "8.0.0");
            var start = new ProcessStartInfo("dotnet");
            ScrubHexalithBuildEnvironment(start);

            start.Environment["HexalithSourceMappingMode"] = mode;
            if (explicitSdkVersion is not null)
            {
                start.Environment["HexalithEventStoreVersion"] = explicitSdkVersion;
            }

            foreach (string argument in new[] { "build", CiTestPaths.RepoFile($"tests/{Host}/{Host}.csproj"),
                "--configuration", "Release", "--artifacts-path", root, "--disable-build-servers", "-t:Rebuild",
                "-m:1", "-warnaserror", "-p:HexalithUsePublishedSdkForHostedTests=true",
                "-p:HexalithPartiesRuntimeTargetFramework=net11.0", "-p:CopyLocalLockFileAssemblies=true",
                "-p:CustomAfterMicrosoftCommonProps=" + CiTestPaths.RepoFile("scripts/PartiesHostedRuntime.props") })
            {
                start.ArgumentList.Add(argument);
            }

            PackageTestProcessResult result = PackageTestProcess.Run(start, CiTestPaths.RepositoryRoot, 600_000);
            result.ExitCode.ShouldBe(0, result.Diagnostic);
            string output = Path.Combine(root, "bin", Host, "release");
            string[] artifactLines = File.ReadAllLines(Path.Combine(output, "native-admin-ui-artifact.tsv"));
            artifactLines.Single(line => line.StartsWith("sdkVersion|", StringComparison.Ordinal)).Split('|')[1]
                .ShouldBe(expectedSdkVersion);
            string manifest = artifactLines
                .Single(line => line.StartsWith("nativeBoundaryManifest|", StringComparison.Ordinal)).Split('|')[1];
            string[] expectedEventStorePackages =
            [
                "Hexalith.EventStore.Admin.Abstractions",
                "Hexalith.EventStore.Client",
                "Hexalith.EventStore.Contracts",
                "Hexalith.EventStore.ServiceDefaults",
                "Hexalith.EventStore.SignalR",
            ];
            using JsonDocument preparedManifest = JsonDocument.Parse(File.ReadAllText(manifest));
            preparedManifest.RootElement.GetProperty("sdkVersion").GetString().ShouldBe(expectedSdkVersion);
            JsonElement[] publicArchives = [.. preparedManifest.RootElement.GetProperty("publicArchives").EnumerateArray()];
            publicArchives.Select(item => item.GetProperty("id").GetString()).Order(StringComparer.Ordinal)
                .ShouldBe(expectedEventStorePackages);
            publicArchives.ShouldAllBe(item => item.GetProperty("version").GetString() == expectedSdkVersion);
            using JsonDocument receipt = JsonDocument.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(manifest)!, "native-owner.json")));
            receipt.RootElement.GetProperty("sdkVersion").GetString().ShouldBe(expectedSdkVersion);
            string owner = receipt.RootElement.GetProperty("targetPath").GetString()!;
            File.ReadAllBytes(Path.Combine(output, "Hexalith.EventStore.Admin.UI.dll")).ShouldBe(File.ReadAllBytes(owner));

            using JsonDocument nativeDeps = JsonDocument.Parse(File.ReadAllText(Path.ChangeExtension(owner, ".deps.json")));
            using JsonDocument hostDeps = JsonDocument.Parse(File.ReadAllText(Path.Combine(output, Host + ".deps.json")));
            JsonElement nativeLibraries = nativeDeps.RootElement.GetProperty("libraries");
            JsonElement hostLibraries = hostDeps.RootElement.GetProperty("libraries");
            foreach (string package in new[] { "Hexalith.FrontComposer.Contracts", "Hexalith.FrontComposer.Contracts.UI", "Hexalith.FrontComposer.Shell" })
            {
                JsonProperty nativeEntry = nativeLibraries.EnumerateObject()
                    .Single(item => item.Name.StartsWith(package + "/", StringComparison.Ordinal));
                nativeEntry.Value.GetProperty("type").GetString().ShouldBe("package");
                hostLibraries.GetProperty(nativeEntry.Name).GetProperty("type").GetString().ShouldBe("package");
            }

            foreach (JsonElement libraries in new[] { nativeLibraries, hostLibraries })
            {
                JsonProperty[] eventStoreLibraries = libraries.EnumerateObject()
                    .Where(item => item.Name.StartsWith("Hexalith.EventStore.", StringComparison.Ordinal)
                        && !item.Name.StartsWith("Hexalith.EventStore.Admin.UI/", StringComparison.Ordinal))
                    .ToArray();
                eventStoreLibraries.Select(static item => item.Name.Split('/')[0]).Order(StringComparer.Ordinal)
                    .ShouldBe(expectedEventStorePackages);
                eventStoreLibraries.ShouldAllBe(item =>
                    item.Name.EndsWith("/" + expectedSdkVersion, StringComparison.Ordinal)
                    && item.Value.GetProperty("type").GetString() == "package");
            }
        }
        finally
        {
            TryDeleteDirectory(root);
        }
    }

    /// <summary>Exercises the historical SDKs against the previously qualified v7.3.0 UI source.</summary>
    /// <param name="sdkVersion">The exact SDK selected for the mapped host.</param>
    [Theory]
    [InlineData("4.2.0")]
    [InlineData("5.4.0")]
    [InlineData("7.0.1")]
    [InlineData("7.1.0")]
    [InlineData("7.2.0")]
    [InlineData("7.4.0")]
    [InlineData("7.5.0")]
    [InlineData("7.5.1")]
    [InlineData("7.6.0")]
    [InlineData("7.7.0")]
    [InlineData("8.0.0")]
    public void MappedPackageArtifactRetainsHistoricalOwnerCompatibility(string sdkVersion)
        => parallel.AssertHistorical(sdkVersion);

    private static void VerifyNativeArtifact(string sdkVersion, bool historicalOwner, string? preExportedLegacyArchive = null)
    {
        string root = Directory.CreateTempSubdirectory("parties-native-ui-boundary-").FullName;
        try
        {
            File.Copy(CiTestPaths.RepoFile("global.json"), Path.Combine(root, "global.json"));
            string owner = CiTestPaths.RepoFile("references/Hexalith.EventStore");
            if (historicalOwner)
            {
                string archive = preExportedLegacyArchive ?? Path.Combine(root, "owner.zip");
                if (preExportedLegacyArchive is null)
                {
                    // Older packages predate AdminClient. Use the complete v7.3.0 UI from the
                    // previous compatible owner, without changing the direct checkout.
                    const string LegacyOwner = "1885c4e842523c390e8601175673470e316ffc6f";
                    PackageTestProcessResult export = PackageTestProcess.Run("git",
                        ["archive", "--format=zip", "--output", archive, LegacyOwner, "--", "src/Hexalith.EventStore.Admin.UI",
                            ".editorconfig", "global.json", "Directory.Build.props", "Directory.Build.targets",
                            "Directory.Packages.props", "buildTransitive", "README.md"], owner);
                    export.ExitCode.ShouldBe(0, "The historical controls require EventStore v7.3.0 in the direct checkout. " + export.Diagnostic);
                }

                owner = Path.Combine(root, "owner");
                ZipFile.ExtractToDirectory(archive, owner);
            }

            string imports = Path.Combine(root, "RootCatalog.targets");
            // Model the demonstrated global SDK5 view at its real import boundary.
            // The native application itself is the complete selected owner, not a tiny producer.
            File.WriteAllText(imports, """
                <Project>
                  <Target Name="RejectPrivateSdkInOrdinaryOwnerContext" BeforeTargets="PrepareForBuild">
                    <Error Condition="'$(MSBuildProjectName)' == 'Hexalith.EventStore.Admin.UI'"
                      Text="HXW012: the ordinary native owner requires the global SDK5 catalog" />
                  </Target>
                </Project>
                """);
            string nativeImport = Path.Combine(root, "NativeInput.targets");
            File.WriteAllText(nativeImport, "<Project><PropertyGroup><NativeInputMarker>original</NativeInputMarker></PropertyGroup></Project>");
            XDocument source = XDocument.Load(CiTestPaths.RepoFile("tests/Hexalith.Parties.EventStoreAdminUI.TestHost/Hexalith.Parties.EventStoreAdminUI.TestHost.csproj"));
            string project = Path.Combine(root, "Host.proj");
            new XDocument(new XElement("Project",
                new XElement("PropertyGroup", new XElement("_AdminUiEventStoreRoot", owner),
                    new XElement("_AdminUiRepositoryRoot", CiTestPaths.RepositoryRoot), new XElement("TargetFramework", "net11.0"),
                    new XElement("HexalithBuildsRoot", CiTestPaths.RepoFile("references/Hexalith.Builds")),
                    new XElement("IntermediateOutputPath", Path.Combine(root, "obj") + Path.DirectorySeparatorChar),
                    new XElement("Configuration", "Release"), new XElement("HexalithEventStoreVersion", sdkVersion),
                    new XElement("HexalithSourceMappingApplies", "true"), new XElement("HexalithSourceMappingMode", "package")),
                source.Root!.Elements("Target").Where(target => (string?)target.Attribute("Name") is "ValidateAdminUiSettingsRoot" or "BuildNativeAdminUiArtifact"),
                new XElement("Target", new XAttribute("Name", "CaptureArtifact"), new XAttribute("AfterTargets", "BuildNativeAdminUiArtifact"),
                    new XElement("WriteLinesToFile", new XAttribute("File", Path.Combine(root, "reference.txt")), new XAttribute("Lines", "@(Reference)")))))
                .Save(project);
            var start = new ProcessStartInfo("python3");
            start.ArgumentList.Add("-c");
            start.ArgumentList.Add("import subprocess,sys; sys.exit(subprocess.call(sys.argv[1:]))");
            foreach (string argument in new[] { "dotnet", "msbuild", project, "-target:BuildNativeAdminUiArtifact", "-nologo", "-m:1", "-nr:false" })
            {
                start.ArgumentList.Add(argument);
            }
            ScrubHexalithBuildEnvironment(start);
            foreach (string key in new[] { "CustomBeforeDirectoryBuildProps", "CustomAfterMicrosoftCommonProps",
                "CustomBeforeDirectoryBuildTargets", "CustomAfterDirectoryBuildTargets", "AfterMicrosoftNETSdkTargets" })
            {
                start.Environment[key] = imports;
            }
            start.Environment["CustomAfterMicrosoftCommonTargets"] = nativeImport;
            // Five independently downloaded archives each support 93 seconds of retries;
            // retain that budget plus bounded restore, compilation and validation time.
            PackageTestProcessResult result = PackageTestProcess.Run(start, root, 600_000);
            result.ExitCode.ShouldBe(0, result.Diagnostic);
            string artifact = File.ReadAllText(Path.Combine(root, "reference.txt")).Trim();
            Path.GetFileName(artifact).ShouldBe("Hexalith.EventStore.Admin.UI.dll");
            Path.GetFullPath(artifact).ShouldStartWith(root + Path.DirectorySeparatorChar);
            string boundary = Path.Combine(root, "obj", "native-admin-ui", "qualified");
            using JsonDocument manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(boundary, "prepared.json")));
            manifest.RootElement.GetProperty("sdkVersion").GetString().ShouldBe(sdkVersion);
            manifest.RootElement.GetProperty("targetFramework").GetString().ShouldBe("net11.0");
            var published = manifest.RootElement.GetProperty("publicArchives").EnumerateArray()
                .ToDictionary(item => item.GetProperty("id").GetString()!, StringComparer.Ordinal);
            published.Keys.Order(StringComparer.Ordinal).ShouldBe(new[]
            {
                "Hexalith.EventStore.Admin.Abstractions", "Hexalith.EventStore.Client", "Hexalith.EventStore.Contracts",
                "Hexalith.EventStore.ServiceDefaults", "Hexalith.EventStore.SignalR",
            });
            using JsonDocument receipt = JsonDocument.Parse(File.ReadAllText(Path.Combine(boundary, "native-owner.json")));
            receipt.RootElement.GetProperty("sdkVersion").GetString().ShouldBe(sdkVersion);
            receipt.RootElement.GetProperty("targetPath").GetString().ShouldBe(artifact);
            JsonElement[] restored = [.. receipt.RootElement.GetProperty("sdkArchives").EnumerateArray()];
            restored.Select(package => package.GetProperty("id").GetString()).Order(StringComparer.Ordinal)
                .ShouldBe(published.Keys.Order(StringComparer.Ordinal));
            foreach (JsonElement package in restored)
            {
                JsonElement proof = published[package.GetProperty("id").GetString()!];
                proof.GetProperty("version").GetString().ShouldBe(sdkVersion);
                package.GetProperty("version").GetString().ShouldBe(sdkVersion);
                package.GetProperty("sha256").GetString().ShouldBe(proof.GetProperty("sha256").GetString());
            }
            receipt.RootElement.GetProperty("sdkBinaries").EnumerateArray().ShouldNotBeEmpty();
            JsonElement files = receipt.RootElement.GetProperty("files");
            foreach (string input in new[] { Path.Combine(owner, "src", "Hexalith.EventStore.Admin.UI", "Program.cs"), nativeImport,
                CiTestPaths.RepoFile("references/Hexalith.Builds/Props/Directory.Packages.props"),
                CiTestPaths.RepoFile("references/Hexalith.Builds/Props/Logging.Build.targets") })
            {
                files.TryGetProperty(input, out _).ShouldBeTrue("The actual evaluated import/source closure must bind " + input);
            }
            if (!historicalOwner && sdkVersion == "8.2.2")
            {
                long firstBuildStartedNs = receipt.RootElement.GetProperty("buildStartedNs").GetInt64();
                File.Exists(artifact).ShouldBeTrue("The repeat preparation check requires an already-built target PE.");
                var repeat = new ProcessStartInfo("python3");
                repeat.ArgumentList.Add("-c");
                repeat.ArgumentList.Add("import subprocess,sys; sys.exit(subprocess.call(sys.argv[1:]))");
                foreach (string argument in new[] { "dotnet", "msbuild", project, "-target:BuildNativeAdminUiArtifact", "-nologo", "-m:1", "-nr:false" })
                {
                    repeat.ArgumentList.Add(argument);
                }
                ScrubHexalithBuildEnvironment(repeat);
                foreach (string key in new[] { "CustomBeforeDirectoryBuildProps", "CustomAfterMicrosoftCommonProps",
                    "CustomBeforeDirectoryBuildTargets", "CustomAfterDirectoryBuildTargets", "AfterMicrosoftNETSdkTargets" })
                {
                    repeat.Environment[key] = imports;
                }
                repeat.Environment["CustomAfterMicrosoftCommonTargets"] = nativeImport;
                PackageTestProcessResult repeatResult = PackageTestProcess.Run(repeat, root, 600_000);
                repeatResult.ExitCode.ShouldBe(0, repeatResult.Diagnostic);
                using JsonDocument repeatReceipt = JsonDocument.Parse(File.ReadAllText(Path.Combine(boundary, "native-owner.json")));
                repeatReceipt.RootElement.GetProperty("buildStartedNs").GetInt64().ShouldBeGreaterThan(firstBuildStartedNs);
                PackageTestProcessResult repeatVerify = PackageTestProcess.Run("python3",
                    [CiTestPaths.RepoFile("scripts/validate-aspire-runtime-cohort.py"), "--manifest", Path.Combine(boundary, "prepared.json"),
                        "--project", Path.Combine(owner, "src", "Hexalith.EventStore.Admin.UI", "Hexalith.EventStore.Admin.UI.csproj"),
                        "--version", sdkVersion, "--configuration", "Release", "--target-framework", "net11.0"], root);
                repeatVerify.ExitCode.ShouldBe(0, repeatVerify.Diagnostic);
            }
            File.WriteAllText(nativeImport, "<Project><PropertyGroup><NativeInputMarker>changed</NativeInputMarker></PropertyGroup></Project>");
            PackageTestProcessResult changedImport = PackageTestProcess.Run("python3",
                [CiTestPaths.RepoFile("scripts/validate-aspire-runtime-cohort.py"), "--manifest", Path.Combine(boundary, "prepared.json"),
                    "--project", Path.Combine(owner, "src", "Hexalith.EventStore.Admin.UI", "Hexalith.EventStore.Admin.UI.csproj"),
                    "--version", sdkVersion, "--configuration", "Release", "--target-framework", "net11.0"], root);
            changedImport.ExitCode.ShouldNotBe(0);
            changedImport.Diagnostic.ShouldContain("drifted after completed build");
        }
        finally
        {
            TryDeleteDirectory(root);
        }
    }

    /// <summary>Unqualified versions must fail before compilation and cannot expose a previous artifact.</summary>
    /// <param name="sdkVersion">An unqualified variant of the delivered SDK.</param>
    [Theory]
    [InlineData("7.2.1")]
    [InlineData("7.2.0-preview.1")]
    [InlineData("7.2.0+foreign")]
    [InlineData("7.6.0-preview.1")]
    [InlineData("7.7.0-preview.1")]
    [InlineData("8.0.0-preview.1")]
    [InlineData("8.2.0-preview.1")]
    [InlineData("7.6.0+foreign")]
    [InlineData("7.7.0+foreign")]
    [InlineData("8.0.0+foreign")]
    [InlineData("8.2.0+foreign")]
    [InlineData("8.2.0.0")]
    [InlineData("8.2.1")]
    [InlineData("8.2.3")]
    [InlineData("8.2.2-preview.1")]
    [InlineData("8.2.2+foreign")]
    [InlineData("8.2.2.0")]
    [InlineData("7.5.2")]
    [InlineData("7.5.1-preview.1")]
    [InlineData("7.5.1+foreign")]
    [InlineData("7.5.0-preview.1")]
    [InlineData("7.5.0+foreign")]
    public void MappedPackageArtifactRejectsUnqualifiedSdkVersions(string sdkVersion)
    {
        var native = parallel.GetUnqualified(sdkVersion);
        native.CompilerInvoked.ShouldBeFalse(native.Process.Diagnostic);
        native.Process.ExitCode.ShouldBe(1, native.Process.Diagnostic);
        native.Process.Diagnostic.ShouldContain("requires an exact SDK version");
        native.Process.Diagnostic.ShouldContain($"got '{sdkVersion}'");
        native.ManifestExists.ShouldBeFalse();
        native.TargetExists.ShouldBeFalse();
    }

    /// <summary>Runs native preparation with stale markers and records any attempted SDK invocation.</summary>
    /// <param name="sdkVersion">The exact value passed to the native preparer.</param>
    /// <returns>The process result, compiler activity and remaining output markers.</returns>
    internal static (PackageTestProcessResult Process, bool CompilerInvoked, bool ManifestExists, bool TargetExists)
        ObserveNativePreparation(string sdkVersion)
    {
        string root = Directory.CreateTempSubdirectory("parties-native-ui-rejected-").FullName;
        try
        {
            string manifest = Path.Combine(root, "prepared.json");
            string target = Path.Combine(root, "target.txt");
            string ownerReceipt = Path.Combine(root, "native-owner.json");
            string evidence = Path.Combine(root, "evidence.txt");
            File.WriteAllText(manifest, "{}");
            File.WriteAllText(target, "previous.dll");
            File.WriteAllText(ownerReceipt, "{}");
            File.WriteAllText(evidence, "previous");

            const string ObserveCompiler = """
                import runpy, sys
                from pathlib import Path
                def observe(event, args):
                    if event == 'subprocess.Popen' and Path(args[0]).stem == 'dotnet':
                        Path('compiler-calls.txt').write_text(repr(args[1]))
                        raise RuntimeError('Unexpected native SDK invocation')
                sys.addaudithook(observe)
                sys.argv = sys.argv[1:]
                runpy.run_path(sys.argv[0], run_name='__main__')
                """;
            PackageTestProcessResult result = PackageTestProcess.Run("python3",
                ["-c", ObserveCompiler, CiTestPaths.RepoFile("scripts/prepare-native-admin-ui-artifact.py"),
                    "--owner-root", CiTestPaths.RepoFile("references/Hexalith.EventStore"),
                    "--output", root, "--configuration", "Release", "--version", sdkVersion, "--target-framework", "net11.0"], root);

            bool anyStaleArtifactExists = File.Exists(manifest) || File.Exists(ownerReceipt) || File.Exists(evidence);
            return (result, File.Exists(Path.Combine(root, "compiler-calls.txt")), anyStaleArtifactExists, File.Exists(target));
        }
        finally
        {
            TryDeleteDirectory(root);
        }
    }

    /// <summary>Source mapping keeps its selectors while package and unmapped builds retain the hosted package profile.</summary>
    /// <param name="mode">The active mapping mode, or empty for an ordinary build.</param>
    /// <param name="configuration">The configuration selected for this build.</param>
    /// <param name="projectReferences">The expected native dependency selector.</param>
    /// <param name="nugetDependencies">The expected native package selector.</param>
    [Theory]
    [InlineData("source", "Debug", "true", "false")]
    [InlineData("package", "Release", "false", "true")]
    [InlineData("", "Release", "false", "true")]
    [InlineData("", "Debug", "false", "true")]
    public void NestedBuildPreservesTheSelectedDependencyMode(string mode, string configuration, string projectReferences, string nugetDependencies)
    {
        const string SdkVersion = "99.1.2-profile";
        string root = Directory.CreateTempSubdirectory("parties-native-ui-profile-").FullName;
        try
        {
            File.Copy(CiTestPaths.RepoFile("global.json"), Path.Combine(root, "global.json"));
            string native = Path.Combine(root, "src", "Hexalith.EventStore.Admin.UI");
            Directory.CreateDirectory(native);
            // A tiny native producer observes the real MSBuild task's global properties.
            // Its local source defaults must survive source mode and be overridden in package mode.
            File.WriteAllText(Path.Combine(native, "Hexalith.EventStore.Admin.UI.csproj"), """
                <Project>
                  <PropertyGroup>
                    <UseHexalithProjectReferences>true</UseHexalithProjectReferences>
                    <UseNuGetDeps>false</UseNuGetDeps>
                  </PropertyGroup>
                  <Target Name="Restore">
                    <WriteLinesToFile File="$(MSBuildThisFileDirectory)profile.txt" Overwrite="true"
                      Lines="Restore|$(Configuration)|$(UseHexalithProjectReferences)|$(UseNuGetDeps)|$(HexalithUsePublishedSdkForHostedTests)|$(HexalithEventStoreVersion)|$(StaticWebAssetsEnabled)|$(CopyLocalLockFileAssemblies)" />
                  </Target>
                  <Target Name="Build">
                    <WriteLinesToFile File="$(MSBuildThisFileDirectory)profile.txt"
                      Lines="Build|$(Configuration)|$(UseHexalithProjectReferences)|$(UseNuGetDeps)|$(HexalithUsePublishedSdkForHostedTests)|$(HexalithEventStoreVersion)|$(StaticWebAssetsEnabled)|$(CopyLocalLockFileAssemblies)" />
                    <Touch Files="$(MSBuildThisFileDirectory)Native.dll" AlwaysCreate="true" />
                  </Target>
                  <Target Name="GetTargetPath" Returns="$(MSBuildThisFileDirectory)Native.dll" />
                </Project>
                """);
            foreach (string name in new[] { "appsettings.json", "appsettings.Development.json", "Properties/launchSettings.json",
                "wwwroot/css/app.css", "wwwroot/js/interop.js", "wwwroot/js/download.js" })
            {
                string path = Path.Combine(native, name);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, "fixture");
            }

            XDocument source = XDocument.Load(CiTestPaths.RepoFile("tests/Hexalith.Parties.EventStoreAdminUI.TestHost/Hexalith.Parties.EventStoreAdminUI.TestHost.csproj"));
            string project = Path.Combine(root, "Host.proj");
            new XDocument(new XElement("Project",
                new XElement("PropertyGroup", new XElement("_AdminUiEventStoreRoot", root)),
                source.Root!.Elements("Target").Where(target => (string?)target.Attribute("Name") is "ValidateAdminUiSettingsRoot" or "BuildNativeAdminUiArtifact")))
                .Save(project);
            PackageTestProcessResult result = PackageTestProcess.Run("dotnet",
                ["msbuild", project, "-target:BuildNativeAdminUiArtifact", "-getItem:Reference", "-nologo", "-m:1", "-nr:false",
                    "-p:Configuration=" + configuration, "-p:HexalithSourceMappingMode=" + mode,
                    "-p:HexalithSourceMappingApplies=" + (mode == "source" ? "true" : "false"), "-p:HexalithEventStoreVersion=" + SdkVersion], root);
            result.ExitCode.ShouldBe(0, result.Diagnostic);
            string profile = $"{configuration}|{projectReferences}|{nugetDependencies}|true|{SdkVersion}|false|true";
            File.ReadAllLines(Path.Combine(native, "profile.txt")).ShouldBe(new[] { "Restore|" + profile, "Build|" + profile });
            using JsonDocument output = JsonDocument.Parse(result.StandardOutput);
            JsonElement reference = output.RootElement.GetProperty("Items").GetProperty("Reference").EnumerateArray().Single();
            Path.GetFullPath(reference.GetProperty("Identity").GetString()!).ShouldBe(Path.Combine(native, "Native.dll"));
            reference.GetProperty("Private").GetString().ShouldBe("true");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
