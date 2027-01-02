using System.Diagnostics;
using System.Reflection;
using System.Xml.Linq;

using Hexalith.Parties.PackageTests;

namespace Hexalith.Parties.Ci.Tests;

/// <summary>Evaluates the owning build target without restoring packages or granting source/runtime qualification.</summary>
/// <param name="batch">Batch-evaluated MSBuild fixtures shared across theory cases.</param>
/// <param name="output">The actual evaluated build-policy diagnostics.</param>
public sealed class MemoriesRefreshCompilationTests(
    MemoriesRefreshCompilationTests.BatchEvaluationFixture batch,
    ITestOutputHelper output) : IClassFixture<MemoriesRefreshCompilationTests.BatchEvaluationFixture>
{
    private static readonly string[] ProjectNames =
        ["Hexalith.Parties", "Hexalith.Parties.Tests", "Hexalith.Parties.Runtime.IntegrationTests", "Unrelated"];

    /// <summary>Evaluates all refresh compilation cases once per test run using parallel MSBuild batching.</summary>
    public sealed class BatchEvaluationFixture
    {
        private readonly Lazy<IReadOnlyDictionary<string, MsbuildBatchEvaluationResult>> _selectionEvaluations;
        private readonly Lazy<IReadOnlyDictionary<string, PackageTestProcessResult>> _staleReferenceEvaluations;

        /// <summary>Initializes lazy batch evaluators so filtered runs evaluate only invoked theories.</summary>
        public BatchEvaluationFixture()
        {
            _selectionEvaluations = new Lazy<IReadOnlyDictionary<string, MsbuildBatchEvaluationResult>>(
                EvaluateAllSelections, LazyThreadSafetyMode.ExecutionAndPublication);
            _staleReferenceEvaluations = new Lazy<IReadOnlyDictionary<string, PackageTestProcessResult>>(
                EvaluateAllStaleReferences, LazyThreadSafetyMode.ExecutionAndPublication);
        }

        internal MsbuildBatchEvaluationResult GetSelection(string? version, bool source, string? foreignPackage, string projectName)
            => _selectionEvaluations.Value[SelectionKey(version, source, foreignPackage, projectName)];

        internal PackageTestProcessResult GetStaleReference(string selectedVersion, string? client, string? contracts)
            => _staleReferenceEvaluations.Value[StaleKey(selectedVersion, client, contracts)];

        private static string SelectionKey(string? version, bool source, string? foreignPackage, string projectName)
            => $"{version ?? "<null>"}|{source}|{foreignPackage ?? "<null>"}|{projectName}";

        private static string StaleKey(string selectedVersion, string? client, string? contracts)
            => $"{selectedVersion}|{client ?? "<null>"}|{contracts ?? "<null>"}";

        private static IReadOnlyDictionary<string, MsbuildBatchEvaluationResult> EvaluateAllSelections()
        {
            MethodInfo method = typeof(MemoriesRefreshCompilationTests)
                .GetMethod(nameof(ExactSelectionControlsSymbolAndAssemblyMetadata))!;
            object?[][] rows = method.GetCustomAttributes<InlineDataAttribute>()
                .Select(static attr => attr.Data)
                .ToArray();
            string workspace = Directory.CreateTempSubdirectory("parties-refresh-compilation-batch-").FullName;
            try
            {
                List<MsbuildBatchCase> cases = new(rows.Length * ProjectNames.Length);
                int caseIndex = 0;
                foreach (object?[] row in rows)
                {
                    string? version = (string?)row[0];
                    bool source = (bool)row[1]!;
                    string? foreignPackage = row.Length > 3 ? (string?)row[3] : null;
                    foreach (string name in ProjectNames)
                    {
                        string caseDirectory = Path.Combine(workspace, "c" + caseIndex++);
                        Directory.CreateDirectory(caseDirectory);
                        string project = Path.Combine(caseDirectory, name + ".csproj");
                        XElement root = new(
                            "Project",
                            new XElement(
                                "PropertyGroup",
                                new XElement("DefineConstants", "UNCHANGED"),
                                new XElement("HexalithSourceMappingMode", source ? "source" : "package"),
                                new XElement("HexalithMemoriesFromSource", source.ToString().ToLowerInvariant())),
                            new XElement("Import", new XAttribute("Project", CiTestPaths.RepoFile("Directory.Packages.props"))),
                            foreignPackage is null
                                ? null
                                : new XElement(
                                    "ItemGroup",
                                    new XElement(
                                        "PackageVersion",
                                        new XAttribute("Update", foreignPackage),
                                        new XAttribute("Version", version == "4.7.0" ? "4.6.0" : "4.6.0+foreign"))),
                            new XElement("Import", new XAttribute("Project", CiTestPaths.RepoFile("Directory.Build.targets"))));
                        MsbuildBatchEvaluator.AppendCaptureTarget(
                            root,
                            ["DefineConstants", "MemoriesSourceRefreshSupported", "HexalithMemoriesVersion"],
                            dependsOnTarget: "ConfigureMemoriesSourceCompilation",
                            itemCaptures: [("AssemblyMetadata", "HexalithMemoriesSourceRefresh", "Value")]);
                        new XDocument(root).Save(project);
                        Dictionary<string, string>? globalProperties = version is null
                            ? null
                            : new Dictionary<string, string>(StringComparer.Ordinal) { ["HexalithMemoriesVersion"] = version };
                        cases.Add(new MsbuildBatchCase(SelectionKey(version, source, foreignPackage, name), project, globalProperties));
                    }
                }

                return MsbuildBatchEvaluator.EvaluateBatch(workspace, cases, removedEnvironment: ["HexalithMemoriesVersion"]);
            }
            finally
            {
                Directory.Delete(workspace, recursive: true);
            }
        }

        private static IReadOnlyDictionary<string, PackageTestProcessResult> EvaluateAllStaleReferences()
        {
            MethodInfo method = typeof(MemoriesRefreshCompilationTests)
                .GetMethod(nameof(StaleReferencesBlockRefreshCompilation))!;
            object?[][] rows = method.GetCustomAttributes<InlineDataAttribute>()
                .Select(static attr => attr.Data)
                .ToArray();
            string workspace = Directory.CreateTempSubdirectory("parties-refresh-references-batch-").FullName;
            try
            {
                (string Key, PackageTestProcessResult Result)[] results = new (string, PackageTestProcessResult)[rows.Length];
                Parallel.For(0, rows.Length, new ParallelOptions { MaxDegreeOfParallelism = Math.Min(Environment.ProcessorCount, 6) }, index =>
                {
                    string selectedVersion = (string)rows[index][0]!;
                    string? client = (string?)rows[index][1];
                    string? contracts = (string?)rows[index][2];
                    string caseDir = Path.Combine(workspace, "s" + index);
                    Directory.CreateDirectory(caseDir);
                    string project = Path.Combine(caseDir, "Hexalith.Parties.csproj");
                    new XDocument(new XElement("Project",
                        new XElement("Import", new XAttribute("Project", CiTestPaths.RepoFile("Directory.Packages.props"))),
                        new XElement("Import", new XAttribute("Project", CiTestPaths.RepoFile("Directory.Build.targets"))),
                        new XElement("Target", new XAttribute("Name", "ResolveReferences"),
                            new XElement("ItemGroup", Reference("Hexalith.Memories.Client.Rest", client),
                                Reference("Hexalith.Memories.Contracts", contracts)))))
                        .Save(project);

                    var start = new ProcessStartInfo("dotnet")
                    {
                        ArgumentList = { "msbuild", project, "-nologo", $"-p:HexalithMemoriesVersion={selectedVersion}",
                            "-target:ConfigureMemoriesSourceCompilation;ResolveReferences" },
                    };
                    results[index] = (StaleKey(selectedVersion, client, contracts), PackageTestProcess.Run(start, caseDir, 30_000));
                });

                return results.ToDictionary(static item => item.Key, static item => item.Result, StringComparer.Ordinal);
            }
            finally
            {
                Directory.Delete(workspace, recursive: true);
            }

            static XElement? Reference(string package, string? version) => version is null ? null :
                new XElement("ReferencePath", new XAttribute("Include", package + ".dll"),
                    new XAttribute("NuGetPackageId", package), new XAttribute("NuGetPackageVersion", version));
        }
    }

    /// <summary>Keeps exact package activation, unknown-version fallback and the existing source branch explicit.</summary>
    /// <param name="version">The explicit package version, or null to use the package catalog.</param>
    /// <param name="source">The source selector branch to evaluate.</param>
    /// <param name="supported">Whether the owning projects must compile the refresh protocol.</param>
    /// <param name="foreignPackage">One catalog entry that differs from the selected family version.</param>
    [Theory]
    [InlineData("3.0.3", false, true)]
    [InlineData("3.0.10", false, true)]
    [InlineData("3.0.11", false, true)]
    [InlineData("3.0.12", false, true)]
    [InlineData("3.0.13", false, true)]
    [InlineData("3.0.18", false, true)]
    [InlineData("3.0.23", false, true)]
    [InlineData("3.0.24", false, true)]
    [InlineData("3.0.25", false, true)]
    [InlineData("3.0.2", false, false)]
    [InlineData("3.0.22", false, false)]
    [InlineData("3.0.26", false, true)]
    [InlineData("3.0.27", false, true)]
    [InlineData("4.0.0", false, true)]
    [InlineData("4.1.0", false, true)]
    [InlineData("4.1.1", false, true)]
    [InlineData("4.1.4", false, true)]
    [InlineData("4.1.5", false, true)]
    [InlineData("4.2.0", false, true)]
    [InlineData("4.3.0", false, true)]
    [InlineData("4.3.1", false, false)]
    [InlineData("4.4.0", false, false)]
    [InlineData("4.5.0", false, false)]
    [InlineData(null, false, true)]
    [InlineData("4.6.0", false, true)]
    [InlineData("4.6.0", false, false, "Hexalith.Memories.Client.Rest")]
    [InlineData("4.6.0", false, false, "Hexalith.Memories.Contracts")]
    [InlineData("4.6.1", false, false)]
    [InlineData("4.6.0-preview.1", false, false)]
    [InlineData("4.6.0+foreign", false, false)]
    [InlineData("4.6.0.0", false, false)]
    [InlineData("4.7.0", false, true)]
    [InlineData("4.7.0", false, false, "Hexalith.Memories.Client.Rest")]
    [InlineData("4.7.0", false, false, "Hexalith.Memories.Contracts")]
    [InlineData("4.7.1", false, false)]
    [InlineData("4.7.0-preview.1", false, false)]
    [InlineData("4.7.0+foreign", false, false)]
    [InlineData("4.7.0.0", false, false)]
    [InlineData("4.1.6", false, false)]
    [InlineData("4.1.5-preview.1", false, false)]
    [InlineData("4.1.5+build.1", false, false)]
    [InlineData("4.1.5.0", false, false)]
    [InlineData("3.9.9", false, false)]
    [InlineData("4.0.1", false, false)]
    [InlineData("4.0.0-preview.1", false, false)]
    [InlineData("4.0.0+build.1", false, false)]
    [InlineData("4.0.0.0", false, false)]
    [InlineData("3.0.28", false, false)]
    [InlineData("3.0.27-preview.1", false, false)]
    [InlineData("3.1.0", false, false)]
    [InlineData("3.0.23-preview.1", false, false)]
    [InlineData("3.0.24-preview.1", false, false)]
    [InlineData("3.0.25-preview.1", false, false)]
    [InlineData("3.0.26-preview.1", false, false)]
    [InlineData("invalid", false, false)]
    [InlineData("", false, false)]
    [InlineData("3.0.24", true, true)]
    [InlineData("", true, true)]
    public void ExactSelectionControlsSymbolAndAssemblyMetadata(string? version, bool source, bool supported, string? foreignPackage = null)
    {
        foreach (string name in ProjectNames)
        {
            MsbuildBatchEvaluationResult evaluation = batch.GetSelection(version, source, foreignPackage, name);
            IReadOnlyDictionary<string, string> properties = evaluation.Properties;
            properties["HexalithMemoriesVersion"].ShouldBe(version ?? "4.7.0");
            bool owner = name != "Unrelated";
            string[] symbols = properties["DefineConstants"].Split(';');
            symbols.ShouldContain("UNCHANGED");
            symbols.Contains("HEXALITH_MEMORIES_SOURCE_REFRESH", StringComparer.Ordinal).ShouldBe(owner && supported);
            properties["MemoriesSourceRefreshSupported"]
                .ShouldBe(owner ? supported ? "true" : "false" : string.Empty);
            IReadOnlyList<(string Identity, string Value)> metadata = evaluation.Items.TryGetValue("AssemblyMetadata", out var captured)
                ? captured.Where(static item => item.Identity == "HexalithMemoriesSourceRefresh").ToArray()
                : [];
            if (owner)
            {
                metadata.ShouldHaveSingleItem().Value.ShouldBe(supported ? "true" : "false");
            }
            else
            {
                metadata.ShouldBeEmpty();
            }

            output.WriteLine($"Build-policy evaluation only: project={name}; version={version}; source={source}; supported={owner && supported}.");
        }
    }

    /// <summary>A no-restore build must not advertise refresh for missing or stale compile references.</summary>
    /// <param name="selectedVersion">The selected Memories package version.</param>
    /// <param name="client">The resolved REST client version.</param>
    /// <param name="contracts">The resolved contracts version.</param>
    [Theory]
    [InlineData("4.6.0", "4.5.0", "4.5.0")]
    [InlineData("4.6.0", "4.5.0", "4.6.0")]
    [InlineData("4.6.0", "4.6.0", "4.6.1")]
    [InlineData("4.6.0", null, "4.6.0")]
    [InlineData("4.6.0", "4.6.0", null)]
    [InlineData("4.7.0", "4.6.0", "4.6.0")]
    [InlineData("4.7.0", "4.6.0", "4.7.0")]
    [InlineData("4.7.0", "4.7.0", "4.7.1")]
    [InlineData("4.7.0", null, "4.7.0")]
    [InlineData("4.7.0", "4.7.0", null)]
    public void StaleReferencesBlockRefreshCompilation(string selectedVersion, string? client, string? contracts)
    {
        PackageTestProcessResult result = batch.GetStaleReference(selectedVersion, client, contracts);
        result.ExitCode.ShouldBe(1, result.Diagnostic);
        result.Diagnostic.ShouldContain($"Restore Memories {selectedVersion}");
    }
}
