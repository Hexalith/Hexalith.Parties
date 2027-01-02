namespace Hexalith.Parties.Ci.Tests;

/// <summary>Describes one project evaluation included in a parallel MSBuild batch.</summary>
/// <param name="Key">Unique case identifier used to retrieve the evaluated result.</param>
/// <param name="ProjectPath">Absolute path to the project file containing the batch capture target.</param>
/// <param name="GlobalProperties">Optional MSBuild global properties passed to this project evaluation.</param>
internal sealed record MsbuildBatchCase(
    string Key,
    string ProjectPath,
    IReadOnlyDictionary<string, string>? GlobalProperties = null);
