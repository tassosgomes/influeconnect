namespace InflueConnect.Accounts.Application.UseCases.Accounts.AcceptTerms;

public sealed record AcceptTermsInput(Guid AccountId, AcceptTermsRequest Request);
