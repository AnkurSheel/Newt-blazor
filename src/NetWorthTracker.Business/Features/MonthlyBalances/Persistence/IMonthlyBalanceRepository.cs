using NetWorthTracker.Business.Features.MonthlyBalances.Api;

namespace NetWorthTracker.Business.Features.MonthlyBalances.Persistence;

public interface IMonthlyBalanceRepository
{
    Task<DateOnly?> GetLastBalanceMonthAsync(int accountId);

    Task AddAsync(MonthlyBalanceCreateDTO monthlyBalance);

    Task<IReadOnlyList<MonthlyBalanceRow>> GetBalancesForMonthAsync(DateOnly monthDate);

    Task<decimal?> GetBalanceForMonthAsync(int accountId, DateOnly monthDate);
}
