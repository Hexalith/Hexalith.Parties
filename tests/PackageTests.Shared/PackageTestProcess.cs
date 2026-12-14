using System.Diagnostics;
using System.Reflection;
using System.Text.Json;

namespace Hexalith.Parties.PackageTests;

internal static class PackageTestProcess
{
    /// <summary>Preserves Debug local probes and the Release package probe when built by CI.</summary>
    internal static string ProbeConfiguration => typeof(PackageTestProcess).Assembly
        .GetCustomAttribute<AssemblyConfigurationAttribute>()?.Configuration switch
        {
            "Release" => "Release",
            "Debug" => "Debug",
            _ => throw new InvalidOperationException("Package probes require an explicit Debug or Release test build."),
        };

    private const int DefaultOutputCaptureTimeoutMilliseconds = 5_000;
    private const int DefaultProcessTimeoutMilliseconds = 120_000;

    internal static string ResolveMsbuildProperty(
        string repositoryRoot,
        string projectRelativePath,
        string propertyName)
        => EffectivePackageVersions.ReadProperty(repositoryRoot, propertyName, projectRelativePath);

    /// <summary>Separates every source project's restore and build outputs for a package fixture.</summary>
    internal static string CreateIsolatedSourceBuildProperty(string workingDirectory)
    {
        string path = Path.Combine(workingDirectory, "IsolatedSourceBuild.props");
        File.WriteAllText(path, """
            <Project>
              <PropertyGroup>
                <BaseIntermediateOutputPath>$(MSBuildThisFileDirectory)artifacts/obj/$(MSBuildProjectName)/</BaseIntermediateOutputPath>
                <MSBuildProjectExtensionsPath>$(BaseIntermediateOutputPath)</MSBuildProjectExtensionsPath>
                <BaseOutputPath>$(MSBuildThisFileDirectory)artifacts/bin/$(MSBuildProjectName)/</BaseOutputPath>
                <DefaultItemExcludes>$(DefaultItemExcludes);$(MSBuildProjectDirectory)/obj/**;$(MSBuildProjectDirectory)/bin/**</DefaultItemExcludes>
              </PropertyGroup>
            </Project>
            """);
        return $"-p:CustomBeforeDirectoryBuildProps=\"{path}\"";
    }

    /// <summary>Ensures a package probe did not point an in-repo project's normal restore state at its temporary cache.</summary>
    internal static void AssertSharedAssetsDoNotUseFixture(string fixtureDirectory, params string[] sourceProjects)
    {
        foreach (string project in sourceProjects)
        {
            string assetsPath = Path.Combine(Path.GetDirectoryName(project)!, "obj", "project.assets.json");
            if (File.Exists(assetsPath) && File.ReadAllText(assetsPath).Contains(fixtureDirectory, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"Package probe rewrote shared restore state for {project} with {fixtureDirectory}.");
            }
        }
    }

    internal static PackageTestProcessResult RunDotnet(string arguments, string workingDirectory)
    {
        PackageTestProcessResult result = Run("dotnet", arguments, workingDirectory);
        EnsureSuccess(result, $"dotnet {arguments}");
        return result;
    }

    /// <summary>Prevents an independent fixture from inheriting another workspace's generated mapping.</summary>
    internal static void RemoveSourceMappingEnvironment(ProcessStartInfo startInfo)
    {
        foreach (string key in new[] { "CustomBeforeDirectoryBuildProps", "CustomAfterMicrosoftCommonProps",
            "CustomBeforeDirectoryBuildTargets", "CustomAfterDirectoryBuildTargets", "AfterMicrosoftNETSdkTargets",
            "HEXALITH_SOURCE_MAPPING_HASH", "Configuration" })
        {
            startInfo.Environment.Remove(key);
        }
    }

