using Microsoft.IdentityModel.Protocols;

namespace InflueConnect.Accounts.Infra.Google.Validation;

public sealed class GoogleDocumentRetriever(IHttpClientFactory clients) : IDocumentRetriever
{
    public const string ClientName = "Accounts.Google";

    public async Task<string> GetDocumentAsync(string address, CancellationToken cancellationToken)
    {
        using var client = clients.CreateClient(ClientName);
        return await new HttpDocumentRetriever(client).GetDocumentAsync(address, cancellationToken);
    }
}
