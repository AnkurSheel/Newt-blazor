using NetWorthTracker.Business.Features.FinancialSummary.Api;

namespace NetWorthTracker.UI.Feature.Dashboard;

public partial class Dashboard
{
    private readonly IFinancialSummaryService _financialSummaryService;
    private readonly TimeProvider _clock;
    private TrendChartData _monthlyTrendData = TrendChartData.Empty;
    private TrendChartData _yearlyTrendData = TrendChartData.Empty;

    public Dashboard(IFinancialSummaryService financialSummaryService, TimeProvider clock)
    {
        _financialSummaryService = financialSummaryService;
        _clock = clock;
    }

    protected override async Task OnInitializedAsync()
    {
        var now = _clock.GetLocalNow();
        var currentMonth = new DateOnly(now.Year, now.Month, 1);
        Task<IReadOnlyList<TrendDTO>> monthlyTrendsAsyncTask =
            _financialSummaryService.GetMonthlyTrendsAsync(currentMonth);
        Task<IReadOnlyList<TrendDTO>> yearlyTrendsAsyncTask =
            _financialSummaryService.GetYearlyTrendsAsync(currentMonth);

        await Task.WhenAll(monthlyTrendsAsyncTask, yearlyTrendsAsyncTask);
        _monthlyTrendData = TrendChartDataMapper.Map(monthlyTrendsAsyncTask.Result, false);
        _yearlyTrendData = TrendChartDataMapper.Map(yearlyTrendsAsyncTask.Result, true);
    }
}
