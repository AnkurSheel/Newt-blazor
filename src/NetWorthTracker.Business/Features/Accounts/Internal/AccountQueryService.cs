using NetWorthTracker.Business.Features.Accounts.Api;
using NetWorthTracker.Business.Features.Accounts.Persistence;

namespace NetWorthTracker.Business.Features.Accounts.Internal;

internal sealed class AccountQueryService : IAccountQueryService
{
    private readonly IAccountRepository _repository;

    public AccountQueryService(IAccountRepository repository)
    {
        _repository = repository;
    }

    public Task<IReadOnlyList<AccountResponseDTO>> GetAccountsAsync()
    {
        return _repository.GetAllAsync();
    }

    public Task<AccountResponseDTO?> GetAccountByIdAsync(int accountId)
    {
        return _repository.GetByIdAsync(accountId);
    }
}
