using InflueConnect.Escrow.Domain.SeedWork;
using InflueConnect.Infra.Persistence.UnitOfWork;

namespace InflueConnect.Escrow.Infra.Data.Persistence;

public sealed class EscrowUnitOfWork(EscrowDbContext dbContext)
    : ModuleUnitOfWork<EscrowDbContext>(dbContext), IEscrowUnitOfWork;
