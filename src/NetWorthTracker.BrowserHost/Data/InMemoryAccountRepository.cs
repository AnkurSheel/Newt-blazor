using NetWorthTracker.Business.Features.Accounts.Api;
using NetWorthTracker.Business.Features.Accounts.Persistence;

namespace NetWorthTracker.BrowserHost.Data;

internal sealed class InMemoryAccountRepository(InMemoryFinancialDataStore store) : IAccountRepository
{
    public Task<IReadOnlyList<AccountResponseDTO>> GetAllAsync(DateOnly selectedDate)
    {
        return Task.FromResult(store.GetAccounts(selectedDate));
    }

    public Task<AccountResponseDTO?> GetByIdAsync(int accountId, DateOnly selectedDate)
    {
        return Task.FromResult(store.GetAccount(accountId, selectedDate));
    }

    public Task AddAsync(AccountCreateDTO account)
    {
        store.AddAccount(account);
        return Task.CompletedTask;
    }
}
