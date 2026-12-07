using FluentValidation;
using InflueConnect.Accounts.Api.ApiModels.Responses;
using InflueConnect.Accounts.Api.Authorization;
using InflueConnect.Accounts.Api.Endpoints;
using InflueConnect.Accounts.Contracts;
using InflueConnect.Accounts.Application;
using InflueConnect.Accounts.Application.Common;
using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Application.UseCases.AdvertiserSegments.ListAdvertiserSegments;
using InflueConnect.Accounts.Application.UseCases.Terms.GetCurrentTerms;
using InflueConnect.Accounts.Domain.Repositories;
using InflueConnect.Accounts.Domain.SeedWork;
using InflueConnect.Accounts.Domain.ValueObjects;
using InflueConnect.Accounts.Infra.Data.Identity;
using InflueConnect.Accounts.Infra.Data.Persistence;
using InflueConnect.Accounts.Infra.Data.Queries;
using InflueConnect.Accounts.Infra.Data.Repositories;
using InflueConnect.Infra.Http.Responses;
using InflueConnect.Infra.Persistence.Extensions;
using InflueConnect.SharedKernel.Application;
using InflueConnect.SharedKernel.Results;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace InflueConnect.Accounts.Api.Extensions;

public static class AccountsModuleExtensions
{
    internal const string LoginAttemptCacheKey = "accounts-login-attempts";
    internal const string LoginResetCacheKey = "accounts-login-resets";
    internal const string MfaAttemptCacheKey = "accounts-mfa-attempts";
    private const int LoginAttemptCacheSizeLimit = 10_000;
    private const int LoginResetCacheSizeLimit = 10_000;
    private const int MfaAttemptCacheSizeLimit = 1_000;

    public static IServiceCollection AddAccountsModule(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(environment);

        // Accounts stores credentials, addresses and token hashes even in development.
        services.AddModuleDbContext<AccountsDbContext>(
            configuration, AccountsDbContext.SchemaName, isDevelopment: false);

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton(new AccountWebLinks(ReadWebBaseUrl(configuration)));
        services.AddScoped<IAccountsUnitOfWork, AccountsUnitOfWork>();
        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<ITermsVersions, TermsVersions>();
        services.AddScoped<IOneTimeTokens, OneTimeTokens>();
        services.AddScoped<IAccountTransactions, AccountTransactions>();
        services.AddScoped<IRefreshTokens, RefreshTokens>();
        services.AddScoped<IMfaChallenges, MfaChallenges>();
        services.AddScoped<IAdvertiserSegmentQueries, AdvertiserSegmentQueries>();
        services.AddScoped<IAdminAccountQueries, AdminAccountQueries>();
        services.AddScoped<IListAdvertiserSegments, ListAdvertiserSegments>();
        services.AddScoped<AdvertiserProfileReader>();
        services.AddScoped<IAccountsModuleContract, AccountAccess>();
        services.AddScoped<SessionIssuer>();
        services.AddScoped<LoginIssuer>();
        services.AddSingleton<IAccessTokenIssuer, AccessTokenIssuer>();
        services.AddKeyedSingleton<IMemoryCache>(LoginAttemptCacheKey,
            (_, _) => new MemoryCache(new MemoryCacheOptions { SizeLimit = LoginAttemptCacheSizeLimit }));
        services.AddKeyedSingleton<IMemoryCache>(LoginResetCacheKey,
            (_, _) => new MemoryCache(new MemoryCacheOptions { SizeLimit = LoginResetCacheSizeLimit }));
        services.AddKeyedSingleton<IMemoryCache>(MfaAttemptCacheKey,
            (_, _) => new MemoryCache(new MemoryCacheOptions { SizeLimit = MfaAttemptCacheSizeLimit }));
        services.AddSingleton<ILoginAttempts, LoginAttempts>();
        services.AddSingleton<IMfaAttempts, MfaAttempts>();
        services.AddHttpContextAccessor();
        services.AddScoped<IRequestOrigin, HttpRequestOrigin>();
        services.AddIdentityCore<AccountCredential>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = PasswordPolicy.MinimumLength;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
            })
            .AddEntityFrameworkStores<AccountsDbContext>()
            .AddTokenProvider<AuthenticatorTokenProvider<AccountCredential>>(TokenOptions.DefaultAuthenticatorProvider)
            .AddUserValidator<AccountEmailValidator>();

        services.AddScoped<IPasswordCredentials, PasswordCredentials>();
        services.AddScoped<IAuthenticatorCredentials, AuthenticatorCredentials>();
        services.AddScoped<IGoogleCredentials, GoogleCredentials>();
        services.AddAccountsGoogle(configuration);
        services.AddScoped<IGetCurrentTerms, GetCurrentTerms>();

        services.Scan(scan => scan
            .FromAssemblyOf<AccountsApplicationAssembly>()
            .AddClasses(classes => classes.AssignableToAny(typeof(IUseCase<,>), typeof(IUseCase<>)))
            .AsMatchingInterface()
            .WithScopedLifetime());

        services.AddValidatorsFromAssemblyContaining<AccountsApplicationAssembly>();

        return services;
    }

    public static IEndpointRouteBuilder MapAccountsModule(this IEndpointRouteBuilder endpoints, string adminPolicy)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        endpoints.MapAccountEndpoints();
        endpoints.MapAdvertiserProfileEndpoints();
        endpoints.MapAuthEndpoints();
        var admin = endpoints.MapGroup("/admin").RequireAuthorization(adminPolicy);
        admin.MapAdminAccountEndpoints();
        admin.MapFallback("/{**path}", (HttpContext context) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return Result.Failure(Error.NotFound("ACCOUNTS_NOT_FOUND", "The account was not found."))
                .ToProblemResult(context);
        }).ExcludeFromDescription();
        return endpoints;
    }

    private static Uri ReadWebBaseUrl(IConfiguration configuration)
    {
        var configuredUrl = configuration["App:WebBaseUrl"] ?? "http://localhost:3000";
        if (!Uri.TryCreate(configuredUrl, UriKind.Absolute, out var url)
            || url.Scheme is not ("http" or "https") || url.UserInfo.Length > 0)
        {
            throw new InvalidOperationException("App:WebBaseUrl must be an absolute HTTP or HTTPS URL.");
        }

        return url;
    }
}
