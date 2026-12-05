using InflueConnect.Billing.Domain.SeedWork;
using InflueConnect.Infra.Persistence.UnitOfWork;

namespace InflueConnect.Billing.Infra.Data.Persistence;

public sealed class BillingUnitOfWork(BillingDbContext dbContext)
    : ModuleUnitOfWork<BillingDbContext>(dbContext), IBillingUnitOfWork;
