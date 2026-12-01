using NetWorthTracker.Business.Features.FinancialSummary.Api;
using NetWorthTracker.Business.Features.FinancialSummary.Persistence;

namespace NetWorthTracker.BrowserHost.Data;

internal sealed class InMemoryFinancialSummaryRepository(InMemoryFinancialDataStore store) : IFinancialSummaryRepository
{
    public Task<MonthlySummaryDTO?> GetMonthlySummaryAsync(DateOnly selectedDate)
    {
        return Task.FromResult(store.GetMonthlySummary(selectedDate));
    }

    public Task<IReadOnlyList<MonthlySummaryDTO>> GetMonthlySummariesAsync(DateOnly selectedDate)
    {
        return Task.FromResult(store.GetMonthlySummaries(selectedDate));
    }

    public Task<IReadOnlyList<MonthlySummaryDTO>> GetYearlySummariesAsync(DateOnly selectedDate)
    {
        return Task.FromResult(store.GetYearlySummaries(selectedDate));
    }
}
