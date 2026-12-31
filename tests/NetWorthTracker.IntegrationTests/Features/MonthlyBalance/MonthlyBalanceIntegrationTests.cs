using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using NetWorthTracker.Business.Features.Accounts.Api;
using NetWorthTracker.Business.Features.MonthlyBalances.Api;
using NetWorthTracker.Data;
using NetWorthTracker.Data.Features.MonthlyBalance;
using NetWorthTracker.Data.Tests.TestHelpers;
using NetWorthTracker.TestHelpers;

using AccountTestHelpers = NetWorthTracker.Data.Tests.TestHelpers.AccountTestHelpers;
using ServiceRegistry = NetWorthTracker.Business.ServiceRegistry;

namespace NetWorthTracker.IntegrationTests.Features.MonthlyBalance;

public sealed class MonthlyBalanceIntegrationTests
{
    [Theory]
    [InlineData(5)]
    [InlineData(6)]
    public async Task Closure_rechecks_a_zero_balance_added_after_the_eligibility_check(int month)
    {
        await using var database = new SqliteTestDatabase();
        var id = await AccountTestHelpers.AddAccount(database);
        await using var services = BuildServices(database);
        var accounts = services.GetRequiredService<IAccountPersistenceService>();
        var queries = services.GetRequiredService<IAccountClosureQueryService>();
        var selected = new DateOnly(2026, month, 1);
        var initial = await queries.GetAccountClosureEligibilityAsync(id);
        Assert.True(initial!.Allows(selected));
        await MonthlyBalanceTestHelpers.AddMonthlyBalance(
            database,
            new MonthlyBalanceEntity(id, new DateOnly(2026, 6, 1), 0));

        var result = await accounts.CloseAccountAsync(id, selected);

        Assert.True(result.IsFailure);
        await using var db = database.CreateDbContext();
        Assert.Null((await db.Accounts.SingleAsync()).ClosedDate);
    }

    [Fact]
    public async Task Closure_preserves_prior_balances_and_cannot_be_overwritten()
    {
        await using var database = new SqliteTestDatabase();
        var id = await AccountTestHelpers.AddAccount(database);
        var june = new DateOnly(2026, 6, 1);
        await MonthlyBalanceTestHelpers.AddMonthlyBalance(database, new MonthlyBalanceEntity(id, june, 150));
        await using var services = BuildServices(database);
        var accounts = services.GetRequiredService<IAccountPersistenceService>();
        await accounts.CloseAccountAsync(id, june.AddMonths(1));

        var overwritten = await accounts.CloseAccountAsync(id, june.AddMonths(2));

        Assert.True(overwritten.IsFailure);
        await using var db = database.CreateDbContext();
        Assert.Equal(june.AddMonths(1), (await db.Accounts.SingleAsync()).ClosedDate);
        Assert.Equal(150m, (await db.MonthlyBalances.SingleAsync()).Amount);
    }

    [Fact]
    public async Task A_balance_is_saved_for_the_selected_account_when_another_account_is_closed()
    {
        await using var database = new SqliteTestDatabase();
        var month = new DateOnly(2026, 6, 1);
        await AccountTestHelpers.AddAccount(database, "Old account", closedDate: month);
        var savings = await AccountTestHelpers.AddAccount(database, "Savings", openDate: month);
        await using var services = BuildServices(database);
        var balances = services.GetRequiredService<IMonthlyBalancePersistenceService>();

        var result = await balances.AddMonthlyBalanceAsync(new MonthlyBalanceCreateDTO(savings, month, 125.50m));

        Assert.True(result.IsSuccess);
        await using var verification = database.CreateDbContext();
        var saved = await verification.MonthlyBalances.SingleAsync();
        Assert.Multiple(
            () => Assert.Equal(savings, saved.AccountId),
            () => Assert.Equal(month, saved.MonthDate),
            () => Assert.Equal(125.50m, saved.Amount));
    }

    [Fact]
    public async Task Monthly_check_in_returns_all_open_accounts_in_at_most_two_database_reads()
    {
        await using var database = new SqliteTestDatabase();
        var month = new DateOnly(2026, 6, 1);
        var checking = await AccountTestHelpers.AddAccount(database);
        var savings = await AccountTestHelpers.AddAccount(database, "Savings");
        var cash = await AccountTestHelpers.AddAccount(database, "Cash");
        await MonthlyBalanceTestHelpers.AddMonthlyBalance(database, new MonthlyBalanceEntity(savings, month, 125m));
        await using var services = BuildServices(database);
        var balances = services.GetRequiredService<IMonthlyBalanceQueryService>();
        database.ClearCapturedSql();

        IReadOnlyList<MonthlyCheckinResponseDTO> rows = await balances.GetMonthlyBalancesForMonthAsync(month);

        Assert.Multiple(
            () => Assert.Equal(
                [checking, savings, cash],
                rows.Select(row => row.AccountId)
                    .Order()),
            () => Assert.Equal(
                125m,
                rows.Single(row => row.AccountId == savings)
                    .BalanceOnDate),
            () => Assert.InRange(database.ExecutedCommands.Count, 1, 2));
    }

    [Fact]
    public async Task A_month_without_open_accounts_needs_only_one_database_read()
    {
        await using var database = new SqliteTestDatabase();
        var month = new DateOnly(2026, 6, 1);
        await AccountTestHelpers.AddAccount(database, closedDate: month);
        await using var services = BuildServices(database);
        var balances = services.GetRequiredService<IMonthlyBalanceQueryService>();
        database.ClearCapturedSql();

        IReadOnlyList<MonthlyCheckinResponseDTO> rows = await balances.GetMonthlyBalancesForMonthAsync(month);

        Assert.Multiple(() => Assert.Empty(rows), () => Assert.Single(database.ExecutedCommands));
    }

    private static ServiceProvider BuildServices(SqliteTestDatabase database)
    {
        var services = new ServiceCollection();
        services.AddSingleton<TimeProvider>(
            new FixedClock(
                new DateTimeOffset(
                    2026,
                    12,
                    15,
                    12,
                    0,
                    0,
                    TimeSpan.Zero)));
        ServiceRegistry.ConfigureServices(services);
        Data.ServiceRegistry.ConfigureServices(services);
        services.AddSingleton<IDbContextFactory<AppDbContext>>(database);

        return services.BuildServiceProvider();
    }
}
