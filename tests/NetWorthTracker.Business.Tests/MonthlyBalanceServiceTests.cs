using Moq;

using NetWorthTracker.Business.Features.Accounts.Api;
using NetWorthTracker.Business.Features.MonthlyBalances.Api;
using NetWorthTracker.Business.Features.MonthlyBalances.Internal;
using NetWorthTracker.Business.Features.MonthlyBalances.Persistence;

namespace NetWorthTracker.Business.Tests;

public sealed class MonthlyBalanceServiceTests
{
    private readonly Mock<IMonthlyBalanceRepository> _repository = new();
    private readonly Mock<IAccountService> _accountService = new();
    private readonly IMonthlyBalanceService _monthlyBalanceService;

    public MonthlyBalanceServiceTests()
    {
        _monthlyBalanceService = new MonthlyBalanceService(_repository.Object, _accountService.Object);
    }

    [Fact]
    public async Task New_balance_for_an_active_account_is_dated_the_first_day_of_the_month()
    {
        var accountId = 12;
        var balanceDate = new DateOnly(2026, 6, 15);
        var monthStart = new DateOnly(2026, 6, 1);
        var amount = 1250m;
        SetupAccountActive(accountId, monthStart, true);
        SetupBalanceForDate(accountId, monthStart, null);

        var result = await _monthlyBalanceService.AddMonthlyBalanceAsync(
            new MonthlyBalanceCreateDTO(accountId, balanceDate, amount));

        Assert.Multiple(
            () => Assert.True(result.IsSuccess),
            () => _repository.Verify(
                repository => repository.AddAsync(It.Is<MonthlyBalanceCreateDTO>(
                    balance => balance.AccountId == accountId
                               && balance.BalanceDate == monthStart
                               && balance.Amount == amount)),
                Times.Once));
    }

    [Fact]
    public async Task Balance_is_rejected_when_the_account_is_inactive_for_the_selected_month()
    {
        var accountId = 12;
        var monthStart = new DateOnly(2026, 6, 1);
        SetupAccountActive(accountId, monthStart, false);

        var result = await _monthlyBalanceService.AddMonthlyBalanceAsync(
            new MonthlyBalanceCreateDTO(accountId, new DateOnly(2026, 6, 15), 1250m));

        Assert.Multiple(
            () => Assert.Equal(MonthlyBalanceErrors.AccountNotEligible.Code, result.Error.Code),
            () => Assert.Equal(MonthlyBalanceErrors.AccountNotEligible.Message, result.Error.Message),
            () => _repository.Verify(
                repository => repository.AddAsync(It.IsAny<MonthlyBalanceCreateDTO>()),
                Times.Never));
    }

    [Fact]
    public async Task A_second_balance_is_rejected_even_when_the_recorded_balance_is_zero()
    {
        var accountId = 12;
        var monthStart = new DateOnly(2026, 6, 1);
        SetupAccountActive(accountId, monthStart, true);
        SetupBalanceForDate(accountId, monthStart, 0m);

        var result = await _monthlyBalanceService.AddMonthlyBalanceAsync(
            new MonthlyBalanceCreateDTO(accountId, new DateOnly(2026, 6, 15), 1250m));

        Assert.Multiple(
            () => Assert.Equal(MonthlyBalanceErrors.DuplicateBalance.Code, result.Error.Code),
            () => Assert.Equal(MonthlyBalanceErrors.DuplicateBalance.Message, result.Error.Message),
            () => _repository.Verify(
                repository => repository.AddAsync(It.IsAny<MonthlyBalanceCreateDTO>()),
                Times.Never));
    }

    [Fact]
    public async Task Saving_fails_with_a_duplicate_balance_error_if_the_monthly_balance_already_exists_at_save_time()
    {
        var accountId = 12;
        var monthStart = new DateOnly(2026, 6, 1);
        SetupAccountActive(accountId, monthStart, true);
        SetupBalanceForDate(accountId, monthStart, null);
        _repository.Setup(repository => repository.AddAsync(It.IsAny<MonthlyBalanceCreateDTO>()))
            .ThrowsAsync(new DuplicateMonthlyBalanceException(new Exception()));

        var result = await _monthlyBalanceService.AddMonthlyBalanceAsync(
            new MonthlyBalanceCreateDTO(accountId, monthStart, 1250m));

        Assert.Multiple(
            () => Assert.Equal(MonthlyBalanceErrors.DuplicateBalance.Code, result.Error.Code),
            () => Assert.Equal(MonthlyBalanceErrors.DuplicateBalance.Message, result.Error.Message));
    }

    private void SetupAccountActive(int accountId, DateOnly selectedDate, bool isActive)
    {
        _accountService.Setup(service => service.IsAccountActive(accountId, selectedDate))
            .ReturnsAsync(isActive);
    }

    private void SetupBalanceForDate(int accountId, DateOnly monthDate, decimal? balance)
    {
        _repository.Setup(repository => repository.GetBalanceByDateAsync(accountId, monthDate))
            .ReturnsAsync(balance);
    }
}
