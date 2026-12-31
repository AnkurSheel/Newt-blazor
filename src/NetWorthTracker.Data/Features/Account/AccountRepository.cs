#region
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

using NetWorthTracker.Business.Features.Accounts.Api;
using NetWorthTracker.Business.Features.Accounts.Persistence;
using NetWorthTracker.Business.Persistence;
#endregion

namespace NetWorthTracker.Data.Features.Account;

public class AccountRepository : IAccountRepository
{
    private const int SqliteUniqueContraintErrorCode = 2067;
    private readonly IDbContextFactory<AppDbContext> _dbContextFactory;

    public AccountRepository(IDbContextFactory<AppDbContext> dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async Task<IReadOnlyList<AccountResponseDTO>> GetAllAsync()
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

        return await GetAccountResponseQuery(dbContext.Accounts.AsNoTracking())
            .OrderBy(account => account.Id)
            .ToListAsync();
    }

    public async Task<AccountResponseDTO?> GetByIdAsync(int accountId)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

        return await GetAccountResponseQuery(
                dbContext.Accounts.AsNoTracking()
                    .Where(account => account.Id == accountId))
            .FirstOrDefaultAsync();
    }

    public async Task<bool> TryCloseAsync(IUnitOfWork unitOfWork, int accountId, DateOnly month)
    {
        var dbContext = UnitOfWork.GetContext(unitOfWork);
        var updated = await dbContext.Accounts.Where(account
                => account.Id == accountId && account.ClosedDate == null && account.OpenDate < month)
            .ExecuteUpdateAsync(update => update.SetProperty(account => account.ClosedDate, month));

        return updated == 1;
    }

    public async Task AddAsync(AccountCreateDTO account)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync();
        try
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync();
            List<string> existingAccountNames = await dbContext.Accounts.Select(existingAccount => existingAccount.Name)
                .ToListAsync();
            if (existingAccountNames.Contains(account.Name, StringComparer.OrdinalIgnoreCase))
            {
                throw new DuplicateAccountException();
            }

            dbContext.Accounts.Add(new AccountEntity(account.Name, account.Type, account.OpenDate, account.ClosedDate));
            await dbContext.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException
                                           {
                                               SqliteExtendedErrorCode: SqliteUniqueContraintErrorCode
                                           })
        {
            throw new DuplicateAccountException(ex);
        }
    }

    private static IQueryable<AccountResponseDTO> GetAccountResponseQuery(IQueryable<AccountEntity> accounts)
    {
        return accounts.Select(accountEntity => new AccountResponseDTO
        {
            Id = accountEntity.Id,
            Name = accountEntity.Name,
            Type = accountEntity.Type,
            OpenDate = accountEntity.OpenDate,
            ClosedDate = accountEntity.ClosedDate
        });
    }
}
