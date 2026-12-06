using System.Text.Json.Serialization;
using InflueConnect.Accounts.Application.Common;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.Login;

public sealed record LoginOutput(
    string Type,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] SessionOutput? Session,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] MfaChallengeOutput? MfaChallenge);
