using InflueConnect.Accounts.Domain.Repositories;

namespace InflueConnect.Accounts.Application.UseCases.Terms.GetCurrentTerms;

public sealed class GetCurrentTerms(ITermsVersions termsVersions) : IGetCurrentTerms
{
    public async Task<CurrentTermsOutput> ExecuteAsync(CancellationToken cancellationToken)
    {
        var terms = await termsVersions.GetCurrentAsync(cancellationToken);
        return new(terms.Version, terms.PublishedAt, terms.Path);
    }
}
