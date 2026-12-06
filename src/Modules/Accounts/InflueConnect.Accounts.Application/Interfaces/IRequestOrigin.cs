namespace InflueConnect.Accounts.Application.Interfaces;

/// <summary>Resolved network origin of the request being handled, already filtered by the trusted proxy chain.</summary>
public interface IRequestOrigin
{
    string Address { get; }
}
