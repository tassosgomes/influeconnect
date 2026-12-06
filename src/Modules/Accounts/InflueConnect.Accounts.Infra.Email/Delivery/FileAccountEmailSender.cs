using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Infra.Email.Options;
using Microsoft.Extensions.Options;

namespace InflueConnect.Accounts.Infra.Email.Delivery;

public sealed class FileAccountEmailSender(IOptions<EmailOptions> options) : IAccountEmailSender
{
    public async Task SendAsync(AccountEmail email, CancellationToken cancellationToken)
    {
        var directory = options.Value.OutboxPath;
        Directory.CreateDirectory(directory);
        var destination = Path.Combine(directory, $"{email.EventId:N}.eml");
        var temporaryFile = Path.Combine(directory, $"{Guid.CreateVersion7():N}.tmp");
        try
        {
            var message = $"From: {options.Value.From}\nTo: {email.Recipient}\nSubject: {email.Subject}\n\n{email.Text}\n";
            if (OperatingSystem.IsWindows())
            {
                await File.WriteAllTextAsync(temporaryFile, message, cancellationToken);
            }
            else
            {
                using var stream = new FileStream(temporaryFile, new FileStreamOptions
                {
                    Mode = FileMode.CreateNew,
                    Access = FileAccess.Write,
                    Options = FileOptions.Asynchronous,
                    UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite
                });
                using var writer = new StreamWriter(stream);
                await writer.WriteAsync(message.AsMemory(), cancellationToken);
            }

            File.Move(temporaryFile, destination, overwrite: true);
        }
        finally
        {
            File.Delete(temporaryFile);
        }
    }
}
