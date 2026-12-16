using Moq;

using NetWorthTracker.Business.Features.FinancialSummary.Api;
using NetWorthTracker.Business.Features.FinancialSummary.Internal;
using NetWorthTracker.Business.Features.FinancialSummary.Persistence;

namespace NetWorthTracker.Business.Tests;

public sealed class FinancialSummaryServiceTests
{
    private readonly Mock<IFinancialSummaryRepository> _financialSummaryRepository;
    private readonly FinancialSummaryService _financialSummaryService;

    public FinancialSummaryServiceTests()
    {
        _financialSummaryRepository = new Mock<IFinancialSummaryRepository>();
        _financialSummaryService = new FinancialSummaryService(_financialSummaryRepository.Object);
    }

    [Fact]
    public async Task Monthly_changes_are_calculated_from_current_and_previous_summaries()
    {
        var selectedDate = new DateOnly(2026, 4, 1);
        var previousDate = selectedDate.AddMonths(-1);
        _financialSummaryRepository.Setup(value => value.GetMonthlySummaryAsync(selectedDate))
            .ReturnsAsync(new MonthlySummaryDTO(selectedDate, 1200m, 300m));
        _financialSummaryRepository.Setup(value => value.GetMonthlySummaryAsync(previousDate))
            .ReturnsAsync(new MonthlySummaryDTO(previousDate, 1000m, 250m));

        var result = await _financialSummaryService.GetMonthlyNetworthChangeAsync(selectedDate);

        Assert.Multiple(
            () => Assert.Equal(selectedDate, result.SelectedDate),
            () => Assert.Equal(200m, result.AbsoluteAssetChange),
            () => Assert.Equal(0.2f, result.AssetPercentChange),
            () => Assert.Equal(50m, result.AbsoluteLiabilityChange),
            () => Assert.Equal(0.2f, result.LiabilityPercentChange),
            () => Assert.Equal(150m, result.AbsoluteNetWorthChange),
            () => Assert.Equal(0.2f, result.NetWorthPercentChange));
    }

    [Fact]
    public async Task Monthly_changes_are_unavailable_when_the_previous_month_has_no_summary()
    {
        var selectedDate = new DateOnly(2026, 4, 1);
        var previousDate = selectedDate.AddMonths(-1);
        _financialSummaryRepository.Setup(value => value.GetMonthlySummaryAsync(selectedDate))
            .ReturnsAsync(new MonthlySummaryDTO(selectedDate, 1200m, 300m));
        _financialSummaryRepository.Setup(value => value.GetMonthlySummaryAsync(previousDate))
            .ReturnsAsync((MonthlySummaryDTO)null!);

        var result = await _financialSummaryService.GetMonthlyNetworthChangeAsync(selectedDate);

        Assert.Multiple(
            () => Assert.Null(result.AbsoluteAssetChange),
            () => Assert.Null(result.AssetPercentChange),
            () => Assert.Null(result.AbsoluteLiabilityChange),
            () => Assert.Null(result.LiabilityPercentChange),
            () => Assert.Null(result.AbsoluteNetWorthChange),
            () => Assert.Null(result.NetWorthPercentChange));
    }

    [Fact]
    public void Asset_change_is_positive_when_assets_increase()
    {
        var changes = new MonthlyNetworthChangeDTO(
            new DateOnly(2026, 6, 1),
            50,
            null,
            -50,
            null,
            -50,
            null);

        var result = _financialSummaryService.GetChangeDirection(SummaryType.ASSET, changes);

        Assert.Equal(ChangeDirection.Positive, result);
    }

    [Fact]
    public void Liability_change_is_negative_when_liabilities_increase()
    {
        var changes = new MonthlyNetworthChangeDTO(
            new DateOnly(2026, 6, 1),
            -50,
            null,
            50,
            null,
            -50,
            null);

        var result = _financialSummaryService.GetChangeDirection(SummaryType.LIABILITY, changes);

        Assert.Equal(ChangeDirection.Negative, result);
    }

    [Fact]
    public void Net_worth_change_is_positive_when_net_worth_increases()
    {
        var changes = new MonthlyNetworthChangeDTO(
            new DateOnly(2026, 6, 1),
            -50,
            null,
            -50,
            null,
            50,
            null);

        var result = _financialSummaryService.GetChangeDirection(SummaryType.NETWORTH, changes);

        Assert.Equal(ChangeDirection.Positive, result);
    }

