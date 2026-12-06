namespace InflueConnect.Accounts.Domain.Entities;

public sealed record TermsVersion(string Version, DateTimeOffset PublishedAt, string Path, bool IsCurrent);
