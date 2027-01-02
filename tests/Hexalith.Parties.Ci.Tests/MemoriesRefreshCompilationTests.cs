using System.Diagnostics;
using System.Text.Json;
using System.Xml.Linq;

using Hexalith.Parties.PackageTests;

namespace Hexalith.Parties.Ci.Tests;

/// <summary>Evaluates the owning build target without restoring packages or granting source/runtime qualification.</summary>
/// <param name="output">The actual evaluated build-policy diagnostics.</param>
public sealed class MemoriesRefreshCompilationTests(ITestOutputHelper output)
{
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
    [InlineData("4.7.0", false, false)]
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
        string workspace = Directory.CreateTempSubdirectory("parties-refresh-compilation-").FullName;
        try
        {
            foreach (string name in new[] { "Hexalith.Parties", "Hexalith.Parties.Tests", "Hexalith.Parties.Runtime.IntegrationTests", "Unrelated" })
            {
                string project = Path.Combine(workspace, name + ".csproj");
                new XDocument(new XElement("Project",
                    new XElement("PropertyGroup", new XElement("DefineConstants", "UNCHANGED"),
                        new XElement("HexalithSourceMappingMode", source ? "source" : "package"),
                        new XElement("HexalithMemoriesFromSource", source.ToString().ToLowerInvariant())),
                    new XElement("Import", new XAttribute("Project", CiTestPaths.RepoFile("Directory.Packages.props"))),
                    foreignPackage is null ? null : new XElement("ItemGroup",
                        new XElement("PackageVersion", new XAttribute("Update", foreignPackage), new XAttribute("Version", version == "4.7.0" ? "4.6.0" : "4.6.0+foreign"))),
                    new XElement("Import", new XAttribute("Project", CiTestPaths.RepoFile("Directory.Build.targets")))))
                    .Save(project);
                var start = new ProcessStartInfo("dotnet");
                start.Environment.Remove("HexalithMemoriesVersion");
                foreach (string argument in new[] { "msbuild", project, "-nologo",
                    "-target:ConfigureMemoriesSourceCompilation",
                    "-getProperty:DefineConstants,MemoriesSourceRefreshSupported,HexalithMemoriesVersion", "-getItem:AssemblyMetadata" })
                {
                    start.ArgumentList.Add(argument);
                }

                if (version is not null)
                {
                    start.ArgumentList.Add($"-p:HexalithMemoriesVersion={version}");
                }

                PackageTestProcessResult result = PackageTestProcess.Run(start, workspace, 30_000);
                result.ExitCode.ShouldBe(0, result.Diagnostic);
                using JsonDocument evaluation = JsonDocument.Parse(result.StandardOutput);
                JsonElement properties = evaluation.RootElement.GetProperty("Properties");
                properties.GetProperty("HexalithMemoriesVersion").GetString().ShouldBe(version ?? "4.6.0");
                bool owner = name != "Unrelated";
                string[] symbols = properties.GetProperty("DefineConstants").GetString()!.Split(';');
                symbols.ShouldContain("UNCHANGED");
                symbols.Contains("HEXALITH_MEMORIES_SOURCE_REFRESH", StringComparer.Ordinal).ShouldBe(owner && supported);
                properties.GetProperty("MemoriesSourceRefreshSupported").GetString()
                    .ShouldBe(owner ? supported ? "true" : "false" : string.Empty);
                JsonElement[] metadata = evaluation.RootElement.GetProperty("Items").GetProperty("AssemblyMetadata")
                    .EnumerateArray().Where(item => item.GetProperty("Identity").GetString() == "HexalithMemoriesSourceRefresh").ToArray();
                if (owner)
                {
                    metadata.ShouldHaveSingleItem().GetProperty("Value").GetString().ShouldBe(supported ? "true" : "false");
                }
                else
                {
                    metadata.ShouldBeEmpty();
                }

                output.WriteLine($"Build-policy evaluation only: project={name}; version={version}; source={source}; supported={owner && supported}; properties={properties}.");
            }
        }
        finally
        {
            Directory.Delete(workspace, recursive: true);
        }
    }

    /// <summary>A no-restore build must not advertise refresh for missing or stale compile references.</summary>
    /// <param name="client">The resolved REST client version.</param>
    /// <param name="contracts">The resolved contracts version.</param>
    [Theory]
    [InlineData("4.5.0", "4.5.0")]
    [InlineData("4.5.0", "4.6.0")]
    [InlineData("4.6.0", "4.6.1")]
    [InlineData(null, "4.6.0")]
    [InlineData("4.6.0", null)]
    public void StaleReferencesBlockRefreshCompilation(string? client, string? contracts)
    {
        string workspace = Directory.CreateTempSubdirectory("parties-refresh-references-").FullName;
        try
        {
            string project = Path.Combine(workspace, "Hexalith.Parties.csproj");
            new XDocument(new XElement("Project",
                new XElement("Import", new XAttribute("Project", CiTestPaths.RepoFile("Directory.Packages.props"))),
                new XElement("Import", new XAttribute("Project", CiTestPaths.RepoFile("Directory.Build.targets"))),
                new XElement("Target", new XAttribute("Name", "ResolveReferences"),
                    new XElement("ItemGroup", Reference("Hexalith.Memories.Client.Rest", client),
                        Reference("Hexalith.Memories.Contracts", contracts)))))
                .Save(project);

            var start = new ProcessStartInfo("dotnet")
            {
                ArgumentList = { "msbuild", project, "-nologo", "-p:HexalithMemoriesVersion=4.6.0",
                    "-target:ConfigureMemoriesSourceCompilation;ResolveReferences" },
            };
            PackageTestProcessResult result = PackageTestProcess.Run(start, workspace, 30_000);
            result.ExitCode.ShouldBe(1, result.Diagnostic);
            result.Diagnostic.ShouldContain("Restore Memories 4.6.0");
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
