using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Domain.Entities;
using InflueConnect.Accounts.Domain.Repositories;
using InflueConnect.Accounts.Infra.Data.Identity;
using InflueConnect.Accounts.Infra.Data.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace InflueConnect.Accounts.Infra.Data.Queries;

public sealed class AdminAccountQueries(AccountsDbContext dbContext, ITermsVersions terms) : IAdminAccountQueries
{
    private const int HistoryLimit = 100;

    public async Task<AdminAccountPage> ListAsync(AdminAccountFilters filters, CancellationToken cancellationToken)
    {
        var accounts = dbContext.Set<Account>().AsNoTracking();
        if (filters.Role is { } role)
        {
            accounts = accounts.Where(account => account.Role == role);
        }

        if (filters.Status is { } status)
        {
            accounts = accounts.Where(account => account.Status == status);
        }

        if (!string.IsNullOrEmpty(filters.Email))
        {
            // Addresses are normalized when written. Contains also treats pattern characters literally.
            var search = filters.Email.ToLowerInvariant();
            accounts = accounts.Where(account => account.Email.Contains(search));
        }

        var total = await accounts.CountAsync(cancellationToken);
        var pages = (int)Math.Ceiling((double)total / filters.Size);
        var pagination = new AdminAccountPagination(filters.Page, filters.Size, total, pages);
        if (filters.Page > pages)
        {
            return new([], pagination);
        }

        var page = accounts.OrderByDescending(account => account.CreatedAt).ThenByDescending(account => account.Id)
            .Skip((filters.Page - 1) * filters.Size).Take(filters.Size);
        var items = await WithLoginMethods(page)
            .Select(row => new AdminAccountSummary(row.Account.Id, row.Account.Role, row.Account.Name,
                row.Account.Email, row.Account.Status, row.Account.EmailConfirmed,
                LoginMethods(row.HasPassword, row.HasGoogle), row.Account.CreatedAt))
            .ToListAsync(cancellationToken);
        return new(items, pagination);
    }

    public async Task<AdminAccountDetail?> FindAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var currentTerms = await terms.GetCurrentAsync(cancellationToken);
        var account = dbContext.Set<Account>().AsNoTracking().Where(account => account.Id == accountId);
        var row = await WithLoginMethods(account).Select(row => new
        {
            row.Account.Id,
            row.Account.Role,
            row.Account.Name,
            row.Account.Email,
            row.Account.Status,
            row.Account.EmailConfirmed,
            row.Account.CreatedAt,
            row.HasPassword,
            row.HasGoogle,
            Terms = row.Account.TermsAcceptances.OrderByDescending(acceptance => acceptance.AcceptedAt)
                .ThenByDescending(acceptance => acceptance.Id)
                .Select(acceptance => new AdminAccountTerms(acceptance.Version, acceptance.AcceptedAt,
                    currentTerms.Version, acceptance.Version == currentTerms.Version)).First(),
            Actions = row.Account.AdminActions.OrderByDescending(action => action.PerformedAt)
                .ThenByDescending(action => EF.Property<long>(action, "sequence"))
                .Take(HistoryLimit)
                .Select(action => new AdminActionEntry(action.Action, action.Reason, action.PerformedBy, action.PerformedAt))
                .ToList()
        }).SingleOrDefaultAsync(cancellationToken);

        return row is null ? null : new AdminAccountDetail(
            row.Id, row.Role, row.Name, row.Email, row.Status, row.EmailConfirmed,
            LoginMethods(row.HasPassword, row.HasGoogle), row.CreatedAt, row.Terms, row.Actions);
    }

    private IQueryable<AccountWithLoginMethods> WithLoginMethods(IQueryable<Account> accounts)
        => accounts.Select(account => new AccountWithLoginMethods
        {
            Account = account,
            HasPassword = dbContext.Set<AccountCredential>()
                .Any(credential => credential.Id == account.Id && credential.PasswordHash != null),
            HasGoogle = dbContext.Set<IdentityUserLogin<Guid>>()
                .Any(login => login.UserId == account.Id && login.LoginProvider == GoogleCredentials.Provider)
        });

    private static IReadOnlyList<string> LoginMethods(bool hasPassword, bool hasGoogle)
        => (hasPassword, hasGoogle) switch
        {
            (true, true) => ["password", "google"],
            (true, false) => ["password"],
            (false, true) => ["google"],
            _ => []
        };

    private sealed class AccountWithLoginMethods
    {
        public required Account Account { get; init; }
        public bool HasPassword { get; init; }
        public bool HasGoogle { get; init; }
    }
}
