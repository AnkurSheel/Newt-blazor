using NetWorthTracker.Business.Features.FinancialSummary.Api;
using NetWorthTracker.Business.Features.FinancialSummary.Persistence;

namespace NetWorthTracker.Business.Features.FinancialSummary.Internal;

internal sealed class FinancialSummaryService : IFinancialSummaryService
{
    private readonly IFinancialSummaryRepository _financialSummaryRepository;

    public FinancialSummaryService(IFinancialSummaryRepository financialSummaryRepository)
    {
        _financialSummaryRepository = financialSummaryRepository;
    }

    public async Task<MonthlySummaryDTO?> GetMonthlySummary(DateOnly selectedDate)
    {
        return await _financialSummaryRepository.GetMonthlySummaryAsync(selectedDate);
    }

    public async Task<MonthlyNetworthChangeDTO> GetMonthlyNetworthChangeAsync(DateOnly selectedDate)
    {
        var previousMonthDate = selectedDate.AddMonths(-1);
        Task<MonthlySummaryDTO?> currentMonthlySummaryAsyncTask =
            _financialSummaryRepository.GetMonthlySummaryAsync(selectedDate);
        Task<MonthlySummaryDTO?> previousMonthlySummaryAsyncTask =
            _financialSummaryRepository.GetMonthlySummaryAsync(previousMonthDate);

        await Task.WhenAll(currentMonthlySummaryAsyncTask, previousMonthlySummaryAsyncTask);

        var currentMonthlySummary = currentMonthlySummaryAsyncTask.Result;
        var previousMonthlySummary = previousMonthlySummaryAsyncTask.Result;

        if (currentMonthlySummary is null || previousMonthlySummary is null)
        {
            return new MonthlyNetworthChangeDTO(selectedDate, null, null, null, null, null, null);
        }

        return new MonthlyNetworthChangeDTO(
            currentMonthlySummary.SelectedDate,
            CalculateAbsoluteChange(currentMonthlySummary.TotalAssets, previousMonthlySummary.TotalAssets),
            CalculatePercentageChange(currentMonthlySummary.TotalAssets, previousMonthlySummary.TotalAssets),
            CalculateAbsoluteChange(currentMonthlySummary.TotalLiabilities, previousMonthlySummary.TotalLiabilities),
            CalculatePercentageChange(currentMonthlySummary.TotalLiabilities, previousMonthlySummary.TotalLiabilities),
            CalculateAbsoluteChange(currentMonthlySummary.NetWorth, previousMonthlySummary.NetWorth),
            CalculatePercentageChange(currentMonthlySummary.NetWorth, previousMonthlySummary.NetWorth));
    }

    public async Task<IReadOnlyList<TrendDTO>> GetMonthlyTrendsAsync(DateOnly selectedDate)
    {
        IReadOnlyList<MonthlySummaryDTO> monthlySummaries =
            await _financialSummaryRepository.GetMonthlySummariesAsync(selectedDate);

        if (monthlySummaries.Count == 0)
        {
            return Array.Empty<TrendDTO>();
        }

        var trends = new List<TrendDTO>();
        var monthlySummary = monthlySummaries[0];
        trends.Add(new TrendDTO(monthlySummary.SelectedDate, monthlySummary.NetWorth, 0, 0));
        for (var i = 1; i < monthlySummaries.Count; i++)
        {
            monthlySummary = monthlySummaries[i];
            var previousMonthlySummary = monthlySummaries[i - 1];
            var trend = new TrendDTO(
                monthlySummary.SelectedDate,
                monthlySummary.NetWorth,
                CalculateAbsoluteChange(monthlySummary.NetWorth, previousMonthlySummary.NetWorth),
                CalculatePercentageChange(monthlySummary.NetWorth, previousMonthlySummary.NetWorth));
            trends.Add(trend);
        }

        return trends;
    }

    public async Task<IReadOnlyList<TrendDTO>> GetYearlyTrendsAsync(DateOnly selectedDate)
    {
        IReadOnlyList<MonthlySummaryDTO> yearlySummaries =
            await _financialSummaryRepository.GetYearlySummariesAsync(selectedDate);

        if (yearlySummaries.Count == 0)
        {
            return Array.Empty<TrendDTO>();
        }

        var trends = new List<TrendDTO>();
        var yearlySummary = yearlySummaries[0];
        trends.Add(new TrendDTO(yearlySummary.SelectedDate, yearlySummary.NetWorth, 0, 0));
        for (var i = 1; i < yearlySummaries.Count; i++)
        {
            yearlySummary = yearlySummaries[i];
            var previousYearlySummary = yearlySummaries[i - 1];
            var trend = new TrendDTO(
                yearlySummary.SelectedDate,
                yearlySummary.NetWorth,
                CalculateAbsoluteChange(yearlySummary.NetWorth, previousYearlySummary.NetWorth),
                CalculatePercentageChange(yearlySummary.NetWorth, previousYearlySummary.NetWorth));
            trends.Add(trend);
        }

        return trends;
    }

    private decimal CalculateAbsoluteChange(decimal currentValue, decimal previous)
    {
        if (previous == 0m)
        {
            return 0;
        }

        return currentValue - previous;
    }

    private float CalculatePercentageChange(decimal currentValue, decimal previous)
    {
        if (previous == 0m)
        {
            return 0;
        }

        var actualChange = currentValue - previous;

        return (float)(actualChange / previous);
    }
}
