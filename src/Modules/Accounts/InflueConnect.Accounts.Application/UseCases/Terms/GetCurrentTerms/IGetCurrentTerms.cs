namespace InflueConnect.Accounts.Application.UseCases.Terms.GetCurrentTerms;

public interface IGetCurrentTerms
{
    Task<CurrentTermsOutput> ExecuteAsync(CancellationToken cancellationToken);
}
