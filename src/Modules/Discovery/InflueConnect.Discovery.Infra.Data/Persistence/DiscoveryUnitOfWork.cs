using InflueConnect.Discovery.Domain.SeedWork;
using InflueConnect.Infra.Persistence.UnitOfWork;

namespace InflueConnect.Discovery.Infra.Data.Persistence;

public sealed class DiscoveryUnitOfWork(DiscoveryDbContext dbContext)
    : ModuleUnitOfWork<DiscoveryDbContext>(dbContext), IDiscoveryUnitOfWork;
