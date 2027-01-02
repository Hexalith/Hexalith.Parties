namespace Hexalith.Parties.Ci.Tests;

/// <summary>Holds the evaluated MSBuild properties and captured items for one batch case.</summary>
/// <param name="Properties">Evaluated property values keyed by property name.</param>
/// <param name="Items">Captured item identity/value pairs keyed by item type.</param>
internal sealed record MsbuildBatchEvaluationResult(
    IReadOnlyDictionary<string, string> Properties,
    IReadOnlyDictionary<string, IReadOnlyList<(string Identity, string Value)>> Items);
