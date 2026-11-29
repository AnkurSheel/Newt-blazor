using Microsoft.AspNetCore.Components;

using NetWorthTracker.Business.Features.FinancialSummary.Api;

namespace NetWorthTracker.UI.Components;

public partial class FinancialSummaryContainer : ComponentBase
{
    private DateOnly _lastFetchedDate;
    private MonthlyNetworthChangeDTO _monthlyNetworthChange = MonthlyNetworthChangeDTO.Default;
    private MonthlySummaryDTO? _monthlySummary;

    [CascadingParameter]
    public DateOnly SelectedDate { get; set; }

    [Inject]
    private IFinancialSummaryService _financialSummaryService { get; set; } = null!;

    protected override async Task OnParametersSetAsync()
    {
        if (SelectedDate != _lastFetchedDate)
        {
            _lastFetchedDate = SelectedDate;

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