    [Fact]
    public void Asset_change_is_zero_when_assets_do_not_change()
    {
        var changes = new MonthlyNetworthChangeDTO(
            new DateOnly(2026, 6, 1),
            0,
            null,
            50,
            null,
            50,
            null);

        var result = _financialSummaryService.GetChangeDirection(SummaryType.ASSET, changes);

        Assert.Equal(ChangeDirection.Zero, result);
    }

    [Fact]
    public void Liability_change_is_unavailable_when_the_change_is_missing()
    {
        var changes = new MonthlyNetworthChangeDTO(
            new DateOnly(2026, 6, 1),
            50,
            null,
            null,
            null,
            50,
            null);

        var result = _financialSummaryService.GetChangeDirection(SummaryType.LIABILITY, changes);

        Assert.Equal(ChangeDirection.Unavailable, result);
    }

    [Fact]
    public void Net_worth_change_is_negative_when_net_worth_decreases()
    {
        var changes = new MonthlyNetworthChangeDTO(
            new DateOnly(2026, 6, 1),
            -50,
            null,
            -50,
            null,
            -50,
            null);

        var result = _financialSummaryService.GetChangeDirection(SummaryType.NETWORTH, changes);

        Assert.Equal(ChangeDirection.Negative, result);
    }

    [Fact]
    public async Task First_monthly_trend_observation_has_no_comparison()
    {
        var selectedDate = new DateOnly(2026, 3, 1);
        _financialSummaryRepository.Setup(value => value.GetMonthlySummariesAsync(selectedDate))
            .ReturnsAsync([new MonthlySummaryDTO(selectedDate, 100m, 0m)]);

        IReadOnlyList<TrendDTO> result = await _financialSummaryService.GetMonthlyTrendsAsync(selectedDate);

        var firstTrend = Assert.Single(result);
        Assert.Multiple(
            () => Assert.Equal(100m, firstTrend.CumulativeNetWorth),
            () => Assert.False(firstTrend.AbsoluteNetWorthChange.HasValue),
            () => Assert.False(firstTrend.NetWorthPercentChange.HasValue));
    }

    [Fact]
    public async Task Monthly_trend_does_not_compare_across_a_missing_month()
    {
        var january = new DateOnly(2026, 1, 1);
        var march = new DateOnly(2026, 3, 1);
        var april = new DateOnly(2026, 4, 1);
        _financialSummaryRepository.Setup(value => value.GetMonthlySummariesAsync(april))
            .ReturnsAsync(
            [
                new MonthlySummaryDTO(january, 100m, 0m),
                new MonthlySummaryDTO(march, 300m, 0m),
                new MonthlySummaryDTO(april, 400m, 0m)
            ]);

        IReadOnlyList<TrendDTO> result = await _financialSummaryService.GetMonthlyTrendsAsync(april);

        var marchTrend = result[1];
        Assert.Multiple(
            () => Assert.Equal(3, result.Count),
            () => Assert.Equal(300m, marchTrend.CumulativeNetWorth),
            () => Assert.False(marchTrend.AbsoluteNetWorthChange.HasValue),
            () => Assert.False(marchTrend.NetWorthPercentChange.HasValue),
            () => Assert.Equal(100m, result[2].AbsoluteNetWorthChange),
            () => Assert.Equal(1f / 3f, result[2].NetWorthPercentChange));
    }

    [Fact]
    public async Task Yearly_trend_does_not_compare_across_a_missing_year()
    {
        var december2024 = new DateOnly(2024, 12, 1);
        var june2026 = new DateOnly(2026, 6, 1);
        var may2027 = new DateOnly(2027, 5, 1);
        _financialSummaryRepository.Setup(value => value.GetYearlySummariesAsync(may2027))
            .ReturnsAsync(
            [
                new MonthlySummaryDTO(december2024, 100m, 0m),
                new MonthlySummaryDTO(june2026, 300m, 0m),
                new MonthlySummaryDTO(may2027, 400m, 0m)
            ]);

        IReadOnlyList<TrendDTO> result = await _financialSummaryService.GetYearlyTrendsAsync(may2027);

        var gapYearTrend = result[1];
        Assert.Multiple(
            () => Assert.Equal(3, result.Count),
            () => Assert.Equal(300m, gapYearTrend.CumulativeNetWorth),
            () => Assert.False(gapYearTrend.AbsoluteNetWorthChange.HasValue),
            () => Assert.False(gapYearTrend.NetWorthPercentChange.HasValue),
            () => Assert.Equal(100m, result[2].AbsoluteNetWorthChange),
            () => Assert.Equal(1f / 3f, result[2].NetWorthPercentChange));
    }

