using NetWorthTracker.Business.Features.MonthlyBalances.Api;
using NetWorthTracker.Business.Results;

namespace NetWorthTracker.Stories.Services;

internal sealed class MonthlyBalanceStoryService : IMonthlyBalanceService
{
    public Task<Result> AddMonthlyBalanceAsync(MonthlyBalanceCreateDTO monthlyBalanceCreateDto) =>
        throw new NotSupportedException("Monthly Balance entry is not supported in this story fixture.");

    public Task<decimal?> GetBalanceByDateAsync(int accountId, DateOnly monthDate) =>
        throw new NotSupportedException("Monthly Balance lookup is not supported in this story fixture.");
}
