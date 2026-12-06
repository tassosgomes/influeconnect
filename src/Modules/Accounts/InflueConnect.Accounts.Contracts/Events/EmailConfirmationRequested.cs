using InflueConnect.SharedKernel.SeedWork;

namespace InflueConnect.Accounts.Contracts.Events;

public sealed record EmailConfirmationRequested(Guid AccountId) : IntegrationEvent(Type)
{
    public const string Type = "contas.confirmacao_email_solicitada.v1";
}
