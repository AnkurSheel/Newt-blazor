using Moq;

using NetWorthTracker.Business.Features.Accounts.Api;
using NetWorthTracker.Business.Features.Accounts.Internal;
using NetWorthTracker.Business.Features.MonthlyBalances.Api;
using NetWorthTracker.TestHelpers;

namespace NetWorthTracker.Business.Tests.Features.Accounts;

public sealed class AccountClosureQueryServiceTests
{
    private readonly Mock<IAccountQueryService> _accounts = new();
    private readonly Mock<IMonthlyBalanceQueryService> _balances = new();
    private readonly AccountClosureQueryService _queries;

    public AccountClosureQueryServiceTests()
    {
        var clock = new FixedClock(
            new DateTimeOffset(
                2026,
                12,
                15,
                12,
                0,
                0,
                TimeSpan.Zero));
        _queries = new AccountClosureQueryService(_accounts.Object, _balances.Object, clock);
    }

    [Theory]
    [InlineData(0, 0, false)]
    [InlineData(0, 1, true)]
    [InlineData(8, 7, false)]
    [InlineData(8, 8, false)]
    [InlineData(8, 9, true)]
    [InlineData(11, 12, true)]
    [InlineData(12, 12, false)]
    [InlineData(12, 13, false)]
    [InlineData(0, 13, false)]
    public async Task Closure_requires_a_month_after_opening_and_balances_through_today(
        int balanceMonth,
        int selectedMonth,
        bool allowed
    )
    {
        var opening = new DateOnly(2025, 12, 1);
        var month = opening.AddMonths(selectedMonth);
        _accounts.Setup(service => service.GetAccountByIdAsync(1))
            .ReturnsAsync(new AccountResponseDTO { Id = 1, Name = "Checking", OpenDate = opening });
        _balances.Setup(service => service.GetLastBalanceMonthAsync(1))
            .ReturnsAsync(balanceMonth == 0 ? null : opening.AddMonths(balanceMonth));

        var eligibility = await _queries.GetAccountClosureEligibilityAsync(1);

        Assert.NotNull(eligibility);
        Assert.Equal(allowed, eligibility.Allows(month));
    }
}
