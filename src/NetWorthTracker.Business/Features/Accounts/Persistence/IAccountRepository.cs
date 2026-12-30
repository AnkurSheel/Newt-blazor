using NetWorthTracker.Business.Features.Accounts.Api;

namespace NetWorthTracker.Business.Features.Accounts.Persistence;

public interface IAccountRepository
{
    Task<IReadOnlyList<AccountResponseDTO>> GetAllAsync();

    Task<AccountResponseDTO?> GetByIdAsync(int accountId);

    Task AddAsync(AccountCreateDTO account);
}
