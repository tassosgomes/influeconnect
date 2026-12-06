using InflueConnect.SharedKernel.SeedWork;

namespace InflueConnect.Accounts.Contracts.Events;

public sealed record AccountReactivated(Guid AccountId) : IntegrationEvent(Type)
{
    public const string Type = "contas.conta_reativada.v1";
}
