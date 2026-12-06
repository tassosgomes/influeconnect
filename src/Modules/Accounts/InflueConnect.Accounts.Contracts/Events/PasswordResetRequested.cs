using InflueConnect.SharedKernel.SeedWork;

namespace InflueConnect.Accounts.Contracts.Events;

public sealed record PasswordResetRequested(Guid AccountId) : IntegrationEvent(Type)
{
    public const string Type = "contas.recuperacao_senha_solicitada.v1";
}
