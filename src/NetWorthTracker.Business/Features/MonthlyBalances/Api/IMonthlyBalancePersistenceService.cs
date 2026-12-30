using NetWorthTracker.Business.Results;

namespace NetWorthTracker.Business.Features.MonthlyBalances.Api;

public interface IMonthlyBalancePersistenceService
{
    Task<Result> AddMonthlyBalanceAsync(MonthlyBalanceCreateDTO monthlyBalanceCreateDto);
}
