using ArchUnitNET.xUnitV3;
using Xunit;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using static InflueConnect.ArchitectureTests.ProjectArchitecture;

namespace InflueConnect.ArchitectureTests;

public sealed class LayerDependencyTest
{
    public static TheoryData<string> ModuleNames()
    {
        var data = new TheoryData<string>();
        foreach (var module in Modules)
        {
            data.Add(module);
        }

        return data;
    }

    [Fact(DisplayName = nameof(SharedKernelDependsOnNoModuleNorFramework))]
    [Trait("Architecture", "Layers - Dependencies")]
    public void SharedKernelDependsOnNoModuleNorFramework()
        => Types().That().Are(SharedKernelLayer)
            .Should().NotDependOnAny(AllModulesLayer)
            .AndShould().NotDependOnAny(EntityFrameworkCore)
            .AndShould().NotDependOnAny(AspNetCore)
            .AndShould().NotDependOnAny(RabbitMqClient)
            .Check(Architecture);

    [Fact(DisplayName = nameof(HttpInfrastructureDependsOnNoModuleOrHost))]
    [Trait("Architecture", "Layers - Dependencies")]
    public void HttpInfrastructureDependsOnNoModuleOrHost()
        => Types().That().Are(InfraHttpLayer)
            .Should().NotDependOnAny(AllModulesLayer)
            .AndShould().NotDependOnAny(ApiHostLayer)
            .AndShould().NotDependOnAny(WorkerHostLayer)
            .AndShould().NotDependOnAny(EntityFrameworkCore)
            .Check(Architecture);

    [Theory(DisplayName = nameof(ModuleDomainDependsOnNoOtherLayerNorFramework))]
    [MemberData(nameof(ModuleNames))]
    [Trait("Architecture", "Layers - Dependencies")]
    public void ModuleDomainDependsOnNoOtherLayerNorFramework(string module)
        => Types().That().Are(ModuleDomainLayer(module))
            .Should().NotDependOnAny(ModuleApplicationLayer(module))
            .AndShould().NotDependOnAny(ModuleInfraLayer(module))
            .AndShould().NotDependOnAny(ModuleApiLayer(module))
            .AndShould().NotDependOnAny(EntityFrameworkCore)
            .AndShould().NotDependOnAny(AspNetCore)
            .Check(Architecture);

    [Theory(DisplayName = nameof(ModuleApplicationDependsOnlyOnDomainAndContracts))]
    [MemberData(nameof(ModuleNames))]
    [Trait("Architecture", "Layers - Dependencies")]
    public void ModuleApplicationDependsOnlyOnDomainAndContracts(string module)
        => Types().That().Are(ModuleApplicationLayer(module))
            .Should().NotDependOnAny(ModuleInfraLayer(module))
            .AndShould().NotDependOnAny(ModuleApiLayer(module))
            .AndShould().NotDependOnAny(EntityFrameworkCore)
            .AndShould().NotDependOnAny(AspNetCore)
            .AndShould().NotDependOnAny(RabbitMqClient)
            .Check(Architecture);

    [Theory(DisplayName = nameof(ModuleInfraDoesNotUseApiNorUseCases))]
    [MemberData(nameof(ModuleNames))]
    [Trait("Architecture", "Layers - Dependencies")]
    public void ModuleInfraDoesNotUseApiNorUseCases(string module)
        => Types().That().Are(ModuleInfraLayer(module))
            .Should().NotDependOnAny(ModuleApiLayer(module))
            .AndShould().NotDependOnAny(UseCases)
            .Check(Architecture);

    [Theory(DisplayName = nameof(ModuleContractsContainNoEntitiesOrFramework))]
    [MemberData(nameof(ModuleNames))]
    [Trait("Architecture", "Layers - Dependencies")]
    public void ModuleContractsContainNoEntitiesOrFramework(string module)
        => Types().That().Are(ModuleContractsLayer(module))
            .Should().NotDependOnAny(ModuleDomainLayer(module))
            .AndShould().NotDependOnAny(ModuleApplicationLayer(module))
            .AndShould().NotDependOnAny(ModuleInfraLayer(module))
            .AndShould().NotDependOnAny(ModuleApiLayer(module))
            .AndShould().NotDependOnAny(EntityFrameworkCore)
            .AndShould().NotDependOnAny(AspNetCore)
            .AndShould().NotDependOnAny(SharedKernelEntities)
            .Check(Architecture);

    [Fact(DisplayName = nameof(OnlyModuleCompositionRootUsesInfra))]
    [Trait("Architecture", "Layers - Dependencies")]
    public void OnlyModuleCompositionRootUsesInfra()
        => Types().That().Are(AllModulesLayer).And().ResideInNamespaceMatching(@"\.Api(\.|$)")
            .And().DoNotResideInNamespaceMatching(@"\.Api\.Extensions(\.|$)")
            .Should().NotDependOnAny(Types().That().Are(AllModulesLayer).And().ResideInNamespaceMatching(@"\.Infra(\.|$)"))
            .AndShould().NotDependOnAny(EntityFrameworkCore)
            .Check(Architecture);

    [Theory(DisplayName = nameof(HostsReferenceOnlyModuleApiLayers))]
    [MemberData(nameof(ModuleNames))]
    [Trait("Architecture", "Layers - Dependencies")]
    public void HostsReferenceOnlyModuleApiLayers(string module)
        => Types().That().Are(ApiHostLayer).Or().Are(WorkerHostLayer)
            .Should().NotDependOnAny(ModuleDomainLayer(module))
            .AndShould().NotDependOnAny(ModuleApplicationLayer(module))
            .AndShould().NotDependOnAny(ModuleInfraLayer(module))
            .Check(Architecture);
}
