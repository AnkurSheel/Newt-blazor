using NetWorthTracker.Business.Features.Accounts.Api;
using NetWorthTracker.Business.Features.FinancialSummary.Api;
using NetWorthTracker.Data.Features.FinancialSummary;
using NetWorthTracker.Data.Features.MonthlyBalance;
using NetWorthTracker.Data.Tests.TestHelpers;

namespace NetWorthTracker.Data.Tests.Features.FinancialSummary;

public sealed class FinancialSummaryRepositoryTests : IAsyncLifetime
{
    private readonly SqliteTestDatabase _database = new();
    private readonly FinancialSummaryRepository _financialSummaryRepository;

    public FinancialSummaryRepositoryTests()
    {
        _financialSummaryRepository = new FinancialSummaryRepository(_database);
    }

    public Task InitializeAsync()
    {
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        await _database.DisposeAsync();
    }

    [Fact]
    public async Task No_summary_is_available_when_the_selected_month_has_no_balances()
    {
        var queryDate = new DateOnly(2026, 5, 1);

        var accountId = await AccountTestHelpers.AddAccount(_database);
        await MonthlyBalanceTestHelpers.AddMonthlyBalances(
            _database,
            [
                new MonthlyBalanceEntity(accountId, queryDate.AddMonths(-1), 100m),
                new MonthlyBalanceEntity(accountId, queryDate.AddMonths(1), 200m)
            ]);

        var result = await _financialSummaryRepository.GetMonthlySummaryAsync(queryDate);

        Assert.Null(result);
    }

    [Fact]
    public async Task Recorded_zero_balances_give_a_summary_with_zero_totals()
    {
        var queryDate = new DateOnly(2026, 5, 1);
        var checkingAccountId = await AccountTestHelpers.AddAccount(_database);
        await MonthlyBalanceTestHelpers.AddMonthlyBalance(
            _database,
            new MonthlyBalanceEntity(checkingAccountId, queryDate, 0m));

        var result = await _financialSummaryRepository.GetMonthlySummaryAsync(queryDate);

        Assert.Multiple(
            () => Assert.Equal(queryDate, result?.SelectedDate),
            () => Assert.Equal(0m, result?.TotalAssets),
            () => Assert.Equal(0m, result?.TotalLiabilities),
            () => Assert.Equal(0m, result?.NetWorth));
    }

    [Fact]
    public async Task Monthly_totals_are_grouped_by_account_type_for_the_selected_month()
    {
        var queryDate = new DateOnly(2026, 4, 1);

        var checkingAccountId = await AccountTestHelpers.AddAccount(_database);
        var savingsAccountId = await AccountTestHelpers.AddAccount(_database, "Savings");
        var creditCardAccountId1 =
            await AccountTestHelpers.AddAccount(_database, "Credit Card 1", AccountType.LIABILITY);
        var creditCardAccountId2 =
            await AccountTestHelpers.AddAccount(_database, "Credit Card 2", AccountType.LIABILITY);

        await MonthlyBalanceTestHelpers.AddMonthlyBalances(
            _database,
            new List<MonthlyBalanceEntity>
            {
                new(checkingAccountId, queryDate.AddMonths(-1), 123m),
                new(creditCardAccountId1, queryDate.AddMonths(1), 456m),
                new(checkingAccountId, queryDate, 5000.00m),
                new(savingsAccountId, queryDate, 15000.00m),
                new(creditCardAccountId1, queryDate, 2000.00m),
                new(creditCardAccountId2, queryDate, 3000.00m)
            });

        var result = await _financialSummaryRepository.GetMonthlySummaryAsync(queryDate);

        Assert.Multiple(
            () => Assert.Equal(queryDate, result?.SelectedDate),
            () => Assert.Equal(20000.00m, result?.TotalAssets),
            () => Assert.Equal(5000.00m, result?.TotalLiabilities),
            () => Assert.Equal(15000.00m, result?.NetWorth));
    }

