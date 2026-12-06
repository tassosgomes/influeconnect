using System.Text.Json.Serialization;
using InflueConnect.Accounts.Application.Common;

namespace InflueConnect.Accounts.Application.UseCases.Accounts.GetCurrentAccount;

public sealed record CurrentAccountOutput(
    Guid Id, string Role, string Name, string Email, bool EmailConfirmed,
    IReadOnlyList<string> LoginMethods, CurrentTermsStatus Terms, DateTimeOffset CreatedAt,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] AdvertiserProfileOutput? AdvertiserProfile);
