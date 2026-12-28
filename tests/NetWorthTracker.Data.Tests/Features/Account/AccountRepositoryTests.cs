using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

using NetWorthTracker.Business.Features.Accounts.Api;
using NetWorthTracker.Data.Features.Account;
using NetWorthTracker.Data.Features.MonthlyBalance;
using NetWorthTracker.Data.Tests.TestHelpers;

namespace NetWorthTracker.Data.Tests.Features.Account;

public sealed class AccountRepositoryTests : IAsyncLifetime
{
    private readonly SqliteTestDatabase _database = new();
    private readonly AccountRepository _repository;
    private readonly DateOnly queryDate = new(2026, 1, 1);

    public AccountRepositoryTests()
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
    public async Task Database_rejects_account_dates_that_fall_after_the_first_day_of_the_month()
    {
        await using var context = await _database.CreateDbContextAsync();

        var error = await Assert.ThrowsAsync<SqliteException>(() => context.Database.ExecuteSqlRawAsync(
            "INSERT INTO accounts (Name, Type, OpenDate) VALUES ('Invalid', 1, '2026-06-15')"));
        Assert.Contains("CK_Account_MonthDates", error.Message);
    }

    [Fact]
    public async Task Account_is_rejected_when_closed_in_its_opening_month()
    {
        var account = AccountTestHelpers.GetAccountCreateDto(
            openDate: new DateOnly(2026, 6, 5), closedDate: new DateOnly(2026, 6, 25));

        var error = await Assert.ThrowsAsync<DbUpdateException>(() => _repository.AddAsync(account));
        Assert.Contains(
            "CK_Account_Dates",
            Assert.IsType<SqliteException>(error.InnerException)
                .Message);
    }

    [Fact]
    public async Task Mid_month_opening_dates_are_saved_as_the_first_day_of_the_month()
    {
        var account = AccountTestHelpers.GetAccountCreateDto(openDate: new DateOnly(2025, 1, 15));

        await _repository.AddAsync(account);

        await using var verification = await _database.CreateDbContextAsync();
        var saved = await verification.Accounts.SingleAsync();
        Assert.Equal(new DateOnly(2025, 1, 1), saved.OpenDate);
    }

    [Fact]
    public async Task Mid_month_closing_dates_are_saved_as_the_first_day_of_the_month()
    {
        var account = AccountTestHelpers.GetAccountCreateDto(closedDate: new DateOnly(2026, 6, 27));

        await _repository.AddAsync(account);

        await using var verification = await _database.CreateDbContextAsync();
        var saved = await verification.Accounts.SingleAsync();
        Assert.Equal(new DateOnly(2026, 6, 1), saved.ClosedDate);
    }

    [Fact]
    public async Task Account_list_is_empty_when_no_accounts_exist()
    {
        IReadOnlyList<AccountResponseDTO> result = await _repository.GetAllAsync(queryDate);

        Assert.Empty(result);
    }

    [Fact]
    public async Task Accounts_have_no_balance_when_none_has_been_recorded()
    {
        await AccountTestHelpers.AddAccount(_database);

        IReadOnlyList<AccountResponseDTO> result = await _repository.GetAllAsync(queryDate);

        var account = Assert.Single(result);
        Assert.Multiple(() => Assert.Equal("Checking", account.Name), () => Assert.Null(account.BalanceOnDate));
    }

    [Fact]
    public async Task Each_account_shows_its_own_balance_for_the_selected_month()
    {
        var accountId = await AccountTestHelpers.AddAccount(_database);
        var otherAccountId = await AccountTestHelpers.AddAccount(_database, "Savings");

        await MonthlyBalanceTestHelpers.AddMonthlyBalances(
            _database,
            [
                new MonthlyBalanceEntity(otherAccountId, queryDate, 20m),
                new MonthlyBalanceEntity(accountId, queryDate.AddMonths(-1), 50m),
                new MonthlyBalanceEntity(accountId, queryDate, 5432.10m)
            ]);

        IReadOnlyList<AccountResponseDTO> result = await _repository.GetAllAsync(queryDate);

        var account = Assert.Single(result, account => account.Id == accountId);
        var otherAccount = Assert.Single(result, account => account.Id == otherAccountId);
        Assert.Multiple(
            () => Assert.Equal(5432.10m, account.BalanceOnDate),
            () => Assert.Equal(20m, otherAccount.BalanceOnDate));
    }

