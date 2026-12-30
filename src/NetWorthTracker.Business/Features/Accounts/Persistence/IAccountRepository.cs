using NetWorthTracker.Business.Features.Accounts.Api;
using NetWorthTracker.Business.Persistence;

namespace NetWorthTracker.Business.Features.Accounts.Persistence;

public interface IAccountRepository
{
    Task<IReadOnlyList<AccountResponseDTO>> GetAllAsync();

    Task<AccountResponseDTO?> GetByIdAsync(int accountId);

    Task<bool> TryCloseAsync(IUnitOfWork unitOfWork, int accountId, DateOnly month);

    Task AddAsync(AccountCreateDTO account);
}
