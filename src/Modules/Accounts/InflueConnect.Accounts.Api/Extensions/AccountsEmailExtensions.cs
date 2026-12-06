using System.Net.Mail;
using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Application.MessageHandlers;
using InflueConnect.Accounts.Contracts.Events;
using InflueConnect.Accounts.Infra.Data.Repositories;
using InflueConnect.Accounts.Infra.Email.Delivery;
using InflueConnect.Accounts.Infra.Email.Options;
using InflueConnect.Infra.Persistence.Outbox;
using InflueConnect.SharedKernel.Application;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Resend;

namespace InflueConnect.Accounts.Api.Extensions;

public static class AccountsEmailExtensions
{
    public static IServiceCollection AddAccountsEmailDelivery(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var section = configuration.GetSection("Email");
        services.AddOptions<EmailOptions>()
            .Bind(section)
            .Validate(options => options.Mode is "file" or "resend", "Email:Mode must be file or resend.")
            .Validate(options => MailAddress.TryCreate(options.From, out _), "Email:From must be a valid mailbox.")
            .Validate(options => options.Mode != "file" || !string.IsNullOrWhiteSpace(options.OutboxPath),
                "File delivery requires Email:OutboxPath.")
            .Validate(options => options.Mode != "resend" || !string.IsNullOrWhiteSpace(options.ResendApiKey),
                "Resend delivery requires Email:ResendApiKey.")
            .ValidateOnStart();

        if (section["Mode"] == "resend")
        {
            services.AddResend(options => options.ApiToken = section["ResendApiKey"] ?? string.Empty);
            services.AddScoped<IAccountEmailSender, ResendAccountEmailSender>();
        }
        else
        {
            services.AddScoped<IAccountEmailSender, FileAccountEmailSender>();
        }

        services.AddScoped<IEmailDeliveries, EmailDeliveries>();
        services.AddScoped<IIntegrationEventHandler<AccountCreated>, SendAccountConfirmation>();
        services.AddScoped<IIntegrationEventHandler<EmailConfirmationRequested>, SendAccountConfirmation>();
        services.AddScoped<IIntegrationEventHandler<ExistingEmailRegistration>, SendExistingEmailNotice>();
        services.AddScoped<IIntegrationEventHandler<PasswordResetRequested>, SendPasswordReset>();
        services.AddScoped<IIntegrationEventHandler<AccountSuspended>, SendAccountStatusNotice>();
        services.AddScoped<IIntegrationEventHandler<AccountReactivated>, SendAccountStatusNotice>();
        return services;
    }

    public static void RegisterAccountsEvents(this IntegrationEventRegistry registry)
    {
        registry.Register<AccountCreated>(AccountCreated.Type);
        registry.Register<EmailConfirmed>(EmailConfirmed.Type);
        registry.Register<EmailConfirmationRequested>(EmailConfirmationRequested.Type);
        registry.Register<ExistingEmailRegistration>(ExistingEmailRegistration.Type);
        registry.Register<PasswordResetRequested>(PasswordResetRequested.Type);
        registry.Register<TermsAccepted>(TermsAccepted.Type);
        registry.Register<AccountSuspended>(AccountSuspended.Type);
        registry.Register<AccountReactivated>(AccountReactivated.Type);
    }
}
