using NetWorthTracker.Business.Results;

namespace NetWorthTracker.Business.Features.MonthlyBalances.Api;

public interface IMonthlyBalanceService
{
    Task<Result> AddMonthlyBalanceAsync(MonthlyBalanceCreateDTO monthlyBalanceCreateDto);

    Task<IReadOnlyList<MonthlyCheckinResponseDTO>> GetMonthlyBalancesForMonthAsync(DateOnly monthDate);

    Task<decimal?> GetBalanceForMonthAsync(int accountId, DateOnly monthDate);
}
