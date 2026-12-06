namespace InflueConnect.Accounts.Application.Common;

public sealed class AccountWebLinks(Uri baseUrl)
{
    public Uri ToWebUri(string path) => new(baseUrl, path);
}
