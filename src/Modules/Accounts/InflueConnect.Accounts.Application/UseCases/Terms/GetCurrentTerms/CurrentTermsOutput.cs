namespace InflueConnect.Accounts.Application.UseCases.Terms.GetCurrentTerms;

public sealed record CurrentTermsOutput(string Version, DateTimeOffset PublishedAt, string Path);
