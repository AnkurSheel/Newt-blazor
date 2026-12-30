using NetWorthTracker.Data.Features.FinancialSummary;
using NetWorthTracker.Data.Tests.TestHelpers;

using IAsyncLifetime = Xunit.IAsyncLifetime;

namespace NetWorthTracker.Data.Tests.Features.FinancialSummary;

[UsesVerify]
public sealed class FinancialSummaryRepositorySqlTests : IAsyncLifetime
{
    private readonly SqliteTestDatabase _database = new();
    private readonly FinancialSummaryRepository _repository;

    public FinancialSummaryRepositorySqlTests()
    {
        _repository = new FinancialSummaryRepository(_database);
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
    public async Task Monthly_query_groups_active_account_balances_by_month_up_to_and_including_the_selected_month()
    {
        await _repository.GetMonthlySummariesAsync(new DateOnly(2026, 3, 1));

        await Verify(_database.LastExecutedSql);
    }

    [Fact]
    public async Task Yearly_query_finds_the_last_qualifying_month_of_each_year_up_to_the_selected_date()
    {
        await _repository.GetYearlySummariesAsync(new DateOnly(2026, 6, 1));

        await Verify(_database.LastExecutedSql);
    }
}
