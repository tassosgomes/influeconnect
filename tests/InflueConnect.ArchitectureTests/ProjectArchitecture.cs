using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using ArchUnitNET.Loader;
using InflueConnect.Accounts.Api.Extensions;
using InflueConnect.Accounts.Application;
using InflueConnect.Accounts.Contracts;
using InflueConnect.Accounts.Domain;
using InflueConnect.Accounts.Infra.Data.Persistence;
using InflueConnect.Accounts.Infra.Email.Delivery;
using InflueConnect.Accounts.Infra.Google.Validation;
using InflueConnect.Billing.Api.Extensions;
using InflueConnect.Billing.Application;
using InflueConnect.Billing.Contracts;
using InflueConnect.Billing.Domain;
using InflueConnect.Billing.Infra.Data.Persistence;
using InflueConnect.Connections.Api.Extensions;
using InflueConnect.Connections.Application;
using InflueConnect.Connections.Contracts;
using InflueConnect.Connections.Domain;
using InflueConnect.Connections.Infra.Data.Persistence;
using InflueConnect.Creators.Api.Extensions;
using InflueConnect.Creators.Application;
using InflueConnect.Creators.Contracts;
using InflueConnect.Creators.Domain;
using InflueConnect.Creators.Infra.Data.Persistence;
using InflueConnect.Creators.Infra.Photos;
using InflueConnect.Infra.Storage;
using InflueConnect.Discovery.Api.Extensions;
using InflueConnect.Discovery.Application;
using InflueConnect.Discovery.Contracts;
using InflueConnect.Discovery.Domain;
using InflueConnect.Discovery.Infra.Data.Persistence;
using InflueConnect.Engagements.Api.Extensions;
using InflueConnect.Engagements.Application;
using InflueConnect.Engagements.Contracts;
using InflueConnect.Engagements.Domain;
using InflueConnect.Engagements.Infra.Data.Persistence;
using InflueConnect.Escrow.Api.Extensions;
using InflueConnect.Escrow.Application;
using InflueConnect.Escrow.Contracts;
using InflueConnect.Escrow.Domain;
using InflueConnect.Escrow.Infra.Data.Persistence;
using InflueConnect.Infra.Http.Responses;
using InflueConnect.Infra.Observability.Extensions;
using InflueConnect.Infra.Persistence.Persistence;
using InflueConnect.Reputation.Api.Extensions;
using InflueConnect.Reputation.Application;
using InflueConnect.Reputation.Contracts;
using InflueConnect.Reputation.Domain;
using InflueConnect.Reputation.Infra.Data.Persistence;
using InflueConnect.SharedKernel.SeedWork;
using InflueConnect.Verification.Api.Extensions;
using InflueConnect.Verification.Application;
using InflueConnect.Verification.Contracts;
using InflueConnect.Verification.Domain;
using InflueConnect.Verification.Infra.Data.Persistence;
using InflueConnect.Worker.Outbox;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using Assembly = System.Reflection.Assembly;

namespace InflueConnect.ArchitectureTests;

internal static class ProjectArchitecture
{
    public static readonly string[] Modules =
    [
        "Accounts",
        "Creators",
        "Verification",
        "Discovery",
        "Connections",
        "Engagements",
        "Billing",
        "Reputation",
        "Escrow"
    ];

    private static readonly Assembly SharedKernelAssembly = typeof(Entity).Assembly;
    private static readonly Assembly InfraHttpAssembly = typeof(ResultExtensions).Assembly;
    private static readonly Assembly InfraPersistenceAssembly = typeof(ModuleDbContext).Assembly;
    private static readonly Assembly InfraObservabilityAssembly = typeof(ObservabilityExtensions).Assembly;
    private static readonly Assembly ApiHostAssembly = typeof(Api.Extensions.PipelineExtensions).Assembly;
    private static readonly Assembly WorkerHostAssembly = typeof(OutboxDispatcherWorker).Assembly;

