using InflueConnect.Verification.Domain.SeedWork;
using InflueConnect.Infra.Persistence.UnitOfWork;

namespace InflueConnect.Verification.Infra.Data.Persistence;

public sealed class VerificationUnitOfWork(VerificationDbContext dbContext)
    : ModuleUnitOfWork<VerificationDbContext>(dbContext), IVerificationUnitOfWork;
