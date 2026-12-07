namespace InflueConnect.Creators.Application.UseCases.Showcases.Common;

public sealed record LinkedNetworkOutput(string Network, string Handle, int DeclaredFollowers, DateTimeOffset UpdatedAt);
