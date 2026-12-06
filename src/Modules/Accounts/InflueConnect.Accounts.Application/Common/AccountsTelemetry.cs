using System.Diagnostics.Metrics;
using InflueConnect.SharedKernel.Observability;

namespace InflueConnect.Accounts.Application.Common;

internal static class AccountsTelemetry
{
    private static readonly Meter Meter = new(InflueConnectTelemetry.SourceName);
    public static readonly Counter<long> Signups = Meter.CreateCounter<long>("accounts.signups");
    public static readonly Counter<long> PasswordResets = Meter.CreateCounter<long>("accounts.password_resets");
    public static readonly Counter<long> Logins = Meter.CreateCounter<long>("accounts.logins");
    public static readonly Counter<long> EmailConfirmations = Meter.CreateCounter<long>("accounts.email_confirmations");

    public static void RecordLogin(string result)
        => Logins.Add(1, new KeyValuePair<string, object?>("result", result));
}
