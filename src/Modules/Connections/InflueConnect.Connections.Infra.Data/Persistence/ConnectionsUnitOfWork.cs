using InflueConnect.Connections.Domain.SeedWork;
using InflueConnect.Infra.Persistence.UnitOfWork;

namespace InflueConnect.Connections.Infra.Data.Persistence;

public sealed class ConnectionsUnitOfWork(ConnectionsDbContext dbContext)
    : ModuleUnitOfWork<ConnectionsDbContext>(dbContext), IConnectionsUnitOfWork;
