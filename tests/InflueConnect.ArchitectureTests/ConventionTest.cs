using ArchUnitNET.xUnitV3;
using InflueConnect.SharedKernel.Application;
using Xunit;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using static InflueConnect.ArchitectureTests.ProjectArchitecture;

namespace InflueConnect.ArchitectureTests;

public sealed class ConventionTest
{
    [Fact(DisplayName = nameof(UseCasesAreSealedAndLiveInUseCasesNamespace))]
    [Trait("Architecture", "Conventions")]
    public void UseCasesAreSealedAndLiveInUseCasesNamespace()
        => Classes().That().ImplementInterface(typeof(IUseCase<,>)).Or().ImplementInterface(typeof(IUseCase<>))
            .Should().BeSealed()
            .AndShould().Be(UseCases)
            // Phase 0 contains no business use cases yet; remove once CAP-001 adds the first use case.
            .WithoutRequiringPositiveResults()
            .Check(Architecture);

    [Fact(DisplayName = nameof(NoMediatR))]
    [Trait("Architecture", "Conventions")]
    public void NoMediatR()
        => Types().That().Are(AllSourceTypes)
            .Should().NotDependOnAny(MediatR)
            .Check(Architecture);

    [Fact(DisplayName = nameof(EndpointsDoNotUsePersistencePorts))]
    [Trait("Architecture", "Conventions")]
    public void EndpointsDoNotUsePersistencePorts()
        => Types().That().Are(Endpoints)
            .Should().NotDependOnAny(PersistencePorts)
            // Phase 0 contains no business endpoints yet; remove once CAP-001 adds the first endpoint.
            .WithoutRequiringPositiveResults()
            .Check(Architecture);

    [Fact(DisplayName = nameof(HttpContractsDoNotExposeDomainEntities))]
    [Trait("Architecture", "Conventions")]
    public void HttpContractsDoNotExposeDomainEntities()
        => Types().That().Are(ApiContracts)
            .Should().NotDependOnAny(DomainEntities)
            .AndShould().NotDependOnAny(SharedKernelEntities)
            .Check(Architecture);
}