    /// <summary>Supplies independent archive bytes at the HTTPS transport boundary for synthetic package compilation.</summary>
    /// <param name="startInfo">The isolated child process that runs the production validator.</param>
    /// <param name="directory">The private directory for the Python transport fixture.</param>
    /// <param name="feeds">The independent fixture feeds containing the expected official archive bytes.</param>
    internal static void UseOfficialArchiveFixtures(ProcessStartInfo startInfo, string directory, params string[] feeds)
    {
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, "sitecustomize.py"), """
            import json
            import os
            import urllib.request
            from pathlib import Path
            from urllib.parse import urlsplit
            def official_fixture(url, timeout=None):
                parsed = urlsplit(url)
                if parsed.scheme != 'https' or parsed.netloc != 'api.nuget.org' or not parsed.path.startswith('/v3-flatcontainer/'):
                    raise OSError('Unexpected fixture download')
                name = Path(parsed.path).name.lower()
                candidates = [path for feed in json.loads(os.environ['PARTIES_OFFICIAL_ARCHIVE_FEEDS'])
                    for path in Path(feed).iterdir() if path.is_file() and path.name.lower() == name]
                if len(candidates) != 1:
                    raise OSError('An exact independent official fixture archive is required')
                return candidates[0].open('rb')
            urllib.request.urlopen = official_fixture
            """.ReplaceLineEndings("\n") + "\n");
        startInfo.Environment["PYTHONPATH"] = directory;
        startInfo.Environment["PARTIES_OFFICIAL_ARCHIVE_FEEDS"] = JsonSerializer.Serialize(feeds);
    }

    private static void EnsureSuccess(PackageTestProcessResult result, string operation)
    {
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"{operation} failed with exit code {result.ExitCode}.{Environment.NewLine}{result.Diagnostic}");
        }
    }

    internal static PackageTestProcessResult Run(
        string fileName,
        string arguments,
        string workingDirectory,
        int processTimeoutMilliseconds = DefaultProcessTimeoutMilliseconds,
        int postKillExitTimeoutMilliseconds = DefaultOutputCaptureTimeoutMilliseconds,
        int outputCaptureTimeoutMilliseconds = DefaultOutputCaptureTimeoutMilliseconds)
        => Run(
            new ProcessStartInfo(fileName) { Arguments = arguments },
            workingDirectory,
            processTimeoutMilliseconds,
            postKillExitTimeoutMilliseconds,
            outputCaptureTimeoutMilliseconds);

    /// <summary>Runs a child process with literal arguments and finite execution and cleanup bounds.</summary>
    internal static PackageTestProcessResult Run(
        string fileName,
        IReadOnlyList<string> arguments,
        string workingDirectory,
        int processTimeoutMilliseconds = DefaultProcessTimeoutMilliseconds,
        int postKillExitTimeoutMilliseconds = DefaultOutputCaptureTimeoutMilliseconds,
        int outputCaptureTimeoutMilliseconds = DefaultOutputCaptureTimeoutMilliseconds,
        string? standardInput = null,
        string? standardOutputFile = null)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        var startInfo = new ProcessStartInfo(fileName);
        foreach (string argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        return Run(startInfo, workingDirectory, processTimeoutMilliseconds,
            postKillExitTimeoutMilliseconds, outputCaptureTimeoutMilliseconds, standardInput, standardOutputFile);
    }

    /// <summary>Captures both streams under one deadline and reaps a stalled process tree.</summary>
    internal static PackageTestProcessResult Run(
        ProcessStartInfo startInfo,
        string workingDirectory,
        int processTimeoutMilliseconds,
        int postKillExitTimeoutMilliseconds = DefaultOutputCaptureTimeoutMilliseconds,
        int outputCaptureTimeoutMilliseconds = DefaultOutputCaptureTimeoutMilliseconds,
        string? standardInput = null,
        string? standardOutputFile = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(processTimeoutMilliseconds);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(postKillExitTimeoutMilliseconds);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(outputCaptureTimeoutMilliseconds);

        // Package probes build independent consumers and packages. A parent source mapping
        // must not rewrite those PackageReferences or force its Debug graph into the probe.
        if (string.Equals(startInfo.FileName, "dotnet", StringComparison.Ordinal))
        {
            RemoveSourceMappingEnvironment(startInfo);
        }
        // Every bounded child owns and reaps its descendants, including dotnet
        // reached through a Python/shell carrier. A shared SDK 11 worker can be
        // reaped by another probe, so keep each evaluation in its own process.
        startInfo.Environment["DOTNET_CLI_USE_MSBUILD_SERVER"] = "false";
        startInfo.Environment["MSBUILDUSESERVER"] = "0";
        startInfo.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
        startInfo.Environment["DOTNET_NOLOGO"] = "1";
        startInfo.WorkingDirectory = workingDirectory;
        startInfo.RedirectStandardError = true;
        startInfo.RedirectStandardOutput = true;
        startInfo.RedirectStandardInput = standardInput is not null;
        startInfo.UseShellExecute = false;
        startInfo.CreateNoWindow = true;
        string fileName = startInfo.FileName;
        string arguments = startInfo.ArgumentList.Count == 0
            ? startInfo.Arguments
            : string.Join(' ', startInfo.ArgumentList);
        using var supervisor = new PackageTestProcessSupervisor(startInfo, postKillExitTimeoutMilliseconds);
        using Process process = new() { StartInfo = supervisor.StartInfo };

        bool started;
        try
        {
            started = process.Start();
        }
        catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            throw new InvalidOperationException($"Could not start {fileName}: {exception.Message}", exception);
        }

        if (!started)
        {
            throw new InvalidOperationException($"Could not start {fileName}.");
        }

        Stopwatch stopwatch = Stopwatch.StartNew();
        Task<string> standardOutput = CaptureStandardOutputAsync(process, standardOutputFile);
        Task<string> standardError = process.StandardError.ReadToEndAsync();
        Task? input = standardInput is null ? null : WriteStandardInputAsync(process, standardInput);
        bool exited;
        try
        {
            // Both streams drain concurrently while exit and capture share one deadline.
            // Once the direct child exits, preserve the shorter output-capture allowance.
            exited = process.WaitForExit(processTimeoutMilliseconds);
        }
        catch
        {
            KillAndWaitForExit(process, supervisor, postKillExitTimeoutMilliseconds);
            throw;
        }

        if (!exited)
        {
            KillAndWaitForExit(process, supervisor, postKillExitTimeoutMilliseconds);
            supervisor.EnsureCleanupSucceeded(fileName);
            WaitForOutput(standardOutput, standardError, outputCaptureTimeoutMilliseconds, fileName, input);
            string diagnostic = string.IsNullOrWhiteSpace(standardError.Result)
                ? standardOutput.Result
                : standardError.Result;
            throw new TimeoutException(
                $"{fileName} exceeded the {processTimeoutMilliseconds} ms timeout.{Environment.NewLine}"
                    + $"Arguments: {arguments}{Environment.NewLine}{diagnostic}");
        }

        supervisor.EnsureCleanupSucceeded(fileName);

        int remainingMilliseconds = (int)Math.Min(
            outputCaptureTimeoutMilliseconds,
            Math.Max(0, processTimeoutMilliseconds - stopwatch.ElapsedMilliseconds));
        WaitForOutput(standardOutput, standardError, remainingMilliseconds, fileName, input);
        return new PackageTestProcessResult(process.ExitCode, standardOutput.Result, standardError.Result);
    }

    private static async Task<string> CaptureStandardOutputAsync(Process process, string? destination)
    {
        if (destination is null)
        {
            return await process.StandardOutput.ReadToEndAsync().ConfigureAwait(false);
        }
        using FileStream output = File.Create(destination);
        await process.StandardOutput.BaseStream.CopyToAsync(output).ConfigureAwait(false);
        return string.Empty;
    }

    /// <summary>
    /// Writes the whole input, treating a broken pipe as end of input. A child may exit, or be
    /// killed at the deadline, before it reads everything; its exit code, stderr or timeout
    /// diagnostic must then remain the reported outcome rather than an <see cref="IOException"/>.
    /// </summary>
    private static async Task WriteStandardInputAsync(Process process, string value)
    {
        try
        {
            await process.StandardInput.WriteAsync(value).ConfigureAwait(false);
        }
        catch (IOException)
        {
            // The reader closed its end (EPIPE on Unix, ERROR_NO_DATA on Windows).
        }
        finally
        {
            CloseStandardInput(process);
        }
    }

    /// <summary>Closes stdin; buffered input that can no longer reach a closed reader is discarded.</summary>
    private static void CloseStandardInput(Process process)
    {
        try
        {
            process.StandardInput.Close();
        }
        catch (IOException)
        {
            // Flushing the remaining buffer hit the same broken pipe; the writer is disposed anyway.
        }
    }

    /// <summary>Requests termination and waits only for the configured cleanup interval.</summary>
    private static void KillAndWaitForExit(Process process, PackageTestProcessSupervisor supervisor, int timeoutMilliseconds)
    {
        if (supervisor.IsContained)
        {
            supervisor.RequestTermination();
        }
        else
        {
            TryKill(process);
        }
        if (!process.WaitForExit(timeoutMilliseconds))
        {
            TryKill(process);
            throw new TimeoutException(
                $"{process.StartInfo.FileName} did not exit within {timeoutMilliseconds} ms after termination was requested.");
        }
    }

    private static void TryKill(Process process)
    {
        try
        {
            process.Kill(entireProcessTree: true);
        }
        catch (InvalidOperationException)
        {
            // The process exited between the timeout and the termination request.
        }
        catch (System.ComponentModel.Win32Exception) when (process.HasExited)
        {
            // The process exited while the operating system was handling the termination request.
        }
    }

    private static void WaitForOutput(
        Task<string> standardOutput,
        Task<string> standardError,
        int timeoutMilliseconds,
        string fileName,
        Task? standardInput = null)
    {
        Task[] captures = standardInput is null ? [standardOutput, standardError] : [standardOutput, standardError, standardInput];
        if (!Task.WaitAll(captures, timeoutMilliseconds))
        {
            throw new TimeoutException(
                $"{fileName} output capture did not complete within {timeoutMilliseconds} ms.");
        }
    }
}