    [Fact]
    public async Task Monthly_increase_from_zero_shows_the_dollar_change_and_unavailable_percentage()
    {
        var previousDate = new DateOnly(2026, 2, 1);
        var selectedDate = new DateOnly(2026, 3, 1);
        _financialSummaryRepository.Setup(value => value.GetMonthlySummaryAsync(previousDate))
            .ReturnsAsync(new MonthlySummaryDTO(previousDate, 0m, 0m));
        _financialSummaryRepository.Setup(value => value.GetMonthlySummaryAsync(selectedDate))
            .ReturnsAsync(new MonthlySummaryDTO(selectedDate, 100m, 0m));

        var result = await _financialSummaryService.GetMonthlyNetworthChangeAsync(selectedDate);

        Assert.Multiple(
            () => Assert.Equal(100m, result.AbsoluteNetWorthChange),
            () => Assert.False(result.NetWorthPercentChange.HasValue));
    }

    [Fact]
    public async Task Improvement_with_a_negative_starting_net_worth_has_no_percentage()
    {
        var previousDate = new DateOnly(2026, 2, 1);
        var selectedDate = new DateOnly(2026, 3, 1);
        _financialSummaryRepository.Setup(value => value.GetMonthlySummaryAsync(previousDate))
            .ReturnsAsync(new MonthlySummaryDTO(previousDate, 0m, 100m));
        _financialSummaryRepository.Setup(value => value.GetMonthlySummaryAsync(selectedDate))
            .ReturnsAsync(new MonthlySummaryDTO(selectedDate, 0m, 50m));

        var result = await _financialSummaryService.GetMonthlyNetworthChangeAsync(selectedDate);

        Assert.Multiple(
            () => Assert.Equal(50m, result.AbsoluteNetWorthChange),
            () => Assert.False(result.NetWorthPercentChange.HasValue));
    }

    [Fact]
    public async Task Net_worth_drop_to_zero_is_shown_as_minus_100_percent()
    {
        var previousDate = new DateOnly(2026, 2, 1);
        var selectedDate = new DateOnly(2026, 3, 1);
        _financialSummaryRepository.Setup(value => value.GetMonthlySummaryAsync(previousDate))
            .ReturnsAsync(new MonthlySummaryDTO(previousDate, 100m, 0m));
        _financialSummaryRepository.Setup(value => value.GetMonthlySummaryAsync(selectedDate))
            .ReturnsAsync(new MonthlySummaryDTO(selectedDate, 0m, 0m));

        var result = await _financialSummaryService.GetMonthlyNetworthChangeAsync(selectedDate);

        Assert.Multiple(
            () => Assert.Equal(-100m, result.AbsoluteNetWorthChange),
            () => Assert.Equal(-1f, result.NetWorthPercentChange));
    }

    [Fact]
    public async Task Unchanged_zero_net_worth_has_zero_change_and_unavailable_percentage()
    {
        var previousDate = new DateOnly(2026, 2, 1);
        var selectedDate = new DateOnly(2026, 3, 1);
        _financialSummaryRepository.Setup(value => value.GetMonthlySummaryAsync(previousDate))
            .ReturnsAsync(new MonthlySummaryDTO(previousDate, 0m, 0m));
        _financialSummaryRepository.Setup(value => value.GetMonthlySummaryAsync(selectedDate))
            .ReturnsAsync(new MonthlySummaryDTO(selectedDate, 0m, 0m));

        var result = await _financialSummaryService.GetMonthlyNetworthChangeAsync(selectedDate);

        Assert.Multiple(
            () => Assert.Equal(0m, result.AbsoluteNetWorthChange),
            () => Assert.False(result.NetWorthPercentChange.HasValue));
    }