    [Fact]
    public async Task Accounts_opened_after_the_selected_date_are_excluded_from_the_summary()
    {
        var queryDate = new DateOnly(2026, 3, 1);

        var activeAccountId = await AccountTestHelpers.AddAccount(_database, "Active");
        var futureAccountId = await AccountTestHelpers.AddAccount(
            _database,
            "Future",
            openDate: new DateOnly(2026, 4, 1));

        await MonthlyBalanceTestHelpers.AddMonthlyBalances(
            _database,
            new List<MonthlyBalanceEntity>
            {
                new(activeAccountId, queryDate, 1000m),
                new(futureAccountId, queryDate, 5000m)
            });

        var result = await _financialSummaryRepository.GetMonthlySummaryAsync(queryDate);

        Assert.Equal(1000m, result?.TotalAssets);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    public async Task Closed_accounts_are_excluded_from_the_monthly_summary(int closureOffset)
    {
        var queryDate = new DateOnly(2026, 3, 1);

        var activeAccountId = await AccountTestHelpers.AddAccount(_database, "Active");
        var closedAccountId = await AccountTestHelpers.AddAccount(
            _database,
            "Closed",
            openDate: new DateOnly(2025, 1, 1),
            closedDate: queryDate.AddMonths(closureOffset));

        await MonthlyBalanceTestHelpers.AddMonthlyBalances(
            _database,
            new List<MonthlyBalanceEntity>
            {
                new(activeAccountId, queryDate, 2000m),
                new(closedAccountId, queryDate, 8000m)
            });

        var result = await _financialSummaryRepository.GetMonthlySummaryAsync(queryDate);

        Assert.Equal(2000m, result?.TotalAssets);
    }

    [Fact]
    public async Task Monthly_summaries_run_from_the_earliest_month_through_the_selected_month()
    {
        var cutoffDate = new DateOnly(2025, 3, 1);

        var assetAccountId = await AccountTestHelpers.AddAccount(_database, "Asset");
        var liabilityAccountId = await AccountTestHelpers.AddAccount(_database, "Debt", AccountType.LIABILITY);

        await MonthlyBalanceTestHelpers.AddMonthlyBalances(
            _database,
            new List<MonthlyBalanceEntity>
            {
                // Month 1
                new(assetAccountId, new DateOnly(2025, 1, 1), 10000m),
                new(liabilityAccountId, new DateOnly(2025, 1, 1), 2000m),
                // Month 2
                new(assetAccountId, new DateOnly(2025, 2, 1), 12000m),
                new(liabilityAccountId, new DateOnly(2025, 2, 1), 1800m),
                // Month 3
                new(assetAccountId, new DateOnly(2025, 3, 1), 15000m),
                new(liabilityAccountId, new DateOnly(2025, 3, 1), 1500m),
                // Future month (should be excluded)
                new(assetAccountId, new DateOnly(2025, 4, 1), 20000m),
                new(liabilityAccountId, new DateOnly(2025, 4, 1), 1000m)
            });

        IReadOnlyList<MonthlySummaryDTO> result =
            await _financialSummaryRepository.GetMonthlySummariesAsync(cutoffDate);

        Assert.Multiple(
            () => Assert.Equal(3, result.Count),
            () => Assert.Equal(new DateOnly(2025, 1, 1), result[0].SelectedDate),
            () => Assert.Equal(10000m, result[0].TotalAssets),
            () => Assert.Equal(2000m, result[0].TotalLiabilities),
            () => Assert.Equal(new DateOnly(2025, 2, 1), result[1].SelectedDate),
            () => Assert.Equal(12000m, result[1].TotalAssets),
            () => Assert.Equal(1800m, result[1].TotalLiabilities),
            () => Assert.Equal(new DateOnly(2025, 3, 1), result[2].SelectedDate),
            () => Assert.Equal(15000m, result[2].TotalAssets),
            () => Assert.Equal(1500m, result[2].TotalLiabilities));
    }

    [Fact]
    public async Task Yearly_summary_uses_the_previous_month_when_the_only_account_closes_in_the_latest_month()
    {
        var eligibleMonth = new DateOnly(2026, 5, 1);
        var closedMonth = new DateOnly(2026, 6, 1);
        var account = await AccountTestHelpers.AddAccount(_database, closedDate: closedMonth);
        await MonthlyBalanceTestHelpers.AddMonthlyBalances(
            _database,
            [
                new MonthlyBalanceEntity(account, eligibleMonth, 100m),
                new MonthlyBalanceEntity(account, closedMonth, 500m)
            ]);

        IReadOnlyList<MonthlySummaryDTO>
            result = await _financialSummaryRepository.GetYearlySummariesAsync(closedMonth);

        var summary = Assert.Single(result);
        Assert.Multiple(
            () => Assert.Equal(eligibleMonth, summary.SelectedDate),
            () => Assert.Equal(100m, summary.TotalAssets));
    }

    [Fact]
    public async Task Each_yearly_summary_uses_the_last_available_month_on_or_before_the_selected_date()
    {
        var cutoffDate = new DateOnly(2026, 6, 1);

        var assetAccountId = await AccountTestHelpers.AddAccount(
            _database,
            "Asset",
            openDate: new DateOnly(2024, 1, 1));
        var liabilityAccountId = await AccountTestHelpers.AddAccount(
            _database,
            "Liability",
            AccountType.LIABILITY,
            new DateOnly(2024, 1, 1));

        await MonthlyBalanceTestHelpers.AddMonthlyBalances(
            _database,
            new List<MonthlyBalanceEntity>
            {
                // 2024 - Dec is latest
                new(assetAccountId, new DateOnly(2024, 6, 1), 1000m),
                new(liabilityAccountId, new DateOnly(2024, 6, 1), 500m),
                new(assetAccountId, new DateOnly(2024, 12, 1), 2000m),
                new(liabilityAccountId, new DateOnly(2024, 12, 1), 400m),

                // 2025 - Dec is latest
                new(assetAccountId, new DateOnly(2025, 6, 1), 3000m),
                new(liabilityAccountId, new DateOnly(2025, 6, 1), 300m),
                new(assetAccountId, new DateOnly(2025, 12, 1), 4000m),
                new(liabilityAccountId, new DateOnly(2025, 12, 1), 200m),

                // 2026 - Jun is latest up to cutoff
                new(assetAccountId, new DateOnly(2026, 3, 1), 5000m),
                new(liabilityAccountId, new DateOnly(2026, 3, 1), 150m),
                new(assetAccountId, new DateOnly(2026, 6, 1), 6000m),
                new(liabilityAccountId, new DateOnly(2026, 6, 1), 100m),

                // 2026 - Dec is after cutoff (should be ignored)
                new(assetAccountId, new DateOnly(2026, 12, 1), 7000m),
                new(liabilityAccountId, new DateOnly(2026, 12, 1), 50m)
            });

        IReadOnlyList<MonthlySummaryDTO> result = await _financialSummaryRepository.GetYearlySummariesAsync(cutoffDate);

        Assert.Multiple(
            () => Assert.Equal(3, result.Count),
            () => Assert.Equal(new DateOnly(2024, 12, 1), result[0].SelectedDate),
            () => Assert.Equal(2000m, result[0].TotalAssets),
            () => Assert.Equal(400m, result[0].TotalLiabilities),
            () => Assert.Equal(new DateOnly(2025, 12, 1), result[1].SelectedDate),
            () => Assert.Equal(4000m, result[1].TotalAssets),
            () => Assert.Equal(200m, result[1].TotalLiabilities),
            () => Assert.Equal(new DateOnly(2026, 6, 1), result[2].SelectedDate),
            () => Assert.Equal(6000m, result[2].TotalAssets),
            () => Assert.Equal(100m, result[2].TotalLiabilities));
    }
}
