using NetWorthTracker.Business.Features.FinancialSummary.Api;

namespace NetWorthTracker.Stories.Services;

internal sealed class FinancialSummaryStoryService : IFinancialSummaryService
{
    private static readonly DateOnly SelectedDate = new(2026, 6, 1);
    private static readonly IReadOnlyDictionary<DateOnly, MonthlySummaryDTO> Summaries =
        new Dictionary<DateOnly, MonthlySummaryDTO>
        {
            [new(2022, 12, 1)] = new(new(2022, 12, 1), 70_000m, 40_000m),
            [new(2023, 12, 1)] = new(new(2023, 12, 1), 115_000m, 40_000m),
            [new(2024, 12, 1)] = new(new(2024, 12, 1), 115_000m, 40_000m),
            [new(2025, 9, 1)] = new(new(2025, 9, 1), 130_000m, 40_000m),
            [new(2025, 11, 1)] = new(new(2025, 11, 1), 70_000m, 40_000m),
            [new(2026, 1, 1)] = new(new(2026, 1, 1), 72_000m, 40_000m),
            [new(2026, 2, 1)] = new(new(2026, 2, 1), 120_000m, 40_000m),
            [new(2026, 3, 1)] = new(new(2026, 3, 1), 120_000m, 40_000m),
            [new(2026, 4, 1)] = new(new(2026, 4, 1), 110_000m, 40_000m),
            [new(2026, 5, 1)] = new(new(2026, 5, 1), 119_000m, 40_000m),
            [SelectedDate] = new(SelectedDate, 125_000m, 42_000m)
        };
    private static readonly IReadOnlyDictionary<DateOnly, MonthlyNetworthChangeDTO> Changes =
        new Dictionary<DateOnly, MonthlyNetworthChangeDTO>
        {
            [new(2026, 2, 1)] = new(new(2026, 2, 1), 48_000m, 0.6667f, 0m, 0f, 48_000m, 1.5f),
            [new(2026, 3, 1)] = new(new(2026, 3, 1), 0m, 0f, 0m, 0f, 0m, 0f),
            [new(2026, 4, 1)] = new(new(2026, 4, 1), -10_000m, -0.0833f, 0m, 0f, -10_000m, -0.125f),
            [new(2026, 5, 1)] = new(new(2026, 5, 1), 9_000m, 0.0818f, 0m, 0f, 9_000m, 0.1286f),
            [SelectedDate] = new(SelectedDate, 6_000m, 0.0504f, 2_000m, 0.05f, 4_000m, 0.0506f)
        };
    private static readonly IReadOnlyDictionary<DateOnly, (ChangeDirection Asset, ChangeDirection Liability, ChangeDirection NetWorth)> Directions =
        new Dictionary<DateOnly, (ChangeDirection, ChangeDirection, ChangeDirection)>
        {
            [new(2026, 2, 1)] = (ChangeDirection.Positive, ChangeDirection.Zero, ChangeDirection.Positive),
            [new(2026, 3, 1)] = (ChangeDirection.Zero, ChangeDirection.Zero, ChangeDirection.Zero),
            [new(2026, 4, 1)] = (ChangeDirection.Negative, ChangeDirection.Zero, ChangeDirection.Negative),
            [new(2026, 5, 1)] = (ChangeDirection.Positive, ChangeDirection.Zero, ChangeDirection.Positive),
            [SelectedDate] = (ChangeDirection.Positive, ChangeDirection.Negative, ChangeDirection.Positive)
        };

    public Task<MonthlySummaryDTO?> GetMonthlySummary(DateOnly selectedDate)
    {
        return Task.FromResult(Summaries.GetValueOrDefault(selectedDate));
    }

    public Task<MonthlyNetworthChangeDTO> GetMonthlyNetworthChangeAsync(DateOnly selectedDate)
    {
        return Task.FromResult(Changes.GetValueOrDefault(selectedDate) ?? MonthlyNetworthChangeDTO.Default);
    }

    public ChangeDirection GetChangeDirection(SummaryType summaryType, MonthlyNetworthChangeDTO changes)
    {
        if (!Directions.TryGetValue(changes.SelectedDate, out var directions))
        {
            return ChangeDirection.Unavailable;
        }

        return summaryType switch
        {
            SummaryType.ASSET => directions.Asset,
            SummaryType.LIABILITY => directions.Liability,
            SummaryType.NETWORTH => directions.NetWorth,
            _ => throw new ArgumentOutOfRangeException(nameof(summaryType), summaryType, null)
        };
    }

    public Task<IReadOnlyList<TrendDTO>> GetMonthlyTrendsAsync(DateOnly selectedDate)
    {
        IReadOnlyList<TrendDTO> trends =
        [
            new(new DateOnly(2025, 11, 1), 30_000m, null, null),
            new(new DateOnly(2026, 1, 1), 32_000m, null, null),
            new(new DateOnly(2026, 2, 1), 80_000m, 48_000m, 1.5f),
            new(new DateOnly(2026, 3, 1), 80_000m, 0m, 0f),
            new(new DateOnly(2026, 4, 1), 70_000m, -10_000m, -0.125f),
            new(new DateOnly(2026, 5, 1), 79_000m, 9_000m, 0.1286f),
            new(SelectedDate, 83_000m, 4_000m, 0.0506f)
        ];
        return Task.FromResult(trends);
    }

    public Task<IReadOnlyList<TrendDTO>> GetYearlyTrendsAsync(DateOnly selectedDate)
    {
        IReadOnlyList<TrendDTO> trends =
        [
            new(new DateOnly(2022, 12, 1), 30_000m, null, null),
            new(new DateOnly(2023, 12, 1), 75_000m, 45_000m, 1.5f),
            new(new DateOnly(2024, 12, 1), 75_000m, 0m, 0f),
            new(new DateOnly(2025, 9, 1), 90_000m, 15_000m, 0.2f),
            new(SelectedDate, 83_000m, -7_000m, -0.0778f)
        ];
        return Task.FromResult(trends);
    }
}
