using System.Diagnostics;
using System.Xml.Linq;

using Hexalith.Parties.PackageTests;

namespace Hexalith.Parties.Ci.Tests;

/// <summary>Evaluates many synthetic MSBuild projects in parallel within one MSBuild invocation.</summary>
internal static class MsbuildBatchEvaluator
{
    private const string CaptureTargetName = "_CaptureBatchEvaluation";

    /// <summary>Appends a capture target to a synthetic MSBuild project root.</summary>
    internal static void AppendCaptureTarget(
        XElement projectRoot,
        IReadOnlyList<string> propertyNames,
        string? dependsOnTarget = null,
        IReadOnlyList<(string ItemType, string? IdentityFilter, string MetadataName)>? itemCaptures = null)
    {
        ArgumentNullException.ThrowIfNull(projectRoot);
        ArgumentNullException.ThrowIfNull(propertyNames);

        XElement target = new("Target", new XAttribute("Name", CaptureTargetName));
        if (!string.IsNullOrWhiteSpace(dependsOnTarget))
        {
            target.Add(new XAttribute("DependsOnTargets", dependsOnTarget));
        }

        XElement linesGroup = new("ItemGroup");
        foreach (string propertyName in propertyNames)
        {
            linesGroup.Add(new XElement(
                "_BatchOutLine",
                new XAttribute("Include", $"P:{propertyName}=$([System.Uri]::EscapeDataString('$({propertyName})'))")));
        }

        target.Add(linesGroup);
        target.Add(new XElement(
            "WriteLinesToFile",
            new XAttribute("File", "$(_BatchOutputFile)"),
            new XAttribute("Overwrite", "true"),
            new XAttribute("Lines", "@(_BatchOutLine)")));

        if (itemCaptures is not null)
        {
            for (int index = 0; index < itemCaptures.Count; index++)
            {
                (string itemType, string? identityFilter, string metadataName) = itemCaptures[index];
                string itemName = $"_BatchCapturedItem{index}";
                XElement captureItem = new(itemName, new XAttribute("Include", $"@({itemType})"));
                if (!string.IsNullOrWhiteSpace(identityFilter))
                {
                    captureItem.Add(new XAttribute("Condition", $"'%(Identity)' == '{identityFilter}'"));
                }

                target.Add(new XElement("ItemGroup", captureItem));
                target.Add(new XElement(
                    "WriteLinesToFile",
                    new XAttribute("File", "$(_BatchOutputFile)"),
                    new XAttribute("Overwrite", "false"),
                    new XAttribute("Lines", $"@({itemName}->'I:{itemType}:%(Identity)=%({metadataName})')"),
                    new XAttribute("Condition", $"'@({itemName})' != ''")));
            }
        }

        projectRoot.Add(target);
    }

