using System.Reflection;

using Hexalith.McpCli.Abstractions;
using Hexalith.McpCli.Core.Catalog;
using Hexalith.Parties.Contracts.Commands;

using Shouldly;

namespace Hexalith.Parties.Contracts.Tests;

/// <summary>Validates producer Contracts using the same catalog rules as the released McpCli tool.</summary>
public sealed class McpCliCatalogTests
{
    /// <summary>Requires every current operation and example to pass McpCli discovery and description lint.</summary>
    [Fact]
    public void CurrentContractsPassTheReleasedCatalog()
    {
        Assembly contracts = typeof(CreatePartyComposite).Assembly;
        CatalogSnapshot catalog = CatalogBuilder.Build([contracts]);

        catalog.Diagnostics.ShouldBeEmpty();
        ModuleDescriptor module = catalog.Modules.ShouldHaveSingleItem();
        module.Name.ShouldBe("parties");
        module.Operations.SelectMany(operation => operation.LintFindings.Select(finding => (operation.Name, finding)))
            .ShouldBeEmpty();

        Type[] declared = contracts.GetTypes()
            .Where(type => type.IsDefined(typeof(HexalithCommandAttribute)) || type.IsDefined(typeof(HexalithQueryAttribute)))
            .OrderBy(type => type.FullName, StringComparer.Ordinal)
            .ToArray();
        declared.ShouldNotBeEmpty();
        module.Operations.Select(operation => operation.ContractType).OrderBy(type => type.FullName, StringComparer.Ordinal)
            .ShouldBe(declared);
    }
}
