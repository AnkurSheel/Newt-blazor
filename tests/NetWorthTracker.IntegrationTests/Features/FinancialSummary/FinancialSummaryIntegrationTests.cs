using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using NetWorthTracker.Business.Features.Accounts.Api;
using NetWorthTracker.Business.Features.FinancialSummary.Api;
using NetWorthTracker.Business.Features.MonthlyBalances.Api;
using NetWorthTracker.Data;
using NetWorthTracker.Data.Tests.TestHelpers;

using ServiceRegistry = NetWorthTracker.Common.ServiceRegistry;

namespace NetWorthTracker.IntegrationTests.Features.FinancialSummary;

public sealed class FinancialSummaryIntegrationTests
{
    [Fact]
    public async Task Net_worth_includes_the_saved_balance_after_reopening_the_database()
    {
        using var paths = new TemporaryDatabasePaths();
        var month = new DateOnly(2026, 6, 1);
        await using (var setup = BuildServices(paths))
        await using (var scope = setup.CreateAsyncScope())
        {
            var services = scope.ServiceProvider;
            await services.GetRequiredService<AppDbContext>()
                .Database.MigrateAsync();
            var accounts = services.GetRequiredService<IAccountPersistenceService>();
            var created =
                await accounts.AddAccountAsync(new AccountCreateDTO("Savings", AccountType.ASSET, month, null));
            Assert.True(created.IsSuccess);
            var account = Assert.Single(
                await services.GetRequiredService<IAccountQueryService>()
                    .GetAccountsAsync());
            var balances = services.GetRequiredService<IMonthlyBalancePersistenceService>();
            var recorded =
                await balances.AddMonthlyBalanceAsync(new MonthlyBalanceCreateDTO(account.Id, month, 125.50m));
            Assert.True(recorded.IsSuccess);
        }

        await using var reopened = BuildServices(paths);
        await using var reading = reopened.CreateAsyncScope();
        var summary = await reading.ServiceProvider.GetRequiredService<IFinancialSummaryService>()
            .GetMonthlySummary(month);

        Assert.NotNull(summary);
        Assert.Multiple(
            () => Assert.Equal(month, summary.SelectedDate),
            () => Assert.Equal(125.50m, summary.TotalAssets),
            () => Assert.Equal(0m, summary.TotalLiabilities),
            () => Assert.Equal(125.50m, summary.NetWorth));
    }

    private static ServiceProvider BuildServices(IAppPaths paths)
    {
        var services = new ServiceCollection();
        services.AddSingleton(paths);
        ServiceRegistry.ConfigureServices(services, new ConfigurationBuilder().Build());

        return services.BuildServiceProvider(true);
    }
}
