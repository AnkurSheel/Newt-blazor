using Microsoft.EntityFrameworkCore;

using NetWorthTracker.Business.Features.Accounts.Api;
using NetWorthTracker.Data.Features.Account;
using NetWorthTracker.Data.Features.MonthlyBalance;
using NetWorthTracker.Data.Tests.TestHelpers;

namespace NetWorthTracker.Data.Tests;

public sealed class DatabaseMigrationTests : IDisposable
{
    private const string FirstMigration = "20260829120711_CreateAccountTable";
    private readonly TemporaryDatabasePaths _paths = new();

    [Fact]
    public async Task A_new_database_starts_with_no_accounts_or_balances()
    {
        await using var database = new AppDbContext(_paths);

        await database.Database.MigrateAsync();

        Assert.Multiple(
            () => Assert.NotEmpty(database.Database.GetAppliedMigrations()),
            () => Assert.Empty(database.Database.GetPendingMigrations()),
            () => Assert.Empty(database.Accounts),
            () => Assert.Empty(database.MonthlyBalances));
    }

    [Fact]
    public async Task Existing_accounts_can_receive_balances_after_upgrading_from_the_first_database_version()
    {
        var month = new DateOnly(2026, 6, 1);
        var account = new AccountEntity("Checking", AccountType.ASSET, month, null);
        await using (var existing = new AppDbContext(_paths))
        {
            await existing.Database.MigrateAsync(FirstMigration);
            existing.Accounts.Add(account);
            await existing.SaveChangesAsync();
        }

        await using var upgraded = new AppDbContext(_paths);
        await upgraded.Database.MigrateAsync();

        upgraded.MonthlyBalances.Add(new MonthlyBalanceEntity(account.Id, month, 100m));
        await upgraded.SaveChangesAsync();
        await using var verification = new AppDbContext(_paths);
        var savedAccount = await verification.Accounts.SingleAsync();
        var savedBalance = await verification.MonthlyBalances.SingleAsync();
        Assert.Multiple(
            () => Assert.Equal("Checking", savedAccount.Name),
            () => Assert.Equal(account.Id, savedAccount.Id),
            () => Assert.Equal(savedAccount.Id, savedBalance.AccountId),
            () => Assert.Equal(100m, savedBalance.Amount));
    }

    public void Dispose()
    {
        _paths.Dispose();
    }
}
