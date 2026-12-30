using NetWorthTracker.Business.Results;

namespace NetWorthTracker.Business.Features.Accounts.Api;

public interface IAccountService
{
    Task<IReadOnlyList<AccountResponseDTO>> GetAccountsAsync();

    Task<Result> AddAccountAsync(AccountCreateDTO account);

    Task<AccountResponseDTO?> GetAccountByIdAsync(int accountId);
}
