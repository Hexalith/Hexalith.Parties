using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Text.Json;
using System.Xml.Linq;

using Hexalith.Parties.PackageTests;

namespace Hexalith.Parties.Ci.Tests;

/// <summary>Executes runtime preparation with a recording compiler to verify explicit package runtime selection.</summary>
/// <param name="batch">Batch-evaluated MSBuild fixtures shared across theory cases.</param>
public sealed class AspireRuntimePreparationTests(AspireRuntimePreparationTests.BatchEvaluationFixture batch)
    : IClassFixture<AspireRuntimePreparationTests.BatchEvaluationFixture>
{
    /// <summary>Evaluates pure MSBuild capability theories in parallel batches while keeping each xUnit row distinct.</summary>
    public sealed class BatchEvaluationFixture
    {
        private readonly Lazy<IReadOnlyDictionary<string, MsbuildBatchEvaluationResult>> _catalogApi;
        private readonly Lazy<IReadOnlyDictionary<string, MsbuildBatchEvaluationResult>> _standaloneFallback;
        private readonly Lazy<IReadOnlyDictionary<string, MsbuildBatchEvaluationResult>> _packageQualification;
        private readonly Lazy<IReadOnlyDictionary<string, MsbuildBatchEvaluationResult>> _transportAndSelectors;
        private readonly Lazy<IReadOnlyDictionary<string, MsbuildBatchEvaluationResult>> _frontComposerBoundaries;
        private readonly Lazy<IReadOnlyDictionary<string, MsbuildBatchEvaluationResult>> _frontComposerCpm;
        private readonly Lazy<IReadOnlyDictionary<string, MsbuildBatchEvaluationResult>> _frontComposerAllow;
        private readonly Lazy<IReadOnlyDictionary<string, PackageTestProcessResult>> _frontComposerStale;
        private readonly ConcurrentDictionary<string, (PackageTestProcessResult Process, bool CompilerInvoked, bool ManifestExists, bool TargetExists)> _nativeRejectionCache = new(StringComparer.Ordinal);

        /// <summary>Initializes lazy per-theory MSBuild batch evaluators.</summary>
        public BatchEvaluationFixture()
        {
            _catalogApi = new(EvaluateCatalogApi, LazyThreadSafetyMode.ExecutionAndPublication);
            _standaloneFallback = new(EvaluateStandaloneFallback, LazyThreadSafetyMode.ExecutionAndPublication);
            _packageQualification = new(EvaluatePackageQualification, LazyThreadSafetyMode.ExecutionAndPublication);
            _transportAndSelectors = new(EvaluateTransportAndSelectors, LazyThreadSafetyMode.ExecutionAndPublication);
            _frontComposerBoundaries = new(EvaluateFrontComposerBoundaries, LazyThreadSafetyMode.ExecutionAndPublication);
            _frontComposerCpm = new(EvaluateFrontComposerCpm, LazyThreadSafetyMode.ExecutionAndPublication);
            _frontComposerAllow = new(EvaluateFrontComposerAllow, LazyThreadSafetyMode.ExecutionAndPublication);
            _frontComposerStale = new(EvaluateFrontComposerStale, LazyThreadSafetyMode.ExecutionAndPublication);
        }

        internal MsbuildBatchEvaluationResult GetCatalogApi(string version, bool source)
            => _catalogApi.Value[$"{version}|{source}"];

        internal MsbuildBatchEvaluationResult GetStandaloneFallback(string selection)
            => _standaloneFallback.Value[selection];

        internal MsbuildBatchEvaluationResult GetPackageQualification(string catalog, string? caller, string? identity)
            => _packageQualification.Value[$"{catalog}|{caller ?? "<null>"}|{identity ?? "<null>"}"];

        internal (PackageTestProcessResult Process, bool CompilerInvoked, bool ManifestExists, bool TargetExists) GetNativeRejection(string selected)
            => _nativeRejectionCache.GetOrAdd(selected, NativeAdminUiBuildProfileTests.ObserveNativePreparation);

        internal MsbuildBatchEvaluationResult GetTransportAndSelectors(string version, bool source)
            => _transportAndSelectors.Value[$"{version}|{source}"];

        internal MsbuildBatchEvaluationResult GetFrontComposerBoundaries(string version, bool source)
            => _frontComposerBoundaries.Value[$"{version}|{source}"];

        internal MsbuildBatchEvaluationResult GetFrontComposerCpm(string? version, string? foreignPackage)
            => _frontComposerCpm.Value[$"{version ?? "<null>"}|{foreignPackage ?? "<null>"}"];

        internal MsbuildBatchEvaluationResult GetFrontComposerAllow(string selectedVersion, bool fromSource, string? foreignPackage, string resolvedVersion)
            => _frontComposerAllow.Value[$"{selectedVersion}|{fromSource}|{foreignPackage ?? "<null>"}|{resolvedVersion}"];

        internal PackageTestProcessResult GetFrontComposerStale(string contractsUiVersion, string shellVersion, string sourceToolsVersion)
            => _frontComposerStale.Value[$"{contractsUiVersion}|{shellVersion}|{sourceToolsVersion}"];

        private static object?[][] InlineRows(string methodName)
            => typeof(AspireRuntimePreparationTests).GetMethod(methodName)!
                .GetCustomAttributes<InlineDataAttribute>()
                .Select(static attr => attr.Data)
                .ToArray();

        private static IReadOnlyDictionary<string, MsbuildBatchEvaluationResult> EvaluateCatalogApi()
        {
            object?[][] rows = InlineRows(nameof(CatalogApiAvailabilityDoesNotSelectNativeHosts));
            string workspace = Directory.CreateTempSubdirectory("parties-catalog-capability-batch-").FullName;
            try
            {
                List<MsbuildBatchCase> cases = new(rows.Length);
                for (int index = 0; index < rows.Length; index++)
                {
                    string version = (string)rows[index][0]!;
                    bool source = (bool)rows[index][1]!;
                    string caseDir = Path.Combine(workspace, "c" + index);
                    Directory.CreateDirectory(caseDir);
                    string project = Path.Combine(caseDir, "Capability.csproj");
                    XElement root = new("Project", new XAttribute("Sdk", "Microsoft.NET.Sdk"),
                        new XElement("PropertyGroup", new XElement("TargetFramework", "net10.0"),
                            new XElement("HexalithEventStoreVersion", version),
                            new XElement("HexalithEventStoreFromSource", source.ToString().ToLowerInvariant())),
                        new XElement("Import", new XAttribute("Project", CiTestPaths.RepoFile("Directory.Build.targets"))));
                    MsbuildBatchEvaluator.AppendCaptureTarget(
                        root,
                        ["DefineConstants", "HexalithEventStoreCatalogApiSupported", "HexalithEventStoreCatalogHostsSupported"]);
                    new XDocument(root).Save(project);
                    cases.Add(new MsbuildBatchCase($"{version}|{source}", project));
                }

                return MsbuildBatchEvaluator.EvaluateBatch(workspace, cases, removedEnvironment: EventStoreCatalogEnvironmentKeys);
            }
            finally { Directory.Delete(workspace, recursive: true); }
        }

        private static IReadOnlyDictionary<string, MsbuildBatchEvaluationResult> EvaluateStandaloneFallback()
        {
            object?[][] rows = InlineRows(nameof(StandaloneCatalogFallbackPreservesSelectionPrecedence));
            string workspace = Directory.CreateTempSubdirectory("parties-catalog-default-batch-").FullName;
            try
            {
                List<MsbuildBatchCase> cases = new(rows.Length);
                for (int index = 0; index < rows.Length; index++)
                {
                    string selection = (string)rows[index][0]!;
                    string caseDir = Path.Combine(workspace, "c" + index);
                    Directory.CreateDirectory(caseDir);
                    string wrapper = Path.Combine(caseDir, "Directory.Packages.props");
                    File.Copy(CiTestPaths.RepoFile("Directory.Packages.props"), wrapper);
                    if (selection == "catalog")
                    {
                        string catalog = Path.Combine(caseDir, "references", "Hexalith.Builds", "Props", "Directory.Packages.props");
                        Directory.CreateDirectory(Path.GetDirectoryName(catalog)!);
                        File.WriteAllText(catalog, "<Project><PropertyGroup><HexalithEventStoreVersion>5.0.0</HexalithEventStoreVersion><HexalithTenantsVersion>7.0.7</HexalithTenantsVersion><HexalithMemoriesVersion>3.0.27</HexalithMemoriesVersion><HexalithFrontComposerVersion>5.0.0</HexalithFrontComposerVersion><HexalithMcpCliVersion>4.0.0</HexalithMcpCliVersion><HexalithVersionsLoaded>true</HexalithVersionsLoaded></PropertyGroup></Project>");
                    }
                    string project = Path.Combine(caseDir, "Capability.proj");
                    XElement root = new("Project",
                        new XElement("PropertyGroup", new XElement("HexalithVersionsLoaded", selection == "catalog" ? "false" : "true"),
                            new XElement("HexalithEventStoreVersion", selection == "caller" ? "5.0.0" : string.Empty),
                            new XElement("HexalithTenantsVersion", selection == "caller" ? "7.0.7" : string.Empty),
                            new XElement("HexalithMemoriesVersion", selection == "caller" ? "3.0.27" : string.Empty),
                            new XElement("HexalithFrontComposerVersion", selection == "caller" ? "5.0.0" : string.Empty),
                            new XElement("HexalithMcpCliVersion", selection == "caller" ? "4.0.0" : string.Empty)),
                        new XElement("Import", new XAttribute("Project", wrapper)),
                        new XElement("Import", new XAttribute("Project", CiTestPaths.RepoFile("Directory.Build.targets"))));
                    MsbuildBatchEvaluator.AppendCaptureTarget(
                        root,
                        ["HexalithEventStoreVersion", "HexalithTenantsVersion", "HexalithMemoriesVersion",
                            "HexalithFrontComposerVersion", "HexalithMcpCliVersion", "HexalithEventStoreCatalogHostsSupported"]);
                    new XDocument(root).Save(project);
                    cases.Add(new MsbuildBatchCase(selection, project));
                }

                return MsbuildBatchEvaluator.EvaluateBatch(workspace, cases, removedEnvironment: EventStoreCatalogEnvironmentKeys);
            }
            finally { Directory.Delete(workspace, recursive: true); }
        }

        private static IReadOnlyDictionary<string, MsbuildBatchEvaluationResult> EvaluatePackageQualification()
        {
            object?[][] rows = InlineRows(nameof(PackageModeDistinguishesCatalogSelectionFromExactSdkQualificationAsync));
            string workspace = Directory.CreateTempSubdirectory("parties-package-sdk-batch-").FullName;
            try
            {
                File.Copy(CiTestPaths.RepoFile("global.json"), Path.Combine(workspace, "global.json"));
                string deliveredBuildsRoot = CiTestPaths.RepoFile("references/Hexalith.Builds");
                string deliveredPackagesXml = File.ReadAllText(Path.Combine(deliveredBuildsRoot, "Props", "Directory.Packages.props"));
                string deliveredEventStoreVersion = XDocument.Parse(deliveredPackagesXml)
                    .Descendants("HexalithEventStoreVersion")
                    .Single()
                    .Value
                    .Trim();
                Dictionary<string, string> catalogRoots = new(StringComparer.Ordinal) { [deliveredEventStoreVersion] = deliveredBuildsRoot };
                List<MsbuildBatchCase> cases = new(rows.Length);
                for (int index = 0; index < rows.Length; index++)
                {
                    string catalog = (string)rows[index][0]!;
                    string? caller = (string?)rows[index][1];
                    string? identity = (string?)rows[index][2];
                    if (!catalogRoots.TryGetValue(catalog, out string? buildsRoot))
                    {
                        buildsRoot = Path.Combine(workspace, "catalog-" + index);
                        Directory.CreateDirectory(Path.Combine(buildsRoot, "Props"));
                        XDocument packages = XDocument.Parse(deliveredPackagesXml);
                        packages.Descendants("HexalithEventStoreVersion").Single().Value = catalog;
                        packages.Save(Path.Combine(buildsRoot, "Props", "Directory.Packages.props"));
                        catalogRoots[catalog] = buildsRoot;
                    }

                    string caseDir = Path.Combine(workspace, "c" + index);
                    Directory.CreateDirectory(caseDir);
                    string project = Path.Combine(caseDir, "Capability.proj");
                    XElement root = new("Project",
                        new XElement("PropertyGroup",
                            new XElement("HexalithBuildsRoot", buildsRoot),
                            new XElement("HexalithSourceMappingMode", "package"),
                            new XElement("HexalithEventStoreFromSource", "false"),
                            new XElement("HexalithEventStoreVersion", caller),
                            new XElement("HexalithCatalogEventStoreVersion", identity)),
                        new XElement("Import", new XAttribute("Project", CiTestPaths.RepoFile("Directory.Packages.props"))),
                        new XElement("Import", new XAttribute("Project", CiTestPaths.RepoFile("Directory.Build.targets"))));
                    MsbuildBatchEvaluator.AppendCaptureTarget(
                        root,
                        ["HexalithEventStoreVersion", "HexalithCatalogEventStoreVersion", "HexalithEventStoreFromSource",
                            "HexalithEventStoreCatalogApiSupported", "HexalithEventStoreCatalogHostsSupported", "DefineConstants"],
                        dependsOnTarget: "ConfigureFrontComposerFeedbackCandidate");
                    new XDocument(root).Save(project);
                    cases.Add(new MsbuildBatchCase($"{catalog}|{caller ?? "<null>"}|{identity ?? "<null>"}", project));
                }

                return MsbuildBatchEvaluator.EvaluateBatch(workspace, cases, removedEnvironment: EventStoreCatalogEnvironmentKeys);
            }
            finally { Directory.Delete(workspace, recursive: true); }
        }

        private static IReadOnlyDictionary<string, MsbuildBatchEvaluationResult> EvaluateTransportAndSelectors()
        {
            object?[][] rows = InlineRows(nameof(EventStoreTransportAndSelectorCapabilitiesRequireExactQualification));
            string workspace = Directory.CreateTempSubdirectory("parties-eventstore-capability-batch-").FullName;
            try
            {
                List<MsbuildBatchCase> cases = new(rows.Length);
                for (int index = 0; index < rows.Length; index++)
                {
                    string version = (string)rows[index][0]!;
                    bool source = (bool)rows[index][1]!;
                    string caseDir = Path.Combine(workspace, "c" + index);
                    Directory.CreateDirectory(caseDir);
                    string project = Path.Combine(caseDir, "Capability.csproj");
                    XElement root = new("Project",
                        new XElement("PropertyGroup", new XElement("DefineConstants", "UNCHANGED"),
                            new XElement("HexalithEventStoreVersion", version),
                            new XElement("HexalithEventStoreFromSource", source.ToString().ToLowerInvariant())),
                        new XElement("Import", new XAttribute("Project", CiTestPaths.RepoFile("Directory.Build.targets"))));
                    MsbuildBatchEvaluator.AppendCaptureTarget(
                        root,
                        ["DefineConstants"],
                        dependsOnTarget: "ConfigureFrontComposerFeedbackCandidate");
                    new XDocument(root).Save(project);
                    cases.Add(new MsbuildBatchCase($"{version}|{source}", project));
                }

                return MsbuildBatchEvaluator.EvaluateBatch(workspace, cases, removedEnvironment: EventStoreCatalogEnvironmentKeys);
            }
            finally { Directory.Delete(workspace, recursive: true); }
        }

        private static IReadOnlyDictionary<string, MsbuildBatchEvaluationResult> EvaluateFrontComposerBoundaries()
        {
            object?[][] rows = InlineRows(nameof(FrontComposerExactSelectionPreservesUiAndReadinessBoundaries));
            string workspace = Directory.CreateTempSubdirectory("parties-feedback-capability-batch-").FullName;
            try
            {
                List<MsbuildBatchCase> cases = new(rows.Length);
                for (int index = 0; index < rows.Length; index++)
                {
                    string version = (string)rows[index][0]!;
                    bool source = (bool)rows[index][1]!;
                    string caseDir = Path.Combine(workspace, "c" + index);
                    Directory.CreateDirectory(caseDir);
                    string project = Path.Combine(caseDir, "Capability.csproj");
                    XElement root = new("Project",
                        new XElement("PropertyGroup", new XElement("DefineConstants", "UNCHANGED"),
                            new XElement("HexalithEventStoreVersion", "4.0.4"),
                            new XElement("HexalithFrontComposerVersion", version),
                            new XElement("HexalithFrontComposerFromSource", source.ToString().ToLowerInvariant())),
                        new XElement("Import", new XAttribute("Project", CiTestPaths.RepoFile("Directory.Build.targets"))));
                    MsbuildBatchEvaluator.AppendCaptureTarget(
                        root,
                        ["DefineConstants"],
                        dependsOnTarget: "ConfigureFrontComposerFeedbackCandidate");
                    new XDocument(root).Save(project);
                    cases.Add(new MsbuildBatchCase($"{version}|{source}", project));
                }

                return MsbuildBatchEvaluator.EvaluateBatch(workspace, cases);
            }
            finally { Directory.Delete(workspace, recursive: true); }
        }

        private static IReadOnlyDictionary<string, MsbuildBatchEvaluationResult> EvaluateFrontComposerCpm()
        {
            object?[][] rows = InlineRows(nameof(PackageModeDefaultCatalogEnablesFrontComposerCapabilitiesAndRefusesSplitPackages));
            string workspace = Directory.CreateTempSubdirectory("parties-frontcomposer-cpm-batch-").FullName;
            try
            {
                List<MsbuildBatchCase> cases = new(rows.Length);
                for (int index = 0; index < rows.Length; index++)
                {
                    string? version = (string?)rows[index][0];
                    string? foreignPackage = (string?)rows[index][2];
                    string caseDir = Path.Combine(workspace, "c" + index);
                    Directory.CreateDirectory(caseDir);
                    string project = Path.Combine(caseDir, "Capability.csproj");
                    XElement root = new("Project",
                        new XElement("PropertyGroup",
                            new XElement("DefineConstants", "UNCHANGED"),
                            new XElement("HexalithSourceMappingMode", "package"),
                            new XElement("HexalithFrontComposerFromSource", "false")),
                        new XElement("Import", new XAttribute("Project", CiTestPaths.RepoFile("Directory.Packages.props"))),
                        foreignPackage is null ? null : new XElement("ItemGroup",
                            new XElement("PackageVersion", new XAttribute("Update", foreignPackage), new XAttribute("Version", "6.6.2+foreign"))),
                        new XElement("Import", new XAttribute("Project", CiTestPaths.RepoFile("Directory.Build.targets"))));
                    MsbuildBatchEvaluator.AppendCaptureTarget(
                        root,
                        ["HexalithFrontComposerVersion", "DefineConstants"],
                        dependsOnTarget: "ConfigureFrontComposerFeedbackCandidate");
                    new XDocument(root).Save(project);
                    Dictionary<string, string>? globalProperties = version is null
                        ? null
                        : new Dictionary<string, string>(StringComparer.Ordinal) { ["HexalithFrontComposerVersion"] = version };
                    cases.Add(new MsbuildBatchCase($"{version ?? "<null>"}|{foreignPackage ?? "<null>"}", project, globalProperties));
                }

                return MsbuildBatchEvaluator.EvaluateBatch(workspace, cases, removedEnvironment: FrontComposerCatalogEnvironmentKeys);
            }
            finally { Directory.Delete(workspace, recursive: true); }
        }

        private static IReadOnlyDictionary<string, MsbuildBatchEvaluationResult> EvaluateFrontComposerAllow()
        {
            object?[][] rows = InlineRows(nameof(FrontComposerReferenceValidationAllowsMatchingFallbackAndSourceBuilds));
            string workspace = Directory.CreateTempSubdirectory("parties-frontcomposer-allow-batch-").FullName;
            try
            {
                List<MsbuildBatchCase> cases = new(rows.Length);
                for (int index = 0; index < rows.Length; index++)
                {
                    string selectedVersion = (string)rows[index][0]!;
                    bool fromSource = (bool)rows[index][1]!;
                    string? foreignPackage = (string?)rows[index][2];
                    string resolvedVersion = (string)rows[index][3]!;
                    string caseDir = Path.Combine(workspace, "c" + index);
                    Directory.CreateDirectory(caseDir);
                    string project = Path.Combine(caseDir, "Hexalith.Parties.UI.csproj");
                    XElement root = new("Project",
                        new XElement("PropertyGroup",
                            new XElement("NETCoreSdkVersion", "11.0.101"),
                            new XElement("TargetFrameworkIdentifier", ".NETCoreApp"),
                            new XElement("TargetFrameworkVersion", "v11.0"),
                            new XElement("HexalithSourceMappingMode", fromSource ? "source" : "package"),
                            new XElement("HexalithFrontComposerFromSource", fromSource.ToString().ToLowerInvariant())),
                        new XElement("Import", new XAttribute("Project", CiTestPaths.RepoFile("Directory.Packages.props"))),
                        foreignPackage is null ? null : new XElement("ItemGroup",
                            new XElement("PackageVersion", new XAttribute("Update", foreignPackage), new XAttribute("Version", "6.6.2+foreign"))),
                        new XElement("Import", new XAttribute("Project", CiTestPaths.RepoFile("Directory.Build.targets"))),
                        new XElement("Target", new XAttribute("Name", "PrepareForBuild")),
                        new XElement("Target", new XAttribute("Name", "ResolveReferences"),
                            new XAttribute("DependsOnTargets", "PrepareForBuild"),
                            new XElement("ItemGroup",
                                new XElement("ReferencePath", new XAttribute("Include", "Unrelated.Local.dll")),
                                new XElement("ReferencePath", new XAttribute("Include", "Hexalith.FrontComposer.Contracts.UI.dll"),
                                    new XAttribute("NuGetPackageId", "Hexalith.FrontComposer.Contracts.UI"),
                                    new XAttribute("NuGetPackageVersion", resolvedVersion)),
                                new XElement("ReferencePath", new XAttribute("Include", "Hexalith.FrontComposer.Shell.dll"),
                                    new XAttribute("NuGetPackageId", "Hexalith.FrontComposer.Shell"),
                                    new XAttribute("NuGetPackageVersion", resolvedVersion)),
                                new XElement("Analyzer", new XAttribute("Include", "Unrelated.Local.Analyzer.dll")),
                                new XElement("Analyzer", new XAttribute("Include", "Hexalith.FrontComposer.SourceTools.dll"),
                                    new XAttribute("NuGetPackageId", "Hexalith.FrontComposer.SourceTools"),
                                    new XAttribute("NuGetPackageVersion", resolvedVersion)))));
                    MsbuildBatchEvaluator.AppendCaptureTarget(root, ["HexalithFrontComposerVersion"], dependsOnTarget: "ResolveReferences");
                    new XDocument(root).Save(project);
                    cases.Add(new MsbuildBatchCase(
                        $"{selectedVersion}|{fromSource}|{foreignPackage ?? "<null>"}|{resolvedVersion}",
                        project,
                        new Dictionary<string, string>(StringComparer.Ordinal) { ["HexalithFrontComposerVersion"] = selectedVersion }));
                }

                return MsbuildBatchEvaluator.EvaluateBatch(workspace, cases, removedEnvironment: FrontComposerCatalogEnvironmentKeys);
            }
            finally { Directory.Delete(workspace, recursive: true); }
        }

        private static IReadOnlyDictionary<string, PackageTestProcessResult> EvaluateFrontComposerStale()
        {
            object?[][] rows = InlineRows(nameof(StaleFrontComposerReferencesBlockSharedUiCompilation));
            string workspace = Directory.CreateTempSubdirectory("parties-frontcomposer-stale-batch-").FullName;
            try
            {
                (string Key, PackageTestProcessResult Result)[] results = new (string, PackageTestProcessResult)[rows.Length];
                Parallel.For(0, rows.Length, new ParallelOptions { MaxDegreeOfParallelism = Math.Min(Environment.ProcessorCount, 6) }, index =>
                {
                    string contractsUiVersion = (string)rows[index][0]!;
                    string shellVersion = (string)rows[index][1]!;
                    string sourceToolsVersion = (string)rows[index][2]!;
                    string caseDir = Path.Combine(workspace, "s" + index);
                    Directory.CreateDirectory(caseDir);
                    string project = Path.Combine(caseDir, "Hexalith.Parties.UI.csproj");
                    new XDocument(new XElement("Project",
                        new XElement("PropertyGroup",
                            new XElement("NETCoreSdkVersion", "11.0.101"),
                            new XElement("TargetFrameworkIdentifier", ".NETCoreApp"),
                            new XElement("TargetFrameworkVersion", "v11.0"),
                            new XElement("HexalithSourceMappingMode", "package"),
                            new XElement("HexalithFrontComposerFromSource", "false")),
                        new XElement("Import", new XAttribute("Project", CiTestPaths.RepoFile("Directory.Packages.props"))),
                        new XElement("Import", new XAttribute("Project", CiTestPaths.RepoFile("Directory.Build.targets"))),
                        new XElement("Target", new XAttribute("Name", "PrepareForBuild")),
                        new XElement("Target", new XAttribute("Name", "ResolveReferences"),
                            new XAttribute("DependsOnTargets", "PrepareForBuild"),
                            new XElement("ItemGroup",
                                new XElement("ReferencePath", new XAttribute("Include", "Hexalith.FrontComposer.Contracts.UI.dll"),
                                    new XAttribute("NuGetPackageId", "Hexalith.FrontComposer.Contracts.UI"),
                                    new XAttribute("NuGetPackageVersion", contractsUiVersion)),
                                new XElement("ReferencePath", new XAttribute("Include", "Hexalith.FrontComposer.Shell.dll"),
                                    new XAttribute("NuGetPackageId", "Hexalith.FrontComposer.Shell"),
                                    new XAttribute("NuGetPackageVersion", shellVersion)),
                                new XElement("Analyzer", new XAttribute("Include", "Hexalith.FrontComposer.SourceTools.dll"),
                                    new XAttribute("NuGetPackageId", "Hexalith.FrontComposer.SourceTools"),
                                    new XAttribute("NuGetPackageVersion", sourceToolsVersion))))))
                        .Save(project);
                    var start = new ProcessStartInfo("dotnet")
                    {
                        ArgumentList = { "msbuild", project, "-nologo", "-p:HexalithFrontComposerVersion=6.6.2", "-target:ResolveReferences" },
                    };
                    foreach (string key in FrontComposerCatalogEnvironmentKeys) { start.Environment.Remove(key); }
                    results[index] = ($"{contractsUiVersion}|{shellVersion}|{sourceToolsVersion}", PackageTestProcess.Run(start, caseDir, 60_000));
                });

                return results.ToDictionary(static item => item.Key, static item => item.Result, StringComparer.Ordinal);
            }
            finally { Directory.Delete(workspace, recursive: true); }
        }
    }

    /// <summary>Only the matching gateway/sample profile is built; invalid or incomplete profiles fail before compilation.</summary>
    /// <param name="profile">The explicit profile or an empty string for the package CI default.</param>
    /// <param name="missingHost">Whether the selected package gateway is deliberately absent.</param>
    /// <param name="missingSample">Whether the selected package sample is deliberately absent.</param>
    /// <param name="cohortMutation">The actual restored SDK graph mutation, independent of evaluated property echo.</param>
    [Theory]
    [InlineData("", false, false, "valid")]
    [InlineData("packaged", false, false, "valid")]
    [InlineData("packaged-debug", false, false, "valid")]
    [InlineData("packaged-isolated", false, false, "valid")]
    [InlineData("packaged-parallel", false, false, "valid")]
    [InlineData("packaged-qualification", false, false, "valid")]
    [InlineData("native", false, false, "valid")]
    [InlineData("invalid", false, false, "valid")]
    [InlineData("missing-value", false, false, "valid")]
    [InlineData("unknown-option", false, false, "valid")]
    [InlineData("extra-arguments", false, false, "valid")]
    [InlineData("packaged", true, false, "valid")]
    [InlineData("packaged-isolated", true, false, "valid")]
    [InlineData("packaged", false, false, "probe-failed")]
    [InlineData("packaged-isolated", false, false, "probe-failed")]
    [InlineData("packaged", false, true, "valid")]
    [InlineData("packaged", false, false, "framework-metadata")]
    [InlineData("packaged", false, false, "framework-assets")]
    [InlineData("packaged", false, false, "framework-deps")]
    [InlineData("packaged", false, false, "framework-runtime")]
    [InlineData("packaged", false, false, "wrong-version")]
    [InlineData("packaged", false, false, "project-type")]
    [InlineData("packaged", false, false, "missing-sdk")]
    [InlineData("packaged", false, false, "missing-assets")]
    [InlineData("packaged", false, false, "missing-core-library")]
    public async Task PreparationBuildsExactlyTheSelectedHost(string profile, bool missingHost, bool missingSample, string cohortMutation)
    {
        ArgumentNullException.ThrowIfNull(profile);
        if (OperatingSystem.IsWindows()) { Assert.Skip("Runtime preparation requires Bash."); return; }
        string root = Path.Combine(Path.GetTempPath(), "parties-runtime-preparation-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "scripts"));
        Directory.CreateDirectory(Path.Combine(root, "tools"));
        string script = Path.Combine(root, "scripts", "prepare-aspire-runtime-hosts.sh");
        string calls = Path.Combine(root, "compiler-calls.jsonl");
        const string NativeSample = "references/Hexalith.EventStore/samples/Hexalith.EventStore.Sample/Hexalith.EventStore.Sample.csproj";
        const string PackageSample = "tests/Hexalith.Parties.EventStoreSample.TestHost/Hexalith.Parties.EventStoreSample.TestHost.csproj";
        string[] commonHosts =
        [
            "references/Hexalith.EventStore/src/Hexalith.EventStore.Admin.Server.Host/Hexalith.EventStore.Admin.Server.Host.csproj",
            "references/Hexalith.EventStore/src/Hexalith.EventStore.Admin.UI/Hexalith.EventStore.Admin.UI.csproj",
            "references/Hexalith.Tenants/src/Hexalith.Tenants/Hexalith.Tenants.csproj",
            "references/Hexalith.Memories/src/Hexalith.Memories.Server/Hexalith.Memories.Server.csproj",
            "references/Hexalith.Memories/src/Hexalith.Memories.DomainService/Hexalith.Memories.DomainService.csproj",
            profile == "native" ? NativeSample : PackageSample,
            "references/Hexalith.EventStore/samples/Hexalith.EventStore.Sample.BlazorUI/Hexalith.EventStore.Sample.BlazorUI.csproj",
        ];
        const string PackageAdminUi = "tests/Hexalith.Parties.EventStoreAdminUI.TestHost/Hexalith.Parties.EventStoreAdminUI.TestHost.csproj";
        const string PackageHost = "tests/Hexalith.Parties.EventStoreGateway.TestHost/Hexalith.Parties.EventStoreGateway.TestHost.csproj";
        const string NativeHost = "references/Hexalith.EventStore/src/Hexalith.EventStore/Hexalith.EventStore.csproj";
        string configuration = profile == "packaged-debug" ? "Debug" : "Release";
        string[] qualificationProjects = profile == "packaged-qualification" ? ["tests/Hexalith.Parties.Runtime.IntegrationTests/Hexalith.Parties.Runtime.IntegrationTests.csproj",
            "tests/Hexalith.Parties.IntegrationTests/Hexalith.Parties.IntegrationTests.csproj"] : [];
        try
        {
            File.Copy(CiTestPaths.RepoFile("scripts/prepare-aspire-runtime-hosts.sh"), script);
            File.Copy(CiTestPaths.RepoFile("scripts/prepare_aspire_runtime_hosts.py"), Path.Combine(root, "scripts", "prepare_aspire_runtime_hosts.py"));
            File.Copy(CiTestPaths.RepoFile("scripts/PartiesHostedRuntime.props"), Path.Combine(root, "scripts", "PartiesHostedRuntime.props"));
            File.Copy(CiTestPaths.RepoFile("scripts/validate-aspire-runtime-cohort.py"), Path.Combine(root, "scripts", "validate-aspire-runtime-cohort.py"));
            string[] catalogProjects = profile == "native" ? [] : ["src/Hexalith.Parties/Hexalith.Parties.csproj",
                "src/Hexalith.Parties.UI/Hexalith.Parties.UI.csproj",
                "src/Hexalith.Parties.EventStoreExtensions/Hexalith.Parties.EventStoreExtensions.csproj"];
            foreach (string relative in commonHosts.Concat(qualificationProjects).Concat(catalogProjects).Append(NativeHost).Append(NativeSample).Append(PackageSample).Append(PackageAdminUi)
                .Concat(missingHost ? [] : new[] { PackageHost }).Distinct(StringComparer.Ordinal)
                .Where(relative => !missingSample || relative != PackageSample))
            {
                string project = Path.Combine(root, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(project)!);
                File.WriteAllText(project, "<Project />");
            }
            string compiler = Path.Combine(root, "tools", "dotnet");
            File.WriteAllText(compiler, """
                #!/usr/bin/env python3
                import json, os, shutil, sys, zipfile
                from pathlib import Path
                args = sys.argv[1:]
                with open(os.environ['PARTIES_COMPILER_CALLS'], 'a') as output:
                    output.write(json.dumps(args) + '\n')
                project = Path(args[1])
                configuration = next((arg.split('=', 1)[1] for arg in args if arg.startswith('-p:Configuration=')), 'Release')
                if '--configuration' in args:
                    configuration = args[args.index('--configuration') + 1]
                framework = next((arg.split('=', 1)[1] for arg in args if arg.startswith('-p:HexalithPartiesRuntimeTargetFramework=')), 'net11.0')
                target = (project.parent / 'bin' / configuration / framework / (project.stem + '.dll')).resolve()
                assets = (project.parent / 'obj/project.assets.json').resolve()
                artifacts = next((arg.split('=', 1)[1] for arg in args if arg.startswith('-p:ArtifactsPath=')), None)
                if artifacts:
                    target = Path(artifacts) / 'bin' / project.stem / configuration.lower() / (project.stem + '.dll')
                    assets = Path(artifacts) / 'obj' / project.stem / 'project.assets.json'
                families = {'HexalithTenantsVersion':'6.0.0', 'HexalithMemoriesVersion':'3.0.13', 'HexalithFrontComposerVersion':'4.7.4', 'HexalithMcpCliVersion':'2.0.1'}
                evaluated_all = {
                    'HexalithEventStoreVersion': '3.130.2',
                    'TargetFramework': 'net11.0',
                    'HexalithCommonsVersion': '3.0.4',
                    'HexalithCatalogEventStoreVersion': '',
                    'HexalithCatalogMcpCliVersion': '',
                    'HexalithEventStoreCatalogHostsSupported': 'true',
                    **families,
                }
                if any(arg.startswith('-getProperty:HexalithEventStoreVersion,') for arg in args):
                    if os.environ['PARTIES_COHORT_MUTATION'] == 'probe-failed': sys.exit(33)
                    print(json.dumps({'Properties': evaluated_all}))
                elif '-getProperty:HexalithEventStoreVersion' in args:
                    if os.environ['PARTIES_COHORT_MUTATION'] == 'probe-failed': sys.exit(33)
                    print('3.130.2')
                elif '-getProperty:HexalithCommonsVersion' in args:
                    print('3.0.4')
                elif '-getProperty:TargetFramework' in args:
                    print('net11.0')
                elif '-getProperty:HexalithEventStoreCatalogHostsSupported' in args:
                    print('true')
                elif any(arg.startswith('-getProperty:HexalithTenantsVersion,') for arg in args):
                    print(json.dumps({'Properties':families}))
                elif any(arg.startswith('-getProperty:TargetPath,') for arg in args):
                    print(json.dumps({'Properties':{'TargetPath':str(target), 'ProjectAssetsFile':str(assets),
                        'Configuration':configuration, 'HexalithEventStoreVersion':'3.130.2',
                        'TargetFramework':'net10.0' if os.environ['PARTIES_COHORT_MUTATION'] == 'framework-metadata' else framework,
                        'HexalithPartiesRuntimeTargetFramework':framework,
                        'CustomAfterMicrosoftCommonProps':next(arg.split('=',1)[1] for arg in args if arg.startswith('-p:CustomAfterMicrosoftCommonProps='))}}))
                elif args[0] == 'build':
                    mode = os.environ['PARTIES_COHORT_MUTATION']
                    target.parent.mkdir(parents=True, exist_ok=True)
                    target.write_bytes(b'completed entry PE')
                    target.with_suffix('.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{
                        'tfm':'net10.0' if mode == 'framework-runtime' else framework,
                        'framework':{'name':'Microsoft.NETCore.App','version':framework[3:] + '.0'}}}))
                    assets.parent.mkdir(parents=True, exist_ok=True)
                    cache = Path('packages').resolve()
                    official = Path(os.environ['PARTIES_OFFICIAL_ARCHIVES'])
                    official.mkdir(parents=True, exist_ok=True)
                    libraries, targets = {}, {}
                    packages = ['Hexalith.EventStore.Client','Hexalith.EventStore.Contracts','Hexalith.EventStore.ServiceDefaults']
                    if project.name == 'Hexalith.Parties.UI.csproj':
                        packages = ['Hexalith.EventStore.Client','Hexalith.EventStore.Contracts','Hexalith.EventStore.SignalR']
                    if project.name == 'Hexalith.EventStore.Admin.Server.Host.csproj':
                        packages = ['Hexalith.EventStore.Admin.Server','Hexalith.EventStore.Admin.Abstractions','Hexalith.EventStore.Contracts','Hexalith.EventStore.ServiceDefaults']
                    for package in packages:
                        relative = package.lower() + '/3.130.2'
                        folder = cache / relative
                        folder.mkdir(parents=True, exist_ok=True)
                        entry = 'lib/net10.0/' + package + '.dll'
                        contents = ('runtime archive ' + package).encode()
                        (target.parent / (package + '.dll')).write_bytes(contents)
                        archive_path = folder / (package.lower() + '.3.130.2.nupkg')
                        if not archive_path.exists():
                            with zipfile.ZipFile(archive_path, 'w') as archive:
                                archive.writestr(package + '.nuspec','<package><metadata><id>' + package + '</id><version>3.130.2</version><repository type="git" url="https://github.com/Hexalith/Hexalith.EventStore" commit="' + 'a'*40 + '" /></metadata></package>')
                                archive.writestr(entry,contents)
                        if not (official / archive_path.name).exists(): shutil.copyfile(archive_path, official / archive_path.name)
                        identity = package + '/3.130.2'
                        libraries[identity] = {'type':'package','path':relative}
                        targets[identity] = {'runtime':{entry:{}}}
                    if mode == 'wrong-version': libraries['Hexalith.EventStore.Client/3.128.4'] = libraries.pop('Hexalith.EventStore.Client/3.130.2')
                    elif mode == 'project-type': libraries['Hexalith.EventStore.Client/3.130.2']['type'] = 'project'
                    elif mode == 'missing-core-library': libraries.pop('Hexalith.EventStore.Contracts/3.130.2')
                    elif mode == 'missing-sdk': libraries = {}
                    if mode != 'missing-assets': assets.write_text(json.dumps({'project':{'frameworks':{'net10.0' if mode == 'framework-assets' else framework:{}}},'libraries':libraries,'targets':{framework:targets},'packageFolders':{str(cache):{}}}))
                    target.with_suffix('.deps.json').write_text(json.dumps({'runtimeTarget':{'name':'net10.0' if mode == 'framework-deps' else framework},'libraries':libraries,'targets':{framework:targets}}))
                    archive_cache = Path(artifacts or 'artifacts') / 'runtime-profile' / configuration / 'public-archives'
                    archive_cache.mkdir(parents=True,exist_ok=True)
                    for package,version,repo in [('Hexalith.Tenants.Contracts','6.0.0','Hexalith.Tenants'),('Hexalith.Tenants.Server','6.0.0','Hexalith.Tenants'),('Hexalith.Memories.EventStore','3.0.13','Hexalith.Memories'),('Hexalith.Memories.EventStoreExtensions','3.0.13','Hexalith.Memories')]:
                        archive_path = archive_cache / (package.lower()+'.'+version+'.nupkg')
                        if not archive_path.exists():
                            with zipfile.ZipFile(archive_path,'w') as archive:
                                archive.writestr(package+'.nuspec','<package><metadata><id>'+package+'</id><version>'+version+'</version><repository type="git" url="https://github.com/Hexalith/'+repo+'" commit="'+'b'*40+'" /></metadata></package>')
                        if not (official / archive_path.name).exists(): shutil.copyfile(archive_path, official / archive_path.name)
                """.ReplaceLineEndings("\n") + "\n");
            File.SetUnixFileMode(compiler, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            var start = new ProcessStartInfo("bash") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            start.ArgumentList.Add(script);
            if (profile == "missing-value") { start.ArgumentList.Add("--gateway-profile"); }
            else if (profile == "unknown-option") { start.ArgumentList.Add("--unknown"); start.ArgumentList.Add("packaged"); }
            else if (profile == "extra-arguments")
            {
                start.ArgumentList.Add("--gateway-profile"); start.ArgumentList.Add("packaged"); start.ArgumentList.Add("extra");
            }
            else if (profile == "packaged-qualification")
            {
                start.ArgumentList.Add("--gateway-profile"); start.ArgumentList.Add("packaged");
                start.ArgumentList.Add("--include-memory-qualification"); start.ArgumentList.Add("true");
            }
            else if (profile == "packaged-debug")
            {
                start.ArgumentList.Add("--gateway-profile"); start.ArgumentList.Add("packaged");
                start.ArgumentList.Add("--configuration"); start.ArgumentList.Add(configuration);
            }
            else if (profile == "packaged-isolated")
            {
                start.ArgumentList.Add("--gateway-profile"); start.ArgumentList.Add("packaged");
                start.ArgumentList.Add("--artifacts-path"); start.ArgumentList.Add(Path.Combine(root, "isolated-artifacts"));
            }
            else if (profile == "packaged-parallel")
            {
                start.ArgumentList.Add("--gateway-profile"); start.ArgumentList.Add("packaged");
                start.ArgumentList.Add("--max-parallel"); start.ArgumentList.Add("4");
            }
            else if (profile.Length > 0) { start.ArgumentList.Add("--gateway-profile"); start.ArgumentList.Add(profile); }
            start.Environment["PATH"] = Path.GetDirectoryName(compiler) + Path.PathSeparator + start.Environment["PATH"];
            start.Environment["PARTIES_COMPILER_CALLS"] = calls;
            start.Environment["PARTIES_COHORT_MUTATION"] = cohortMutation;
            PackageTestProcess.UseOfficialArchiveFixtures(start, Path.Combine(root, "tools"), Path.Combine(root, "official-archives"));
            start.Environment["PARTIES_OFFICIAL_ARCHIVES"] = Path.Combine(root, "official-archives");
            string oldManifest = Path.Combine(root, profile == "packaged-isolated" ? "isolated-artifacts" : "artifacts",
                "runtime-profile", configuration, "prepared.json");
            Directory.CreateDirectory(Path.GetDirectoryName(oldManifest)!);
            File.WriteAllText(oldManifest, "{\"completed\":true}");
            using Process process = Process.Start(start)!;
            Task<string> stdout = process.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
            Task<string> stderr = process.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(20));
            try { await process.WaitForExitAsync(timeout.Token).ConfigureAwait(true); }
            catch (OperationCanceledException) { process.Kill(entireProcessTree: true); await process.WaitForExitAsync().ConfigureAwait(true); throw; }
            string diagnostics = await stdout.ConfigureAwait(true) + await stderr.ConfigureAwait(true);
            if (profile is "invalid" or "missing-value" or "unknown-option" or "extra-arguments" || missingHost || missingSample)
            {
                process.ExitCode.ShouldBe(missingHost || missingSample ? 1 : 2, diagnostics);
                File.Exists(calls).ShouldBeFalse("Admission must fail before any runtime output is changed.");
                File.Exists(oldManifest).ShouldBe(!(missingHost || missingSample));
                return;
            }
            string[][] arguments = File.ReadAllLines(calls).Select(line => JsonSerializer.Deserialize<string[]>(line)!).ToArray();
            string[][] builds = arguments.Where(call => call[0] == "build").ToArray();
            if (cohortMutation == "probe-failed")
            {
                process.ExitCode.ShouldBe(33, diagnostics);
                builds.ShouldBeEmpty();
                File.Exists(oldManifest).ShouldBeFalse("Failed preflight cannot retain a completed manifest.");
                return;
            }
            if (cohortMutation != "valid")
            {
                process.ExitCode.ShouldBe(1, diagnostics);
                File.Exists(oldManifest).ShouldBeFalse();
                diagnostics.ShouldContain("Runtime SDK qualification failed");
                builds.ShouldHaveSingleItem("Restore drift must stop preparation before another host or any runner starts.");
                return;
            }
            process.ExitCode.ShouldBe(0, diagnostics);
            string[] selectedCommonHosts = commonHosts.Select(path => profile != "native" && path.EndsWith("Hexalith.EventStore.Admin.UI.csproj", StringComparison.Ordinal)
                ? PackageAdminUi : path).ToArray();
            string[] expectedBuilds = [.. new[] { profile == "native" ? NativeHost : PackageHost }.Concat(selectedCommonHosts).Concat(qualificationProjects).Concat(catalogProjects)];
            if (profile == "packaged-parallel")
            {
                builds.First()[1].ShouldBe(PackageHost);
                builds.Select(call => call[1]).ShouldBe(expectedBuilds, ignoreOrder: true);
            }
            else
            {
                builds.Select(call => call[1]).ShouldBe(expectedBuilds);
            }
            builds.ShouldAllBe(call => call.Contains(configuration) && call.Contains("-warnaserror") && call.Contains("-m:1"));
            if (profile != "native")
            {
                builds.ShouldAllBe(call => call.Contains("-p:HexalithPartiesRuntimeTargetFramework=net11.0") && call.Contains("-p:CustomAfterMicrosoftCommonProps=" + Path.Combine(root, "scripts", "PartiesHostedRuntime.props")) && call.Contains("-p:HexalithEventStoreVersion=3.130.2") && call.Contains("-p:HexalithUsePublishedSdkForHostedTests=true"));
                arguments.Count(call => call.Any(argument => argument.StartsWith("-getProperty:TargetPath,", StringComparison.Ordinal))).ShouldBe(11 + qualificationProjects.Length);
                arguments.Where(call => call.Any(argument => argument.StartsWith("-getProperty:TargetPath,", StringComparison.Ordinal)))
                    .ShouldAllBe(call => call.Contains("-p:HexalithPartiesRuntimeTargetFramework=net11.0") && call.Contains("-p:CustomAfterMicrosoftCommonProps=" + Path.Combine(root, "scripts", "PartiesHostedRuntime.props")));
                builds.ShouldAllBe(call => call.Contains("-t:Rebuild") && call.Contains("-p:HexalithFrontComposerVersion=4.7.4")
                    && call.Contains("-p:HexalithCommonsVersion=3.0.4") && call.Contains("-p:HexalithTenantsVersion=6.0.0") && call.Contains("-p:HexalithMemoriesVersion=3.0.13")
                    && call.Contains("-p:HexalithMcpCliVersion=2.0.1"));
                arguments.Where(call => call[0] == "msbuild").ShouldAllBe(call => call.Contains("-p:Configuration=" + configuration));
                string artifacts = Path.Combine(root, profile == "packaged-isolated" ? "isolated-artifacts" : "artifacts");
                File.Exists(Path.Combine(artifacts, "runtime-profile", configuration, "prepared.json")).ShouldBeTrue();
                if (profile == "packaged-isolated")
                {
                    builds.ShouldAllBe(call => call.Contains("-p:UseArtifactsOutput=true") && call.Contains("-p:ArtifactsPath=" + artifacts));
                    arguments.Where(call => call.Any(argument => argument.StartsWith("-getProperty:TargetPath,", StringComparison.Ordinal)))
                        .ShouldAllBe(call => call.Contains("-p:ArtifactsPath=" + artifacts));
                    File.Exists(Path.Combine(root, "artifacts", "runtime-profile", configuration, "prepared.json")).ShouldBeFalse();
                }
            }
            else
            {
                arguments.Length.ShouldBe(8);
                builds.ShouldAllBe(call => !call.Any(argument => argument.StartsWith("-p:HexalithEventStoreVersion=", StringComparison.Ordinal)));
            }
        }
        finally { Directory.Delete(root, recursive: true); }
    }

    /// <summary>The hosted profile reaches real restore discovery while ordinary CLI publication retains owner targets.</summary>
    /// <param name="hosted">Whether the private package profile is selected.</param>
    /// <param name="publishing">Whether the real publish command is invoked.</param>
    /// <param name="expected">The expected inherited host framework.</param>
    [Theory]
    [InlineData(true, false, "net11.0")]
    [InlineData(false, false, "net10.0")]
    [InlineData(true, true, "net10.0")]
    public async Task HostedFrameworkProfileSurvivesActualRestoreDiscovery(bool hosted, bool publishing, string expected)
    {
        string workspace = Path.Combine(Path.GetTempPath(), "parties-runtime-framework-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workspace);
        try
        {
            string owner = Path.Combine(workspace, "Directory.Build.props");
            const string Original = "<Project><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>";
            File.WriteAllText(owner, Original);
            string library = Path.Combine(workspace, "Library", "Library.csproj");
            string project = Path.Combine(workspace, "Host", "Host.csproj");
            Directory.CreateDirectory(Path.GetDirectoryName(library)!);
            Directory.CreateDirectory(Path.GetDirectoryName(project)!);
            File.WriteAllText(library, """<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>netstandard2.0</TargetFramework></PropertyGroup></Project>""");
            File.WriteAllText(project, """<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType></PropertyGroup><ItemGroup><ProjectReference Include="../Library/Library.csproj" /></ItemGroup></Project>""");
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(project)!, "Program.cs"), "System.Console.WriteLine(\"published owner target\");");
            string graph = Path.Combine(workspace, "restore-graph.json");
            string published = Path.Combine(workspace, "published");
            string[] command = publishing
                ? ["publish", project, "--configuration", "Release", "--output", published]
                : ["msbuild", project, "-nologo", "-target:GenerateRestoreGraphFile", "-p:RestoreGraphOutputPath=" + graph];
            var result = await RunDotnetAsync(workspace, [.. command,
                "-p:HexalithUsePublishedSdkForHostedTests=" + hosted.ToString().ToLowerInvariant(),
                "-p:HexalithPartiesRuntimeTargetFramework=net11.0",
                "-p:CustomAfterMicrosoftCommonProps=" + CiTestPaths.RepoFile("scripts/PartiesHostedRuntime.props")]).ConfigureAwait(true);
            result.ExitCode.ShouldBe(0, result.Output + result.Error);
            if (publishing)
            {
                foreach ((string file, string target) in new[] { (project, expected), (library, "netstandard2.0") })
                {
                    using JsonDocument assets = JsonDocument.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(file)!, "obj", "project.assets.json")));
                    assets.RootElement.GetProperty("project").GetProperty("frameworks").EnumerateObject().Select(item => item.Name).ShouldBe([target]);
                }
                File.Exists(Path.Combine(published, "Host.dll")).ShouldBeTrue("The normal Publish target must complete.");
                using JsonDocument runtime = JsonDocument.Parse(File.ReadAllText(Path.Combine(published, "Host.runtimeconfig.json")));
                runtime.RootElement.GetProperty("runtimeOptions").GetProperty("tfm").GetString().ShouldBe(expected);
            }
            else
            {
                using JsonDocument document = JsonDocument.Parse(File.ReadAllText(graph));
                JsonElement projects = document.RootElement.GetProperty("projects");
                projects.GetProperty(project).GetProperty("frameworks").EnumerateObject().Select(item => item.Name).ShouldBe([expected]);
                projects.GetProperty(library).GetProperty("frameworks").EnumerateObject().Select(item => item.Name).ShouldBe(["netstandard2.0"]);
            }
            File.ReadAllText(owner).ShouldBe(Original, "The compatibility profile cannot edit the selected owner's props.");
        }
        finally { Directory.Delete(workspace, recursive: true); }
    }

    /// <summary>Configuration uses the explicit owner root or bounded declared layouts without initializing submodules.</summary>
    /// <param name="layout">The selected checkout layout or missing root declaration.</param>
    /// <param name="sampleHost">Whether the sample rather than gateway package host is evaluated.</param>
    [Theory]
    [InlineData("standalone", false)]
    [InlineData("standalone", true)]
    [InlineData("umbrella", false)]
    [InlineData("umbrella", true)]
    [InlineData("explicit", false)]
    [InlineData("explicit", true)]
    [InlineData("undeclared", false)]
    [InlineData("undeclared", true)]
    public async Task PackageRuntimeSettingsResolveOnlyTheSelectedOrRootDeclaredOwner(string layout, bool sampleHost)
    {
        ArgumentNullException.ThrowIfNull(layout);
        string workspace = Path.Combine(Path.GetTempPath(), "parties-gateway-settings-" + Guid.NewGuid().ToString("N"));
        string repository = layout is "umbrella" or "undeclared" ? Path.Combine(workspace, "references", "Hexalith.Parties") : Path.Combine(workspace, "parties");
        string kind = sampleHost ? "Sample" : "Gateway";
        string hostName = sampleHost ? "Hexalith.Parties.EventStoreSample.TestHost" : "Hexalith.Parties.EventStoreGateway.TestHost";
        string projectDirectory = Path.Combine(repository, "tests", hostName);
        Directory.CreateDirectory(projectDirectory);
        try
        {
            string nested = Path.Combine(repository, "references", "Hexalith.EventStore");
            string selected = layout switch
            {
                "umbrella" or "undeclared" => Path.Combine(workspace, "references", "Hexalith.EventStore"),
                "explicit" => Path.Combine(workspace, "tool-selected-eventstore"),
                _ => nested,
            };
            const string Declaration = "[submodule \"Hexalith.EventStore\"]\n path = references/Hexalith.EventStore\n";
            File.WriteAllText(Path.Combine(repository, ".gitmodules"), Declaration);
            if (layout is "umbrella" or "undeclared")
            {
                File.WriteAllText(Path.Combine(workspace, ".gitmodules"), layout == "undeclared" ? string.Empty : Declaration);
            }
            foreach (string owner in new[] { nested, selected }.Distinct(StringComparer.Ordinal))
            {
                string settings = sampleHost ? Path.Combine(owner, "samples", "Hexalith.EventStore.Sample") : Path.Combine(owner, "src", "Hexalith.EventStore");
                Directory.CreateDirectory(settings);
                File.WriteAllText(Path.Combine(settings, "appsettings.json"), "{}");
                File.WriteAllText(Path.Combine(settings, "appsettings.Development.json"), "{}");
                if (sampleHost) { WriteRepresentativeSampleRoot(owner, owner == selected ? "selected" : "stale"); }
            }
            string project = Path.Combine(projectDirectory, hostName + ".csproj");
            File.Copy(CiTestPaths.RepoFile($"tests/{hostName}/{hostName}.csproj"), project);
            var start = new ProcessStartInfo("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            PackageTestProcess.RemoveSourceMappingEnvironment(start);
            foreach (string argument in new[] { "msbuild", project, $"-target:Validate{kind}SettingsRoot,ComputeRunArguments", "-getItem:Content,Compile",
                $"-getProperty:_{kind}EventStoreRoot,HexalithEventStoreFromSource,UseHexalithProjectReferences,RunWorkingDirectory,TargetDir" }) { start.ArgumentList.Add(argument); }
            if (layout == "explicit") { start.ArgumentList.Add("-p:HexalithEventStoreRoot=" + selected); }
            // This isolated copied project has no capability import; select the catalog branch whose source inventory is asserted below.
            if (sampleHost) { start.ArgumentList.Add("-p:HexalithEventStoreCatalogApiSupported=true"); }
            using Process process = Process.Start(start)!;
            Task<string> output = process.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
            Task<string> error = process.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
            deadline.CancelAfter(TimeSpan.FromSeconds(30));
            try { await process.WaitForExitAsync(deadline.Token).ConfigureAwait(true); }
            catch (OperationCanceledException) { process.Kill(entireProcessTree: true); await process.WaitForExitAsync().ConfigureAwait(true); throw; }
            string stdout = await output.ConfigureAwait(true);
            string stderr = await error.ConfigureAwait(true);
            if (layout == "undeclared")
            {
                process.ExitCode.ShouldNotBe(0, stdout + stderr);
                (stdout + stderr).ShouldContain("root-declared standalone/umbrella EventStore reference");
            }
            else
            {
                process.ExitCode.ShouldBe(0, stdout + stderr);
                using JsonDocument result = JsonDocument.Parse(stdout);
                JsonElement properties = result.RootElement.GetProperty("Properties");
                Path.GetFullPath(properties.GetProperty($"_{kind}EventStoreRoot").GetString()!).ShouldBe(selected);
                properties.GetProperty("HexalithEventStoreFromSource").GetString().ShouldNotBe("true");
                properties.GetProperty("UseHexalithProjectReferences").GetString().ShouldNotBe("true");
                if (sampleHost)
                {
                    properties.GetProperty("RunWorkingDirectory").GetString().ShouldBe(properties.GetProperty("TargetDir").GetString());
                    string[] compiled = result.RootElement.GetProperty("Items").GetProperty("Compile").EnumerateArray()
                        .Select(item => item.GetProperty("FullPath").GetString()!).Order(StringComparer.Ordinal).ToArray();
                    compiled.ShouldBe(RepresentativeSampleSources(selected).Where(path => !path.Contains("Hexalith.EventStore.Sample.Contracts", StringComparison.Ordinal))
                        .Concat(new[] { "Counter/SampleCatalog.cs", "Greeting/GreetingCatalogDeclarations.cs" }
                            .Select(path => Path.GetFullPath(Path.Combine(selected, "samples", "Hexalith.EventStore.Sample", path))))
                        .Order(StringComparer.Ordinal));
                    compiled.ShouldAllBe(path => path.StartsWith(selected + Path.DirectorySeparatorChar, StringComparison.Ordinal));
                    File.ReadAllText(Path.Combine(selected, "samples", "Hexalith.EventStore.Sample", "Program.cs")).ShouldContain("selected");
                }
                var contents = result.RootElement.GetProperty("Items").GetProperty("Content").EnumerateArray()
                    .Where(item => item.TryGetProperty("Link", out _)).ToArray();
                contents.Length.ShouldBe(2);
                contents.ShouldAllBe(item => item.GetProperty("FullPath").GetString()!.StartsWith(selected + Path.DirectorySeparatorChar, StringComparison.Ordinal));
            }
            Directory.EnumerateFileSystemEntries(workspace, ".git", SearchOption.AllDirectories).ShouldBeEmpty();
            Directory.EnumerateFileSystemEntries(workspace, "modules", SearchOption.AllDirectories).ShouldBeEmpty();
        }
        finally { Directory.Delete(workspace, recursive: true); }
    }

    /// <summary>The compatibility host retains native defaults while remaining outside every publication inventory.</summary>
    [Fact]
    public void PackageGatewayUsesNativeDefaultsAndCannotBePublished()
    {
        XDocument project = XDocument.Load(CiTestPaths.RepoFile("tests/Hexalith.Parties.EventStoreGateway.TestHost/Hexalith.Parties.EventStoreGateway.TestHost.csproj"));
        project.Descendants("IsPackable").Single().Value.ShouldBe("false");
        project.Descendants("IsPublishable").Single().Value.ShouldBe("false");
        project.Descendants("PackageReference").Single().Attribute("Include")!.Value.ShouldBe("Hexalith.EventStore.Gateway");
        XElement[] defaults = project.Descendants("Content").ToArray();
        defaults.Select(item => item.Attribute("Link")!.Value).ShouldBe(["appsettings.gateway.json", "appsettings.gateway.Development.json"]);
        defaults.ShouldAllBe(item => item.Attribute("CopyToOutputDirectory")!.Value == "PreserveNewest"
            && item.Attribute("CopyToPublishDirectory")!.Value == "Never");
        project.Descendants("HexalithEventStoreFromSource").ShouldBeEmpty();
        project.Descendants("UseHexalithProjectReferences").ShouldBeEmpty();
        CiTestPaths.ReadRepoFile("tests/Hexalith.Parties.EventStoreGateway.TestHost/Properties/launchSettings.json")
            .ReplaceLineEndings().ShouldBe(CiTestPaths.ReadRepoFile("references/Hexalith.EventStore/src/Hexalith.EventStore/Properties/launchSettings.json").ReplaceLineEndings());
        CiTestPaths.ReadRepoFile("tools/release-packages.json").ShouldNotContain("EventStoreGateway.TestHost");
        CiTestPaths.ReadRepoFile("tests/Hexalith.Parties.EventStoreGateway.TestHost/Program.cs").ShouldContain("builder.Configuration.Sources.Insert(defaultsFile == \"appsettings.gateway.json\" ? 0 : 1,");
    }

    /// <summary>The linked native program and distinct Contracts identity retain complete catalog inputs and stay outside publication.</summary>
    [Fact]
    public void PackageSampleRetainsNativeProgramProfilesAndNonpublicationBoundary()
    {
        const string Host = "tests/Hexalith.Parties.EventStoreSample.TestHost/";
        XDocument project = XDocument.Load(CiTestPaths.RepoFile(Host + "Hexalith.Parties.EventStoreSample.TestHost.csproj"));
        project.Descendants("IsPackable").Single().Value.ShouldBe("false");
        project.Descendants("IsPublishable").Single().Value.ShouldBe("false");
        project.Descendants("ProjectReference").Single().Attribute("Include")!.Value.ShouldContain("Hexalith.Parties.EventStoreSample.Contracts.TestArtifact");
        XElement dependency = project.Descendants("PackageReference").ShouldHaveSingleItem();
        dependency.Attribute("Include")!.Value.ShouldBe("Hexalith.EventStore.DomainService");
        dependency.Attribute("Version").ShouldBeNull();
        project.Descendants("Compile").Where(item => item.Attribute("Include") is not null).Select(item => item.Attribute("Include")!.Value)
            .ShouldBe(["$(_SampleEventStoreRoot)/samples/Hexalith.EventStore.Sample/**/*.cs"]);
        XElement catalogTarget = project.Descendants("Target").Single(target => target.Attribute("Name")?.Value == "SelectSampleCatalogCompilation");
        catalogTarget.Descendants("DefineConstants").Single().Value.ShouldContain("HEXALITH_SAMPLE_CATALOG");
        catalogTarget.Descendants("Compile").Single().Attribute("Remove")!.Value.Split(';').Select(Path.GetFileName)
            .ShouldBe(["SampleCatalog.cs", "SampleCatalogAdapters.cs", "GreetingCatalogDeclarations.cs"]);
        const string ContractsArtifact = "tests/Hexalith.Parties.EventStoreSample.Contracts.TestArtifact/Hexalith.Parties.EventStoreSample.Contracts.TestArtifact.csproj";
        XDocument contracts = XDocument.Load(CiTestPaths.RepoFile(ContractsArtifact));
        contracts.Descendants("AssemblyName").Single().Value.ShouldBe("Hexalith.EventStore.Sample.Contracts");
        contracts.Descendants("IsPackable").Single().Value.ShouldBe("false");
        contracts.Descendants("IsPublishable").Single().Value.ShouldBe("false");
        contracts.Descendants("Compile").Single(item => item.Attribute("Include") is not null).Attribute("Include")!.Value
            .ShouldBe("$(_SampleEventStoreRoot)/samples/Hexalith.EventStore.Sample.Contracts/**/*.cs");
        CiTestPaths.ReadRepoFile("tools/release-packages.json").ShouldNotContain("EventStoreSample.Contracts.TestArtifact");
        File.Exists(CiTestPaths.RepoFile(Host + "Program.cs")).ShouldBeFalse("The wrapper must execute the original program and its SDK security policy.");
        project.Descendants("Content").Single().Attribute("CopyToPublishDirectory")!.Value.ShouldBe("Never");
        project.Descendants("RunWorkingDirectory").Single().Value.ShouldBe("$(TargetDir)");
        CiTestPaths.ReadRepoFile(Host + "Properties/launchSettings.json").ReplaceLineEndings()
            .ShouldBe(CiTestPaths.ReadRepoFile("references/Hexalith.EventStore/samples/Hexalith.EventStore.Sample/Properties/launchSettings.json").ReplaceLineEndings());
        CiTestPaths.ReadRepoFile("tools/release-packages.json").ShouldNotContain("EventStoreSample.TestHost");
        foreach (string solution in new[] { "Hexalith.Parties.slnx", "Hexalith.Parties.Standalone.slnx" })
        {
            CiTestPaths.ReadRepoFile(solution).ShouldContain(Host + "Hexalith.Parties.EventStoreSample.TestHost.csproj");
        }
    }

    /// <summary>Nonempty roots must still contain every required native source/config input before compilation.</summary>
    /// <param name="missing">The required input or complete root deliberately removed.</param>
    [Theory]
    [InlineData("root")]
    [InlineData("samples/Hexalith.EventStore.Sample/Program.cs")]
    [InlineData("samples/Hexalith.EventStore.Sample/Counter")]
    [InlineData("samples/Hexalith.EventStore.Sample/Greeting")]
    [InlineData("samples/Hexalith.EventStore.Sample.Contracts")]
    [InlineData("samples/Hexalith.EventStore.Sample/appsettings.json")]
    [InlineData("samples/Hexalith.EventStore.Sample/appsettings.Development.json")]
    [InlineData("samples/Hexalith.EventStore.Sample/Properties/launchSettings.json")]
    public async Task PackageSampleRefusesIncompleteSelectedSourcesBeforeCompile(string missing)
    {
        string workspace = Path.Combine(Path.GetTempPath(), "parties-sample-missing-" + Guid.NewGuid().ToString("N"));
        string owner = Path.Combine(workspace, "selected-owner");
        Directory.CreateDirectory(workspace);
        try
        {
            WriteRepresentativeSampleRoot(owner, "selected");
            string removed = missing == "root" ? owner : Path.Combine(owner, missing);
            if (Directory.Exists(removed)) { Directory.Delete(removed, recursive: true); }
            else { File.Delete(removed); }
            string project = Path.Combine(workspace, "Sample.csproj");
            File.Copy(CiTestPaths.RepoFile("tests/Hexalith.Parties.EventStoreSample.TestHost/Hexalith.Parties.EventStoreSample.TestHost.csproj"), project);
            var result = await RunDotnetAsync(workspace, "msbuild", project, "-nologo", "-target:ValidateSampleSettingsRoot",
                "-getItem:Compile", "-p:HexalithEventStoreRoot=" + owner).ConfigureAwait(true);
            result.ExitCode.ShouldNotBe(0);
            (result.Output + result.Error).ShouldContain("missing required native source/config");
            (result.Output + result.Error).ShouldContain(owner);
            (result.Output + result.Error).ShouldContain("do not initialize nested submodules");
            Directory.Exists(Path.Combine(workspace, "bin")).ShouldBeFalse("Source admission must fail before compilation.");
        }
        finally { Directory.Delete(workspace, recursive: true); }
    }

    /// <summary>The actual linked native program loads copied base/Development JSON and environment overrides.</summary>
    [Fact]
    public async Task PackageSampleLoadsCopiedConfigurationWithNormalProviderPrecedence()
    {
        string workspace = Path.Combine(Path.GetTempPath(), "parties-sample-config-" + Guid.NewGuid().ToString("N"));
        string owner = Path.Combine(workspace, "selected-owner");
        string projectDirectory = Path.Combine(workspace, "tests", "Hexalith.Parties.EventStoreSample.TestHost");
        Directory.CreateDirectory(projectDirectory);
        try
        {
            foreach (string name in new[] { "Hexalith.EventStore.Sample", "Hexalith.EventStore.Sample.Contracts" })
            {
                string source = CiTestPaths.RepoFile("references/Hexalith.EventStore/samples/" + name);
                foreach (string file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories)
                    .Where(file => !Path.GetRelativePath(source, file).Split(Path.DirectorySeparatorChar).Any(segment => segment is "obj" or "bin"))
                    .Where(file => Path.GetExtension(file) is ".cs" or ".json" or ".csproj"))
                {
                    string target = Path.Combine(owner, "samples", name, Path.GetRelativePath(source, file));
                    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                    File.Copy(file, target);
                }
                foreach (string generated in new[] { "obj", "bin" })
                {
                    string excluded = Path.Combine(owner, "samples", name, generated, "NeverCompile.cs");
                    Directory.CreateDirectory(Path.GetDirectoryName(excluded)!);
                    File.WriteAllText(excluded, "#error build output must not compile\n");
                }
            }
            string project = Path.Combine(projectDirectory, "Hexalith.Parties.EventStoreSample.TestHost.csproj");
            File.Copy(CiTestPaths.RepoFile("tests/Hexalith.Parties.EventStoreSample.TestHost/Hexalith.Parties.EventStoreSample.TestHost.csproj"), project);
            string contractsDirectory = Path.Combine(workspace, "tests", "Hexalith.Parties.EventStoreSample.Contracts.TestArtifact");
            Directory.CreateDirectory(contractsDirectory);
            const string ContractsProject = "Hexalith.Parties.EventStoreSample.Contracts.TestArtifact.csproj";
            File.Copy(CiTestPaths.RepoFile("tests/Hexalith.Parties.EventStoreSample.Contracts.TestArtifact/" + ContractsProject), Path.Combine(contractsDirectory, ContractsProject));
            File.Copy(CiTestPaths.RepoFile("global.json"), Path.Combine(workspace, "global.json"));
            File.WriteAllText(Path.Combine(workspace, "Directory.Build.props"),
                "<Project><PropertyGroup><TargetFramework>net11.0</TargetFramework><Nullable>enable</Nullable><ImplicitUsings>enable</ImplicitUsings><TreatWarningsAsErrors>true</TreatWarningsAsErrors></PropertyGroup></Project>");
            new XDocument(new XElement("Project", new XElement("Import", new XAttribute("Project", CiTestPaths.RepoFile("Directory.Packages.props")))))
                .Save(Path.Combine(workspace, "Directory.Packages.props"));
            string native = Path.Combine(owner, "samples", "Hexalith.EventStore.Sample");
            foreach ((string file, string host) in new[] { ("appsettings.json", "base.invalid"), ("appsettings.Development.json", "development.invalid") })
            {
                string path = Path.Combine(native, file);
                JsonObject settings = JsonNode.Parse(File.ReadAllText(path))!.AsObject();
                settings["AllowedHosts"] = host;
                File.WriteAllText(path, settings.ToJsonString());
            }
            var built = await RunDotnetAsync(workspace, "build", project, "-c", "Release", "--disable-build-servers", "-m:1",
                "-p:HexalithEventStoreRoot=" + owner, "-warnaserror").ConfigureAwait(true);
            built.ExitCode.ShouldBe(0, built.Output + built.Error);
            var evaluated = await RunDotnetAsync(workspace, "msbuild", project, "-nologo", "-p:Configuration=Release",
                "-p:HexalithEventStoreRoot=" + owner, "-target:ComputeRunArguments", "-getProperty:RunWorkingDirectory").ConfigureAwait(true);
            evaluated.ExitCode.ShouldBe(0, evaluated.Output + evaluated.Error);
            string output = evaluated.Output.Trim();
            foreach (string file in new[] { "appsettings.json", "appsettings.Development.json" })
            {
                File.ReadAllBytes(Path.Combine(output, file)).ShouldBe(File.ReadAllBytes(Path.Combine(native, file)));
            }
            // Same actual program and Development environment in each case; only provider inputs change.
            string development = Path.Combine(output, "appsettings.Development.json");
            File.Move(development, development + ".saved");
            await AssertActualSampleAllowedHostsAsync(output, "base.invalid", null).ConfigureAwait(true);
            File.Move(development + ".saved", development);
            await AssertActualSampleAllowedHostsAsync(output, "development.invalid", null).ConfigureAwait(true);
            await AssertActualSampleAllowedHostsAsync(output, "environment.invalid", "environment.invalid").ConfigureAwait(true);
            Directory.EnumerateDirectories(workspace, ".git", SearchOption.AllDirectories).ShouldBeEmpty();
        }
        finally { Directory.Delete(workspace, recursive: true); }
    }

    /// <summary>Actual file/archive/configuration mutations fail through the same completed-receipt entrypoint used before startup.</summary>
    [Fact]
    public async Task CompletedRuntimeReceiptsRefuseDriftBeforeAnyRunner()
    {
        var start = new ProcessStartInfo("python3") { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        start.ArgumentList.Add(CiTestPaths.RepoFile("tests/Hexalith.Parties.Ci.Tests/runtime_cohort_receipt_cases.py"));
        using Process process = Process.Start(start)!;
        Task<string> output = process.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
        Task<string> error = process.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
        using var bound = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        bound.CancelAfter(TimeSpan.FromSeconds(30));
        try { await process.WaitForExitAsync(bound.Token).ConfigureAwait(true); }
        catch (OperationCanceledException) { process.Kill(entireProcessTree: true); await process.WaitForExitAsync().ConfigureAwait(true); throw; }
        process.ExitCode.ShouldBe(0, await output.ConfigureAwait(true) + await error.ConfigureAwait(true));
    }

    /// <summary>Package API availability never selects native hosts and refuses unqualified future cohorts.</summary>
    /// <param name="version">The selected EventStore package version.</param>
    /// <param name="source">Whether this is actual source mode.</param>
    /// <param name="available">Whether the catalog API has been explicitly qualified.</param>
    /// <param name="hostsAvailable">Whether the complete private hosted topology is qualified.</param>
    [Theory]
    [InlineData("3.128.4", false, false, false)]
    [InlineData("3.129.0", false, true, false)]
    [InlineData("3.129.1", false, false, false)]
    [InlineData("3.130.0", false, true, true)]
    [InlineData("3.130.1", false, true, true)]
    [InlineData("3.130.2", false, true, true)]
    [InlineData("3.132.2", false, true, true)]
    [InlineData("3.130.3", false, false, false)]
    [InlineData("3.131.0", false, false, false)]
    [InlineData("4.0.3", false, false, false)]
    [InlineData("4.0.4", false, true, true)]
    [InlineData("4.0.5", false, false, false)]
    [InlineData("4.1.0", false, true, true)]
    [InlineData("4.1.1", false, false, false)]
    [InlineData("4.2.0", false, true, true)]
    [InlineData("4.2.1", false, false, false)]
    [InlineData("5.0.0", false, false, false)]
    [InlineData("5.1.0", false, true, true)]
    [InlineData("5.1.1", false, true, true)]
    [InlineData("5.3.0", false, true, true)]
    [InlineData("5.3.1", false, true, true)]
    [InlineData("5.4.0", false, true, true)]
    [InlineData("5.5.2", false, true, true)]
    [InlineData("5.6.0", false, true, true)]
    [InlineData("5.8.0", false, true, true)]
    [InlineData("6.0.0", false, true, true)]
    [InlineData("7.0.1", false, true, true)]
    [InlineData("7.1.0", false, true, true)]
    [InlineData("7.2.0", false, true, true)]
    [InlineData("7.4.0", false, true, true)]
    [InlineData("7.4.1", false, false, false)]
    [InlineData("7.5.0", false, true, true)]
    [InlineData("7.5.1", false, true, true)]
    [InlineData("7.6.0", false, true, true)]
    [InlineData("7.7.0", false, true, true)]
    [InlineData("8.0.0", false, true, true)]
    [InlineData("8.2.0", false, true, true)]
    [InlineData("8.2.1", false, false, false)]
    [InlineData("8.2.2", false, true, true)]
    [InlineData("8.2.3", false, false, false)]
    [InlineData("7.6.0-preview.1", false, false, false)]
    [InlineData("7.7.0-preview.1", false, false, false)]
    [InlineData("8.0.0-preview.1", false, false, false)]
    [InlineData("8.2.0-preview.1", false, false, false)]
    [InlineData("8.2.0+foreign", false, false, false)]
    [InlineData("8.2.0.0", false, false, false)]
    [InlineData("8.2.2-preview.1", false, false, false)]
    [InlineData("8.2.2+foreign", false, false, false)]
    [InlineData("8.2.2.0", false, false, false)]
    [InlineData("7.5.2", false, false, false)]
    [InlineData("7.2.1", false, false, false)]
    [InlineData("7.0.2", false, false, false)]
    [InlineData("5.3.2", false, false, false)]
    [InlineData("5.1.0-preview.1", false, false, false)]
    [InlineData("5.1.0+build.1", false, false, false)]
    [InlineData("5.2.0", false, false, false)]
    [InlineData("4.0.4-preview.1", false, false, false)]
    [InlineData("4.0.4+build.1", false, false, false)]
    [InlineData("4.0.4.0", false, false, false)]
    [InlineData("v4.0.4", false, false, false)]
    [InlineData("4.0", false, false, false)]
    [InlineData("invalid", false, false, false)]
    [InlineData("", false, false, false)]
    [InlineData("8.0.0", true, true, true)]
    [InlineData("8.2.0", true, true, true)]
    [InlineData("8.2.2", true, true, true)]
    [InlineData("4.0.5", true, true, true)]
    [InlineData("3.128.4", true, true, true)]
    public Task CatalogApiAvailabilityDoesNotSelectNativeHosts(string version, bool source, bool available, bool hostsAvailable)
    {
        IReadOnlyDictionary<string, string> properties = batch.GetCatalogApi(version, source).Properties;
        properties["HexalithEventStoreCatalogApiSupported"].ShouldBe(available ? "true" : string.Empty);
        properties["HexalithEventStoreCatalogHostsSupported"].ShouldBe(hostsAvailable ? "true" : string.Empty);
        string[] constants = properties["DefineConstants"].Split(';');
        constants.Contains("HEXALITH_EVENTSTORE_CATALOG_API", StringComparer.Ordinal).ShouldBe(available);
        constants.Contains("HEXALITH_EVENTSTORE_CATALOG_HOSTS", StringComparer.Ordinal).ShouldBe(hostsAvailable);
        constants.Contains("HEXALITH_DEVELOPMENT_CATALOG_SOURCE", StringComparer.Ordinal).ShouldBe(source);
        constants.Contains("HEXALITH_EVENTSTORE_REQUEST_PIPELINE", StringComparer.Ordinal).ShouldBe(!source && version is "8.0.0" or "8.2.0" or "8.2.2");
        constants.Contains("HEXALITH_EVENTSTORE_JWT_INVENTORY", StringComparer.Ordinal).ShouldBe(!source && version is "7.7.0" or "8.0.0" or "8.2.0" or "8.2.2");
        constants.Contains("HEXALITH_EVENTSTORE_RETIRED_PROJECTION_CALLBACK", StringComparer.Ordinal)
            .ShouldBe(source || version is "7.0.1" or "7.1.0" or "7.2.0" or "7.4.0" or "7.5.0" or "7.5.1" or "7.6.0" or "7.7.0" or "8.0.0" or "8.2.0" or "8.2.2");
        constants.Contains("HEXALITH_EVENTSTORE_QUERY_SELECTOR_BINDINGS", StringComparer.Ordinal)
            .ShouldBe(source || version is "4.1.0" or "4.2.0" or "5.1.0" or "5.1.1" or "5.3.0" or "5.3.1" or "5.4.0" or "5.5.2" or "5.6.0" or "5.8.0" or "6.0.0" or "7.0.1" or "7.1.0" or "7.2.0" or "7.4.0" or "7.5.0" or "7.5.1" or "7.6.0" or "7.7.0" or "8.0.0" or "8.2.0" or "8.2.2");
        return Task.CompletedTask;
    }

    /// <summary>Uses the qualified fallback while preserving both caller and catalog authority, including explicit unsupported selections.</summary>
    /// <param name="selection">The independent caller or catalog selection.</param>
    [Theory]
    [InlineData("fallback")]
    [InlineData("caller")]
    [InlineData("catalog")]
    public Task StandaloneCatalogFallbackPreservesSelectionPrecedence(string selection)
    {
        IReadOnlyDictionary<string, string> properties = batch.GetStandaloneFallback(selection).Properties;
        properties["HexalithEventStoreVersion"].ShouldBe(selection == "fallback" ? "8.0.0" : "5.0.0");
        properties["HexalithTenantsVersion"].ShouldBe(selection == "fallback" ? "8.2.6" : "7.0.7");
        properties["HexalithMemoriesVersion"].ShouldBe(selection == "fallback" ? "4.3.0" : "3.0.27");
        properties["HexalithFrontComposerVersion"].ShouldBe(selection == "fallback" ? "6.6.1" : "5.0.0");
        properties["HexalithMcpCliVersion"].ShouldBe(selection == "fallback" ? "6.0.4" : "4.0.0");
        properties["HexalithEventStoreCatalogHostsSupported"].ShouldBe(selection == "fallback" ? "true" : string.Empty);
        return Task.CompletedTask;
    }

    /// <summary>A sibling Builds checkout selects the SDK when Parties is an umbrella dependency.</summary>
    [Fact]
    public async Task SiblingCatalogSelectsEventStoreWithoutStandaloneBuilds()
    {
        string workspace = Directory.CreateTempSubdirectory("parties-sibling-catalog-").FullName;
        try
        {
            string owner = Directory.CreateDirectory(Path.Combine(workspace, "Hexalith.Parties")).FullName;
            string wrapper = Path.Combine(owner, "Directory.Packages.props");
            File.Copy(CiTestPaths.RepoFile("Directory.Packages.props"), wrapper);
            string catalog = Path.Combine(workspace, "Hexalith.Builds", "Props", "Directory.Packages.props");
            Directory.CreateDirectory(Path.GetDirectoryName(catalog)!);
            File.WriteAllText(catalog, """
                <Project>
                  <PropertyGroup>
                    <HexalithEventStoreVersion Condition="'$(HexalithEventStoreVersion)' == ''">7.5.1</HexalithEventStoreVersion>
                    <HexalithVersionsLoaded>true</HexalithVersionsLoaded>
                  </PropertyGroup>
                </Project>
                """);
            var result = await RunDotnetAsync(owner, "msbuild", wrapper, "-nologo", "-getProperty:HexalithEventStoreVersion").ConfigureAwait(true);
            result.ExitCode.ShouldBe(0, result.Output + result.Error);
            result.Output.Trim().ShouldBe("7.5.1");
        }
        finally { Directory.Delete(workspace, recursive: true); }
    }

    /// <summary>A catalog that only fills empty versions preserves the standalone defaults.</summary>
    [Fact]
    public async Task DefaultToolCatalogEmptyConditionKeepsStandaloneDefaults()
    {
        string workspace = Directory.CreateTempSubdirectory("parties-tool-catalog-lock-").FullName;
        try
        {
            string buildsRoot = Path.Combine(workspace, "tool-catalog");
            string catalog = Path.Combine(buildsRoot, "Props", "Directory.Packages.props");
            Directory.CreateDirectory(Path.GetDirectoryName(catalog)!);
            File.WriteAllText(catalog, """
                <Project>
                  <PropertyGroup>
                    <HexalithEventStoreVersion Condition="'$(HexalithEventStoreVersion)' == ''">5.9.0</HexalithEventStoreVersion>
                    <HexalithTenantsVersion Condition="'$(HexalithTenantsVersion)' == ''">8.1.0</HexalithTenantsVersion>
                    <HexalithMemoriesVersion Condition="'$(HexalithMemoriesVersion)' == ''">4.1.2</HexalithMemoriesVersion>
                    <HexalithFrontComposerVersion Condition="'$(HexalithFrontComposerVersion)' == ''">6.3.0</HexalithFrontComposerVersion>
                    <HexalithMcpCliVersion Condition="'$(HexalithMcpCliVersion)' == ''">5.0.3</HexalithMcpCliVersion>
                    <HexalithVersionsLoaded>true</HexalithVersionsLoaded>
                  </PropertyGroup>
                </Project>
                """);
            string wrapper = Path.Combine(workspace, "Directory.Packages.props");
            File.Copy(CiTestPaths.RepoFile("Directory.Packages.props"), wrapper);
            string project = Path.Combine(workspace, "Capability.proj");
            new XDocument(new XElement("Project",
                new XElement("PropertyGroup", new XElement("HexalithBuildsRoot", buildsRoot)),
                new XElement("Import", new XAttribute("Project", wrapper)),
                new XElement("Import", new XAttribute("Project", CiTestPaths.RepoFile("Directory.Build.targets")))))
                .Save(project);
            var result = await RunDotnetAsync(workspace, "msbuild", project, "-nologo",
                "-getProperty:HexalithEventStoreVersion,HexalithTenantsVersion,HexalithMemoriesVersion,HexalithFrontComposerVersion,HexalithMcpCliVersion").ConfigureAwait(true);
            result.ExitCode.ShouldBe(0, result.Output + result.Error);
            using JsonDocument evaluation = JsonDocument.Parse(result.Output);
            JsonElement properties = evaluation.RootElement.GetProperty("Properties");
            properties.GetProperty("HexalithEventStoreVersion").GetString().ShouldBe("8.0.0");
            properties.GetProperty("HexalithTenantsVersion").GetString().ShouldBe("8.2.6");
            properties.GetProperty("HexalithMemoriesVersion").GetString().ShouldBe("4.3.0");
            properties.GetProperty("HexalithFrontComposerVersion").GetString().ShouldBe("6.6.1");
            properties.GetProperty("HexalithMcpCliVersion").GetString().ShouldBe("6.0.4");
        }
        finally { Directory.Delete(workspace, recursive: true); }
    }

    /// <summary>The packaged gateway must supply a catalog identity that Tenants accepts without source references.</summary>
    [Fact]
    public async Task PackagedGatewaySelectsPublishedMcpCliForTenants()
    {
        string root = CiTestPaths.RepositoryRoot;
        var gateway = await RunDotnetAsync(root, "msbuild",
            CiTestPaths.RepoFile("tests/Hexalith.Parties.EventStoreGateway.TestHost/Hexalith.Parties.EventStoreGateway.TestHost.csproj"),
            "-nologo", "-p:Configuration=Release", "-p:HexalithSourceMappingMode=package",
            "-getProperty:HexalithMcpCliVersion,HexalithCatalogMcpCliVersion,HexalithEventStoreVersion,HexalithCatalogEventStoreVersion").ConfigureAwait(true);
        gateway.ExitCode.ShouldBe(0, gateway.Output + gateway.Error);
        using JsonDocument evaluation = JsonDocument.Parse(gateway.Output);
        JsonElement properties = evaluation.RootElement.GetProperty("Properties");
        string version = properties.GetProperty("HexalithMcpCliVersion").GetString()!;
        version.ShouldNotBeNullOrWhiteSpace();
        properties.GetProperty("HexalithCatalogMcpCliVersion").GetString().ShouldBe(version);

        var tenants = await RunDotnetAsync(root, "msbuild",
            CiTestPaths.RepoFile("references/Hexalith.Tenants/src/Hexalith.Tenants/Hexalith.Tenants.csproj"),
            "-nologo", "-p:Configuration=Release", "-p:HexalithSourceMappingMode=package",
            "-p:HexalithUsePublishedSdkForHostedTests=true",
            "-p:CustomAfterMicrosoftCommonProps=" + CiTestPaths.RepoFile("scripts/PartiesHostedRuntime.props"),
            "-p:HexalithMcpCliVersion=" + version,
            "-p:HexalithCatalogMcpCliVersion=" + properties.GetProperty("HexalithCatalogMcpCliVersion").GetString(),
            "-p:HexalithEventStoreVersion=" + properties.GetProperty("HexalithEventStoreVersion").GetString(),
            "-p:HexalithCatalogEventStoreVersion=" + properties.GetProperty("HexalithCatalogEventStoreVersion").GetString(),
            "-target:ValidateCanonicalBoundaryPackageCohort", "-getProperty:HexalithMcpCliFromSource").ConfigureAwait(true);
        tenants.ExitCode.ShouldBe(0, tenants.Output + tenants.Error);
        tenants.Output.Trim().ShouldNotBe("true");
    }

    /// <summary>Package mode defers empty default catalog properties to the imported catalog while explicit overrides still win.</summary>
    /// <param name="explicitOverride">Whether explicit caller properties are supplied in package mode.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PackageModeDefersEmptyDefaultCatalogToToolCatalogWhileOverridesWin(bool explicitOverride)
    {
        string workspace = Directory.CreateTempSubdirectory("parties-package-catalog-deferral-").FullName;
        try
        {
            string buildsRoot = Path.Combine(workspace, "tool-catalog");
            string catalog = Path.Combine(buildsRoot, "Props", "Directory.Packages.props");
            Directory.CreateDirectory(Path.GetDirectoryName(catalog)!);
            File.WriteAllText(catalog, """
                <Project>
                  <PropertyGroup>
                    <HexalithEventStoreVersion Condition="'$(HexalithEventStoreVersion)' == ''">6.0.0</HexalithEventStoreVersion>
                    <HexalithTenantsVersion Condition="'$(HexalithTenantsVersion)' == ''">8.1.3</HexalithTenantsVersion>
                    <HexalithMemoriesVersion Condition="'$(HexalithMemoriesVersion)' == ''">4.1.5</HexalithMemoriesVersion>
                    <HexalithFrontComposerVersion Condition="'$(HexalithFrontComposerVersion)' == ''">6.4.0</HexalithFrontComposerVersion>
                    <HexalithMcpCliVersion Condition="'$(HexalithMcpCliVersion)' == ''">5.0.3</HexalithMcpCliVersion>
                    <HexalithVersionsLoaded>true</HexalithVersionsLoaded>
                  </PropertyGroup>
                </Project>
                """);
            string wrapper = Path.Combine(workspace, "Directory.Packages.props");
            File.Copy(CiTestPaths.RepoFile("Directory.Packages.props"), wrapper);
            string project = Path.Combine(workspace, "Capability.proj");
            new XDocument(new XElement("Project",
                new XElement("PropertyGroup",
                    new XElement("HexalithBuildsRoot", buildsRoot),
                    new XElement("HexalithSourceMappingMode", "package"),
                    explicitOverride ? new XElement("HexalithEventStoreVersion", "91.1.1") : null,
                    explicitOverride ? new XElement("HexalithTenantsVersion", "91.2.1") : null,
                    explicitOverride ? new XElement("HexalithMemoriesVersion", "91.4.1") : null,
                    explicitOverride ? new XElement("HexalithFrontComposerVersion", "91.3.1") : null,
                    explicitOverride ? new XElement("HexalithMcpCliVersion", "91.5.1") : null),
                new XElement("Import", new XAttribute("Project", wrapper)),
                new XElement("Import", new XAttribute("Project", CiTestPaths.RepoFile("Directory.Build.targets")))))
                .Save(project);
            var result = await RunDotnetAsync(workspace, "msbuild", project, "-nologo",
                "-getProperty:HexalithEventStoreVersion,HexalithTenantsVersion,HexalithMemoriesVersion,HexalithFrontComposerVersion,HexalithMcpCliVersion").ConfigureAwait(true);
            result.ExitCode.ShouldBe(0, result.Output + result.Error);
            using JsonDocument evaluation = JsonDocument.Parse(result.Output);
            JsonElement properties = evaluation.RootElement.GetProperty("Properties");
            properties.GetProperty("HexalithEventStoreVersion").GetString().ShouldBe(explicitOverride ? "91.1.1" : "6.0.0");
            properties.GetProperty("HexalithTenantsVersion").GetString().ShouldBe(explicitOverride ? "91.2.1" : "8.1.3");
            properties.GetProperty("HexalithMemoriesVersion").GetString().ShouldBe(explicitOverride ? "91.4.1" : "4.1.5");
            properties.GetProperty("HexalithFrontComposerVersion").GetString().ShouldBe(explicitOverride ? "91.3.1" : "6.4.0");
            properties.GetProperty("HexalithMcpCliVersion").GetString().ShouldBe(explicitOverride ? "91.5.1" : "5.0.3");
        }
        finally { Directory.Delete(workspace, recursive: true); }
    }

    /// <summary>Distinguishes catalog capabilities from exact SDK qualification in package mode.</summary>
    /// <param name="catalog">The expected Builds catalog default.</param>
    /// <param name="caller">The optional version supplied before the catalog import.</param>
    /// <param name="identity">An optional conflicting catalog identity supplied with an override.</param>
    /// <param name="qualified">Whether the selected version qualifies for exact EventStore SDK capabilities (including EventStore 8 pipeline/JWT where applicable, callback retirement, and native UI).</param>
    [Theory]
    [InlineData("8.2.2", null, null, true)]
    [InlineData("8.2.2", "8.2.2", null, true)]
    [InlineData("8.2.0", "8.2.2", "8.2.0", true)]
    [InlineData("8.2.2", "8.2.0", "8.2.2", true)]
    [InlineData("7.5.1", "8.2.2", null, true)]
    [InlineData("7.5.1", "8.2.2", "7.5.1", true)]
    [InlineData("8.2.2", "7.5.1", null, true)]
    [InlineData("8.2.2.0", null, null, false)]
    [InlineData("8.2.2", "8.2.2.0", null, false)]
    [InlineData("8.2.2", "8.2.2.0", "8.2.2", false)]
    [InlineData("8.2.2-preview.1", null, null, false)]
    [InlineData("8.2.2", "8.2.2-preview.1", null, false)]
    [InlineData("8.2.2", "8.2.2-preview.1", "8.2.2", false)]
    [InlineData("8.2.2+foreign", null, null, false)]
    [InlineData("8.2.2", "8.2.2+foreign", null, false)]
    [InlineData("8.2.2", "8.2.2+foreign", "8.2.2", false)]
    [InlineData("8.2.1", null, null, false)]
    [InlineData("8.2.2", "8.2.1", null, false)]
    [InlineData("8.2.2", "8.2.1", "8.2.2", false)]
    [InlineData("8.2.3", null, null, false)]
    [InlineData("8.2.2", "8.2.3", null, false)]
    [InlineData("8.2.2", "8.2.3", "8.2.2", false)]
    [InlineData("8.2.0", null, null, true)]
    [InlineData("8.2.0", "8.2.0", null, true)]
    [InlineData("7.5.1", "8.2.0", null, true)]
    [InlineData("7.5.1", "8.2.0", "7.5.1", true)]
    [InlineData("8.2.0", "7.5.1", null, true)]
    [InlineData("8.2.0.0", null, null, false)]
    [InlineData("8.2.0", "8.2.0.0", null, false)]
    [InlineData("8.2.0-preview.1", null, null, false)]
    [InlineData("8.2.0", "8.2.0-preview.1", null, false)]
    [InlineData("8.2.0", "8.2.0-preview.1", "8.2.0", false)]
    [InlineData("8.2.0+foreign", null, null, false)]
    [InlineData("8.2.0", "8.2.0+foreign", null, false)]
    [InlineData("8.2.0", "8.2.0+foreign", "8.2.0", false)]
    [InlineData("7.5.2", null, null, false)]
    [InlineData("7.5.1", "7.5.2", null, false)]
    [InlineData("7.5.1", "7.5.2", "7.5.1", false)]
    [InlineData("7.6.0-preview.1", null, null, false)]
    [InlineData("7.7.0-preview.1", null, null, false)]
    [InlineData("8.0.0-preview.1", null, null, false)]
    [InlineData("7.5.1", "7.6.0-preview.1", null, false)]
    [InlineData("7.5.1", "7.6.0-preview.1", "7.5.1", false)]
    [InlineData("7.6.0+foreign", null, null, false)]
    [InlineData("7.5.1", "7.6.0+foreign", null, false)]
    [InlineData("7.5.1", "7.7.0+foreign", null, false)]
    [InlineData("7.5.1", "8.0.0+foreign", null, false)]
    [InlineData("7.5.1", "7.6.0+foreign", "7.5.1", false)]
    [InlineData("7.5.1", null, null, true)]
    [InlineData("7.6.0", "7.5.1", null, true)]
    [InlineData("7.6.0", null, null, true)]
    [InlineData("7.7.0", null, null, true)]
    [InlineData("8.0.0", null, null, true)]
    [InlineData("7.5.1", "7.6.0", null, true)]
    [InlineData("7.5.1", "7.7.0", null, true)]
    [InlineData("7.5.1", "8.0.0", null, true)]
    public Task PackageModeDistinguishesCatalogSelectionFromExactSdkQualificationAsync(
        string catalog, string? caller, string? identity, bool qualified)
    {
        IReadOnlyDictionary<string, string> properties = batch.GetPackageQualification(catalog, caller, identity).Properties;
        string selected = properties["HexalithEventStoreVersion"];
        selected.ShouldBe(caller ?? catalog);
        properties["HexalithCatalogEventStoreVersion"].ShouldBe(caller is null ? catalog : identity ?? string.Empty);
        properties["HexalithEventStoreFromSource"].ShouldBe("false");

        bool available = caller is null || qualified;
        properties["HexalithEventStoreCatalogApiSupported"].ShouldBe(available ? "true" : string.Empty);
        properties["HexalithEventStoreCatalogHostsSupported"].ShouldBe(available ? "true" : string.Empty);
        string[] symbols = properties["DefineConstants"].Split(';');
        symbols.ShouldNotContain("HEXALITH_DEVELOPMENT_CATALOG_SOURCE");
        symbols.Contains("HEXALITH_EVENTSTORE_CATALOG_API", StringComparer.Ordinal).ShouldBe(available);
        symbols.Contains("HEXALITH_EVENTSTORE_CATALOG_HOSTS", StringComparer.Ordinal).ShouldBe(available);
        symbols.Contains("HEXALITH_EVENTSTORE_QUERY_SELECTOR_BINDINGS", StringComparer.Ordinal).ShouldBe(available);
        symbols.Contains("HES_CANCELLABLE_PROJECTIONS", StringComparer.Ordinal).ShouldBe(available);
        symbols.Contains("HEXALITH_EVENTSTORE_REQUEST_PIPELINE", StringComparer.Ordinal).ShouldBe(selected is "8.0.0" or "8.2.0" or "8.2.2");
        symbols.Contains("HEXALITH_EVENTSTORE_JWT_INVENTORY", StringComparer.Ordinal).ShouldBe(selected is "7.7.0" or "8.0.0" or "8.2.0" or "8.2.2");
        symbols.Contains("HEXALITH_EVENTSTORE_RETIRED_PROJECTION_CALLBACK", StringComparer.Ordinal).ShouldBe(qualified);
        if (!qualified)
        {
            var native = batch.GetNativeRejection(selected);
            native.CompilerInvoked.ShouldBeFalse(native.Process.Diagnostic);
            native.Process.ExitCode.ShouldBe(1, native.Process.Diagnostic);
            native.Process.Diagnostic.ShouldContain("requires an exact SDK version");
            native.Process.Diagnostic.ShouldContain($"got '{selected}'");
            native.ManifestExists.ShouldBeFalse();
            native.TargetExists.ShouldBeFalse();
        }

        return Task.CompletedTask;
    }

    /// <summary>Unconditionally evaluates the real transport target and the separate selector fence, even when guarded callers compile away.</summary>
    /// <param name="version">The exact selected EventStore package.</param>
    /// <param name="source">Whether the tool selected current source.</param>
    /// <param name="transport">Whether cancellable projections are qualified.</param>
    /// <param name="selectors">Whether compatibility selectors are qualified.</param>
    [Theory]
    [InlineData("3.132.2", false, false, false)]
    [InlineData("4.0.4", false, true, false)]
    [InlineData("4.1.0", false, true, true)]
    [InlineData("4.1.1", false, false, false)]
    [InlineData("4.2.0", false, true, true)]
    [InlineData("4.2.1", false, false, false)]
    [InlineData("5.0.0", false, false, false)]
    [InlineData("5.1.0", false, true, true)]
    [InlineData("5.1.1", false, true, true)]
    [InlineData("5.3.0", false, true, true)]
    [InlineData("5.3.1", false, true, true)]
    [InlineData("5.4.0", false, true, true)]
    [InlineData("5.5.2", false, true, true)]
    [InlineData("5.6.0", false, true, true)]
    [InlineData("5.8.0", false, true, true)]
    [InlineData("6.0.0", false, true, true)]
    [InlineData("7.0.1", false, true, true)]
    [InlineData("7.1.0", false, true, true)]
    [InlineData("7.2.0", false, true, true)]
    [InlineData("7.4.0", false, true, true)]
    [InlineData("7.4.1", false, false, false)]
    [InlineData("7.5.0", false, true, true)]
    [InlineData("7.5.1", false, true, true)]
    [InlineData("7.6.0", false, true, true)]
    [InlineData("7.7.0", false, true, true)]
    [InlineData("8.0.0", false, true, true)]
    [InlineData("8.2.0", false, true, true)]
    [InlineData("8.2.1", false, false, false)]
    [InlineData("8.2.2", false, true, true)]
    [InlineData("8.2.3", false, false, false)]
    [InlineData("7.6.0-preview.1", false, false, false)]
    [InlineData("7.7.0-preview.1", false, false, false)]
    [InlineData("8.0.0-preview.1", false, false, false)]
    [InlineData("8.2.0-preview.1", false, false, false)]
    [InlineData("8.2.0+foreign", false, false, false)]
    [InlineData("8.2.0.0", false, false, false)]
    [InlineData("8.2.2-preview.1", false, false, false)]
    [InlineData("8.2.2+foreign", false, false, false)]
    [InlineData("8.2.2.0", false, false, false)]
    [InlineData("7.5.2", false, false, false)]
    [InlineData("7.2.1", false, false, false)]
    [InlineData("7.0.2", false, false, false)]
    [InlineData("5.3.2", false, false, false)]
    [InlineData("5.1.0-preview.1", false, false, false)]
    [InlineData("5.1.0+build.1", false, false, false)]
    [InlineData("5.2.0", false, false, false)]
    [InlineData("4.1.0-preview.1", false, false, false)]
    [InlineData("4.1.0+build.1", false, false, false)]
    [InlineData("4.1.0.0", false, false, false)]
    [InlineData("v4.1.0", false, false, false)]
    [InlineData("4.2.0-preview.1", false, false, false)]
    [InlineData("4.2.0+build.1", false, false, false)]
    [InlineData("4.2.0.0", false, false, false)]
    [InlineData("v4.2.0", false, false, false)]
    [InlineData("", false, false, false)]
    [InlineData("4.1.1", true, true, true)]
    public Task EventStoreTransportAndSelectorCapabilitiesRequireExactQualification(string version, bool source, bool transport, bool selectors)
    {
        string[] symbols = batch.GetTransportAndSelectors(version, source).Properties["DefineConstants"].Split(';');
        symbols.ShouldContain("UNCHANGED");
        symbols.Contains("HES_CANCELLABLE_PROJECTIONS", StringComparer.Ordinal).ShouldBe(transport);
        symbols.Contains("HEXALITH_EVENTSTORE_QUERY_SELECTOR_BINDINGS", StringComparer.Ordinal).ShouldBe(selectors);
        return Task.CompletedTask;
    }

    /// <summary>Evaluates exact published UI and readiness capabilities without accepting unknown packages.</summary>
    /// <param name="version">The isolated candidate package selection.</param>
    /// <param name="source">The existing source selector branch.</param>
    /// <param name="sharedUi">Whether shared UI APIs are enabled.</param>
    /// <param name="readiness">Whether shared reconciliation readiness is enabled.</param>
    [Theory]
    [InlineData("4.7.1", false, true, false)]
    [InlineData("4.7.3", false, true, false)]
    [InlineData("4.7.4", false, true, false)]
    [InlineData("4.7.5", false, true, true)]
    [InlineData("4.7.6", false, true, true)]
    [InlineData("5.0.0", false, true, true)]
    [InlineData("5.0.1", false, false, false)]
    [InlineData("6.0.0", false, true, true)]
    [InlineData("6.0.1", false, true, true)]
    [InlineData("5.9.9", false, false, false)]
    [InlineData("6.1.0", false, true, true)]
    [InlineData("6.2.0", false, true, true)]
    [InlineData("6.3.0", false, false, false)]
    [InlineData("6.4.0", false, true, true)]
    [InlineData("6.5.0", false, true, true)]
    [InlineData("6.6.0", false, true, true)]
    [InlineData("6.6.1", false, true, true)]
    [InlineData("6.6.2", false, true, true)]
    [InlineData("6.6.3", false, false, false)]
    [InlineData("6.6.2-preview.1", false, false, false)]
    [InlineData("6.6.2+build.1", false, false, false)]
    [InlineData("6.6.2.0", false, false, false)]
    [InlineData("6.5.1", false, false, false)]
    [InlineData("6.4.1", false, false, false)]
    [InlineData("6.4.0-preview.1", false, false, false)]
    [InlineData("6.4.0+build.1", false, false, false)]
    [InlineData("6.4.0.0", false, false, false)]
    [InlineData("6.0.0-preview.1", false, false, false)]
    [InlineData("6.0.0+build.1", false, false, false)]
    [InlineData("6.0.0.0", false, false, false)]
    [InlineData("5.0.0-preview.1", false, false, false)]
    [InlineData("4.7.0", false, false, false)]
    [InlineData("4.7.2", false, false, false)]
    [InlineData("4.7.7", false, false, false)]
    [InlineData("4.8.0", false, false, false)]
    [InlineData("4.7.6-preview.1", false, false, false)]
    [InlineData("invalid", false, false, false)]
    [InlineData("", false, false, false)]
    [InlineData("4.7.0", true, true, true)]
    [InlineData("", true, true, true)]
    public Task FrontComposerExactSelectionPreservesUiAndReadinessBoundaries(
        string version, bool source, bool sharedUi, bool readiness)
    {
        string[] symbols = batch.GetFrontComposerBoundaries(version, source).Properties["DefineConstants"].Split(';');
        symbols.ShouldContain("UNCHANGED");
        symbols.ShouldContain("HES_CANCELLABLE_PROJECTIONS");
        symbols.Contains("HFC_SHARED_UI", StringComparer.Ordinal).ShouldBe(sharedUi);
        symbols.Contains("HFC_SHARED_RECONCILE_READINESS", StringComparer.Ordinal).ShouldBe(readiness);
        return Task.CompletedTask;
    }

    /// <summary>Evaluates the delivered package catalog default and rejects split FrontComposer CPM package versions.</summary>
    /// <param name="version">Explicit FrontComposer version, or null to inherit the delivered package catalog default.</param>
    /// <param name="expectedEnabled">Whether shared UI and reconciliation readiness constants must be enabled.</param>
    /// <param name="foreignPackage">Optional FrontComposer CPM entry overridden to an unqualified version.</param>
    [Theory]
    [InlineData(null, true, null)]
    [InlineData("6.6.2", false, "Hexalith.FrontComposer.Contracts")]
    [InlineData("6.6.2", false, "Hexalith.FrontComposer.Contracts.UI")]
    [InlineData("6.6.2", false, "Hexalith.FrontComposer.Mcp")]
    [InlineData("6.6.2", false, "Hexalith.FrontComposer.Shell")]
    [InlineData("6.6.2", false, "Hexalith.FrontComposer.SourceTools")]
    public Task PackageModeDefaultCatalogEnablesFrontComposerCapabilitiesAndRefusesSplitPackages(
        string? version, bool expectedEnabled, string? foreignPackage)
    {
        IReadOnlyDictionary<string, string> properties = batch.GetFrontComposerCpm(version, foreignPackage).Properties;
        properties["HexalithFrontComposerVersion"].ShouldBe(version ?? "6.6.2");
        string[] symbols = properties["DefineConstants"].Split(';');
        symbols.ShouldContain("UNCHANGED");
        symbols.Contains("HFC_SHARED_UI", StringComparer.Ordinal).ShouldBe(expectedEnabled);
        symbols.Contains("HFC_SHARED_RECONCILE_READINESS", StringComparer.Ordinal).ShouldBe(expectedEnabled);
        return Task.CompletedTask;
    }

    /// <summary>A no-restore build must not compile shared FrontComposer capabilities against stale resolved references or analyzers.</summary>
    /// <param name="contractsUiVersion">The resolved Contracts.UI package version.</param>
    /// <param name="shellVersion">The resolved Shell package version.</param>
    /// <param name="sourceToolsVersion">The resolved SourceTools analyzer package version.</param>
    [Theory]
    [InlineData("6.6.1", "6.6.1", "6.6.1")]
    [InlineData("6.6.1", "6.6.2", "6.6.2")]
    [InlineData("6.6.2", "6.6.1", "6.6.2")]
    [InlineData("6.6.2", "6.6.3", "6.6.2")]
    [InlineData("6.6.2", "6.6.2", "6.6.1")]
    [InlineData("6.6.2", "6.6.2", "6.6.3")]
    public Task StaleFrontComposerReferencesBlockSharedUiCompilation(
        string contractsUiVersion, string shellVersion, string sourceToolsVersion)
    {
        PackageTestProcessResult result = batch.GetFrontComposerStale(contractsUiVersion, shellVersion, sourceToolsVersion);
        result.ExitCode.ShouldBe(1, result.Diagnostic);
        result.Diagnostic.ShouldContain("Restore FrontComposer 6.6.2");
        return Task.CompletedTask;
    }

    /// <summary>Reference validation passes for matching package builds, local fallbacks, and source-mode builds.</summary>
    /// <param name="selectedVersion">The selected FrontComposer family version.</param>
    /// <param name="fromSource">Whether FrontComposer is mapped from source.</param>
    /// <param name="foreignPackage">Optional CPM package overridden to trigger split-CPM fallback.</param>
    /// <param name="resolvedVersion">The resolved package version in ReferencePath and Analyzer items.</param>
    [Theory]
    [InlineData("6.6.2", false, null, "6.6.2")]
    [InlineData("6.6.2", false, "Hexalith.FrontComposer.Contracts.UI", "6.6.1")]
    [InlineData("6.6.3", false, null, "6.6.1")]
    [InlineData("6.6.2", true, null, "6.6.1")]
    public Task FrontComposerReferenceValidationAllowsMatchingFallbackAndSourceBuilds(
        string selectedVersion, bool fromSource, string? foreignPackage, string resolvedVersion)
    {
        batch.GetFrontComposerAllow(selectedVersion, fromSource, foreignPackage, resolvedVersion)
            .Properties["HexalithFrontComposerVersion"]
            .ShouldBe(selectedVersion);
        return Task.CompletedTask;
    }

    private static string[] RepresentativeSampleSources(string owner) => [.. new[]
    {
        "samples/Hexalith.EventStore.Sample/Program.cs",
        "samples/Hexalith.EventStore.Sample/Counter/CounterAggregate.cs",
        "samples/Hexalith.EventStore.Sample/Greeting/GreetingAggregate.cs",
        "samples/Hexalith.EventStore.Sample.Contracts/Counter/Commands/IncrementCounter.cs",
        "samples/Hexalith.EventStore.Sample.Contracts/Counter/Queries/GetCounterStatusQuery.cs",
    }.Select(path => Path.GetFullPath(Path.Combine(owner, path)))];

    private static void WriteRepresentativeSampleRoot(string owner, string marker)
    {
        foreach (string file in RepresentativeSampleSources(owner))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, "// " + marker + "\n");
        }
        string sample = Path.Combine(owner, "samples", "Hexalith.EventStore.Sample");
        Directory.CreateDirectory(Path.Combine(sample, "Properties"));
        File.WriteAllText(Path.Combine(sample, "appsettings.json"), "{\"AllowedHosts\":\"base-" + marker + ".invalid\"}");
        File.WriteAllText(Path.Combine(sample, "appsettings.Development.json"), "{\"AllowedHosts\":\"development-" + marker + ".invalid\"}");
        File.WriteAllText(Path.Combine(sample, "Properties", "launchSettings.json"), "{\"profiles\":{}}");
        File.WriteAllText(Path.Combine(owner, "samples", "Hexalith.EventStore.Sample.Contracts", "Hexalith.EventStore.Sample.Contracts.csproj"), "<Project />");
        foreach (string excluded in new[]
        {
            "samples/Hexalith.EventStore.Sample/Counter/SampleCatalog.cs",
            "samples/Hexalith.EventStore.Sample/Greeting/GreetingCatalogDeclarations.cs",
            "samples/Hexalith.EventStore.Sample.Contracts/Counter/CounterCatalogDeclarations.cs",
            "samples/Hexalith.EventStore.Sample/obj/NeverCompile.cs", "samples/Hexalith.EventStore.Sample/bin/NeverCompile.cs",
            "samples/Hexalith.EventStore.Sample.Contracts/obj/NeverCompile.cs", "samples/Hexalith.EventStore.Sample.Contracts/bin/NeverCompile.cs",
        })
        {
            string path = Path.Combine(owner, excluded);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, "#error excluded offline/build output\n");
        }
    }

    /// <summary>Ambient _PartiesQualifiedEventStore8 environment variables cannot unlock EventStore 8 capabilities for unqualified versions.</summary>
    [Fact]
    public void UnqualifiedEventStoreIgnoresAmbientQualifiedEventStore8Flag()
    {
        string workspace = Directory.CreateTempSubdirectory("parties-eventstore8-flag-reset-").FullName;
        try
        {
            string project = Path.Combine(workspace, "Capability.proj");
            new XDocument(new XElement("Project",
                new XElement("PropertyGroup",
                    new XElement("DefineConstants", "UNCHANGED"),
                    new XElement("HexalithEventStoreFromSource", "false"),
                    new XElement("HexalithEventStoreVersion", "8.2.1")),
                new XElement("Import", new XAttribute("Project", CiTestPaths.RepoFile("Directory.Build.targets")))))
                .Save(project);
            var start = new ProcessStartInfo("dotnet");
            PackageTestProcess.RemoveSourceMappingEnvironment(start);
            HashSet<string> excluded = new(EventStoreCatalogEnvironmentKeys, StringComparer.OrdinalIgnoreCase);
            foreach (string key in start.Environment.Keys.Where(excluded.Contains).ToArray()) { start.Environment.Remove(key); }
            start.Environment["_PartiesQualifiedEventStore8"] = "true";
            foreach (string argument in new[] { "msbuild", project, "-nologo", "-m:1", "-nr:false",
                "-target:ConfigureFrontComposerFeedbackCandidate", "-getProperty:_PartiesQualifiedEventStore8,DefineConstants" })
            {
                start.ArgumentList.Add(argument);
            }
            PackageTestProcessResult result = PackageTestProcess.Run(start, workspace, 60_000);
            result.ExitCode.ShouldBe(0, result.Diagnostic);
            using JsonDocument evaluation = JsonDocument.Parse(result.StandardOutput);
            JsonElement properties = evaluation.RootElement.GetProperty("Properties");
            properties.GetProperty("_PartiesQualifiedEventStore8").GetString().ShouldBe("false");
            string[] symbols = properties.GetProperty("DefineConstants").GetString()!.Split(';');
            symbols.ShouldNotContain("HEXALITH_EVENTSTORE_REQUEST_PIPELINE");
            symbols.ShouldNotContain("HEXALITH_EVENTSTORE_JWT_INVENTORY");
            symbols.ShouldNotContain("HEXALITH_EVENTSTORE_RETIRED_PROJECTION_CALLBACK");
            symbols.ShouldNotContain("HEXALITH_EVENTSTORE_CATALOG_API");
            symbols.ShouldNotContain("HEXALITH_EVENTSTORE_CATALOG_HOSTS");
            symbols.ShouldNotContain("HEXALITH_EVENTSTORE_QUERY_SELECTOR_BINDINGS");
            symbols.ShouldNotContain("HES_CANCELLABLE_PROJECTIONS");
        }
        finally { Directory.Delete(workspace, recursive: true); }
    }

    private static readonly string[] EventStoreCatalogEnvironmentKeys =
    [
        "HexalithSourceMappingMode",
        "HexalithEventStoreVersion",
        "HexalithCatalogEventStoreVersion",
        "HexalithEventStoreFromSource",
        "HexalithVersionsLoaded",
        "HexalithBuildsRoot",
        "Hexalith1BuildPackageProps",
        "Hexalith2BuildPackageProps",
        "Hexalith3BuildPackageProps",
        "_PartiesQualifiedEventStore8",
    ];

    private static readonly string[] FrontComposerCatalogEnvironmentKeys =
    [
        "HexalithFrontComposerVersion",
        "HexalithBuildsRoot",
        "Hexalith1BuildPackageProps",
        "Hexalith2BuildPackageProps",
        "Hexalith3BuildPackageProps",
    ];

    private static Task<(int ExitCode, string Output, string Error)> RunDotnetAsync(string directory, params string[] arguments) =>
        RunDotnetWithRemovedEnvironmentAsync(directory, [], arguments);

    private static async Task<(int ExitCode, string Output, string Error)> RunDotnetWithRemovedEnvironmentAsync(
        string directory, IReadOnlyCollection<string> removedEnvironment, params string[] arguments)
    {
        var start = new ProcessStartInfo("dotnet") { WorkingDirectory = directory, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        PackageTestProcess.RemoveSourceMappingEnvironment(start);
        foreach (string key in removedEnvironment) { start.Environment.Remove(key); }
        foreach (string argument in arguments) { start.ArgumentList.Add(argument); }
        using Process process = Process.Start(start)!;
        Task<string> output = process.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
        Task<string> error = process.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(60));
        try { await process.WaitForExitAsync(deadline.Token).ConfigureAwait(true); }
        catch (OperationCanceledException) { process.Kill(entireProcessTree: true); await process.WaitForExitAsync().ConfigureAwait(true); throw; }
        return (process.ExitCode, await output.ConfigureAwait(true), await error.ConfigureAwait(true));
    }

    private static async Task AssertActualSampleAllowedHostsAsync(string output, string allowedHost, string? environmentOverride)
    {
        var start = new ProcessStartInfo("dotnet") { WorkingDirectory = output, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        start.ArgumentList.Add(Path.Combine(output, "Hexalith.Parties.EventStoreSample.TestHost.dll"));
        start.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        start.Environment["ASPNETCORE_URLS"] = "http://127.0.0.1:0";
        start.Environment.Remove("AllowedHosts");
        if (environmentOverride is not null) { start.Environment["AllowedHosts"] = environmentOverride; }
        var listening = new TaskCompletionSource<Uri>(TaskCreationOptions.RunContinuationsAsynchronously);
        var diagnostics = new StringBuilder();
        using var process = new Process { StartInfo = start };
        process.OutputDataReceived += (_, args) =>
        {
            if (args.Data is null) { return; }
            lock (diagnostics) { diagnostics.AppendLine(args.Data); }
            Match match = Regex.Match(args.Data, @"Now listening on: (?<url>http://127\.0\.0\.1:\d+)");
            if (match.Success) { listening.TrySetResult(new Uri(match.Groups["url"].Value)); }
        };
        process.ErrorDataReceived += (_, args) => { lock (diagnostics) { diagnostics.AppendLine(args.Data); } };
        process.Start().ShouldBeTrue();
        process.BeginOutputReadLine(); process.BeginErrorReadLine();
        try
        {
            Uri address;
            try { address = await listening.Task.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken).ConfigureAwait(true); }
            catch (TimeoutException) { throw new InvalidOperationException("The actual sample configuration probe did not start: " + diagnostics); }
            using var client = new HttpClient { BaseAddress = address, Timeout = TimeSpan.FromSeconds(5) };
            foreach (string host in new[] { "base.invalid", "development.invalid", "environment.invalid" })
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, "/alive");
                request.Headers.Host = host;
                using HttpResponseMessage response = await client.SendAsync(request, TestContext.Current.CancellationToken).ConfigureAwait(true);
                response.StatusCode.ShouldBe(host == allowedHost ? HttpStatusCode.OK : HttpStatusCode.BadRequest,
                    "The actual linked program must load copied files below the environment provider: " + diagnostics);
            }
        }
        finally
        {
            if (!process.HasExited) { process.Kill(entireProcessTree: true); }
            await process.WaitForExitAsync().ConfigureAwait(true);
        }
    }

}
