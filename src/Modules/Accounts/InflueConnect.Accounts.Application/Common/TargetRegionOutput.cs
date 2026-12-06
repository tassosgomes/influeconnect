using System.Text.Json.Serialization;

namespace InflueConnect.Accounts.Application.Common;

public sealed record TargetRegionOutput(
    string Scope,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? StateCode,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? MunicipalityCode,
    string Label);
