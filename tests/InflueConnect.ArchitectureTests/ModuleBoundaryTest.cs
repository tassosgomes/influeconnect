using ArchUnitNET.xUnitV3;
using Xunit;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using static InflueConnect.ArchitectureTests.ProjectArchitecture;

namespace InflueConnect.ArchitectureTests;

public sealed class ModuleBoundaryTest
{
    public static TheoryData<string, string> ModulePairs()
    {
        var data = new TheoryData<string, string>();
        foreach (var source in Modules)
        {
            foreach (var target in Modules)
            {
                if (!string.Equals(source, target, StringComparison.Ordinal))
                {
                    data.Add(source, target);
                }
            }
        }

        return data;
    }

    [Theory(DisplayName = nameof(ModuleNeverReferencesInternalsOfAnotherModule))]
    [MemberData(nameof(ModulePairs))]
    [Trait("Architecture", "Modules - Isolation")]
    public void ModuleNeverReferencesInternalsOfAnotherModule(string sourceModule, string targetModule)
        => Types().That().Are(ModuleAllTypes(sourceModule))
            .Should().NotDependOnAny(ModuleInternalTypes(targetModule))
            .Because($"module '{sourceModule}' may communicate with '{targetModule}' only through '{targetModule}.Contracts' or integration events")
            .Check(Architecture);
}
