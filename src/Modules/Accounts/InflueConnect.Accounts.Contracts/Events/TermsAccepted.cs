using InflueConnect.SharedKernel.SeedWork;

namespace InflueConnect.Accounts.Contracts.Events;

public sealed record TermsAccepted(Guid AccountId, string Version) : IntegrationEvent(Type)
{
    public const string Type = "contas.termos_aceitos.v1";
}