    private static readonly Assembly[] ModuleAssemblies =
    [
        // Accounts
        typeof(IAccountsModuleContract).Assembly,
        typeof(AccountsDomainAssembly).Assembly,
        typeof(AccountsApplicationAssembly).Assembly,
        typeof(AccountsDbContext).Assembly,
        typeof(FileAccountEmailSender).Assembly,
        typeof(GoogleIdTokenVerifier).Assembly,
        typeof(AccountsModuleExtensions).Assembly,
        // Creators
        typeof(ICreatorsModuleContract).Assembly,
        typeof(CreatorsDomainAssembly).Assembly,
        typeof(CreatorsApplicationAssembly).Assembly,
        typeof(CreatorsDbContext).Assembly,
        typeof(ShowcasePhotoProcessor).Assembly,
        typeof(CreatorsModuleExtensions).Assembly,
        // Verification
        typeof(IVerificationModuleContract).Assembly,
        typeof(VerificationDomainAssembly).Assembly,
        typeof(VerificationApplicationAssembly).Assembly,
        typeof(VerificationDbContext).Assembly,
        typeof(VerificationModuleExtensions).Assembly,
        // Discovery
        typeof(IDiscoveryModuleContract).Assembly,
        typeof(DiscoveryDomainAssembly).Assembly,
        typeof(DiscoveryApplicationAssembly).Assembly,
        typeof(DiscoveryDbContext).Assembly,
        typeof(DiscoveryModuleExtensions).Assembly,
        // Connections
        typeof(IConnectionsModuleContract).Assembly,
        typeof(ConnectionsDomainAssembly).Assembly,
        typeof(ConnectionsApplicationAssembly).Assembly,
        typeof(ConnectionsDbContext).Assembly,
        typeof(ConnectionsModuleExtensions).Assembly,
        // Engagements
        typeof(IEngagementsModuleContract).Assembly,
        typeof(EngagementsDomainAssembly).Assembly,
        typeof(EngagementsApplicationAssembly).Assembly,
        typeof(EngagementsDbContext).Assembly,
        typeof(EngagementsModuleExtensions).Assembly,
        // Billing
        typeof(IBillingModuleContract).Assembly,
        typeof(BillingDomainAssembly).Assembly,
        typeof(BillingApplicationAssembly).Assembly,
        typeof(BillingDbContext).Assembly,
        typeof(BillingModuleExtensions).Assembly,
        // Reputation
        typeof(IReputationModuleContract).Assembly,
        typeof(ReputationDomainAssembly).Assembly,
        typeof(ReputationApplicationAssembly).Assembly,
        typeof(ReputationDbContext).Assembly,
        typeof(ReputationModuleExtensions).Assembly,
        // Escrow
        typeof(IEscrowModuleContract).Assembly,
        typeof(EscrowDomainAssembly).Assembly,
        typeof(EscrowApplicationAssembly).Assembly,
        typeof(EscrowDbContext).Assembly,
        typeof(EscrowModuleExtensions).Assembly
    ];

    public static readonly Architecture Architecture = new ArchLoader()
        .LoadAssemblies(
            [
                SharedKernelAssembly,
                InfraHttpAssembly,
                typeof(S3ObjectStorage).Assembly,
                InfraPersistenceAssembly,
                InfraObservabilityAssembly,
                ApiHostAssembly,
                WorkerHostAssembly,
                .. ModuleAssemblies
            ])
        .Build();

    public static readonly IObjectProvider<IType> SharedKernelLayer =
        Types().That().ResideInAssembly(SharedKernelAssembly).As("SharedKernel");

    public static readonly IObjectProvider<IType> InfraHttpLayer =
        Types().That().ResideInAssembly(InfraHttpAssembly).As("HTTP infrastructure");

    public static readonly IObjectProvider<IType> AllModulesLayer =
        Types().That().ResideInNamespaceMatching($"^InflueConnect\\.({string.Join("|", Modules)})\\.").As("All modules");

    public static readonly IObjectProvider<IType> ApiHostLayer =
        Types().That().ResideInAssembly(ApiHostAssembly).As("Api host");