    [Fact]
    public async Task No_balance_is_found_for_the_selected_month_when_only_last_month_has_a_balance()
    {
        var queryDate = new DateOnly(2026, 1, 1);

        var accountId = await AccountTestHelpers.AddAccount(_database);

        await MonthlyBalanceTestHelpers.AddMonthlyBalance(
            _database,
            new MonthlyBalanceEntity(accountId, new DateOnly(2025, 12, 1), 10000.00m));

        IReadOnlyList<AccountResponseDTO> result = await _repository.GetAllAsync(queryDate);

        var account = Assert.Single(result);
        Assert.Multiple(() => Assert.Equal("Checking", account.Name), () => Assert.Null(account.BalanceOnDate));
    }

    [Fact]
    public async Task Liability_details_are_listed_even_when_no_balance_has_been_recorded()
    {
        var openDate = new DateOnly(2024, 6, 1);
        var closedDate = new DateOnly(2026, 12, 1);
        var queryDate = new DateOnly(2025, 1, 1);

        var accountId = await AccountTestHelpers.AddAccount(
            _database,
            "Savings",
            AccountType.LIABILITY,
            openDate,
            closedDate);

        IReadOnlyList<AccountResponseDTO> result = await _repository.GetAllAsync(queryDate);

        var account = Assert.Single(result);
        Assert.Multiple(
            () => Assert.Equal(accountId, account.Id),
            () => Assert.Equal("Savings", account.Name),
            () => Assert.Equal(AccountType.LIABILITY, account.Type),
            () => Assert.Equal(openDate, account.OpenDate),
            () => Assert.Equal(closedDate, account.ClosedDate),
            () => Assert.Null(account.BalanceOnDate));
    }

    [Fact]
    public async Task Account_details_match_the_requested_account_even_when_other_accounts_exist()
    {
        var otherId = await AccountTestHelpers.AddAccount(_database, "Other", AccountType.LIABILITY);
        await MonthlyBalanceTestHelpers.AddMonthlyBalance(
            _database,
            new MonthlyBalanceEntity(otherId, queryDate, 123m));
        var opened = new DateOnly(2024, 6, 1);
        var closed = queryDate.AddMonths(1);
        var requestedAccountId = await AccountTestHelpers.AddAccount(
            _database,
            "Requested",
            AccountType.ASSET,
            opened,
            closed);
        await MonthlyBalanceTestHelpers.AddMonthlyBalance(
            _database,
            new MonthlyBalanceEntity(requestedAccountId, queryDate, 5432.10m));

        AccountResponseDTO? result = await _repository.GetByIdAsync(requestedAccountId, queryDate);

        Assert.NotNull(result);
        Assert.Multiple(
            () => Assert.Equal(requestedAccountId, result.Id),
            () => Assert.Equal("Requested", result.Name),
            () => Assert.Equal(AccountType.ASSET, result.Type),
            () => Assert.Equal(opened, result.OpenDate),
            () => Assert.Equal(closed, result.ClosedDate),
            () => Assert.Equal(5432.10m, result.BalanceOnDate));
    }

    [Fact]
    public async Task No_account_is_found_when_the_requested_account_does_not_exist()
    {
        await AccountTestHelpers.AddAccount(_database);

        AccountResponseDTO? result = await _repository.GetByIdAsync(42, queryDate);

        Assert.Null(result);
    }

    [Theory]
    [InlineData("Checking", "cHeCkInG")]
    [InlineData("Épargne", "éPARGNE")]
    public async Task Account_names_count_as_duplicates_when_only_capitalization_differs(
        string existingName,
        string duplicateName
    )
    {
        var openDate = new DateOnly(2025, 1, 1);
        await _repository.AddAsync(AccountTestHelpers.GetAccountCreateDto(existingName, openDate: openDate));
        var duplicate = AccountTestHelpers.GetAccountCreateDto(duplicateName, openDate: openDate);

        await Assert.ThrowsAsync<DuplicateAccountException>(() => _repository.AddAsync(duplicate));
    }
}
