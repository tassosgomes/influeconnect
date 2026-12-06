using Microsoft.AspNetCore.Mvc;

namespace InflueConnect.Accounts.Api.ApiModels;

internal sealed record AdminAccountQuery(
    [FromQuery(Name = "_page")] int? Page,
    [FromQuery(Name = "_size")] int? Size,
    [FromQuery(Name = "role")] string? Role,
    [FromQuery(Name = "status")] string? Status,
    [FromQuery(Name = "email")] string? Email);
