using InflueConnect.Creators.Domain.SeedWork;
using InflueConnect.Infra.Persistence.UnitOfWork;

namespace InflueConnect.Creators.Infra.Data.Persistence;

public sealed class CreatorsUnitOfWork(CreatorsDbContext dbContext)
    : ModuleUnitOfWork<CreatorsDbContext>(dbContext), ICreatorsUnitOfWork;
