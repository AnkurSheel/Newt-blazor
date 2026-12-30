using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using NetWorthTracker.Business.Features.MonthlyBalances.Api;
using NetWorthTracker.Data;
using NetWorthTracker.Data.Features.MonthlyBalance;
using NetWorthTracker.Data.Tests.TestHelpers;

using ServiceRegistry = NetWorthTracker.Business.ServiceRegistry;

namespace NetWorthTracker.IntegrationTests.Features.MonthlyBalance;

public sealed class MonthlyBalanceIntegrationTests
{
    [Fact]
    public async Task A_balance_is_saved_for_the_selected_account_when_another_account_is_closed()
    {
        await using var database = new SqliteTestDatabase();
        var month = new DateOnly(2026, 6, 1);
        await AccountTestHelpers.AddAccount(database, "Old account", closedDate: month);
        var savings = await AccountTestHelpers.AddAccount(database, "Savings", openDate: month);
        await using var services = BuildServices(database);
        var balances = services.GetRequiredService<IMonthlyBalanceService>();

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
        var balances = services.GetRequiredService<IMonthlyBalanceService>();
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
        var balances = services.GetRequiredService<IMonthlyBalanceService>();
        database.ClearCapturedSql();

        IReadOnlyList<MonthlyCheckinResponseDTO> rows = await balances.GetMonthlyBalancesForMonthAsync(month);

        Assert.Multiple(() => Assert.Empty(rows), () => Assert.Single(database.ExecutedCommands));
    }

    private static ServiceProvider BuildServices(SqliteTestDatabase database)
    {
        var services = new ServiceCollection();
        ServiceRegistry.ConfigureServices(services);
        Data.ServiceRegistry.ConfigureServices(services);
        services.AddSingleton<IDbContextFactory<AppDbContext>>(database);

        return services.BuildServiceProvider();
    }
}
