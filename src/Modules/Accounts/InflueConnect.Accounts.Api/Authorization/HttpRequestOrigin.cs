using InflueConnect.Accounts.Application.Interfaces;
using Microsoft.AspNetCore.Http;

namespace InflueConnect.Accounts.Api.Authorization;

internal sealed class HttpRequestOrigin(IHttpContextAccessor accessor) : IRequestOrigin
{
    public string Address => accessor.HttpContext is { } context
        ? AccountsTraffic.OriginOf(context.Connection)
        : AccountsTraffic.UnknownOrigin;
}
