using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Infra.Email.Options;
using Microsoft.Extensions.Options;
using Resend;

namespace InflueConnect.Accounts.Infra.Email.Delivery;

public sealed class ResendAccountEmailSender(IResend resend, IOptions<EmailOptions> options) : IAccountEmailSender
{
    public async Task SendAsync(AccountEmail email, CancellationToken cancellationToken)
    {
        var message = new EmailMessage
        {
            From = options.Value.From,
            Subject = email.Subject,
            TextBody = email.Text
        };
        message.To.Add(email.Recipient);
        var key = email.TokenId is { } tokenId ? $"{email.EventId:N}/{tokenId:N}" : $"{email.EventId:N}";

        try
        {
            var result = await resend.EmailSendAsync(key, message, cancellationToken);
            if (result.Success)
            {
                return;
            }
        }
        catch (ResendException)
        {
            // Provider validation errors may include the recipient or request content.
        }

        throw new InvalidOperationException("The email provider rejected the message.");
    }
}
