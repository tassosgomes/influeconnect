using InflueConnect.Accounts.Api.Extensions;
using InflueConnect.SharedKernel.Results;

namespace InflueConnect.Worker.Extensions;

internal static class AdminProvisioningExtensions
{
    public static bool IsAdminProvisioning(this string[] args) => args is ["provision-admin", ..];

    public static async Task<int> ProvisionAdminAsync(this WebApplication app, string[] args)
    {
        (string Email, string Name)? input = args switch
        {
            ["provision-admin", "--email", var email, "--name", var name] => (email, name),
            ["provision-admin", "--name", var name, "--email", var email] => (email, name),
            _ => null
        };
        if (input is not { } admin)
        {
            Console.Error.WriteLine("Usage: provision-admin --email <email> --name <name>");
            return 2;
        }

        var result = await app.Services.ProvisionAdministratorAsync(admin.Email, admin.Name, app.Lifetime.ApplicationStopping);
        if (!result.IsSuccess)
        {
            Console.Error.WriteLine("Administrator provisioning rejected ({0}). {1}", result.Error.Code, result.Error.Message);
            return result.Error.Type == ErrorType.Validation ? 2 : 1;
        }

        Console.WriteLine("Administrator provisioned. The password setup email is queued.");
        return 0;
    }
}
