using InflueConnect.Engagements.Domain.SeedWork;
using InflueConnect.Infra.Persistence.UnitOfWork;

namespace InflueConnect.Engagements.Infra.Data.Persistence;

public sealed class EngagementsUnitOfWork(EngagementsDbContext dbContext)
    : ModuleUnitOfWork<EngagementsDbContext>(dbContext), IEngagementsUnitOfWork;
