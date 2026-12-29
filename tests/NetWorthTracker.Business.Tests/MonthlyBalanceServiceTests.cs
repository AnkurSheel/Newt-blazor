using Moq;

using NetWorthTracker.Business.Features.Accounts.Api;
using NetWorthTracker.Business.Features.MonthlyBalances.Api;
using NetWorthTracker.Business.Features.MonthlyBalances.Internal;
using NetWorthTracker.Business.Features.MonthlyBalances.Persistence;
using NetWorthTracker.TestHelpers;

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
    public async Task Check_in_includes_the_opening_month_and_excludes_the_closing_month()
    {
        var month = new DateOnly(2026, 6, 1);
        _accountService.Setup(service => service.GetAccountsAsync())
            .ReturnsAsync(
            [
                AccountTestHelpers.CreateAccountResponseDto(1, "Opening", month),
                AccountTestHelpers.CreateAccountResponseDto(2, "Closing", closedDate: month),
                AccountTestHelpers.CreateAccountResponseDto(3, "Future", month.AddMonths(1)),
                AccountTestHelpers.CreateAccountResponseDto(4, "Historical", closedDate: month.AddMonths(1))
            ]);
        _repository.Setup(repository => repository.GetBalancesForMonthAsync(month))
            .ReturnsAsync([]);

        IReadOnlyList<MonthlyCheckinResponseDTO> rows =
            await _monthlyBalanceService.GetMonthlyBalancesForMonthAsync(month);

        Assert.Equal([1, 4], rows.Select(row => row.AccountId));
    }

    [Fact]
    public async Task Check_in_matches_balances_by_account_and_preserves_missing_and_zero_amounts()
    {
        var month = new DateOnly(2026, 6, 1);
        _accountService.Setup(service => service.GetAccountsAsync())
            .ReturnsAsync(
            [
                AccountTestHelpers.CreateAccountResponseDto(5, "Cash"),
                AccountTestHelpers.CreateAccountResponseDto(7, "Loan", type: AccountType.LIABILITY),
                AccountTestHelpers.CreateAccountResponseDto(9, "Savings")
            ]);
        _repository.Setup(repository => repository.GetBalancesForMonthAsync(month))
            .ReturnsAsync([new MonthlyBalanceRow(9, 0m), new MonthlyBalanceRow(7, 125m)]);

        IReadOnlyList<MonthlyCheckinResponseDTO> rows =
            await _monthlyBalanceService.GetMonthlyBalancesForMonthAsync(month);

        Assert.Equal<MonthlyCheckinResponseDTO>(
            [
                new MonthlyCheckinResponseDTO(5, "Cash", AccountType.ASSET, null),
                new MonthlyCheckinResponseDTO(7, "Loan", AccountType.LIABILITY, 125m),
                new MonthlyCheckinResponseDTO(9, "Savings", AccountType.ASSET, 0m)
            ],
            rows);
    }

    [Fact]
    public async Task New_balance_for_an_active_account_is_dated_the_first_day_of_the_month()
    {
        var accountId = 12;
        var balanceDate = new DateOnly(2026, 6, 15);
        var monthStart = new DateOnly(2026, 6, 1);
        var amount = 1250m;
        _accountService.Setup(service => service.GetAccountByIdAsync(accountId))
            .ReturnsAsync(AccountTestHelpers.CreateAccountResponseDto(accountId, openDate: monthStart));
        SetupBalanceForMonth(accountId, monthStart, null);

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
    public async Task Balance_is_rejected_when_the_account_does_not_exist()
    {
        const int accountId = 12;
        _accountService.Setup(service => service.GetAccountByIdAsync(accountId))
            .ReturnsAsync((AccountResponseDTO?)null);

        var result = await _monthlyBalanceService.AddMonthlyBalanceAsync(
            new MonthlyBalanceCreateDTO(accountId, new DateOnly(2026, 6, 15), 1250m));

        Assert.Multiple(
            () => Assert.Equal(MonthlyBalanceErrors.AccountNotEligible.Code, result.Error.Code),
            () => Assert.Equal(MonthlyBalanceErrors.AccountNotEligible.Message, result.Error.Message),
            () => _repository.Verify(
                repository => repository.AddAsync(It.IsAny<MonthlyBalanceCreateDTO>()),
                Times.Never));
    }

    [Theory]
    [InlineData(1, 6)]
    [InlineData(7, 12)]
    public async Task Balance_is_rejected_in_the_closing_month_or_before_opening(int openingMonth, int closingMonth)
    {
        const int accountId = 12;
        _accountService.Setup(service => service.GetAccountByIdAsync(accountId))
            .ReturnsAsync(
                AccountTestHelpers.CreateAccountResponseDto(
                    accountId,
                    openDate: new DateOnly(2026, openingMonth, 1),
                    closedDate: new DateOnly(2026, closingMonth, 1)));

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
        _accountService.Setup(service => service.GetAccountByIdAsync(accountId))
            .ReturnsAsync(AccountTestHelpers.CreateAccountResponseDto(accountId, openDate: monthStart));
        SetupBalanceForMonth(accountId, monthStart, 0m);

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
        _accountService.Setup(service => service.GetAccountByIdAsync(accountId))
            .ReturnsAsync(AccountTestHelpers.CreateAccountResponseDto(accountId, openDate: monthStart));
        SetupBalanceForMonth(accountId, monthStart, null);
        _repository.Setup(repository => repository.AddAsync(It.IsAny<MonthlyBalanceCreateDTO>()))
            .ThrowsAsync(new DuplicateMonthlyBalanceException(new Exception()));

        var result = await _monthlyBalanceService.AddMonthlyBalanceAsync(
            new MonthlyBalanceCreateDTO(accountId, monthStart, 1250m));

        Assert.Multiple(
            () => Assert.Equal(MonthlyBalanceErrors.DuplicateBalance.Code, result.Error.Code),
            () => Assert.Equal(MonthlyBalanceErrors.DuplicateBalance.Message, result.Error.Message));
    }

    private void SetupBalanceForMonth(int accountId, DateOnly monthDate, decimal? balance)
    {
        _repository.Setup(repository => repository.GetBalanceForMonthAsync(accountId, monthDate))
            .ReturnsAsync(balance);
    }
}
