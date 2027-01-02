using System.IO.Compression;
using System.Xml.Linq;

using Hexalith.Parties.PackageTests;

namespace Hexalith.Parties.Client.Tests.Package;

/// <summary>Builds and cleans up the isolated local package feed shared across client package tests.</summary>
public sealed class ClientPackageFixture : IDisposable
{
    private const string LocalVersionOverride = "0.0.0-local.0";
    private const string LocalPackVersionProperties = $"-p:MinVerVersionOverride={LocalVersionOverride} -p:PackageVersion={LocalVersionOverride}";

    private readonly string _workDirectory = Path.Combine(
        Path.GetTempPath(),
        "hexalith-parties-client-package-" + Guid.NewGuid().ToString("N"));

    /// <summary>Initializes the shared isolated client package feed once per test class.</summary>
    public ClientPackageFixture()
    {
        Directory.CreateDirectory(_workDirectory);
        Probe = BuildLocalPackageFeed();
    }

    internal string WorkDirectory => _workDirectory;

    internal ClientPackageProbe Probe { get; }

    /// <inheritdoc />
    public void Dispose()
    {
        try
        {
            Directory.Delete(_workDirectory, recursive: true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    internal static string RunDotnet(string command, string arguments, string workingDirectory)
    {
        string effectiveArguments = string.Equals(command, "pack", StringComparison.Ordinal)
            ? $"-m:1 {arguments}"
            : arguments;
        PackageTestProcessResult result = PackageTestProcess.RunDotnet(
            $"{command} {effectiveArguments}",
            workingDirectory);
        return result.StandardOutput + result.StandardError;
    }

    internal static string ReadNuspecXml(string packagePath)
    {
        using ZipArchive archive = ZipFile.OpenRead(packagePath);
        ZipArchiveEntry nuspecEntry = archive
            .Entries
            .Single(entry => entry.FullName.EndsWith(".nuspec", StringComparison.OrdinalIgnoreCase));

        using Stream stream = nuspecEntry.Open();
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private ClientPackageProbe BuildLocalPackageFeed()
    {
        string repoRoot = LocateRepositoryRoot();
        string feedDirectory = Path.Combine(_workDirectory, "feed");
        Directory.CreateDirectory(feedDirectory);
        string configPath = Path.Combine(_workDirectory, "NuGet.Config");
        new XDocument(new XElement("configuration",
            new XElement("packageSources", new XElement("clear"),
                new XElement("add", new XAttribute("key", "fixture"), new XAttribute("value", feedDirectory)),
                new XElement("add", new XAttribute("key", "public"), new XAttribute("value", "https://api.nuget.org/v3/index.json"))),
            new XElement("packageSourceMapping",
                new XElement("packageSource", new XAttribute("key", "fixture"),
                    new XElement("package", new XAttribute("pattern", "Hexalith.Parties.Contracts")),
                    new XElement("package", new XAttribute("pattern", "Hexalith.Parties.Client")),
                    new XElement("package", new XAttribute("pattern", "Hexalith.Commons.UniqueIds"))),
                new XElement("packageSource", new XAttribute("key", "public"),
                    new XElement("package", new XAttribute("pattern", "*")))))).Save(configPath);
        string restoreSources = $"-p:UseHexalithProjectReferences=false -p:UseNuGetDeps=true --source \"{feedDirectory}\" --source \"https://api.nuget.org/v3/index.json\" "
            + $"-p:RestorePackagesPath=\"{Path.Combine(_workDirectory, "packages")}\" -p:RestoreNoCache=true -p:RestoreConfigFile=\"{configPath}\"";
        string isolatedBuild = PackageTestProcess.CreateIsolatedSourceBuildProperty(_workDirectory);
        (IReadOnlyDictionary<string, string> versions, _) = EffectivePackageVersions.ReadPropertiesAndPackages(
            repoRoot,
            ["HexalithEventStoreVersion", "HexalithCommonsVersion"],
            "src/Hexalith.Parties.Client/Hexalith.Parties.Client.csproj");
        string eventStoreVersion = versions["HexalithEventStoreVersion"];
        string commonsVersion = versions["HexalithCommonsVersion"];
        string commonsPackVersionProperties = $"-p:MinVerVersionOverride={commonsVersion} -p:PackageVersion={commonsVersion}";
        string uniqueIdsProject = RepositoryDependencyPaths.Resolve(repoRoot,
            "references/Hexalith.Commons/src/libraries/Hexalith.Commons.UniqueIds/Hexalith.Commons.UniqueIds.csproj");
        string partiesContractsProject = Path.Combine(repoRoot, "src", "Hexalith.Parties.Contracts", "Hexalith.Parties.Contracts.csproj");
        string partiesClientProject = Path.Combine(repoRoot, "src", "Hexalith.Parties.Client", "Hexalith.Parties.Client.csproj");

        // Pack each dependency once into the isolated local feed (GeneratePackageOnBuild=false lets dotnet pack restore, build, and pack in one pass).
        RunDotnet("pack", $"\"{uniqueIdsProject}\" --configuration {PackageTestProcess.ProbeConfiguration} --output \"{feedDirectory}\" {restoreSources} {isolatedBuild} {commonsPackVersionProperties} -p:GeneratePackageOnBuild=false", repoRoot);
        RunDotnet(
            "pack",
            $"\"{partiesContractsProject}\" --configuration {PackageTestProcess.ProbeConfiguration} --output \"{feedDirectory}\" {restoreSources} {isolatedBuild} {LocalPackVersionProperties}",
            repoRoot);
        RunDotnet(
            "pack",
            $"\"{partiesClientProject}\" --configuration {PackageTestProcess.ProbeConfiguration} --output \"{feedDirectory}\" {restoreSources} {isolatedBuild} {LocalPackVersionProperties}",
            repoRoot);
        PackageTestProcess.AssertSharedAssetsDoNotUseFixture(
            _workDirectory, uniqueIdsProject, partiesContractsProject, partiesClientProject);

        string clientPackagePath = Directory
            .GetFiles(feedDirectory, "Hexalith.Parties.Client.*.nupkg", SearchOption.TopDirectoryOnly)
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .First();

        return new ClientPackageProbe(
            feedDirectory,
            clientPackagePath,
            ReadPackageVersion(clientPackagePath),
            eventStoreVersion);
    }

    private static string ReadPackageVersion(string packagePath)
    {
        string nuspecXml = ReadNuspecXml(packagePath);
        XDocument document = XDocument.Parse(nuspecXml);
        string? version = document
            .Descendants()
            .FirstOrDefault(static element => element.Name.LocalName == "version")
            ?.Value;

        return string.IsNullOrWhiteSpace(version)
            ? throw new InvalidOperationException($"Package version not found in {packagePath}.")
            : version;
    }

    private static string LocateRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Hexalith.Parties.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Unable to locate repository root.");
    }
}
