using NetWorthTracker.Data.Features.Account;
using NetWorthTracker.Data.Tests.TestHelpers;

namespace NetWorthTracker.Data.Tests.Features.Account;

[UsesVerify]
public sealed class AccountQuerySqlTests : IAsyncLifetime
{
    private readonly SqliteTestDatabase _database = new();
    private readonly AccountRepository _repository;

    public AccountQuerySqlTests()
    {
        _repository = new AccountRepository(_database);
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
    public async Task Account_list_query_includes_each_account_with_its_balance_for_the_selected_month()
    {
        await _repository.GetAllAsync(new DateOnly(2026, 1, 1));

        await Verify(_database.LastExecutedSql);
    }

    [Fact]
    public async Task Account_query_finds_the_requested_account_and_its_monthly_balance_by_id()
    {
        await _repository.GetByIdAsync(42, new DateOnly(2026, 1, 1));

        await Verify(_database.LastExecutedSql);
    }
}
