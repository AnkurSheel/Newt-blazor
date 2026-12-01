using NetWorthTracker.Business.Features.MonthlyBalances.Api;
using NetWorthTracker.Business.Features.MonthlyBalances.Persistence;

namespace NetWorthTracker.BrowserHost.Data;

internal sealed class InMemoryMonthlyBalanceRepository(InMemoryFinancialDataStore store) : IMonthlyBalanceRepository
{
    public Task AddAsync(MonthlyBalanceCreateDTO monthlyBalance)
    {
        store.AddBalance(monthlyBalance);
        return Task.CompletedTask;
    }

    public Task<decimal?> GetBalanceByDateAsync(int accountId, DateOnly monthDate)
    {
        return Task.FromResult(store.GetBalance(accountId, monthDate));
    }
}
