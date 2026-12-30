using Moq;

using NetWorthTracker.Business.Features.Accounts.Api;
using NetWorthTracker.Business.Features.MonthlyBalances.Api;
using NetWorthTracker.Business.Features.MonthlyBalances.Internal;
using NetWorthTracker.Business.Features.MonthlyBalances.Persistence;
using NetWorthTracker.TestHelpers;

namespace NetWorthTracker.Business.Tests.Features.MonthlyBalances;

public sealed class MonthlyBalancePersistenceServiceTests
{
    private readonly Mock<IMonthlyBalanceRepository> _repository = new();
    private readonly Mock<IAccountQueryService> _accountService = new();
    private readonly IMonthlyBalancePersistenceService _monthlyBalanceService;

    public MonthlyBalancePersistenceServiceTests()
    {
        _monthlyBalanceService = new MonthlyBalancePersistenceService(_repository.Object, _accountService.Object);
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
            () => Assert.Equal(MonthlyBalanceErrors.AccountNotEligible, result.Error),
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
            () => Assert.Equal(MonthlyBalanceErrors.AccountNotEligible, result.Error),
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
            () => Assert.Equal(MonthlyBalanceErrors.DuplicateBalance, result.Error),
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

        Assert.Equal(MonthlyBalanceErrors.DuplicateBalance, result.Error);
    }

    private void SetupBalanceForMonth(int accountId, DateOnly monthDate, decimal? balance)
    {
        _repository.Setup(repository => repository.GetBalanceForMonthAsync(accountId, monthDate))
            .ReturnsAsync(balance);
    }
}
