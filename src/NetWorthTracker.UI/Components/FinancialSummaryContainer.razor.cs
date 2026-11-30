using Microsoft.AspNetCore.Components;

using NetWorthTracker.Business.Features.FinancialSummary.Api;

namespace NetWorthTracker.UI.Components;

public partial class FinancialSummaryContainer : ComponentBase
{
    private DateOnly _lastFetchedDate;
    private int _lastRefreshVersion;
    private MonthlyNetworthChangeDTO _monthlyNetworthChange = MonthlyNetworthChangeDTO.Default;
    private MonthlySummaryDTO? _monthlySummary;

    [CascadingParameter]
    public DateOnly SelectedDate { get; set; }

    [Parameter]
    public int RefreshVersion { get; set; }

    [Inject]
    private IFinancialSummaryService _financialSummaryService { get; set; } = null!;

    protected override async Task OnParametersSetAsync()
    {
        if (SelectedDate != _lastFetchedDate || RefreshVersion != _lastRefreshVersion)
        {
            _lastFetchedDate = SelectedDate;
            _lastRefreshVersion = RefreshVersion;

            await LoadSummaryAsync();
            await LoadMonthlyNetworthChangeAsync();
        }
    }

    private async Task LoadSummaryAsync()
    {
        _monthlySummary = await _financialSummaryService.GetMonthlySummary(SelectedDate);
    }

    private async Task LoadMonthlyNetworthChangeAsync()
    {
        _monthlyNetworthChange = await _financialSummaryService.GetMonthlyNetworthChangeAsync(SelectedDate);
    }

    private ChangeDirection GetChangeDirection(SummaryType summaryType)
    {
        return _financialSummaryService.GetChangeDirection(summaryType, _monthlyNetworthChange);
    }
}
