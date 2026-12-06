namespace InflueConnect.Creators.Contracts;

public interface ICreatorsModuleContract
{
    /// <summary>Returns the label for a valid UF or a municipality in that UF.</summary>
    Task<string?> GetRegionLabelAsync(string stateCode, string? municipalityCode, CancellationToken cancellationToken);
}
