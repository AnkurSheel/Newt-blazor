using NetWorthTracker.Business.Features.Accounts.Api;
using NetWorthTracker.Business.Features.MonthlyBalances.Api;

namespace NetWorthTracker.Business.Features.Accounts.Internal;

internal sealed class AccountClosureQueryService : IAccountClosureQueryService
{
    private readonly IAccountQueryService _accounts;
    private readonly IMonthlyBalanceQueryService _balances;
    private readonly TimeProvider _clock;

    public AccountClosureQueryService(
        IAccountQueryService accounts,
        IMonthlyBalanceQueryService balances,
        TimeProvider clock
    )
    {
        _accounts = accounts;
        _balances = balances;
        _clock = clock;
    }

    public async Task<AccountClosureEligibility?> GetAccountClosureEligibilityAsync(int accountId)
    {
        var account = await _accounts.GetAccountByIdAsync(accountId);
        if (account == null || account.ClosedDate.HasValue)
        {
            return null;
        }

        DateOnly? latest = await _balances.GetLastBalanceMonthAsync(accountId);
        var now = _clock.GetLocalNow();

        return new AccountClosureEligibility(account.OpenDate, latest, new DateOnly(now.Year, now.Month, 1));
    }
}
