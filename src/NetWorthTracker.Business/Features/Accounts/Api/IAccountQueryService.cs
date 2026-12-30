namespace NetWorthTracker.Business.Features.Accounts.Api;

public interface IAccountQueryService
{
    Task<IReadOnlyList<AccountResponseDTO>> GetAccountsAsync();

    Task<AccountResponseDTO?> GetAccountByIdAsync(int accountId);
}
