using NetWorthTracker.Business.Results;

namespace NetWorthTracker.Business.Features.Accounts.Api;

public interface IAccountPersistenceService
{
    Task<Result> AddAccountAsync(AccountCreateDTO account);

    Task<Result> CloseAccountAsync(int accountId, DateOnly month);
}
