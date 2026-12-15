using Microsoft.Extensions.Configuration;

namespace Hexalith.Parties.AppHost;

/// <summary>Resolves and validates the prepared runtime manifest used by the private topology.</summary>
internal static class PartiesPreparedRuntimeManifest
{
    private const string ManifestKey = "Parties:Testing:PreparedRuntimeManifest";
    private const string RunnerSelectorKey = "Parties:Testing:UseRunnerPreparedRuntimeManifest";

    /// <summary>Selects the hosted Release artifact, the explicit local manifest, or the default local preparation.</summary>
    internal static string Resolve(IConfiguration configuration, string root, string buildConfiguration)
        => Resolve(configuration[ManifestKey], configuration[RunnerSelectorKey], configuration["RUNNER_TEMP"], root, buildConfiguration);

    /// <summary>Requires the same explicitly selected manifest for integration test provenance.</summary>
    internal static string RequireOverride()
        => Resolve(Environment.GetEnvironmentVariable(ManifestKey.Replace(":", "__", StringComparison.Ordinal)),
            Environment.GetEnvironmentVariable(RunnerSelectorKey.Replace(":", "__", StringComparison.Ordinal)),
            Environment.GetEnvironmentVariable("RUNNER_TEMP"), null, "Release");

    private static string Resolve(string? explicitManifest, string? runnerSelector, string? runnerTemp, string? root, string buildConfiguration)
    {
        string? path = explicitManifest;
        if (runnerSelector is not null)
        {
            if (runnerSelector != "true" || buildConfiguration != "Release" || runnerTemp is null || !Path.IsPathFullyQualified(runnerTemp))
            {
                throw new InvalidDataException("The hosted prepared runtime manifest requires the Release runner selector and an absolute RUNNER_TEMP directory.");
            }
            path = Path.Combine(runnerTemp, "parties-runtime-artifacts", "runtime-profile", "Release", "prepared.json");
        }
        if (path is null)
        {
            if (root is null) { throw new InvalidOperationException("Runtime provenance requires an exact prepared manifest."); }
            path = Path.Combine(root, "artifacts", "runtime-profile", buildConfiguration, "prepared.json");
        }
        if (!Path.IsPathFullyQualified(path)) { throw new InvalidDataException("The private prepared runtime manifest must be absolute."); }
        FileInfo file = new(path);
        if (!file.Exists || file.LinkTarget is not null || (file.Attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint | FileAttributes.Device)) != 0
            || file.Length is <= 0 or > 16_777_216)
        {
            throw new InvalidDataException("The private prepared runtime manifest must be a bounded regular non-linked file.");
        }
        return path;
    }
}
