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
            return new MonthlyNetworthChangeDTO(
                selectedDate,
                null,
                null,
                null,
                null,
                null,
                null);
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

    public ChangeDirection GetChangeDirection(SummaryType summaryType, MonthlyNetworthChangeDTO changes)
    {
        decimal? change = summaryType switch
        {
            SummaryType.ASSET => changes.AbsoluteAssetChange,
            SummaryType.LIABILITY => changes.AbsoluteLiabilityChange,
            SummaryType.NETWORTH => changes.AbsoluteNetWorthChange,
            _ => throw new ArgumentOutOfRangeException(nameof(summaryType), summaryType, null)
        };

        return change switch
        {
            null => ChangeDirection.Unavailable,
            0 => ChangeDirection.Zero,
            > 0 => summaryType != SummaryType.LIABILITY ? ChangeDirection.Positive : ChangeDirection.Negative,
            < 0 => summaryType != SummaryType.LIABILITY ? ChangeDirection.Negative : ChangeDirection.Positive
        };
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
        trends.Add(new TrendDTO(monthlySummary.SelectedDate, monthlySummary.NetWorth, null, null));
        for (var i = 1; i < monthlySummaries.Count; i++)
        {
            monthlySummary = monthlySummaries[i];
            var previousMonthlySummary = monthlySummaries[i - 1];
            var hasPreviousMonth = monthlySummary.SelectedDate == previousMonthlySummary.SelectedDate.AddMonths(1);
            var trend = new TrendDTO(
                monthlySummary.SelectedDate,
                monthlySummary.NetWorth,
                hasPreviousMonth
                    ? CalculateAbsoluteChange(monthlySummary.NetWorth, previousMonthlySummary.NetWorth)
                    : null,
                hasPreviousMonth
                    ? CalculatePercentageChange(monthlySummary.NetWorth, previousMonthlySummary.NetWorth)
                    : null);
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
        trends.Add(new TrendDTO(yearlySummary.SelectedDate, yearlySummary.NetWorth, null, null));
        for (var i = 1; i < yearlySummaries.Count; i++)
        {
            yearlySummary = yearlySummaries[i];
            var previousYearlySummary = yearlySummaries[i - 1];
            var hasPreviousYear = yearlySummary.SelectedDate.Year == previousYearlySummary.SelectedDate.Year + 1;
            var trend = new TrendDTO(
                yearlySummary.SelectedDate,
                yearlySummary.NetWorth,
                hasPreviousYear
                    ? CalculateAbsoluteChange(yearlySummary.NetWorth, previousYearlySummary.NetWorth)
                    : null,
                hasPreviousYear
                    ? CalculatePercentageChange(yearlySummary.NetWorth, previousYearlySummary.NetWorth)
                    : null);
            trends.Add(trend);
        }

        return trends;
    }

    private decimal CalculateAbsoluteChange(decimal currentValue, decimal previous)
    {
        return currentValue - previous;
    }

    private float? CalculatePercentageChange(decimal currentValue, decimal previous)
    {
        if (previous <= 0m || currentValue < 0m)
        {
            return null;
        }

        var actualChange = currentValue - previous;

        return (float)(actualChange / previous);
    }
}
