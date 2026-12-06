using InflueConnect.SharedKernel.SeedWork;

namespace InflueConnect.Accounts.Contracts.Events;

public sealed record AccountSuspended(Guid AccountId) : IntegrationEvent(Type)
{
    public const string Type = "contas.conta_suspensa.v1";
}
