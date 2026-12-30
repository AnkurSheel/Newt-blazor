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
    public async Task Account_list_query_reads_only_accounts_in_id_order()
    {
        await _repository.GetAllAsync();

        await Verify(_database.LastExecutedSql);
    }

    [Fact]
    public async Task Account_query_reads_only_the_requested_account_by_id()
    {
        await _repository.GetByIdAsync(42);

        await Verify(_database.LastExecutedSql);
    }

    [Fact]
    public async Task Closure_updates_only_the_requested_open_account_after_its_opening_month()
    {
        await using var unitOfWork = await new UnitOfWorkFactory(_database).BeginAsync();

        await _repository.TryCloseAsync(unitOfWork, 42, new DateOnly(2026, 12, 1));

        await Verify(Assert.Single(_database.ExecutedCommands));
    }
}