    [Fact]
    public async Task Crossing_from_positive_to_negative_has_signed_change_and_unavailable_percentage()
    {
        var previousDate = new DateOnly(2026, 2, 1);
        var selectedDate = new DateOnly(2026, 3, 1);
        _financialSummaryRepository.Setup(value => value.GetMonthlySummaryAsync(previousDate))
            .ReturnsAsync(new MonthlySummaryDTO(previousDate, 100m, 0m));
        _financialSummaryRepository.Setup(value => value.GetMonthlySummaryAsync(selectedDate))
            .ReturnsAsync(new MonthlySummaryDTO(selectedDate, 0m, 100m));

        var result = await _financialSummaryService.GetMonthlyNetworthChangeAsync(selectedDate);

        Assert.Multiple(
            () => Assert.Equal(-200m, result.AbsoluteNetWorthChange),
            () => Assert.False(result.NetWorthPercentChange.HasValue));
    }

    [Fact]
    public async Task Large_change_after_crossing_zero_keeps_its_actual_percentage()
    {
        var january = new DateOnly(2026, 1, 1);
        var february = new DateOnly(2026, 2, 1);
        var march = new DateOnly(2026, 3, 1);
        _financialSummaryRepository.Setup(value => value.GetMonthlySummariesAsync(march))
            .ReturnsAsync(
            [
                new MonthlySummaryDTO(january, 0m, 1000m),
                new MonthlySummaryDTO(february, 10m, 0m),
                new MonthlySummaryDTO(march, 1000m, 0m)
            ]);

        IReadOnlyList<TrendDTO> result = await _financialSummaryService.GetMonthlyTrendsAsync(march);

        Assert.Multiple(
            () => Assert.Equal(1010m, result[1].AbsoluteNetWorthChange),
            () => Assert.False(result[1].NetWorthPercentChange.HasValue),
            () => Assert.Equal(990m, result[2].AbsoluteNetWorthChange),
            () => Assert.Equal(99f, result[2].NetWorthPercentChange));
    }

    [Fact]
    public async Task Yearly_net_worth_changes_are_returned_in_order()
    {
        var firstDate = new DateOnly(2024, 12, 1);
        var secondDate = new DateOnly(2025, 12, 1);
        var selectedDate = new DateOnly(2026, 6, 1);
        _financialSummaryRepository.Setup(value => value.GetYearlySummariesAsync(selectedDate))
            .ReturnsAsync(
            [
                new MonthlySummaryDTO(firstDate, 120m, 20m),
                new MonthlySummaryDTO(secondDate, 180m, 30m),
                new MonthlySummaryDTO(selectedDate, 100m, 10m)
            ]);

        IReadOnlyList<TrendDTO> result = await _financialSummaryService.GetYearlyTrendsAsync(selectedDate);

        Assert.Multiple(
            () => Assert.Equal(3, result.Count),
            () => Assert.Equal(firstDate, result[0].SelectedDate),
            () => Assert.Equal(100m, result[0].CumulativeNetWorth),
            () => Assert.False(result[0].AbsoluteNetWorthChange.HasValue),
            () => Assert.False(result[0].NetWorthPercentChange.HasValue),
            () => Assert.Equal(secondDate, result[1].SelectedDate),
            () => Assert.Equal(150m, result[1].CumulativeNetWorth),
            () => Assert.Equal(50m, result[1].AbsoluteNetWorthChange),
            () => Assert.Equal(0.5f, result[1].NetWorthPercentChange),
            () => Assert.Equal(selectedDate, result[2].SelectedDate),
            () => Assert.Equal(90m, result[2].CumulativeNetWorth),
            () => Assert.Equal(-60m, result[2].AbsoluteNetWorthChange),
            () => Assert.Equal(-0.4f, result[2].NetWorthPercentChange));
    }

    [Fact]
    public async Task Monthly_trends_are_empty_when_no_summaries_exist()
    {
        var selectedDate = new DateOnly(2026, 6, 1);
        _financialSummaryRepository.Setup(value => value.GetMonthlySummariesAsync(selectedDate))
            .ReturnsAsync(Array.Empty<MonthlySummaryDTO>());

        IReadOnlyList<TrendDTO> result = await _financialSummaryService.GetMonthlyTrendsAsync(selectedDate);

        Assert.Empty(result);
    }

    [Fact]
    public async Task Yearly_trends_are_empty_when_no_summaries_exist()
    {
        var selectedDate = new DateOnly(2026, 6, 1);
        _financialSummaryRepository.Setup(value => value.GetYearlySummariesAsync(selectedDate))
            .ReturnsAsync(Array.Empty<MonthlySummaryDTO>());

        IReadOnlyList<TrendDTO> result = await _financialSummaryService.GetYearlyTrendsAsync(selectedDate);

        Assert.Empty(result);
    }
}
