using InflueConnect.SharedKernel.Exceptions;

namespace InflueConnect.Accounts.Domain.ValueObjects;

public sealed record TargetRegion
{
    public const int StateCodeLength = 2;
    public const int MunicipalityCodeLength = 7;

    public string Scope { get; }
    public string? StateCode { get; }
    public string? MunicipalityCode { get; }

    private TargetRegion(string scope, string? stateCode, string? municipalityCode)
        => (Scope, StateCode, MunicipalityCode) = (scope, stateCode, municipalityCode);

    public static TargetRegion Create(string? scope, string? stateCode, string? municipalityCode)
    {
        var valid = scope switch
        {
            "national" => stateCode is null && municipalityCode is null,
            "state" => IsStateCode(stateCode) && municipalityCode is null,
            "municipality" => IsStateCode(stateCode) && IsMunicipalityCode(municipalityCode),
            _ => false
        };

        return valid
            ? new TargetRegion(scope!, stateCode, municipalityCode)
            : throw new EntityValidationException("ACCOUNTS_REGION_INVALID", "Select a valid target region.");
    }

    private static bool IsStateCode(string? code)
        => code is { Length: StateCodeLength } && code.All(char.IsAsciiLetterUpper);

    private static bool IsMunicipalityCode(string? code)
        => code is { Length: MunicipalityCodeLength } && code.All(char.IsAsciiDigit);
}
