using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

using NetWorthTracker.Business.Features.Accounts.Api;
using NetWorthTracker.Data.Features.Account;
using NetWorthTracker.Data.Tests.TestHelpers;

namespace NetWorthTracker.Data.Tests.Features.Account;

public sealed class AccountRepositoryTests : IAsyncLifetime
{
    private readonly SqliteTestDatabase _database = new();
    private readonly AccountRepository _repository;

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
    public async Task Closing_an_account_is_rolled_back_when_the_transaction_is_disposed_without_committing()
    {
        var id = await AccountTestHelpers.AddAccount(_database);

        await using (var unitOfWork = await new UnitOfWorkFactory(_database).BeginAsync())
        {
            Assert.True(await _repository.TryCloseAsync(unitOfWork, id, new DateOnly(2026, 6, 1)));
        }

        Assert.Null((await _repository.GetByIdAsync(id))!.ClosedDate);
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
        IReadOnlyList<AccountResponseDTO> result = await _repository.GetAllAsync();

        Assert.Empty(result);
    }


    [Fact]
    public async Task Accounts_are_listed_in_id_order()
    {
        var first = await AccountTestHelpers.AddAccount(_database, "Savings");
        var second = await AccountTestHelpers.AddAccount(_database);

        IReadOnlyList<AccountResponseDTO> accounts = await _repository.GetAllAsync();

        Assert.Equal([first, second], accounts.Select(account => account.Id));
    }

    [Fact]
    public async Task Liability_details_are_listed_with_opening_and_closing_dates()
    {
        var openDate = new DateOnly(2024, 6, 1);
        var closedDate = new DateOnly(2026, 12, 1);

        var accountId = await AccountTestHelpers.AddAccount(
            _database,
            "Savings",
            AccountType.LIABILITY,
            openDate,
            closedDate);

        IReadOnlyList<AccountResponseDTO> result = await _repository.GetAllAsync();

        var account = Assert.Single(result);
        Assert.Multiple(
            () => Assert.Equal(accountId, account.Id),
            () => Assert.Equal("Savings", account.Name),
            () => Assert.Equal(AccountType.LIABILITY, account.Type),
            () => Assert.Equal(openDate, account.OpenDate),
            () => Assert.Equal(closedDate, account.ClosedDate));
    }

    [Fact]
    public async Task Account_details_match_the_requested_account_even_when_other_accounts_exist()
    {
        await AccountTestHelpers.AddAccount(_database, "Other", AccountType.LIABILITY);
        var opened = new DateOnly(2024, 6, 1);
        var closed = new DateOnly(2026, 2, 1);
        var requestedAccountId = await AccountTestHelpers.AddAccount(
            _database,
            "Requested",
            AccountType.ASSET,
            opened,
            closed);

        var result = await _repository.GetByIdAsync(requestedAccountId);

        Assert.NotNull(result);
        Assert.Multiple(
            () => Assert.Equal(requestedAccountId, result.Id),
            () => Assert.Equal("Requested", result.Name),
            () => Assert.Equal(AccountType.ASSET, result.Type),
            () => Assert.Equal(opened, result.OpenDate),
            () => Assert.Equal(closed, result.ClosedDate));
    }

    [Fact]
    public async Task No_account_is_found_when_the_requested_account_does_not_exist()
    {
        await AccountTestHelpers.AddAccount(_database);

        var result = await _repository.GetByIdAsync(42);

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
