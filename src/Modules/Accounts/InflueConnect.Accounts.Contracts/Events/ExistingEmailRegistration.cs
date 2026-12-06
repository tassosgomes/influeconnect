using InflueConnect.SharedKernel.SeedWork;

namespace InflueConnect.Accounts.Contracts.Events;

public sealed record ExistingEmailRegistration(Guid AccountId) : IntegrationEvent(Type)
{
    public const string Type = "contas.cadastro_com_email_existente.v1";
}
