using NetWorthTracker.Data.Features.MonthlyBalance;
using NetWorthTracker.Data.Tests.TestHelpers;

namespace NetWorthTracker.Data.Tests.Features.MonthlyBalance;

[UsesVerify]
public sealed class MonthlyBalanceQuerySqlTests
{
    [Fact]
    public async Task Latest_balance_query_finds_the_maximum_month_for_one_account()
    {
        await using var database = new SqliteTestDatabase();
        var repository = new MonthlyBalanceRepository(database);

        await repository.GetLastBalanceMonthAsync(42);

        await Verify(Assert.Single(database.ExecutedCommands));
    }
}
