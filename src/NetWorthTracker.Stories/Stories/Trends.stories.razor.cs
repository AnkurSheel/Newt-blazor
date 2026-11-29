using NetWorthTracker.UI.Components.Charts;

namespace NetWorthTracker.Stories.Stories;

public partial class Trends_stories
{
    private readonly IReadOnlyList<ChartData> _monthlyCumulative =
    [
        new(new DateOnly(2026, 1, 1), 10000),
        new(new DateOnly(2026, 2, 1), 25000),
        new(new DateOnly(2026, 3, 1), 25000),
        new(new DateOnly(2026, 4, 1), 15000),
        new(new DateOnly(2026, 5, 1), null),
        new(new DateOnly(2026, 6, 1), 8000)
    ];

    private readonly IReadOnlyList<ChartData> _monthlyPercentage =
    [
        new(new DateOnly(2026, 1, 1), null),
        new(new DateOnly(2026, 2, 1), 1.5),
        new(new DateOnly(2026, 3, 1), 0),
        new(new DateOnly(2026, 4, 1), -0.4),
        new(new DateOnly(2026, 5, 1), null),
        new(new DateOnly(2026, 6, 1), null)
    ];

    private readonly IReadOnlyList<ChartData> _monthlyAbsolute =
    [
        new(new DateOnly(2026, 1, 1), null),
        new(new DateOnly(2026, 2, 1), 15000),
        new(new DateOnly(2026, 3, 1), 0),
        new(new DateOnly(2026, 4, 1), -10000),
        new(new DateOnly(2026, 5, 1), null),
        new(new DateOnly(2026, 6, 1), null)
    ];

    private readonly IReadOnlyList<ChartData> _yearlyCumulative =
    [
        new(new DateOnly(2021, 12, 1), 10000),
        new(new DateOnly(2022, 12, 1), 25000),
        new(new DateOnly(2023, 12, 1), 25000),
        new(new DateOnly(2024, 12, 1), 15000),
        new(new DateOnly(2025, 1, 1), null),
        new(new DateOnly(2026, 12, 1), 8000)
    ];

    private readonly IReadOnlyList<ChartData> _yearlyPercentage =
    [
        new(new DateOnly(2021, 12, 1), null),
        new(new DateOnly(2022, 12, 1), 1.5),
        new(new DateOnly(2023, 12, 1), 0),
        new(new DateOnly(2024, 12, 1), -0.4),
        new(new DateOnly(2025, 1, 1), null),
        new(new DateOnly(2026, 12, 1), null)
    ];

    private readonly IReadOnlyList<ChartData> _yearlyAbsolute =
    [
        new(new DateOnly(2021, 12, 1), null),
        new(new DateOnly(2022, 12, 1), 15000),
        new(new DateOnly(2023, 12, 1), 0),
        new(new DateOnly(2024, 12, 1), -10000),
        new(new DateOnly(2025, 1, 1), null),
        new(new DateOnly(2026, 12, 1), null)
    ];
}
