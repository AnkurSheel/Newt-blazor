using Microsoft.EntityFrameworkCore;

using NetWorthTracker.Business.Features.MonthlyBalances.Api;
using NetWorthTracker.Business.Features.MonthlyBalances.Persistence;
using NetWorthTracker.Data.Features.MonthlyBalance;
using NetWorthTracker.Data.Tests.TestHelpers;

namespace NetWorthTracker.Data.Tests.Features.MonthlyBalance;

public sealed class MonthlyBalanceRepositoryTests : IAsyncLifetime
{
    private readonly SqliteTestDatabase _database = new();
    private readonly IMonthlyBalanceRepository _repository;

    public MonthlyBalanceRepositoryTests()
    {
        _repository = new MonthlyBalanceRepository(_database);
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
    public async Task Only_balances_from_the_requested_month_are_returned_with_their_account_ids()
    {
        var month = new DateOnly(2026, 3, 1);
        var checking = await AccountTestHelpers.AddAccount(_database);
        var savings = await AccountTestHelpers.AddAccount(_database, "Savings");
        var other = await AccountTestHelpers.AddAccount(_database, "Other");
        await AddMonthlyBalance(savings, month, 0m);
        await AddMonthlyBalance(checking, month, 123.45m);
        await AddMonthlyBalance(other, month.AddMonths(-1), 50m);

        IReadOnlyList<MonthlyBalanceRow> balances = await _repository.GetBalancesForMonthAsync(month);

        Assert.Equal(2, balances.Count);
        Assert.Contains(new MonthlyBalanceRow(checking, 123.45m), balances);
        Assert.Contains(new MonthlyBalanceRow(savings, 0m), balances);
    }

    [Fact]
    public async Task A_balance_entered_mid_month_is_saved_for_the_first_day_of_that_month()
    {
        var accountId = await AccountTestHelpers.AddAccount(_database);

        await AddMonthlyBalance(accountId, new DateOnly(2026, 3, 15), 1500.50m);

        await using var verification = await _database.CreateDbContextAsync();
        var balance = await verification.MonthlyBalances.SingleAsync();

        Assert.Multiple(
            () => Assert.Equal(accountId, balance.AccountId),
            () => Assert.Equal(new DateOnly(2026, 3, 1), balance.MonthDate),
            () => Assert.Equal(1500.50m, balance.Amount));
    }

    [Fact]
    public async Task Balance_matches_both_the_requested_account_and_month()
    {
        var targetDate = new DateOnly(2026, 2, 1);
        var accountId = await AccountTestHelpers.AddAccount(_database);
        var otherAccountId = await AccountTestHelpers.AddAccount(_database, "Savings");

        await AddMonthlyBalance(otherAccountId, targetDate, 20m);
        await AddMonthlyBalance(accountId, targetDate.AddMonths(-1), 50m);
        await AddMonthlyBalance(accountId, targetDate, 3200.00m);

        var result = await _repository.GetBalanceForMonthAsync(accountId, targetDate);

        Assert.Equal(3200.00m, result);
    }

    [Fact]
    public async Task No_balance_is_found_when_only_other_accounts_or_other_months_have_balances()
    {
        var queryDate = new DateOnly(2026, 2, 1);
        var accountId = await AccountTestHelpers.AddAccount(_database);
        var otherAccountId = await AccountTestHelpers.AddAccount(_database, "Savings");
        await AddMonthlyBalance(otherAccountId, queryDate, 20m);
        await AddMonthlyBalance(accountId, queryDate.AddMonths(-1), 50m);

        var result = await _repository.GetBalanceForMonthAsync(accountId, queryDate);

        Assert.Null(result);
    }

    [Fact]
    public async Task A_second_balance_for_the_same_account_and_month_is_rejected()
    {
        var balanceDate = new DateOnly(2026, 2, 1);
        var accountId = await AccountTestHelpers.AddAccount(_database);
        await AddMonthlyBalance(accountId, balanceDate, 3200m);

        await Assert.ThrowsAsync<DuplicateMonthlyBalanceException>(
            () => AddMonthlyBalance(accountId, balanceDate.AddDays(10), 3400m));
    }

    private async Task AddMonthlyBalance(int accountId, DateOnly balanceDate, decimal amount)
    {
        var createDto = new MonthlyBalanceCreateDTO(accountId, balanceDate, amount);

        await _repository.AddAsync(createDto);
    }
}
