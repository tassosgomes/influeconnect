namespace InflueConnect.Accounts.Api.ApiModels.Responses;

public sealed record CurrentTermsResponse(string Version, DateTimeOffset PublishedAt, Uri Url);