    public static readonly IObjectProvider<IType> WorkerHostLayer =
        Types().That().ResideInAssembly(WorkerHostAssembly).As("Worker host");

    public static readonly IObjectProvider<IType> AllSourceTypes =
        Types().That().HaveFullNameContaining("InflueConnect.").As("All solution types");

    public static IObjectProvider<IType> ModuleDomainLayer(string module)
        => Types().That().ResideInNamespaceMatching($"^InflueConnect\\.{module}\\.Domain(\\..+)?$")
            .As($"{module}.Domain");

    public static IObjectProvider<IType> ModuleApplicationLayer(string module)
        => Types().That().ResideInNamespaceMatching($"^InflueConnect\\.{module}\\.Application(\\..+)?$")
            .As($"{module}.Application");

    public static IObjectProvider<IType> ModuleInfraLayer(string module)
        => Types().That().ResideInNamespaceMatching($"^InflueConnect\\.{module}\\.Infra(\\..+)?$")
            .As($"{module}.Infra");

    public static IObjectProvider<IType> ModuleContractsLayer(string module)
        => Types().That().ResideInNamespaceMatching($"^InflueConnect\\.{module}\\.Contracts(\\..+)?$")
            .As($"{module}.Contracts");

    public static IObjectProvider<IType> ModuleApiLayer(string module)
        => Types().That().ResideInNamespaceMatching($"^InflueConnect\\.{module}\\.Api(\\..+)?$")
            .As($"{module}.Api");

    public static IObjectProvider<IType> ModuleApiExtensionsLayer(string module)
        => Types().That().ResideInNamespaceMatching($"^InflueConnect\\.{module}\\.Api\\.Extensions(\\..+)?$")
            .As($"{module}.Api.Extensions");

    public static IObjectProvider<IType> ModuleAllTypes(string module)
        => Types().That().ResideInNamespaceMatching($"^InflueConnect\\.{module}\\.")
            .As($"Module {module}");

    public static IObjectProvider<IType> ModuleInternalTypes(string module)
        => Types().That().ResideInNamespaceMatching($"^InflueConnect\\.{module}\\.(Domain|Application|Infra|Api)(\\..+)?$")
            .As($"{module} internals");

    public static readonly IObjectProvider<IType> UseCases =
        Types().That().HaveFullNameContaining(".Application.UseCases.").As("Use cases");

    public static readonly IObjectProvider<IType> Endpoints =
        Types().That().HaveFullNameContaining(".Api.Endpoints.").As("Endpoints");

    public static readonly IObjectProvider<IType> ApiContracts =
        Types().That().HaveFullNameContaining(".Api.ApiModels.").As("HTTP contracts");

    public static readonly IObjectProvider<IType> DomainEntities =
        Types().That().HaveFullNameContaining(".Domain.Entities.").As("Domain entities");

    public static readonly IObjectProvider<IType> PersistencePorts =
        Types().That().HaveFullNameContaining(".Domain.Repositories.")
            .Or().HaveFullNameContaining("IUnitOfWork")
            .As("Persistence ports");

    public static readonly IObjectProvider<IType> EntityFrameworkCore =
        Types(true).That().HaveFullNameContaining("Microsoft.EntityFrameworkCore").As("EF Core");

    public static readonly IObjectProvider<IType> AspNetCore =
        Types(true).That().HaveFullNameContaining("Microsoft.AspNetCore").As("ASP.NET Core");

    public static readonly IObjectProvider<IType> RabbitMqClient =
        Types(true).That().HaveFullNameContaining("RabbitMQ.Client").As("RabbitMQ.Client");

    public static readonly IObjectProvider<IType> MediatR =
        Types(true).That().HaveFullNameContaining("MediatR").As("MediatR");

    public static readonly IObjectProvider<IType> SharedKernelEntities =
        Types().That().AreAssignableTo(typeof(Entity)).As("Domain entities (Entity subclasses)");
}
