using InflueConnect.SharedKernel.SeedWork;

namespace InflueConnect.Accounts.Contracts.Events;

public sealed record EmailConfirmed(Guid AccountId) : IntegrationEvent(Type)
{
    public const string Type = "contas.email_confirmado.v1";
}
