using InflueConnect.SharedKernel.SeedWork;

namespace InflueConnect.Accounts.Contracts.Events;

public sealed record AccountCreated(Guid AccountId, string Role, string Method) : IntegrationEvent(Type)
{
    public const string Type = "contas.conta_criada.v1";
}
