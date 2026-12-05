using InflueConnect.Reputation.Domain.SeedWork;
using InflueConnect.Infra.Persistence.UnitOfWork;

namespace InflueConnect.Reputation.Infra.Data.Persistence;

public sealed class ReputationUnitOfWork(ReputationDbContext dbContext)
    : ModuleUnitOfWork<ReputationDbContext>(dbContext), IReputationUnitOfWork;
