using System.Security.Cryptography;
using System.Text;

namespace InflueConnect.Accounts.Application.Common;

internal static class EmailConfirmationSecret
{
    public static string Create() => Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32));

    public static string Hash(string token)
        => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
