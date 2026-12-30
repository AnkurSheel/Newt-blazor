namespace NetWorthTracker.Business.Features.Accounts.Api;

public interface IAccountClosureQueryService
{
    Task<AccountClosureEligibility?> GetAccountClosureEligibilityAsync(int accountId);
}