    /// <summary>Executes all batch cases in parallel using one MSBuild process and returns parsed results.</summary>
    internal static IReadOnlyDictionary<string, MsbuildBatchEvaluationResult> EvaluateBatch(
        string workspace,
        IReadOnlyList<MsbuildBatchCase> cases,
        IReadOnlyCollection<string>? removedEnvironment = null,
        int timeoutMilliseconds = 120_000)
    {
        ArgumentNullException.ThrowIfNull(cases);
        if (cases.Count == 0)
        {
            return new Dictionary<string, MsbuildBatchEvaluationResult>(StringComparer.Ordinal);
        }

        string outputsDir = Path.Combine(workspace, "_batch_outputs");
        Directory.CreateDirectory(outputsDir);
        string[] outputFiles = new string[cases.Count];
        XElement itemGroup = new("ItemGroup");
        for (int index = 0; index < cases.Count; index++)
        {
            MsbuildBatchCase batchCase = cases[index];
            string outputFile = Path.Combine(outputsDir, $"case-{index}.txt");
            outputFiles[index] = outputFile;
            List<string> props = [$"_BatchOutputFile={EscapePropertyValue(outputFile)}"];
            if (batchCase.GlobalProperties is not null)
            {
                foreach ((string name, string value) in batchCase.GlobalProperties)
                {
                    props.Add($"{name}={EscapePropertyValue(value)}");
                }
            }

            itemGroup.Add(new XElement(
                "_BatchCase",
                new XAttribute("Include", batchCase.ProjectPath),
                new XAttribute("Properties", string.Join(';', props))));
        }

        string driverPath = Path.Combine(workspace, "_batch_driver.proj");
        new XDocument(
            new XElement(
                "Project",
                itemGroup,
                new XElement(
                    "Target",
                    new XAttribute("Name", "EvaluateAll"),
                    new XElement(
                        "MSBuild",
                        new XAttribute("Projects", "@(_BatchCase)"),
                        new XAttribute("Targets", CaptureTargetName),
                        new XAttribute("BuildInParallel", "true")))))
            .Save(driverPath);

        var start = new ProcessStartInfo("dotnet");
        foreach (string argument in new[] { "msbuild", driverPath, "-nologo", "-m", "-nr:false", "-target:EvaluateAll" })
        {
            start.ArgumentList.Add(argument);
        }

        if (removedEnvironment is not null)
        {
            HashSet<string> excluded = new(removedEnvironment, StringComparer.OrdinalIgnoreCase);
            foreach (string key in start.Environment.Keys.Where(excluded.Contains).ToArray())
            {
                start.Environment.Remove(key);
            }
        }

        PackageTestProcessResult result = PackageTestProcess.Run(start, workspace, timeoutMilliseconds);
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException($"MSBuild batch evaluation failed with exit code {result.ExitCode}:{Environment.NewLine}{result.Diagnostic}");
        }

        Dictionary<string, MsbuildBatchEvaluationResult> results = new(cases.Count, StringComparer.Ordinal);
        for (int index = 0; index < cases.Count; index++)
        {
            results.Add(cases[index].Key, ParseOutputFile(outputFiles[index]));
        }

        return results;
    }

    private static string EscapePropertyValue(string value)
        => value.Replace("%", "%25", StringComparison.Ordinal)
            .Replace(";", "%3B", StringComparison.Ordinal)
            .Replace(",", "%2C", StringComparison.Ordinal)
            .Replace("=", "%3D", StringComparison.Ordinal);

    private static MsbuildBatchEvaluationResult ParseOutputFile(string outputFile)
    {
        Dictionary<string, string> properties = new(StringComparer.Ordinal);
        Dictionary<string, List<(string Identity, string Value)>> items = new(StringComparer.Ordinal);
        foreach (string line in File.ReadAllLines(outputFile))
        {
            if (line.StartsWith("P:", StringComparison.Ordinal))
            {
                int eq = line.IndexOf('=', 2);
                if (eq > 2)
                {
                    string name = line[2..eq];
                    string value = Uri.UnescapeDataString(line[(eq + 1)..]);
                    properties[name] = value;
                }
            }
            else if (line.StartsWith("I:", StringComparison.Ordinal))
            {
                int secondColon = line.IndexOf(':', 2);
                int eq = secondColon > 2 ? line.IndexOf('=', secondColon + 1) : -1;
                if (eq > secondColon)
                {
                    string itemType = line[2..secondColon];
                    string identity = line[(secondColon + 1)..eq];
                    string value = line[(eq + 1)..];
                    if (!items.TryGetValue(itemType, out List<(string Identity, string Value)>? list))
                    {
                        list = [];
                        items[itemType] = list;
                    }

                    list.Add((identity, value));
                }
            }
        }

        return new MsbuildBatchEvaluationResult(
            properties,
            items.ToDictionary(
                static pair => pair.Key,
                static pair => (IReadOnlyList<(string Identity, string Value)>)pair.Value,
                StringComparer.Ordinal));
    }
}
