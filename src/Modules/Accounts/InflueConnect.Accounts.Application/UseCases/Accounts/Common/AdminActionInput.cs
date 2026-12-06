namespace InflueConnect.Accounts.Application.UseCases.Accounts.Common;

public sealed record AdminActionInput(Guid AccountId, Guid ActorId, AdminActionRequest Request);
