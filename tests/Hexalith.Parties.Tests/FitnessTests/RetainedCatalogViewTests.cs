using Hexalith.Parties.PackageTests;

using Shouldly;

namespace Hexalith.Parties.Tests.FitnessTests;

/// <summary>Checks the actual product graph's qualified default and explicit compatibility selection.</summary>
public sealed class RetainedCatalogViewTests
{
    /// <summary>Every actual project keeps package mode and honors the selected SDK family.</summary>
    [Fact]
    public void ActualProjectsUseTheQualifiedDefaultAndPreserveExplicitCompatibilitySelection()
    {
        string root = RepositoryRoot.Locate();
        string[] projects = new[] { "src", "samples", "tests" }
            .SelectMany(directory => Directory.GetFiles(Path.Combine(root, directory), "*.csproj", SearchOption.AllDirectories))
            .Where(path => !Path.GetRelativePath(root, path).Split(Path.DirectorySeparatorChar).Any(segment => segment is "bin" or "obj"))
            // The compatibility entry delegates MSBuild targets and has no package graph of its own.
            .Where(path => Path.GetFileName(path) != "Hexalith.Parties.Platform.AttachedLifecycleTests.csproj")
            .Select(path => Path.GetRelativePath(root, path))
            .Order(StringComparer.Ordinal)
            .ToArray();
        projects.ShouldNotBeEmpty();
        projects.Select(path => Path.GetFileNameWithoutExtension(path)!).Distinct(StringComparer.Ordinal).Count().ShouldBe(projects.Length);
        var currentProperties = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["UseHexalithProjectReferences"] = "false",
            ["UseNuGetDeps"] = "true",
        };
        var compatibilityProperties = new Dictionary<string, string>(currentProperties, StringComparer.Ordinal)
        {
            ["HexalithEventStoreVersion"] = "4.2.0",
        };
        Exception?[] errors = new Exception?[projects.Length * 2];
        Parallel.For(0, projects.Length * 2, new ParallelOptions { MaxDegreeOfParallelism = Math.Min(Environment.ProcessorCount, 8) }, workIndex =>
        {
            string project = projects[workIndex / 2];
            bool checkCompatibility = (workIndex & 1) == 1;
            try
            {
                IReadOnlyDictionary<string, string> packages = EffectivePackageVersions.ReadPackages(root, project,
                    configuration: "Release", isolateEnvironment: true,
                    globalProperties: checkCompatibility ? compatibilityProperties : currentProperties);
                packages["Hexalith.EventStore.Contracts"].ShouldBe(checkCompatibility ? "4.2.0" : "8.0.0", project);
            }
            catch (Exception ex)
            {
                errors[workIndex] = ex;
            }
        });
        foreach (Exception? error in errors)
        {
            if (error is not null)
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error).Throw();
            }
        }
    }
}
