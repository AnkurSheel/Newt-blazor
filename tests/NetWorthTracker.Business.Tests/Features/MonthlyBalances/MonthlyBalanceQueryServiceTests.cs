using Moq;

using NetWorthTracker.Business.Features.Accounts.Api;
using NetWorthTracker.Business.Features.MonthlyBalances.Api;
using NetWorthTracker.Business.Features.MonthlyBalances.Internal;
using NetWorthTracker.Business.Features.MonthlyBalances.Persistence;
using NetWorthTracker.TestHelpers;

namespace NetWorthTracker.Business.Tests.Features.MonthlyBalances;

public sealed class MonthlyBalanceQueryServiceTests
{
    private readonly Mock<IMonthlyBalanceRepository> _repository = new();
    private readonly Mock<IAccountQueryService> _accountService = new();
    private readonly IMonthlyBalanceQueryService _queries;

    public MonthlyBalanceQueryServiceTests()
    {
        _queries = new MonthlyBalanceQueryService(_repository.Object, _accountService.Object);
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

        IReadOnlyList<MonthlyCheckinResponseDTO> rows = await _queries.GetMonthlyBalancesForMonthAsync(month);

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

        IReadOnlyList<MonthlyCheckinResponseDTO> rows = await _queries.GetMonthlyBalancesForMonthAsync(month);

        Assert.Equal<MonthlyCheckinResponseDTO>(
            [
                new MonthlyCheckinResponseDTO(5, "Cash", AccountType.ASSET, null),
                new MonthlyCheckinResponseDTO(7, "Loan", AccountType.LIABILITY, 125m),
                new MonthlyCheckinResponseDTO(9, "Savings", AccountType.ASSET, 0m)
            ],
            rows);
    }
}
