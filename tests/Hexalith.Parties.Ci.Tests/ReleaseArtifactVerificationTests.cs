using System.Diagnostics;
using System.Reflection;
using System.Text.Json;

using Hexalith.Parties.PackageTests;

namespace Hexalith.Parties.Ci.Tests;

/// <summary>Validates actual package and OCI bytes, identity and provenance.</summary>
/// <param name="parallel">Lazy parallel fixture executing independent artifact scenarios concurrently.</param>
public sealed class ReleaseArtifactVerificationTests(ReleaseArtifactVerificationTests.ParallelScenarioFixture parallel)
    : IClassFixture<ReleaseArtifactVerificationTests.ParallelScenarioFixture>
{
    /// <summary>Pre-runs non-timing-sensitive scenarios in parallel while sharing static MSBuild catalog properties.</summary>
    public sealed class ParallelScenarioFixture
    {
        private readonly Lazy<IReadOnlyDictionary<string, (int ExitCode, string Diagnostics)>> _results;

        /// <summary>Initializes the lazy parallel scenario runner.</summary>
        public ParallelScenarioFixture()
        {
            _results = new(RunAllScenarios, LazyThreadSafetyMode.ExecutionAndPublication);
        }

        internal (int ExitCode, string Diagnostics) GetResult(string scenario)
            => _results.Value[scenario];

        private static IReadOnlyDictionary<string, (int ExitCode, string Diagnostics)> RunAllScenarios()
        {
            string[] scenarios = typeof(ReleaseArtifactVerificationTests)
                .GetMethod(nameof(PublishedArtifactsRequireTheCompleteExactSourceSet))!
                .GetCustomAttributes<InlineDataAttribute>()
                .Select(static attr => (string)attr.Data[0]!)
                .ToArray();
            string defaultCatalogJson = ResolveCatalogJson(packageMappingMode: false);
            string packageCatalogJson = ResolveCatalogJson(packageMappingMode: true);

            // Download scenarios assert tight sub-second timing bounds; run them after heavy parallel
            // scenarios so CPU contention cannot cause spurious timeout assertions.
            string[] heavy = scenarios.Where(static s => !s.StartsWith("download-", StringComparison.Ordinal)).ToArray();
            string[] download = scenarios.Where(static s => s.StartsWith("download-", StringComparison.Ordinal)).ToArray();
            (string Scenario, (int ExitCode, string Diagnostics) Result)[] outcomes = new (string, (int, string))[scenarios.Length];

            Parallel.For(0, heavy.Length, new ParallelOptions { MaxDegreeOfParallelism = Math.Min(Environment.ProcessorCount, 6) }, index =>
            {
                string scenario = heavy[index];
                string catalogJson = scenario == "package-mapping-mode" ? packageCatalogJson : defaultCatalogJson;
                outcomes[index] = (scenario, RunSingleScenario(scenario, catalogJson));
            });

            for (int index = 0; index < download.Length; index++)
            {
                string scenario = download[index];
                outcomes[heavy.Length + index] = (scenario, RunSingleScenario(scenario, defaultCatalogJson));
            }

            return outcomes.ToDictionary(static item => item.Scenario, static item => item.Result, StringComparer.Ordinal);
        }

        private static string ResolveCatalogJson(bool packageMappingMode)
        {
            var start = new ProcessStartInfo("dotnet");
            foreach (string arg in new[]
            {
                "msbuild",
                CiTestPaths.RepoFile("src/Hexalith.Parties.Client/Hexalith.Parties.Client.csproj"),
                "-nologo",
                "-p:Configuration=Release",
                "-getProperty:HexalithCommonsVersion,HexalithEventStoreVersion,HexalithMcpCliVersion,HexalithSourceMappingMode",
            })
            {
                start.ArgumentList.Add(arg);
            }

            PackageTestProcess.RemoveSourceMappingEnvironment(start);
            if (packageMappingMode)
            {
                start.Environment["HexalithSourceMappingMode"] = "package";
            }
            else
            {
                start.Environment.Remove("HexalithSourceMappingMode");
            }

            PackageTestProcessResult result = PackageTestProcess.Run(start, CiTestPaths.RepositoryRoot, 30_000);
            result.ExitCode.ShouldBe(0, result.Diagnostic);
            using JsonDocument doc = JsonDocument.Parse(result.StandardOutput);
            return doc.RootElement.GetProperty("Properties").GetRawText();
        }

        private static (int ExitCode, string Diagnostics) RunSingleScenario(string scenario, string catalogJson)
        {
            ProcessStartInfo start = new("python3")
            {
                WorkingDirectory = CiTestPaths.RepositoryRoot,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };
            start.ArgumentList.Add(Path.Combine(CiTestPaths.RepositoryRoot, "tests/Hexalith.Parties.Ci.Tests/release_artifact_cases.py"));
            start.ArgumentList.Add(CiTestPaths.RepositoryRoot);
            start.ArgumentList.Add(scenario);
            start.ArgumentList.Add(CiTestPaths.RepoFile("references/Hexalith.Builds"));
            start.Environment["PARTIES_RELEASE_CASE_CATALOG_JSON"] = catalogJson;
            PackageTestProcessResult result = PackageTestProcess.Run(start, CiTestPaths.RepositoryRoot, 25_000);
            return (result.ExitCode, result.StandardOutput + result.StandardError);
        }
    }

    /// <summary>Rejects incomplete or mismatched publication and proves bounded propagation recovery.</summary>
    /// <param name="scenario">The local package, HTTP or OCI graph mutation.</param>
    [Theory]
    [InlineData("valid")]
    [InlineData("package-mapping-mode")]
    [InlineData("invalid-source-mapping-mode")]
    [InlineData("propagation-package")]
    [InlineData("propagation-image")]
    [InlineData("transient-recovery")]
    [InlineData("transport-recovery")]
    [InlineData("missing-package")]
    [InlineData("missing-image-parties")]
    [InlineData("missing-image-parties-mcp")]
    [InlineData("missing-image-parties-ui")]
    [InlineData("wrong-id")]
    [InlineData("wrong-version")]
    [InlineData("wrong-repository")]
    [InlineData("wrong-repository-type")]
    [InlineData("wrong-commit")]
    [InlineData("missing-license")]
    [InlineData("missing-readme")]
    [InlineData("forbidden-dependency")]
    [InlineData("malformed-package")]
    [InlineData("corrupt-package-crc")]
    [InlineData("duplicate-nuspec")]
    [InlineData("nested-nuspec")]
    [InlineData("member-count-bound")]
    [InlineData("archive-size-bound")]
    [InlineData("nuspec-size-bound")]
    [InlineData("duplicate-repository")]
    [InlineData("non-package-root")]
    [InlineData("uppercase-file-license")]
    [InlineData("nuspec-doctype")]
    [InlineData("duplicate-member")]
    [InlineData("ambiguous-metadata")]
    [InlineData("partial-inventory")]
    [InlineData("duplicate-inventory")]
    [InlineData("ambiguous-inventory")]
    [InlineData("duplicate-json-inventory")]
    [InlineData("malformed-index")]
    [InlineData("oversized-index")]
    [InlineData("wrong-index-digest")]
    [InlineData("immutable-mismatch")]
    [InlineData("missing-platform")]
    [InlineData("duplicate-platform")]
    [InlineData("wrong-config-platform")]
    [InlineData("wrong-child-digest")]
    [InlineData("wrong-config-digest")]
    [InlineData("wrong-provenance")]
    [InlineData("missing-created-label")]
    [InlineData("missing-artifact-created-label")]
    [InlineData("truncated-created-label")]
    [InlineData("invalid-created-date")]
    [InlineData("inconsistent-created-pair")]
    [InlineData("different-child-created-pair")]
    [InlineData("authentication")]
    [InlineData("forbidden")]
    [InlineData("oci-authentication")]
    [InlineData("retry-exhaustion")]
    [InlineData("request-timeout")]
    [InlineData("total-budget")]
    [InlineData("unpinned-validator")]
    [InlineData("nested-metadata")]
    [InlineData("nested-id")]
    [InlineData("valid-file-license")]
    [InlineData("missing-file-license")]
    [InlineData("valid-legacy-file-license")]
    [InlineData("missing-legacy-file-license")]
    [InlineData("no-dependencies")]
    [InlineData("missing-eventstore-dependency")]
    [InlineData("wrong-eventstore-version")]
    [InlineData("wrong-commons-version")]
    [InlineData("missing-required-commons-http")]
    [InlineData("missing-required-mcpcli-abstractions")]
    [InlineData("wrong-mcpcli-version")]
    [InlineData("wrong-extra-mcpcli-version")]
    [InlineData("wrong-extra-eventstore-version")]
    [InlineData("download-slow-body")]
    [InlineData("download-slow-headers")]
    [InlineData("download-redirect-body")]
    [InlineData("download-redirect-deadline")]
    [InlineData("download-same-origin-auth")]
    [InlineData("download-two-origin-auth")]
    [InlineData("download-default-ports")]
    [InlineData("download-https-downgrade")]
    [InlineData("download-uppercase-https")]
    [InlineData("download-https-trusted-certificate")]
    [InlineData("download-https-untrusted-certificate")]
    [InlineData("download-https-mismatched-hostname")]
    [InlineData("download-unsafe-redirect")]
    [InlineData("download-resolver-stall")]
    [InlineData("download-late-socket")]
    [InlineData("download-candidate-remaining-budget")]
    [InlineData("download-candidate-exhausted-budget")]
    public Task PublishedArtifactsRequireTheCompleteExactSourceSet(string scenario)
    {
        if (OperatingSystem.IsWindows()) { Assert.Skip("Publication fixtures require python3 and Git."); }
        (int exitCode, string diagnostics) = parallel.GetResult(scenario);
        exitCode.ShouldBe(0, diagnostics);
        return Task.CompletedTask;
    }
}
