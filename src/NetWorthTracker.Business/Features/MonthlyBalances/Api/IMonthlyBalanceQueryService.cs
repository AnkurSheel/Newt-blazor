namespace NetWorthTracker.Business.Features.MonthlyBalances.Api;

public interface IMonthlyBalanceQueryService
{
    Task<IReadOnlyList<MonthlyCheckinResponseDTO>> GetMonthlyBalancesForMonthAsync(DateOnly monthDate);

    Task<decimal?> GetBalanceForMonthAsync(int accountId, DateOnly monthDate);

    Task<DateOnly?> GetLastBalanceMonthAsync(int accountId);
}
